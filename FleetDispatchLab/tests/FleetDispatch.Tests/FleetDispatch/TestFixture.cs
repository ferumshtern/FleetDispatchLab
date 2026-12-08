using FleetDispatch.Domain.Model.Entities;
using FleetDispatch.Domain.Model.State;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Tests;

// Тестові дані. Стани машини будуються через Restore, без інших операцій
internal static class TestFixture
{
    // 6 листопада 2026, 08:00 (Київ) — запланований час виїзду.
    public static readonly DateTimeOffset BaseTime = new(2026, 11, 6, 8, 0, 0, TimeSpan.FromHours(2));

    public static readonly Actor Dispatcher = new("Іваненко О.", Role.Dispatcher);
    public static readonly Actor Foreman = new("Петренко В.", Role.CrewForeman);
    public static readonly Actor GridDispatcher = new("Сидоренко М.", Role.GridDispatcher);
    public static readonly Actor Medic = new("Ковальчук Г.", Role.MedWorker);
    public static readonly Actor Mechanic = new("Бондар Т.", Role.Mechanic);

    public static readonly VehicleId DefaultVehicleId = new("AA-1042-KX");
    public static readonly DriverId PrimaryDriver = new("DRV-01");
    public static readonly DriverId BackupDriver = new("DRV-02");
    public static readonly CrewId PlannedCrew = new("CREW-3");
    public static readonly CrewId EmergencyCrew = new("CREW-1-EMG");
    public static readonly MechanicId InspectorMechanic = new("MECH-07");
    public static readonly WorkOrderId PlannedOrder = new("ND-2026-105");
    public static readonly WaybillId OpenWaybillId = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    public const int InitialOdometerKm = 45200;

    //  Об'єкти-значення 

    // Слот 08:00–16:00
    public static TimeWindow DaytimeWindow() => new(BaseTime, BaseTime.AddHours(8));

    public static BookingAllocation Booking(
        DispatchPriority priority = DispatchPriority.Planned, DriverId? driver = null) =>
        new(PlannedOrder, priority, PlannedCrew, driver ?? PrimaryDriver, DaytimeWindow());

    // Медогляд за N хв до 08:00
    public static MedicalClearance Medical(
        int minutesBeforeDeparture = 20, bool isFit = true, DriverId? driver = null) =>
        new(driver ?? PrimaryDriver, BaseTime.AddMinutes(-minutesBeforeDeparture), isFit);

    // Техогляд 07:45: 45200 км, 60 л
    public static TechnicalClearance Technical() =>
        new(InspectorMechanic, BaseTime.AddMinutes(-15), InitialOdometerKm, 60m, isRoadworthy: true);

    public static DamageAct Damage() =>
        new("ACT-2026-09", "Тріщина картера заднього моста", BaseTime.AddHours(4));

    public static ReturnInspection Inspection(int finalOdometerKm = 45285, DamageAct? damage = null) =>
        new(InspectorMechanic, finalOdometerKm, 42m, BaseTime.AddHours(4), damage);

    // Стани автомобіля 

    // Вільна машина (через Register)
    public static ServiceVehicle Available(bool hasCurfewPass = true) =>
        ServiceVehicle.Register(DefaultVehicleId, VehicleSpecialization.AerialPlatform, hasCurfewPass);

    // Заброньована, без допусків
    public static ServiceVehicle Reserved(DispatchPriority priority = DispatchPriority.Planned) =>
        ServiceVehicle.Restore(EmptyState() with
        {
            Status = VehicleStatus.Reserved,
            CurrentBooking = Booking(priority)
        });

    // Заброньована, обидва допуски є
    public static ServiceVehicle ReadyToOpen(
        DispatchPriority priority = DispatchPriority.Planned,
        int medicalMinutesBeforeDeparture = 20,
        bool medicalIsFit = true) =>
        ServiceVehicle.Restore(EmptyState() with
        {
            Status = VehicleStatus.Reserved,
            CurrentBooking = Booking(priority),
            CurrentMedicalClearance = Medical(medicalMinutesBeforeDeparture, medicalIsFit),
            CurrentTechnicalClearance = Technical()
        });

    // У рейсі, лист відкрито о 08:00
    public static ServiceVehicle InTransit() =>
        ServiceVehicle.Restore(OnTripState(VehicleStatus.InTransit));

    // На базі, чекає огляду
    public static ServiceVehicle AwaitingReturnCheck(ReturnInspection? inspection = null) =>
        ServiceVehicle.Restore(OnTripState(VehicleStatus.AwaitingReturnCheck) with
        {
            CurrentReturnInspection = inspection
        });

    // На дефектовці
    public static ServiceVehicle UnderDefectsInspection()
    {
        var damage = Damage();
        return ServiceVehicle.Restore(EmptyState() with
        {
            Status = VehicleStatus.UnderDefectsInspection,
            ActiveWaybill = OpenWaybillState() with
            {
                FinalOdometerKm = 45240,
                FinalFuelLiters = 50m,
                ClosedAt = BaseTime.AddHours(4),
                Status = WaybillStatus.ClosedWithDamage,
                AttachedDamageAct = damage
            },
            ActiveDamageBlock = damage
        });
    }

    //  Допоміжні знімки стану 

    private static ServiceVehicleState EmptyState() => new(
        DefaultVehicleId, VehicleSpecialization.AerialPlatform, HasCurfewPass: true,
        VehicleStatus.Available, null, null, null, null, null, null);

    private static WaybillState OpenWaybillState() => new(
        OpenWaybillId, PlannedOrder, PrimaryDriver, InitialOdometerKm, 60m, BaseTime,
        null, null, null, WaybillStatus.Open, null);

    private static ServiceVehicleState OnTripState(VehicleStatus status) => EmptyState() with
    {
        Status = status,
        CurrentBooking = Booking(),
        CurrentMedicalClearance = Medical(),
        CurrentTechnicalClearance = Technical(),
        ActiveWaybill = OpenWaybillState()
    };
}
