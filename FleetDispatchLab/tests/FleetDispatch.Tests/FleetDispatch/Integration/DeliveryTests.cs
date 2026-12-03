// тести протоколу доставлення і локальної атомарності: Outbox відправника - транспорт - Inbox одержувача.
using FleetDispatch.Application.Services;
using FleetDispatch.Infrastructure.Messaging;
using FleetDispatch.Infrastructure.Persistence;
using FleetDispatch.Integration;
using FleetDispatch.Integration.Contracts;
using MedicalAdmission.Infrastructure.Messaging;
using MedicalAdmission.Infrastructure.Messaging.Outbox;
using MedicalAdmission.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class DeliveryTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;

    // Відправник: огляд завершено, результат і запис Outbox зафіксовано разом
    private static MedicalExamStore SenderWithCompletedExam()
    {
        var exam = new MedicalExam("AA-1042-KX", "DRV-01", "Ковальчук Г.");
        exam.Complete(isFit: true, BaseTime.AddMinutes(-20));
        var store = new MedicalExamStore();
        store.SaveCompleted(exam);
        return store;
    }

    // Одержувач: машина Reserved, ревізія 1; failedCommits — скільки перших фіксацій зірве MemorySession
    private static (MemorySession Session, MedicalExamHandler Handler) Receiver(int failedCommits = 0)
    {
        var session = new MemorySession(TestFixture.Reserved()) { FailNextCommits = failedCommits };
        var clock = new StubClock(BaseTime);
        var service = new ClearanceIntakeService(session, session, session, clock);
        return (session, new MedicalExamHandler(service, session, clock));
    }

    // Ревізія машини: 1 — ефекту немає, 2 — один ефект
    private static async Task<long> RevisionAsync(MemorySession session) =>
        (await session.FindAsync(TestFixture.DefaultVehicleId))!.Revision;

    // Тест 0. Відмова відправника до фіксації.
    // перевіряє: огляд не завершено — SaveCompleted відмовляє, і в сховищі відправника
    // не з'являється ні результат, ні запис Outbox (локальна атомарність відправника).
    [Fact]
    public void SenderRefusalBeforeCommit_LeavesNoOutbox()
    {
        // Підготовка: огляд створено, але не завершено
        var exam = new MedicalExam("AA-1042-KX", "DRV-01", "Ковальчук Г.");
        var store = new MedicalExamStore();

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() => store.SaveCompleted(exam));
        Assert.Null(store.State.ResultCode);   // предметної зміни немає
        Assert.Null(store.State.Outbox);       // запису Outbox немає
    }

    // Тест 1. Звичайна доставка.
    // перевіряє: видавець бере зафіксований запис Outbox, одержувач застосовує факт і записує Inbox,
    // після підтвердження запис Outbox позначається доставленим.
    [Fact]
    public async Task NormalDelivery_AppliesOnce_AndMarksSent()
    {
        // Підготовка
        var sender = SenderWithCompletedExam();
        var (session, handler) = Receiver();
        var publisher = new OutboxPublisher(sender, new LocalTransport(handler));

        // Дія
        await publisher.PublishAsync();

        // Перевірка
        Assert.True(sender.State.Outbox!.Sent);           // Outbox: доставлено
        Assert.Equal(1, session.InboxCount);               // Inbox: один запис
        Assert.Equal(2, await RevisionAsync(session));    // один локальний ефект
    }

    // Тест 2. Повтор після втрати підтвердження.
    // перевіряє: одержувач застосував факт, але відповідь загубилась — відправник не позначає доставлення
    // і повторює той самий MessageId і зміст; одержувач за записом Inbox бачить точний повтор.
    [Fact]
    public async Task LostAcknowledgement_Retry_DoesNotApplyTwice()
    {
        // Підготовка
        var sender = SenderWithCompletedExam();
        var (session, handler) = Receiver();
        var transport = new LocalTransport(handler) { LoseNextAcknowledgement = true };
        var publisher = new OutboxPublisher(sender, transport);

        // Спроба 1: факт застосовано, підтвердження втрачено
        await Assert.ThrowsAsync<IOException>(() => publisher.PublishAsync());
        Assert.False(sender.State.Outbox!.Sent);           // відправник не знає про успіх
        Assert.Equal(2, await RevisionAsync(session));    // а одержувач уже застосував

        // Спроба 2: те саме повідомлення ще раз
        await publisher.PublishAsync();

        // Перевірка
        Assert.Equal(Receipt.Duplicate, transport.LastReceipt);   // одержувач розпізнав повтор
        Assert.True(sender.State.Outbox!.Sent);                   // тепер доставлено
        Assert.Equal(1, session.InboxCount);                      // запис Inbox один
        Assert.Equal(2, await RevisionAsync(session));            // другого ефекту немає
    }

    // Тест 3. Збій перед локальною фіксацією одержувача.
    // перевіряє: агрегат уже прийняв рішення, але SaveChangesAsync зірвався — не має лишитися
    // ні допуску без запису Inbox, ні запису Inbox без допуску. Наступна спроба застосовує факт один раз.

    [Fact]
    public async Task FailureBeforeReceiverCommit_LeavesNothing_ThenRetryAppliesOnce()
    {
        // Підготовка: перша фіксація одержувача зірветься
        var sender = SenderWithCompletedExam();
        var (session, handler) = Receiver(failedCommits: 1);
        var publisher = new OutboxPublisher(sender, new LocalTransport(handler));

        // Спроба 1: збій перед фіксацією
        await Assert.ThrowsAsync<IOException>(() => publisher.PublishAsync());

        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(1, stored.Revision);                        // стан машини не змінився
        Assert.Null(stored.Vehicle.CurrentMedicalClearance);     // допуску немає
        Assert.Equal(0, session.InboxCount);                     // запису Inbox немає
        Assert.False(sender.State.Outbox!.Sent);                 // відправник повторить

        // Підготовлене в невдалій спробі відкинуто: наступна фіксація нічого з нього не дописує
        await session.SaveChangesAsync();
        Assert.Equal(1, await RevisionAsync(session));
        Assert.Equal(0, session.InboxCount);

        // Спроба 2: фіксація проходить
        await publisher.PublishAsync();

        // Перевірка
        Assert.True(sender.State.Outbox!.Sent);
        Assert.Equal(1, session.InboxCount);
        Assert.Equal(2, await RevisionAsync(session));           // рівно один ефект
    }
}
