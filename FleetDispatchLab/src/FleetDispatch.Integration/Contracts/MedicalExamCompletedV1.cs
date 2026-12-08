// контракт, як його бачить одержувач
namespace FleetDispatch.Integration.Contracts;

// Зовнішнє повідомлення версії 1 (лише погоджені поля)
public sealed record MedicalExamCompletedV1
{
    public required Guid MessageId { get; init; }
    public required int Version { get; init; }
    public required string VehicleId { get; init; }
    public required string DriverId { get; init; }
    public required DateTimeOffset ExaminedAtUtc { get; init; }
    public required string ResultCode { get; init; }
    public required string MedWorkerName { get; init; }
}

