// Інтеграційні тести обробника медогляду.
// Ланцюжок: відправник (MedicalExam) - контракт - переклад - DispatchService - агрегат - MemorySession.
using System.Text.Json.Nodes;
using FleetDispatch.Application.Services;
using FleetDispatch.Infrastructure.Persistence;
using FleetDispatch.Integration;
using FleetDispatch.Integration.Contracts;
using FleetDispatch.Integration.Validation;
using MedicalAdmission.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class MedicalExamHandlerTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;   // 08:00 (+02:00)

    // Підготовка для всіх тестів: заброньована машина AA-1042-KX (водій DRV-01), ревізія 1, допусків немає
    private static (MemorySession Session, MedicalExamHandler Handler) Setup()
    {
        var session = new MemorySession(TestFixture.Reserved());
        var clock = new StubClock(BaseTime);
        var service = new ClearanceIntakeService(session, session, session, clock);   // сховище, Inbox і фіксація — одна сесія
        return (session, new MedicalExamHandler(service, session, clock));
    }

    // JSON формує справжній відправник (контекст Медичний допуск): огляд о 07:40, придатний
    private static string SenderJson(string driverId = "DRV-01")
    {
        var exam = new MedicalExam("AA-1042-KX", driverId, "Ковальчук Г.");
        exam.Complete(isFit: true, BaseTime.AddMinutes(-20));
        return exam.PendingJson();
    }

    // Тест 1. Коректне повідомлення застосовується.
    // перевіряє повідомлення відправника проходить увесь ланцюжок і зберігається у сховищі.
    [Fact]
    public async Task ValidMessage_FromSender_IsAppliedAndCommitted()
    {
        // Підготовка
        var (session, handler) = Setup();

        // Дія
        var receipt = await handler.HandleAsync(SenderJson());

        // Перевірка
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(Receipt.Applied, receipt);                       // обробник повідомив "застосовано"
        Assert.Equal(2, stored.Revision);                             // було одне збереження
        Assert.True(stored.Vehicle.CurrentMedicalClearance!.IsFit);   // "FIT" перекладено в IsFit = true
        Assert.Equal(BaseTime.AddMinutes(-20), stored.Vehicle.CurrentMedicalClearance.ExaminedAt);   // час факту
        Assert.Equal(1, session.InboxCount);   // запис Inbox зафіксовано разом з ефектом
    }

    // Тест 2. Порушення контракту не змінює стан.
    // перевіряє: повідомлення без обов'язкового поля відхиляється ще на перевірці контракту.
    [Fact]
    public async Task InvalidContract_DoesNotChangeStoredState()
    {
        // Підготовка: правильне повідомлення, з якого прибрано DriverId
        var (session, handler) = Setup();
        var json = MedicalExamMessages.Valid();
        json.Remove("DriverId");

        // Дія + перевірка: відмова з точним кодом причини
        var error = await Assert.ThrowsAsync<ContractViolationException>(() => handler.HandleAsync(json.ToJsonString()));
        Assert.Equal(ContractErrors.MissingField, error.Code);

        // Сховище не змінилося
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(1, stored.Revision);                        // збереження не було
        Assert.Null(stored.Vehicle.CurrentMedicalClearance);     // допуск не записано
        Assert.Equal(0, session.InboxCount);   // запису Inbox теж немає
    }

    // Тест 3. Точний повтор не застосовується вдруге.
    // перевіряє: те саме повідомлення (той самий MessageId і зміст) розпізнається як дубль.
    [Fact]
    public async Task ExactDuplicate_IsNotAppliedTwice()
    {
        // Підготовка: повідомлення вже застосовано один раз
        var (session, handler) = Setup();
        var json = SenderJson();
        await handler.HandleAsync(json);

        // Дія: той самий текст удруге
        var receipt = await handler.HandleAsync(json);

        // Перевірка
        Assert.Equal(Receipt.Duplicate, receipt);                                              
        Assert.Equal(2, (await session.FindAsync(TestFixture.DefaultVehicleId))!.Revision); 
        Assert.Equal(1, session.InboxCount);   // запис Inbox один
    }

    // Тест 4. Той самий MessageId з іншим змістом — конфлікт.
    // Що перевіряє: повідомлення з уже відомим MessageId, але іншим результатом (UNFIT) відхиляється.
    [Fact]
    public async Task SameMessageIdChangedContent_IsConflict()
    {
        // Підготовка: застосовано FIT, потім у тому самому повідомленні змінено результат
        var (session, handler) = Setup();
        var json = SenderJson();
        await handler.HandleAsync(json);

        var changed = JsonNode.Parse(json)!.AsObject();
        changed["ResultCode"] = "UNFIT";

        // Дія + перевірка: конфлікт
        await Assert.ThrowsAsync<MessageConflictException>(() => handler.HandleAsync(changed.ToJsonString()));

        // Перше рішення не перезаписано
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(2, stored.Revision);
        Assert.True(stored.Vehicle.CurrentMedicalClearance!.IsFit);
        Assert.Equal(1, session.InboxCount);  // Inbox не змінився
    }

    // Тест 5. Предметна відмова агрегату нічого не фіксує.
    // перевіряє: контракт правильний, але водій DRV-99 не той, на кого заброньована машина.
    [Fact]
    public async Task DomainRefusal_OtherDriver_DoesNotCommit()
    {
        // Підготовка
        var (session, handler) = Setup();

        // Дія + перевірка: відмовляє ServiceVehicle.RecordMedicalClearance
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(SenderJson(driverId: "DRV-99")));

        // Сховище не змінилося
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(1, stored.Revision);
        Assert.Null(stored.Vehicle.CurrentMedicalClearance);
        Assert.Equal(0, session.InboxCount);  // відхилене повідомлення не записано в Inbox
    }
}
