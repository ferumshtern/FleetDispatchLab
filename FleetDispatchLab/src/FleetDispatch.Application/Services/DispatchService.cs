using FleetDispatch.Application.Ports;
using FleetDispatch.Domain.Model.Events;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Application.Services;

// Результат: номер листа і події
public sealed record OpenWaybillResult(WaybillId WaybillId, IReadOnlyList<DomainEvent> Events);

// Прикладна служба: координує кроки, правила - в агрегаті
public sealed class DispatchService(
    IServiceVehicleRepository vehicles,
    IUnitOfWork unitOfWork,
    IActorContext actorContext,
    IClock clock)
{
    public async Task<OpenWaybillResult> OpenWaybillAsync(VehicleId vehicleId)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);

        // 1. Завантаження
        var loaded = await vehicles.FindAsync(vehicleId)
            ?? throw new KeyNotFoundException($"Автомобіль '{vehicleId.Value}' не знайдено.");

        // 2. Довірені факти
        var actor = actorContext.CurrentActor;
        var now = clock.Now;

        // 3. Предметне рішення (при відмові кроки 4–5 не виконуються)
        var waybillId = new WaybillId(Guid.NewGuid());
        loaded.Vehicle.OpenWaybill(actor, waybillId, now);

        // 4. Підготовка зміни
        vehicles.Stage(loaded.Vehicle, loaded.Revision);

        // 5. Фіксація — лише після неї успіх
        await unitOfWork.SaveChangesAsync();

        return new OpenWaybillResult(waybillId, loaded.Vehicle.Events.ToList());
    }

    // ЛР5: застосування медогляду з контексту Медичний допуск (дані вже в локальних типах)
    public async Task RecordMedicalClearanceAsync(VehicleId vehicleId, MedicalClearance clearance, Actor medic)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);

        // 1. Завантаження
        var loaded = await vehicles.FindAsync(vehicleId)
            ?? throw new KeyNotFoundException($"Автомобіль '{vehicleId.Value}' не знайдено.");

        // 2. Предметне рішення (роль, стан Reserved, водій броні — перевіряє агрегат)
        loaded.Vehicle.RecordMedicalClearance(medic, clearance, clock.Now);

        // 3. Підготовка і фіксація
        vehicles.Stage(loaded.Vehicle, loaded.Revision);
        await unitOfWork.SaveChangesAsync();
    }

    // ЛР5: застосування техогляду з контексту Технічний контроль (дані вже в локальних типах)
    public async Task RecordTechnicalClearanceAsync(VehicleId vehicleId, TechnicalClearance clearance, Actor mechanic)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);

        // 1. Завантаження
        var loaded = await vehicles.FindAsync(vehicleId)
            ?? throw new KeyNotFoundException($"Автомобіль '{vehicleId.Value}' не знайдено.");

        // 2. Предметне рішення (роль механіка, стан Reserved — перевіряє агрегат)
        loaded.Vehicle.RecordTechnicalClearance(mechanic, clearance, clock.Now);

        // 3. Підготовка і фіксація
        vehicles.Stage(loaded.Vehicle, loaded.Revision);
        await unitOfWork.SaveChangesAsync();
    }
}
