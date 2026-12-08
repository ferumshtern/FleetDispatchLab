using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Domain.Model.State;

// Знімок стану машини для збереження (лише дані, без подій)
public sealed record ServiceVehicleState(
    VehicleId Id,
    VehicleSpecialization Specialization,
    bool HasCurfewPass,
    VehicleStatus Status,
    BookingAllocation? CurrentBooking,
    MedicalClearance? CurrentMedicalClearance,
    TechnicalClearance? CurrentTechnicalClearance,
    WaybillState? ActiveWaybill,
    ReturnInspection? CurrentReturnInspection,
    DamageAct? ActiveDamageBlock);

// Знімок дорожнього листа
public sealed record WaybillState(
    WaybillId Id,
    WorkOrderId WorkOrderId,
    DriverId DriverId,
    int InitialOdometerKm,
    decimal InitialFuelLiters,
    DateTimeOffset OpenedAt,
    int? FinalOdometerKm,
    decimal? FinalFuelLiters,
    DateTimeOffset? ClosedAt,
    WaybillStatus Status,
    DamageAct? AttachedDamageAct);
