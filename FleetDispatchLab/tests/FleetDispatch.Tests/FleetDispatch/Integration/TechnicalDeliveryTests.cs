// тести протоколу доставлення для відправника Технічний контроль.
using FleetDispatch.Application.Services;
using FleetDispatch.Infrastructure.Messaging;
using FleetDispatch.Infrastructure.Persistence;
using FleetDispatch.Integration;
using FleetDispatch.Integration.Contracts;
using TechnicalControl.Infrastructure.Messaging;
using TechnicalControl.Infrastructure.Messaging.Outbox;
using TechnicalControl.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class TechnicalDeliveryTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;

    // Тест 1. Відмова відправника техогляду до фіксації.
    // перевіряє: техогляд не завершено — SaveCompleted відмовляє, і в сховищі відправника
    // не з'являється ні результат, ні запис Outbox.
    [Fact]
    public void SenderRefusalBeforeCommit_LeavesNoOutbox()
    {
        // Підготовка: техогляд створено, але не завершено
        var check = new TechnicalCheck("AA-1042-KX", "MECH-07", "Бондар Т.");
        var store = new TechnicalCheckStore();

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() => store.SaveCompleted(check));
        Assert.Null(store.State.ResultCode);   // предметної зміни немає
        Assert.Null(store.State.Outbox);       // запису Outbox немає
    }

    // Тест 2. Повтор техогляду після втрати підтвердження.
    // перевіряє: одержувач застосував техдопуск, але відповідь загубилась — відправник повторює
    // той самий MessageId і зміст; одержувач за записом Inbox бачить точний повтор.
    [Fact]
    public async Task LostAcknowledgement_Retry_DoesNotApplyTwice()
    {
        // Підготовка: відправник зафіксував результат і Outbox; одержувач — машина Reserved, ревізія 1
        var check = new TechnicalCheck("AA-1042-KX", "MECH-07", "Бондар Т.");
        check.Complete(isRoadworthy: true, 45200, 60m, BaseTime.AddMinutes(-15));
        var sender = new TechnicalCheckStore();
        sender.SaveCompleted(check);

        var session = new MemorySession(TestFixture.Reserved());
        var clock = new StubClock(BaseTime);
        var service = new ClearanceIntakeService(session, session, session, clock);
        var transport = new TechnicalLocalTransport(new TechnicalCheckHandler(service, session, clock))
        {
            LoseNextAcknowledgement = true
        };
        var publisher = new OutboxPublisher(sender, transport);

        // Спроба 1: техдопуск застосовано, підтвердження втрачено
        await Assert.ThrowsAsync<IOException>(() => publisher.PublishAsync());
        Assert.False(sender.State.Outbox!.Sent);                                                // відправник не знає про успіх
        Assert.Equal(2, (await session.FindAsync(TestFixture.DefaultVehicleId))!.Revision);    // а одержувач уже застосував

        // Спроба 2: те саме повідомлення ще раз
        await publisher.PublishAsync();

        // Перевірка
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(Receipt.Duplicate, transport.LastReceipt);           // одержувач розпізнав повтор
        Assert.True(sender.State.Outbox!.Sent);                           // тепер доставлено
        Assert.Equal(1, session.InboxCount);                              // запис Inbox один
        Assert.Equal(2, stored.Revision);                                 // другого ефекту немає
        Assert.Equal(45200, stored.Vehicle.CurrentTechnicalClearance!.OdometerKm);   // техдопуск збережено
    }
}
