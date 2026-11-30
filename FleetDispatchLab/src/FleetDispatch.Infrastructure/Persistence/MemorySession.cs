using FleetDispatch.Application.Ports;
using FleetDispatch.Domain.Model.Entities;
using FleetDispatch.Domain.Model.State;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Infrastructure.Persistence;

// сховище в пам'яті
public sealed class MemorySession : IServiceVehicleRepository, IUnitOfWork
{
    // Зафіксовані дані
    private readonly Dictionary<string, (ServiceVehicleState State, long Revision)> rows = [];

    // Підготовлені зміни
    private readonly Dictionary<string, (ServiceVehicleState State, long ExpectedRevision)> staged = [];

    // Початкові дані, ревізія 1
    public MemorySession(params ServiceVehicle[] seed)
    {
        foreach (var vehicle in seed)
            rows[vehicle.Id.Value] = (vehicle.ToState(), 1);
    }

    public Task<LoadedVehicle?> FindAsync(VehicleId id)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (!rows.TryGetValue(id.Value, out var row))
            return Task.FromResult<LoadedVehicle?>(null);

        // Новий екземпляр зі знімка
        var vehicle = ServiceVehicle.Restore(row.State);
        return Task.FromResult<LoadedVehicle?>(new LoadedVehicle(vehicle, row.Revision));
    }

    public void Stage(ServiceVehicle vehicle, long expectedRevision)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        // Знімок береться одразу
        staged[vehicle.Id.Value] = (vehicle.ToState(), expectedRevision);
    }

    public Task SaveChangesAsync()
    {
        try
        {
            // 1. Перевірка ревізій
            foreach (var (key, change) in staged)
            {
                long currentRevision = rows.TryGetValue(key, out var row) ? row.Revision : 0;
                if (currentRevision != change.ExpectedRevision)
                    throw new ConcurrencyConflictException(
                        $"Автомобіль '{key}' змінено іншим учасником: очікувалась ревізія " +
                        $"{change.ExpectedRevision}, у сховищі {currentRevision}.");
            }

            // 2. Запис усього разом, ревізія + 1
            foreach (var (key, change) in staged)
                rows[key] = (change.State, change.ExpectedRevision + 1);

            return Task.CompletedTask;
        }
        finally
        {
            staged.Clear();
        }
    }
}
