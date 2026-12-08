namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record ReturnInspection
{
    public MechanicId MechanicId { get; }
    public int FinalOdometerKm { get; }
    public decimal FinalFuelLiters { get; }
    public DamageAct? DamageAct { get; }
    public DateTimeOffset InspectedAt { get; }

    public bool IsClean => DamageAct is null;

    public ReturnInspection(
        MechanicId mechanicId,
        int finalOdometerKm,
        decimal finalFuelLiters,
        DateTimeOffset inspectedAt,
        DamageAct? damageAct = null)
    {
        ArgumentNullException.ThrowIfNull(mechanicId);

        if (finalOdometerKm < 0)
            throw new ArgumentOutOfRangeException(nameof(finalOdometerKm), "Кінцевий одометр не може бути від'ємним.");
        if (finalFuelLiters < 0)
            throw new ArgumentOutOfRangeException(nameof(finalFuelLiters), "Кінцевий залишок палива не може бути від'ємним.");

        MechanicId = mechanicId;
        FinalOdometerKm = finalOdometerKm;
        FinalFuelLiters = finalFuelLiters;
        InspectedAt = inspectedAt;
        DamageAct = damageAct;
    }
}