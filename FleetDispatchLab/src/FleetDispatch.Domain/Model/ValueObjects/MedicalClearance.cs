namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record MedicalClearance
{
    public DriverId DriverId { get; }
    public DateTimeOffset ExaminedAt { get; }
    public bool IsFit { get; }
    public bool HasEmergencyForemanExtension { get; }

    public MedicalClearance(
        DriverId driverId,
        DateTimeOffset examinedAt,
        bool isFit,
        bool hasEmergencyForemanExtension = false)
    {
        DriverId = driverId ?? throw new ArgumentNullException(nameof(driverId));
        ExaminedAt = examinedAt;
        IsFit = isFit;
        HasEmergencyForemanExtension = hasEmergencyForemanExtension;
    }
}