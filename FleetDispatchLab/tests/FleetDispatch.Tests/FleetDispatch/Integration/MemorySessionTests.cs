using FleetDispatch.Application.Ports;
using FleetDispatch.Domain.Model.Events;
using FleetDispatch.Domain.Model.ValueObjects;
using FleetDispatch.Infrastructure.Persistence;
using Xunit;

namespace FleetDispatch.Tests;

// Інтеграційні тести: реальний MemorySession + агрегат
public sealed class MemorySessionTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;

    // відновлення — інший екземпляр, той самий стан, без подій
    [Fact]
    public async Task SaveChanges_ThenFind_ReturnsNewInstanceWithSameStateAndNoEvents()
    {
        // Підготовка: завантажили, відкрили рейс, зафіксували (ревізія 1 - 2)
        var session = new MemorySession(TestFixture.ReadyToOpen());
        var first = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        first.Vehicle.OpenWaybill(TestFixture.Dispatcher, TestFixture.OpenWaybillId, BaseTime);
        session.Stage(first.Vehicle, first.Revision);
        await session.SaveChangesAsync();

        // Дія: повторне завантаження
        var second = (await session.FindAsync(TestFixture.DefaultVehicleId))!;

        // Перевірка: інший екземпляр, той самий стан, без нових подій
        Assert.NotSame(first.Vehicle, second.Vehicle);
        Assert.Equal(first.Vehicle.ToState(), second.Vehicle.ToState());
        Assert.Equal(2, second.Revision);
        Assert.Empty(second.Vehicle.Events);

        // Відновлений агрегат працює далі за тими самими правилами
        second.Vehicle.ArriveAtBase(TestFixture.Dispatcher, BaseTime.AddHours(4));
        Assert.IsType<VehicleArrivedAtBaseEvent>(Assert.Single(second.Vehicle.Events));
    }

    // конфлікт ревізій двох диспетчерів
    [Fact]
    public async Task SaveChanges_WithStaleRevision_RejectsAndKeepsStoredState()
    {
        // Підготовка: два учасники прочитали ту саму машину (ревізія 1)
        var session = new MemorySession(TestFixture.ReadyToOpen());
        var dispatcherCopy = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        var gridCopy = (await session.FindAsync(TestFixture.DefaultVehicleId))!;

        // Диспетчер першим випускає машину в рейс - ревізія 2
        dispatcherCopy.Vehicle.OpenWaybill(TestFixture.Dispatcher, TestFixture.OpenWaybillId, BaseTime);
        session.Stage(dispatcherCopy.Vehicle, dispatcherCopy.Revision);
        await session.SaveChangesAsync();

        // ОДС за застарілою копією витісняє бронь 
        gridCopy.Vehicle.PreemptForEmergency(TestFixture.GridDispatcher, new WorkOrderId("EMG-RACE-01"),
            TestFixture.EmergencyCrew, TestFixture.BackupDriver, TestFixture.DaytimeWindow(), BaseTime.AddMinutes(1));
        session.Stage(gridCopy.Vehicle, gridCopy.Revision);

        // Дія + перевірка: запис із ревізією 1 відхилено
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => session.SaveChangesAsync());

        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(2, stored.Revision);
        Assert.Equal(VehicleStatus.InTransit, stored.Vehicle.Status);
        Assert.Equal(DispatchPriority.Planned, stored.Vehicle.CurrentBooking!.Priority);
    }
}
