using FleetDispatch.Domain.Model.Entities;
using FleetDispatch.Domain.Model.Events;
using FleetDispatch.Domain.Model.ValueObjects;
using Xunit;

namespace FleetDispatch.Tests;

// Модульні тести агрегату
public sealed class ServiceVehicleTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;

    // сутність рівна за Id
    [Fact]
    public void Equals_SameIdDifferentData_AreEqual()
    {
        // Підготовка: різний тип і перепустка, той самий держномер
        var first = ServiceVehicle.Register(new VehicleId("aa-1042-kx"), VehicleSpecialization.AerialPlatform, true);
        var second = ServiceVehicle.Register(new VehicleId("AA-1042-KX"), VehicleSpecialization.MobileLab, false);

        // Перевірка: сутності рівні за Id
        Assert.Equal(first, second);
    }

    // нічний слот без перепустки — відмова
    [Fact]
    public void ReservePlanned_CurfewWindowWithoutPass_Rejects()
    {
        // Підготовка: без перепустки, слот 01:00–04:00
        var vehicle = TestFixture.Available(hasCurfewPass: false);
        var night = new TimeWindow(BaseTime.AddHours(17), BaseTime.AddHours(20));

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() =>
            vehicle.ReservePlanned(TestFixture.Foreman, TestFixture.PlannedOrder, TestFixture.PlannedCrew,
                TestFixture.PrimaryDriver, night, BaseTime));

        Assert.Equal(VehicleStatus.Available, vehicle.Status);
        Assert.Empty(vehicle.Events);
    }

    // машину на дефектовці не
    // можнва забронювати
    [Fact]
    public void ReservePlanned_UnderDefectsInspection_Rejects()
    {
        // Підготовка: машина на дефектовці
        var vehicle = TestFixture.UnderDefectsInspection();

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() =>
            vehicle.ReservePlanned(TestFixture.Foreman, new WorkOrderId("ND-2026-999"), TestFixture.PlannedCrew,
                TestFixture.PrimaryDriver, TestFixture.DaytimeWindow(), BaseTime.AddDays(1)));

        Assert.Equal(VehicleStatus.UnderDefectsInspection, vehicle.Status);
        Assert.Empty(vehicle.Events);
    }

    // аварія витісняє планову бронь до виїзду
    [Fact]
    public void PreemptForEmergency_PlannedBooking_ReplacedByEmergency()
    {
        // Підготовка: планова бронь
        var vehicle = TestFixture.Reserved();

        // Дія: ОДС забирає машину під аварію
        vehicle.PreemptForEmergency(TestFixture.GridDispatcher, new WorkOrderId("EMG-HOSPITAL-01"),
            TestFixture.EmergencyCrew, TestFixture.BackupDriver, TestFixture.DaytimeWindow(), BaseTime.AddMinutes(-15));

        // Перевірка
        Assert.Equal(DispatchPriority.Emergency, vehicle.CurrentBooking!.Priority);
        Assert.Equal(TestFixture.BackupDriver, vehicle.CurrentBooking.DriverId);
        Assert.IsType<PlannedBookingPreemptedEvent>(Assert.Single(vehicle.Events));
    }

    // після виїзду витіснення заборонене
    [Fact]
    public void PreemptForEmergency_InTransit_RejectsAndKeepsBooking()
    {
        // Підготовка: машина вже в рейсі
        var vehicle = TestFixture.InTransit();
        var bookingBefore = vehicle.CurrentBooking;

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() =>
            vehicle.PreemptForEmergency(TestFixture.GridDispatcher, new WorkOrderId("EMG-LATE-02"),
                TestFixture.EmergencyCrew, TestFixture.BackupDriver, TestFixture.DaytimeWindow(), BaseTime.AddMinutes(5)));

        Assert.Equal(VehicleStatus.InTransit, vehicle.Status);
        Assert.Equal(bookingBefore, vehicle.CurrentBooking);
        Assert.Empty(vehicle.Events);
    }

    //  заміна водія скидає медогляд
    [Fact]
    public void ReplaceDriver_WithValidOrder_ChangesDriverAndResetsMedical()
    {
        // Підготовка: основний водій не пройшов медогляд
        var vehicle = TestFixture.ReadyToOpen(medicalIsFit: false);

        // Дія
        vehicle.ReplaceDriver(TestFixture.Foreman, TestFixture.BackupDriver,
            hasValidCategoryAndOrder: true, BaseTime.AddMinutes(-15));

        // Перевірка: новий водій, старий медогляд скинуто, техогляд лишився
        Assert.Equal(TestFixture.BackupDriver, vehicle.CurrentBooking!.DriverId);
        Assert.Null(vehicle.CurrentMedicalClearance);
        Assert.NotNull(vehicle.CurrentTechnicalClearance);
    }

    //  правило двох допусків — водій непридатний
    [Fact]
    public void OpenWaybill_MedicalUnfit_RejectsAndKeepsState()
    {
        // Підготовка: техдопуск є, водій непридатний
        var vehicle = TestFixture.ReadyToOpen(medicalIsFit: false);

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() =>
            vehicle.OpenWaybill(TestFixture.Dispatcher, TestFixture.OpenWaybillId, BaseTime));

        Assert.Equal(VehicleStatus.Reserved, vehicle.Status);
        Assert.Null(vehicle.ActiveWaybill);
        Assert.Empty(vehicle.Events);
    }

    //  межі вікна медогляду — ще можна (30 хв / 4 год)
    [Theory]
    [InlineData(DispatchPriority.Planned, 30)]     // межа планового вікна
    [InlineData(DispatchPriority.Emergency, 240)]  // межа аварійного вікна (4 год)
    public void OpenWaybill_MedicalInsideTimeWindow_Opens(DispatchPriority priority, int minutesSinceExam)
    {
        // Підготовка
        var vehicle = TestFixture.ReadyToOpen(priority, minutesSinceExam);

        // Дія
        vehicle.OpenWaybill(TestFixture.Dispatcher, TestFixture.OpenWaybillId, BaseTime);

        // Перевірка
        Assert.Equal(VehicleStatus.InTransit, vehicle.Status);
        Assert.IsType<WaybillOpenedEvent>(Assert.Single(vehicle.Events));
    }

    // межі вікна медогляду
    [Theory]
    [InlineData(DispatchPriority.Planned, 31)]
    [InlineData(DispatchPriority.Emergency, 241)]
    public void OpenWaybill_MedicalOutsideTimeWindow_Rejects(DispatchPriority priority, int minutesSinceExam)
    {
        // Підготовка
        var vehicle = TestFixture.ReadyToOpen(priority, minutesSinceExam);

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() =>
            vehicle.OpenWaybill(TestFixture.Dispatcher, TestFixture.OpenWaybillId, BaseTime));

        Assert.Equal(VehicleStatus.Reserved, vehicle.Status);
        Assert.Empty(vehicle.Events);
    }

    // штатне закриття, пробіг 85 км
    [Fact]
    public void CloseWaybillCleanly_CleanInspection_ReleasesVehicleWithDistance()
    {
        // Підготовка: огляд без пошкоджень, одометр 45285
        var vehicle = TestFixture.AwaitingReturnCheck(TestFixture.Inspection(finalOdometerKm: 45285));

        // Дія
        vehicle.CloseWaybillCleanly(TestFixture.Dispatcher, BaseTime.AddHours(5));

        // Перевірка: машина вільна, пробіг 45285 − 45200 = 85
        Assert.Equal(VehicleStatus.Available, vehicle.Status);
        var closed = Assert.IsType<WaybillClosedCleanlyEvent>(Assert.Single(vehicle.Events));
        Assert.Equal(85, closed.TotalDistanceKm);
    }

    // з актом пошкоджень штатно не закрити
    [Fact]
    public void CloseWaybillCleanly_WithDamageAct_RejectsAndKeepsWaybillOpen()
    {
        // Підготовка: огляд з актом пошкоджень
        var vehicle = TestFixture.AwaitingReturnCheck(TestFixture.Inspection(damage: TestFixture.Damage()));

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() =>
            vehicle.CloseWaybillCleanly(TestFixture.Dispatcher, BaseTime.AddHours(5)));

        Assert.Equal(VehicleStatus.AwaitingReturnCheck, vehicle.Status);
        Assert.Equal(WaybillStatus.Open, vehicle.ActiveWaybill!.Status);
        Assert.Empty(vehicle.Events);
    }

    // ізоляція на дефектовку
    [Fact]
    public void IsolateForDefects_WithDamageAct_MovesToUnderInspection()
    {
        // Підготовка
        var vehicle = TestFixture.AwaitingReturnCheck(TestFixture.Inspection(damage: TestFixture.Damage()));

        // Дія
        vehicle.IsolateForDefects(TestFixture.Mechanic, BaseTime.AddHours(5));

        // Перевірка
        Assert.Equal(VehicleStatus.UnderDefectsInspection, vehicle.Status);
        Assert.Equal(WaybillStatus.ClosedWithDamage, vehicle.ActiveWaybill!.Status);
        Assert.IsType<VehicleIsolatedForDefectsEvent>(Assert.Single(vehicle.Events));
    }
}
