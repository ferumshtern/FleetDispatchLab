// Наскрізний тест: два зовнішні контексти дають допуски, а старий код з ЛР4 відкриває дорожній лист.
using FleetDispatch.Application.Services;
using FleetDispatch.Domain.Model.ValueObjects;
using FleetDispatch.Infrastructure.Persistence;
using FleetDispatch.Integration;
using MedicalAdmission.Integration.Outgoing;
using TechnicalControl.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class TwoClearancesFlowTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;

    // Підготовка: одне сховище і одна прикладна служба для обох обробників (машина Reserved, ревізія 1)
    private static (MemorySession Session, DispatchService Service, MedicalExamHandler Medical, TechnicalCheckHandler Technical) Setup()
    {
        var session = new MemorySession(TestFixture.Reserved());
        var clock = new StubClock(BaseTime);
        var service = new DispatchService(session, session, new StubActorContext(TestFixture.Dispatcher), clock);
        var intake = new ClearanceIntakeService(session, session, session, clock);   // прийом допусків
        return (session, service, new MedicalExamHandler(intake, session, clock), new TechnicalCheckHandler(intake, session, clock));
    }

    // Повідомлення від Медичного допуску
    private static string MedicalJson()
    {
        var exam = new MedicalExam("AA-1042-KX", "DRV-01", "Ковальчук Г.");
        exam.Complete(isFit: true, BaseTime.AddMinutes(-20));
        return exam.PendingJson();
    }

    // Повідомлення від Технічного контролю
    private static string TechnicalJson()
    {
        var check = new TechnicalCheck("AA-1042-KX", "MECH-07", "Бондар Т.");
        check.Complete(isRoadworthy: true, 45200, 60m, BaseTime.AddMinutes(-15));
        return check.PendingJson();
    }

    // Тест. Обидва допуски надійшли ззовні - дорожній лист відкривається.
    // перевіряє: правило двох допусків виконується фактами з двох інших контекстів,
    // і метод OpenWaybillAsync відкриває лист з пробігом, що прийшов із техогляду.
    [Fact]
    public async Task BothClearancesFromContexts_ThenWaybillOpens()
    {
        // Підготовка: факти з двох контекстів
        var (session, service, medical, technical) = Setup();
        await medical.HandleAsync(MedicalJson());
        await technical.HandleAsync(TechnicalJson());

        // Дія
        await service.OpenWaybillAsync(TestFixture.DefaultVehicleId);

        // Перевірка: рейс почався, лист узяв пробіг із техогляду, три фіксації
        var stored = (await session.FindAsync(TestFixture.DefaultVehicleId))!;
        Assert.Equal(VehicleStatus.InTransit, stored.Vehicle.Status);              
        Assert.Equal(45200, stored.Vehicle.ActiveWaybill!.InitialOdometerKm);     
        Assert.Equal(4, stored.Revision);                                         
    }
}
