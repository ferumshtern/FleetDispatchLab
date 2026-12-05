// Тести моделі читання "Табло машин": команда - фіксація - оновлення проєкції - запит.
using FleetDispatch.Application.Queries;
using FleetDispatch.Application.ReadModels;
using FleetDispatch.Application.Services;
using FleetDispatch.Domain.Model.ValueObjects;
using FleetDispatch.Infrastructure.Persistence;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class VehicleBoardTests
{
    // Підготовка: машина готова до виїзду (Reserved, обидва допуски), ревізія 1; порожнє табло
    private static (MemorySession Session, DispatchService Service, VehicleBoardProjector Projector, VehicleBoardQuery Query) Setup()
    {
        var session = new MemorySession(TestFixture.ReadyToOpen());
        var service = new DispatchService(session, session,
            new StubActorContext(TestFixture.Dispatcher), new StubClock(TestFixture.BaseTime));
        var projector = new VehicleBoardProjector();
        return (session, service, projector, new VehicleBoardQuery(projector));
    }

    // Повний образ із первинного джерела: зафіксований стан машини та його ревізія
    private static async Task<VehicleBoardRow> ImageAsync(MemorySession session) =>
        VehicleBoardProjector.Image((await session.FindAsync(TestFixture.DefaultVehicleId))!);

    // Тест 1. Табло відстає від команди, потім показує зафіксований стан.
    // перевіряє: після OpenWaybillAsync табло ще старе (відставання); застарілий рядок не дає
    // права на дію - повторну команду перевіряє актуальний агрегат; після оновлення проєкції
    // запит показує InTransit з листом.
    [Fact]
    public async Task Board_LagsBehindCommand_ThenShowsCommittedState()
    {
        // Підготовка: табло заповнене з первинного джерела
        var (session, service, projector, query) = Setup();
        projector.Apply(await ImageAsync(session));

        // Команда через агрегат: відкрити лист, зафіксовано ревізію 2
        await service.OpenWaybillAsync(TestFixture.DefaultVehicleId);

        // Відставання: проєкцію ще не оновлено
        var stale = query.Execute().Single();
        Assert.Equal(VehicleStatus.Reserved, stale.Status);
        Assert.Null(stale.WaybillId);

        // Старий рядок "Reserved" не дозволяє дію: агрегат уже InTransit і відмовляє
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.OpenWaybillAsync(TestFixture.DefaultVehicleId));

        // Оновлення проєкції повним образом після фіксації
        projector.Apply(await ImageAsync(session));

        // Перевірка запиту
        var row = query.Execute(VehicleStatus.InTransit).Single();
        Assert.Equal(2, row.Revision);
        Assert.Equal("DRV-01", row.DriverId);
        Assert.True(row.MedicalFit);
        Assert.True(row.Roadworthy);
        Assert.NotNull(row.WaybillId);
        Assert.Empty(query.Execute(VehicleStatus.Reserved));
    }

    // Тест 2. Повтор, старіша ревізія, конфлікт і перебудова.
    // перевіряє: точний повтор і старіший образ не змінюють табло; інший зміст під тією самою
    // ревізією відхиляється; табло, що пропустило оновлення, перебудовується з первинного джерела.
    [Fact]
    public async Task Board_IgnoresRepeatAndStale_RejectsConflict_AndRebuilds()
    {
        // Підготовка: два зафіксовані образи - ревізія 1 (Reserved) і ревізія 2 (InTransit)
        var (session, service, projector, query) = Setup();
        var reserved = await ImageAsync(session);
        await service.OpenWaybillAsync(TestFixture.DefaultVehicleId);
        var inTransit = await ImageAsync(session);

        // Оновлення, точний повтор, старіший образ
        projector.Apply(inTransit);
        projector.Apply(inTransit);
        projector.Apply(reserved);
        Assert.Equal(inTransit, query.Execute().Single());

        // Конфлікт: та сама ревізія 2, але інший статус
        var error = Assert.Throws<InvalidDataException>(
            () => projector.Apply(inTransit with { Status = VehicleStatus.Reserved }));
        Assert.Equal("revision_conflict", error.Message);
        Assert.Equal(inTransit, query.Execute().Single()); 

        // Перебудова: табло пропустило оновлення і показує ревізію 1
        var lagging = new VehicleBoardProjector();
        lagging.Apply(reserved);
        lagging.Rebuild([await ImageAsync(session)]);

        // Перевірка: відновлене табло збігається з первинним станом, який не змінився
        Assert.Equal(inTransit, new VehicleBoardQuery(lagging).Execute().Single());
        Assert.Equal(2, (await session.FindAsync(TestFixture.DefaultVehicleId))!.Revision);
    }
}
