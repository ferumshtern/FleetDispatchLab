// зовнішнє повідомлення відправника
namespace MedicalAdmission.Integration.Outgoing;

// Власний DTO відправника (без жодних типів FleetDispatch)
public sealed record MedicalExamCompletedMessage(
    Guid MessageId,
    int Version,
    string VehicleId,
    string DriverId,
    DateTimeOffset ExaminedAtUtc,
    string ResultCode,
    string MedWorkerName);
