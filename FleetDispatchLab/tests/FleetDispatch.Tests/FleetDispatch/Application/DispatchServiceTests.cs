using FleetDispatch.Application.Services;
using FleetDispatch.Domain.Model.Events;
using Xunit;

namespace FleetDispatch.Tests;

// Модульні тести служби (залежності — двійники з TestDoubles.cs)
public sealed class DispatchServiceTests
{
    private static DateTimeOffset BaseTime => TestFixture.BaseTime;

    // успішний сценарій — Stage з ревізією читання, одна фіксація
    [Fact]
    public async Task OpenWaybill_ValidClearances_StagesAndCommitsOnce()
    {
        // Підготовка: машина готова до виїзду, ревізія 7
        var repository = new FakeVehicleRepository(TestFixture.ReadyToOpen(), revision: 7);
        var unitOfWork = new SpyUnitOfWork();
        var service = new DispatchService(repository, unitOfWork,
            new StubActorContext(TestFixture.Dispatcher), new StubClock(BaseTime));

        // Дія
        var result = await service.OpenWaybillAsync(TestFixture.DefaultVehicleId);

        // Перевірка: підготовлено з ревізією читання, зафіксовано один раз
        Assert.Equal(7, repository.StagedRevision);
        Assert.Equal(1, unitOfWork.SaveCalls);
        Assert.IsType<WaybillOpenedEvent>(Assert.Single(result.Events));
    }

    // предметна відмова — без Stage і фіксації
    [Fact]
    public async Task OpenWaybill_MedicalExpiredByTrustedClock_DoesNotStageOrCommit()
    {
        // Підготовка: медогляд о 07:40, годинник 08:45 (65 хв > 30 хв)
        var repository = new FakeVehicleRepository(TestFixture.ReadyToOpen(), revision: 1);
        var unitOfWork = new SpyUnitOfWork();
        var service = new DispatchService(repository, unitOfWork,
            new StubActorContext(TestFixture.Dispatcher), new StubClock(BaseTime.AddMinutes(45)));

        // Дія + перевірка: предметна відмова
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.OpenWaybillAsync(TestFixture.DefaultVehicleId));

        Assert.Null(repository.StagedVehicle);
        Assert.Equal(0, unitOfWork.SaveCalls);
    }

    // технічна відмова під час фіксації — успіх не повертається
    [Fact]
    public async Task OpenWaybill_CommitFails_ExceptionReachesCaller()
    {
        // Підготовка: фіксація падає (технічна відмова)
        var repository = new FakeVehicleRepository(TestFixture.ReadyToOpen(), revision: 1);
        var service = new DispatchService(repository, new FailingUnitOfWork(),
            new StubActorContext(TestFixture.Dispatcher), new StubClock(BaseTime));

        // Дія + перевірка: успіх не повернуто, виняток дійшов до клієнта
        await Assert.ThrowsAsync<IOException>(() =>
            service.OpenWaybillAsync(TestFixture.DefaultVehicleId));

        Assert.NotNull(repository.StagedVehicle);   // збій на фіксації
    }
}
