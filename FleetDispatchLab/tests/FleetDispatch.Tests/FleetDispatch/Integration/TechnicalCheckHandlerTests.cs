// Інтеграційні тести обробника техогляду.
// відправник (TechnicalCheck) - контракт - переклад - DispatchService - агрегат - MemorySession.
using FleetDispatch.Application.Services;
using FleetDispatch.Infrastructure.Persistence;
using FleetDispatch.Integration;
using FleetDispatch.Integration.Contracts;
using TechnicalControl.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class TechnicalCheckHandlerTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;   // 08:00 (+02:00)

    // Підготовка для всіх тестів: заброньована машина без допусків, ревізія 1
    private static (MemorySession Session, TechnicalCheckHandler Handler) Setup()
    {
        var session = new MemorySession(TestFixture.Reserved());
        var clock = new StubClock(BaseTime);
        var service = new DispatchService(session, session, new StubActorContext(TestFixture.Dispatcher), clock);
        return (session, new TechnicalCheckHandler(service, clock));
    }

    // JSON формує справжній відправник (контекст Технічний контроль): 07:45, 45200 км, справний
    private static string SenderJson(decimal fuelLiters = 60m)
    {
        var check = new TechnicalCheck("AA-1042-KX", "MECH-07", "Бондар Т.");
        check.Complete(isRoadworthy: true, 45200, fuelLiters, BaseTime.AddMinutes(-15));
        return check.PendingJson();
    }

    // Тест 1. Коректний техогляд застосовується.
    // перевіряє: повідомлення механіка проходить увесь ланцюжок і техдопуск зберігається.
    [Fact]
    public async Task ValidMessage_FromSender_IsAppliedAndCommitted()
    {
        // Підготовка
        var (session, handler) = Setup();

        // Дія
        var receipt = await handler.HandleAsync(SenderJson());

        // Перевірка
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        var clearance = stored.Vehicle.CurrentTechnicalClearance!;
        Assert.Equal(Receipt.Applied, receipt);                        
        Assert.Equal(2, stored.Revision);                              
        Assert.True(clearance.IsRoadworthy);                           
        Assert.Equal(45200, clearance.OdometerKm);                     
        Assert.Equal(BaseTime.AddMinutes(-15), clearance.InspectedAt); 
    }

    // Тест 2. Доменна відмова: 'справний' з порожнім баком.
    // перевіряє: контракт правильний (паливо 0 не від'ємне), але правило домену з ЛР3
    // забороняє справний автомобіль без пального. Відмовляє конструктор TechnicalClearance під час перекладу.
    [Fact]
    public async Task DomainRefusal_RoadworthyWithEmptyTank_DoesNotCommit()
    {
        // Підготовка
        var (session, handler) = Setup();

        // Дія + перевірка
        await Assert.ThrowsAsync<ArgumentException>(() => handler.HandleAsync(SenderJson(fuelLiters: 0m)));

        // Сховище не змінилося
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(1, stored.Revision);
        Assert.Null(stored.Vehicle.CurrentTechnicalClearance);
    }
}
