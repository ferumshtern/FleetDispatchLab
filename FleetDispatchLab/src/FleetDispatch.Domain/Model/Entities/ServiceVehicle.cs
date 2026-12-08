using FleetDispatch.Domain.Model.Events;
using FleetDispatch.Domain.Model.State;  
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Domain.Model.Entities;

public sealed class ServiceVehicle
{
    private readonly List<DomainEvent> events = [];

    public VehicleId Id { get; }
    public VehicleSpecialization Specialization { get; }
    public bool HasCurfewPass { get; }
    public VehicleStatus Status { get; private set; }

    public BookingAllocation? CurrentBooking { get; private set; }
    public MedicalClearance? CurrentMedicalClearance { get; private set; }
    public TechnicalClearance? CurrentTechnicalClearance { get; private set; }
    public Waybill? ActiveWaybill { get; private set; }
    public ReturnInspection? CurrentReturnInspection { get; private set; }
    public DamageAct? ActiveDamageBlock { get; private set; }

    public IReadOnlyList<DomainEvent> Events => events;

    // конструктор закритий — створення лише через Register або Restore
    private ServiceVehicle(
        VehicleId id,
        VehicleSpecialization specialization,
        bool hasCurfewPass)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Specialization = specialization;
        HasCurfewPass = hasCurfewPass;
        Status = VehicleStatus.Available;
    }

    // фабричний метод — створює нову машину (стан Available)
    public static ServiceVehicle Register(
        VehicleId id,
        VehicleSpecialization specialization,
        bool hasCurfewPass) =>
        new(id, specialization, hasCurfewPass);

    // знімок стану для сховища (без подій)
    public ServiceVehicleState ToState() => new(
        Id,
        Specialization,
        HasCurfewPass,
        Status,
        CurrentBooking,
        CurrentMedicalClearance,
        CurrentTechnicalClearance,
        ActiveWaybill?.ToState(),
        CurrentReturnInspection,
        ActiveDamageBlock);

    // відновлення зі знімка — новий екземпляр, без подій, лише перевірка узгодженості
    public static ServiceVehicle Restore(ServiceVehicleState s)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(s.Id);

        var waybill = s.ActiveWaybill is null ? null : Waybill.Restore(s.ActiveWaybill);
        bool waybillOpen = waybill?.Status == WaybillStatus.Open;

        switch (s.Status)
        {
            case VehicleStatus.Available:
                Require(s.CurrentBooking is null, "вільний автомобіль не може мати броні.");
                Require(s.CurrentMedicalClearance is null && s.CurrentTechnicalClearance is null,
                    "вільний автомобіль не може мати допусків.");
                Require(!waybillOpen, "вільний автомобіль не може мати відкритого дорожнього листа.");
                break;

            case VehicleStatus.Reserved:
                Require(s.CurrentBooking is not null, "заброньований автомобіль повинен мати бронь.");
                Require(!waybillOpen, "до виїзду дорожній лист не може бути відкритим.");
                Require(s.CurrentMedicalClearance is null ||
                        s.CurrentMedicalClearance.DriverId == s.CurrentBooking!.DriverId,
                    "меддопуск належить водію, який не закріплений за броню.");
                break;

            case VehicleStatus.InTransit:
            case VehicleStatus.AwaitingReturnCheck:
                Require(s.CurrentBooking is not null, "автомобіль у рейсі повинен мати бронь.");
                Require(s.CurrentMedicalClearance is not null && s.CurrentTechnicalClearance is not null,
                    "рейс не міг бути відкритий без двох допусків.");
                Require(waybillOpen, "автомобіль у рейсі повинен мати відкритий дорожній лист.");
                Require(waybill!.DriverId == s.CurrentBooking!.DriverId,
                    "водій у дорожньому листі не збігається з водієм броні.");
                Require(s.Status == VehicleStatus.AwaitingReturnCheck || s.CurrentReturnInspection is null,
                    "огляд повернення можливий лише після прибуття на базу.");
                break;

            case VehicleStatus.UnderDefectsInspection:
                Require(s.ActiveDamageBlock is not null, "автомобіль на дефектовці повинен мати акт пошкоджень.");
                Require(s.CurrentBooking is null, "автомобіль на дефектовці не може мати броні.");
                Require(waybill?.Status == WaybillStatus.ClosedWithDamage,
                    "дорожній лист має бути закритий з пошкодженням.");
                break;
        }

        Require(s.Status == VehicleStatus.UnderDefectsInspection || s.ActiveDamageBlock is null,
            "акт блокування можливий лише у стані 'На дефектовці'.");

        return new ServiceVehicle(s.Id, s.Specialization, s.HasCurfewPass)
        {
            Status = s.Status,
            CurrentBooking = s.CurrentBooking,
            CurrentMedicalClearance = s.CurrentMedicalClearance,
            CurrentTechnicalClearance = s.CurrentTechnicalClearance,
            ActiveWaybill = waybill,
            CurrentReturnInspection = s.CurrentReturnInspection,
            ActiveDamageBlock = s.ActiveDamageBlock
        };
    }

    // перевірка узгодженості для Restore
    private static void Require(bool condition, string reason)
    {
        if (!condition)
            throw new InvalidOperationException($"Неузгоджений збережений стан автомобіля: {reason}");
    }

    public void ReservePlanned(
        Actor actor,
        WorkOrderId workOrderId,
        CrewId crewId,
        DriverId driverId,
        TimeWindow window,
        DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.CrewForeman, Role.Dispatcher);
        RequireStatus(VehicleStatus.Available);

        if (window.TouchesCurfewHours() && !HasCurfewPass)
            throw new InvalidOperationException(
                "Відмовлено: автомобіль не має спецперепустки для руху в комендантську годину.");

        CurrentBooking = new BookingAllocation(workOrderId, DispatchPriority.Planned, crewId, driverId, window);
        CurrentMedicalClearance = null;
        CurrentTechnicalClearance = null;
        CurrentReturnInspection = null;
        Status = VehicleStatus.Reserved;

        events.Add(new VehicleReservedEvent(Id, workOrderId, DispatchPriority.Planned, driverId, now));
    }

    public void PreemptForEmergency(
        Actor actor,
        WorkOrderId emergencyWorkOrderId,
        CrewId emergencyCrewId,
        DriverId emergencyDriverId,
        TimeWindow window,
        DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.GridDispatcher, Role.Dispatcher);

        if (Status is VehicleStatus.InTransit or VehicleStatus.AwaitingReturnCheck)
            throw new InvalidOperationException(
                "Відмовлено: автомобіль уже виїхав за КПП (у рейсі). Примусове вилучення на лінії заборонено.");

        if (Status == VehicleStatus.UnderDefectsInspection)
            throw new InvalidOperationException(
                "Відмовлено: автомобіль заблоковано у статусі 'На дефектовці'.");

        if (window.TouchesCurfewHours() && !HasCurfewPass)
            throw new InvalidOperationException(
                "Відмовлено: автомобіль не має спецперепустки для руху в комендантську годину.");

        var previousOrder = CurrentBooking?.WorkOrderId;

        CurrentBooking = new BookingAllocation(
            emergencyWorkOrderId, DispatchPriority.Emergency, emergencyCrewId, emergencyDriverId, window);

        if (CurrentMedicalClearance is not null && CurrentMedicalClearance.DriverId != emergencyDriverId)
        {
            CurrentMedicalClearance = null;
        }

        Status = VehicleStatus.Reserved;

        if (previousOrder is not null)
        {
            events.Add(new PlannedBookingPreemptedEvent(Id, previousOrder, emergencyWorkOrderId, now));
        }
        else
        {
            events.Add(new VehicleReservedEvent(Id, emergencyWorkOrderId, DispatchPriority.Emergency, emergencyDriverId, now));
        }
    }

    public void RecordMedicalClearance(Actor actor, MedicalClearance clearance, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.MedWorker);
        RequireStatus(VehicleStatus.Reserved);
        ArgumentNullException.ThrowIfNull(clearance);

        if (CurrentBooking!.DriverId != clearance.DriverId)
            throw new InvalidOperationException(
                "Відмовлено: медичний огляд стосується водія, який не закріплений за поточною бронею.");

        CurrentMedicalClearance = clearance;
        events.Add(new MedicalClearanceRecordedEvent(Id, clearance.DriverId, clearance.IsFit, now));
    }

    public void ReplaceDriver(
        Actor actor,
        DriverId backupDriverId,
        bool hasValidCategoryAndOrder,
        DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.CrewForeman, Role.Dispatcher);
        RequireStatus(VehicleStatus.Reserved);
        ArgumentNullException.ThrowIfNull(backupDriverId);

        if (!hasValidCategoryAndOrder)
            throw new InvalidOperationException(
                "Відмовлено: резервний член бригади не має підтвердженої категорії прав або наказу про суміщення.");

        var oldDriver = CurrentBooking!.DriverId;
        CurrentBooking = new BookingAllocation(
            CurrentBooking.WorkOrderId,
            CurrentBooking.Priority,
            CurrentBooking.CrewId,
            backupDriverId,
            CurrentBooking.Window);

        CurrentMedicalClearance = null;
        events.Add(new DriverReplacedEvent(Id, oldDriver, backupDriverId, now));
    }

    public void RecordTechnicalClearance(Actor actor, TechnicalClearance clearance, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.Mechanic);
        RequireStatus(VehicleStatus.Reserved);
        ArgumentNullException.ThrowIfNull(clearance);

        CurrentTechnicalClearance = clearance;
        events.Add(new TechnicalClearanceRecordedEvent(Id, clearance.MechanicId, clearance.IsRoadworthy, now));
    }

    public void OpenWaybill(Actor actor, WaybillId waybillId, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.Dispatcher);
        RequireStatus(VehicleStatus.Reserved);
        ArgumentNullException.ThrowIfNull(waybillId);

        if (CurrentMedicalClearance is null || !CurrentMedicalClearance.IsFit)
            throw new InvalidOperationException(
                "Відмовлено у відкритті дорожнього листа: відсутній позитивний медичний допуск водія.");

        if (CurrentTechnicalClearance is null || !CurrentTechnicalClearance.IsRoadworthy)
            throw new InvalidOperationException(
                "Відмовлено у відкритті дорожнього листа: відсутній позитивний технічний допуск автомобіля.");

        ValidateMedicalTimeWindow(CurrentBooking!.Priority, CurrentMedicalClearance, now);

        ActiveWaybill = new Waybill(
            waybillId,
            CurrentBooking.WorkOrderId,
            CurrentBooking.DriverId,
            CurrentTechnicalClearance.OdometerKm,
            CurrentTechnicalClearance.FuelLiters,
            now);

        Status = VehicleStatus.InTransit;
        events.Add(new WaybillOpenedEvent(
            Id, waybillId, CurrentBooking.WorkOrderId, CurrentBooking.DriverId, CurrentTechnicalClearance.OdometerKm, now));
    }

    public void ArriveAtBase(Actor actor, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.Dispatcher, Role.Mechanic);
        RequireStatus(VehicleStatus.InTransit);

        Status = VehicleStatus.AwaitingReturnCheck;
        events.Add(new VehicleArrivedAtBaseEvent(Id, ActiveWaybill!.Id, now));
    }

    public void RecordReturnInspection(Actor actor, ReturnInspection inspection, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.Mechanic);
        RequireStatus(VehicleStatus.AwaitingReturnCheck);
        ArgumentNullException.ThrowIfNull(inspection);

        if (inspection.FinalOdometerKm < ActiveWaybill!.InitialOdometerKm)
            throw new InvalidOperationException(
                "Відмовлено: кінцевий показник одометра не може бути меншим за початковий.");

        CurrentReturnInspection = inspection;
        events.Add(new ReturnInspectionRecordedEvent(Id, ActiveWaybill.Id, !inspection.IsClean, now));
    }

    public void CloseWaybillCleanly(Actor actor, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.Dispatcher, Role.Mechanic);
        RequireStatus(VehicleStatus.AwaitingReturnCheck);

        if (CurrentReturnInspection is null)
            throw new InvalidOperationException(
                "Відмовлено: неможливо закрити дорожній лист без проведеного контрольного огляду повернення.");

        if (!CurrentReturnInspection.IsClean)
            throw new InvalidOperationException(
                "Відмовлено: виявлено Акт пошкоджень. Штатне закриття заборонено — необхідна ізоляція на дефектовку.");

        int distance = CurrentReturnInspection.FinalOdometerKm - ActiveWaybill!.InitialOdometerKm;
        var closedWaybillId = ActiveWaybill.Id;

        ActiveWaybill.CloseCleanly(
            CurrentReturnInspection.FinalOdometerKm,
            CurrentReturnInspection.FinalFuelLiters,
            now);

        CurrentBooking = null;
        CurrentMedicalClearance = null;
        CurrentTechnicalClearance = null;
        CurrentReturnInspection = null;
        Status = VehicleStatus.Available;

        events.Add(new WaybillClosedCleanlyEvent(Id, closedWaybillId, distance, now));
    }

    public void IsolateForDefects(Actor actor, DateTimeOffset now)
    {
        Guard.RoleIs(actor, Role.Mechanic, Role.Dispatcher);
        RequireStatus(VehicleStatus.AwaitingReturnCheck);

        if (CurrentReturnInspection?.DamageAct is null)
            throw new InvalidOperationException(
                "Відмовлено: переведення на дефектовку вимагає зафіксованого Акта пошкоджень.");

        var damageAct = CurrentReturnInspection.DamageAct;
        var waybillId = ActiveWaybill!.Id;

        ActiveWaybill.CloseWithDamage(
            CurrentReturnInspection.FinalOdometerKm,
            CurrentReturnInspection.FinalFuelLiters,
            damageAct,
            now);

        ActiveDamageBlock = damageAct;
        CurrentBooking = null;
        CurrentMedicalClearance = null;
        CurrentTechnicalClearance = null;
        Status = VehicleStatus.UnderDefectsInspection;

        events.Add(new VehicleIsolatedForDefectsEvent(Id, waybillId, damageAct.ActNumber, now));
    }

    private static void ValidateMedicalTimeWindow(
        DispatchPriority priority,
        MedicalClearance clearance,
        DateTimeOffset now)
    {
        if (now < clearance.ExaminedAt)
            throw new InvalidOperationException("Час відкриття дорожнього листа не може передувати часу медогляду.");

        var elapsed = now - clearance.ExaminedAt;

        if (priority == DispatchPriority.Planned && elapsed > TimeSpan.FromMinutes(30))
        {
            throw new InvalidOperationException(
                "Відмовлено: для планового рейсу медичний допуск прострочено (минуло більше 30 хв до виїзду).");
        }

        if (priority == DispatchPriority.Emergency &&
            elapsed > TimeSpan.FromHours(4) &&
            !clearance.HasEmergencyForemanExtension)
        {
            throw new InvalidOperationException(
                "Відмовлено: сплив 4-годинний інтервал медогляду чергової зміни без аварійного подовження.");
        }
    }

    private void RequireStatus(VehicleStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException(
                $"Операція недопустима у поточному стані '{Status}'. Очікувався стан '{expected}'.");
    }

    public override bool Equals(object? obj) =>
        obj is ServiceVehicle other && Id.Equals(other.Id);

    public override int GetHashCode() => Id.GetHashCode();
}