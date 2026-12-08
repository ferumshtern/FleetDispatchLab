// запит табло: лише читання підготовлених рядків, без звернення до агрегату
using FleetDispatch.Application.ReadModels;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Application.Queries;

public sealed class VehicleBoardQuery(VehicleBoardProjector board)
{
    // Усі рядки табло або лише машини в заданому стані
    public IReadOnlyList<VehicleBoardRow> Execute(VehicleStatus? status = null) =>
        board.Rows
            .Where(row => status is null || row.Status == status)
            .OrderBy(row => row.VehicleId)
            .ToArray();
}
