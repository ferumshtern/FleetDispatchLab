// переклад зовнішнього факту в локальну модель (захисний шар)
using FleetDispatch.Domain.Model.ValueObjects;
using FleetDispatch.Integration.Contracts;

namespace FleetDispatch.Integration.Translation;

// Локальні значення FleetDispatch, утворені з повідомлення
public sealed record LocalMedicalExam(VehicleId VehicleId, MedicalClearance Clearance, Actor Medic);

public static class MedicalExamTranslator
{
    public static LocalMedicalExam ToLocal(MedicalExamCompletedV1 m) => new(
        new VehicleId(m.VehicleId),
        new MedicalClearance(new DriverId(m.DriverId), m.ExaminedAtUtc, isFit: m.ResultCode == "FIT"),
        new Actor(m.MedWorkerName, Role.MedWorker));   // роль задає джерело факту, а не поле повідомлення
}
