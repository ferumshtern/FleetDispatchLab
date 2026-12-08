using FleetDispatch.Application.Ports;
using FleetDispatch.Domain.Model.Entities;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Tests;

// Stub: заданий виконавець
internal sealed class StubActorContext(Actor actor) : IActorContext
{
    public Actor CurrentActor { get; } = actor;
}

// Stub: заданий час
internal sealed class StubClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now { get; } = now;
}

// Fake: сховище в пам'яті, запам'ятовує Stage
internal sealed class FakeVehicleRepository(ServiceVehicle vehicle, long revision) : IServiceVehicleRepository
{
    public ServiceVehicle? StagedVehicle { get; private set; }
    public long? StagedRevision { get; private set; }

    public Task<LoadedVehicle?> FindAsync(VehicleId id) =>
        Task.FromResult<LoadedVehicle?>(id == vehicle.Id ? new LoadedVehicle(vehicle, revision) : null);

    public void Stage(ServiceVehicle changed, long expectedRevision)
    {
        StagedVehicle = changed;
        StagedRevision = expectedRevision;
    }
}

// Spy: рахує виклики SaveChanges
internal sealed class SpyUnitOfWork : IUnitOfWork
{
    public int SaveCalls { get; private set; }

    public Task SaveChangesAsync()
    {
        SaveCalls++;
        return Task.CompletedTask;
    }
}

// Stub зі збоєм: імітує падіння сховища
internal sealed class FailingUnitOfWork : IUnitOfWork
{
    public Task SaveChangesAsync() =>
        throw new IOException("Імітація збою сховища під час фіксації.");
}
