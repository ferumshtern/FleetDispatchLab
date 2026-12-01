// контракт техогляд завершено, як його бачить одержувач
namespace FleetDispatch.Integration.Contracts;

// Зовнішнє повідомлення версії 1 (лише погоджені поля)
public sealed record TechnicalCheckCompletedV1
{
    public required Guid MessageId { get; init; }
    public required int Version { get; init; }
    public required string VehicleId { get; init; }
    public required string MechanicId { get; init; }
    public required DateTimeOffset InspectedAtUtc { get; init; }
    public required int OdometerKm { get; init; }
    public required decimal FuelLiters { get; init; }
    public required string ResultCode { get; init; }
    public required string MechanicName { get; init; }
}
