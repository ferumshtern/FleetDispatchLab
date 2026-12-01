// переклад техогляду в локальну модель (захисний шар)
using FleetDispatch.Domain.Model.ValueObjects;
using FleetDispatch.Integration.Contracts;

namespace FleetDispatch.Integration.Translation;

// Локальні значення FleetDispatch, утворені з повідомлення
public sealed record LocalTechnicalCheck(VehicleId VehicleId, TechnicalClearance Clearance, Actor Mechanic);

public static class TechnicalCheckTranslator
{
    // Правило "справний з порожнім баком" перевіряє вже конструктор TechnicalClearance
    public static LocalTechnicalCheck ToLocal(TechnicalCheckCompletedV1 m) => new(
        new VehicleId(m.VehicleId),
        new TechnicalClearance(
            new MechanicId(m.MechanicId), m.InspectedAtUtc, m.OdometerKm, m.FuelLiters,
            isRoadworthy: m.ResultCode == "ROADWORTHY"),
        new Actor(m.MechanicName, Role.Mechanic));   // роль задає джерело факту, а не поле повідомлення
}
