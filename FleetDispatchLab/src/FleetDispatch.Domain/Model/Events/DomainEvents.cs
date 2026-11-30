using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Domain.Model.Events;

public abstract record DomainEvent(DateTimeOffset OccurredAt);

public sealed record VehicleReservedEvent(
    VehicleId VehicleId,
    WorkOrderId WorkOrderId,
    DispatchPriority Priority,
    DriverId DriverId,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record PlannedBookingPreemptedEvent(
    VehicleId VehicleId,
    WorkOrderId PreemptedWorkOrderId,
    WorkOrderId EmergencyWorkOrderId,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record DriverReplacedEvent(
    VehicleId VehicleId,
    DriverId OldDriverId,
    DriverId NewDriverId,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record MedicalClearanceRecordedEvent(
    VehicleId VehicleId,
    DriverId DriverId,
    bool IsFit,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record TechnicalClearanceRecordedEvent(
    VehicleId VehicleId,
    MechanicId MechanicId,
    bool IsRoadworthy,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record WaybillOpenedEvent(
    VehicleId VehicleId,
    WaybillId WaybillId,
    WorkOrderId WorkOrderId,
    DriverId DriverId,
    int InitialOdometerKm,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record VehicleArrivedAtBaseEvent(
    VehicleId VehicleId,
    WaybillId WaybillId,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record ReturnInspectionRecordedEvent(
    VehicleId VehicleId,
    WaybillId WaybillId,
    bool HasDamage,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record WaybillClosedCleanlyEvent(
    VehicleId VehicleId,
    WaybillId WaybillId,
    int TotalDistanceKm,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);

public sealed record VehicleIsolatedForDefectsEvent(
    VehicleId VehicleId,
    WaybillId WaybillId,
    string DamageActNumber,
    DateTimeOffset OccurredAt) : DomainEvent(OccurredAt);