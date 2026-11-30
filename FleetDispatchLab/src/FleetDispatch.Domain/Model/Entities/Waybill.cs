using FleetDispatch.Domain.Model.State;   
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Domain.Model.Entities;

public sealed class Waybill
{
    public WaybillId Id { get; }
    public WorkOrderId WorkOrderId { get; }
    public DriverId DriverId { get; }
    public int InitialOdometerKm { get; }
    public decimal InitialFuelLiters { get; }
    public DateTimeOffset OpenedAt { get; }

    public int? FinalOdometerKm { get; private set; }
    public decimal? FinalFuelLiters { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public WaybillStatus Status { get; private set; }
    public DamageAct? AttachedDamageAct { get; private set; }

    internal Waybill(
        WaybillId id,
        WorkOrderId workOrderId,
        DriverId driverId,
        int initialOdometerKm,
        decimal initialFuelLiters,
        DateTimeOffset openedAt)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        WorkOrderId = workOrderId ?? throw new ArgumentNullException(nameof(workOrderId));
        DriverId = driverId ?? throw new ArgumentNullException(nameof(driverId));
        InitialOdometerKm = initialOdometerKm;
        InitialFuelLiters = initialFuelLiters;
        OpenedAt = openedAt;
        Status = WaybillStatus.Open;
    }

    internal void CloseCleanly(int finalOdometerKm, decimal finalFuelLiters, DateTimeOffset closedAt)
    {
        FinalOdometerKm = finalOdometerKm;
        FinalFuelLiters = finalFuelLiters;
        ClosedAt = closedAt;
        Status = WaybillStatus.ClosedCleanly;
    }

    internal void CloseWithDamage(
        int finalOdometerKm,
        decimal finalFuelLiters,
        DamageAct damageAct,
        DateTimeOffset closedAt)
    {
        FinalOdometerKm = finalOdometerKm;
        FinalFuelLiters = finalFuelLiters;
        AttachedDamageAct = damageAct;
        ClosedAt = closedAt;
        Status = WaybillStatus.ClosedWithDamage;
    }

    // знімок стану
    internal WaybillState ToState() => new(
        Id, WorkOrderId, DriverId, InitialOdometerKm, InitialFuelLiters, OpenedAt,
        FinalOdometerKm, FinalFuelLiters, ClosedAt, Status, AttachedDamageAct);

    // відновлення дорожнього листа зі знімка
    internal static Waybill Restore(WaybillState s)
    {
        ArgumentNullException.ThrowIfNull(s);

        bool hasFinalData = s.FinalOdometerKm is not null && s.FinalFuelLiters is not null && s.ClosedAt is not null;

        switch (s.Status)
        {
            case WaybillStatus.Open:
                if (s.FinalOdometerKm is not null || s.ClosedAt is not null || s.AttachedDamageAct is not null)
                    throw Inconsistent("відкритий дорожній лист не може мати кінцевих показників або акта.");
                break;
            case WaybillStatus.ClosedCleanly:
                if (!hasFinalData || s.AttachedDamageAct is not null)
                    throw Inconsistent("штатно закритий лист повинен мати кінцеві показники і не мати акта.");
                break;
            case WaybillStatus.ClosedWithDamage:
                if (!hasFinalData || s.AttachedDamageAct is null)
                    throw Inconsistent("лист, закритий з пошкодженням, повинен мати кінцеві показники та акт.");
                break;
        }

        if (s.FinalOdometerKm is not null && s.FinalOdometerKm < s.InitialOdometerKm)
            throw Inconsistent("кінцевий одометр менший за початковий.");

        var waybill = new Waybill(s.Id, s.WorkOrderId, s.DriverId, s.InitialOdometerKm, s.InitialFuelLiters, s.OpenedAt)
        {
            FinalOdometerKm = s.FinalOdometerKm,
            FinalFuelLiters = s.FinalFuelLiters,
            ClosedAt = s.ClosedAt,
            Status = s.Status,
            AttachedDamageAct = s.AttachedDamageAct
        };
        return waybill;
    }

    // помилка неузгодженого стану
    private static InvalidOperationException Inconsistent(string reason) =>
        new($"Неузгоджений збережений стан дорожнього листа: {reason}");

    public override bool Equals(object? obj) =>
        obj is Waybill other && Id.Equals(other.Id);

    public override int GetHashCode() => Id.GetHashCode();
}