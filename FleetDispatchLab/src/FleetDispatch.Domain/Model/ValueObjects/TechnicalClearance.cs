namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record TechnicalClearance
{
    public MechanicId MechanicId { get; }
    public DateTimeOffset InspectedAt { get; }
    public int OdometerKm { get; }
    public decimal FuelLiters { get; }
    public bool IsRoadworthy { get; }

    public TechnicalClearance(
        MechanicId mechanicId,
        DateTimeOffset inspectedAt,
        int odometerKm,
        decimal fuelLiters,
        bool isRoadworthy)
    {
        ArgumentNullException.ThrowIfNull(mechanicId);

        if (odometerKm < 0)
            throw new ArgumentOutOfRangeException(nameof(odometerKm), "Показник одометра не може бути від'ємним.");
        if (fuelLiters < 0)
            throw new ArgumentOutOfRangeException(nameof(fuelLiters), "Залишок палива не може бути від'ємним.");
        if (isRoadworthy && fuelLiters == 0)
            throw new ArgumentException("Автомобіль із порожнім баком не може отримати технічний допуск до рейсу.");

        MechanicId = mechanicId;
        InspectedAt = inspectedAt;
        OdometerKm = odometerKm;
        FuelLiters = fuelLiters;
        IsRoadworthy = isRoadworthy;
    }
}