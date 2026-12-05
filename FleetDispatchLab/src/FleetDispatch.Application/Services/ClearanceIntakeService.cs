// прикладна служба прийому допусків з інших контекстів
using FleetDispatch.Application.Ports;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Application.Services;

public sealed class ClearanceIntakeService(
    IServiceVehicleRepository vehicles,
    IInbox inbox,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    // Медогляд з контексту "Медичний допуск"
    public async Task RecordMedicalClearanceAsync(
        VehicleId vehicleId, MedicalClearance clearance, Actor medic, InboxEntry entry)
    {
        var loaded = await LoadAsync(vehicleId);

        // Предметне рішення (роль, стан Reserved, водій броні — перевіряє агрегат)
        loaded.Vehicle.RecordMedicalClearance(medic, clearance, clock.Now);

        await CommitWithInboxAsync(loaded, entry);
    }

    // Техогляд з контексту "Технічний контроль"
    public async Task RecordTechnicalClearanceAsync(
        VehicleId vehicleId, TechnicalClearance clearance, Actor mechanic, InboxEntry entry)
    {
        var loaded = await LoadAsync(vehicleId);

        // Предметне рішення (роль механіка, стан Reserved — перевіряє агрегат)
        loaded.Vehicle.RecordTechnicalClearance(mechanic, clearance, clock.Now);

        await CommitWithInboxAsync(loaded, entry);
    }

    private async Task<LoadedVehicle> LoadAsync(VehicleId vehicleId)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);
        return await vehicles.FindAsync(vehicleId)
            ?? throw new KeyNotFoundException($"Автомобіль '{vehicleId.Value}' не знайдено.");
    }

    // Предметний ефект і запис Inbox: підготувати обидва, зафіксувати одним викликом
    private async Task CommitWithInboxAsync(LoadedVehicle loaded, InboxEntry entry)
    {
        vehicles.Stage(loaded.Vehicle, loaded.Revision);
        inbox.StageProcessed(entry);
        await unitOfWork.SaveChangesAsync();   // або все разом, або нічого
    }
}
