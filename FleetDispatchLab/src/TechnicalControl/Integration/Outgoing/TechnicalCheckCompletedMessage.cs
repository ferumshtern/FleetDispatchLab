// ЛР5: новий файл — зовнішнє повідомлення відправника Технічний контроль
namespace TechnicalControl.Integration.Outgoing;

// Власний DTO відправника (без жодних типів FleetDispatch)
public sealed record TechnicalCheckCompletedMessage(
    Guid MessageId,
    int Version,
    string VehicleId,
    string MechanicId,
    DateTimeOffset InspectedAtUtc,
    int OdometerKm,
    decimal FuelLiters,
    string ResultCode,
    string MechanicName);
