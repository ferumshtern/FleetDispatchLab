// модель читання "Табло машин" для диспетчера та її проєкція
using FleetDispatch.Application.Ports;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Application.ReadModels;

// Рядок табло: повний образ потрібних полів однієї машини
public sealed record VehicleBoardRow(
    string VehicleId,
    long Revision,          
    VehicleStatus Status,
    string? DriverId,       
    bool? MedicalFit,       
    bool? Roadworthy,      
    Guid? WaybillId);       

// Проєктор: робить рядок із зафіксованого стану й оновлює табло
public sealed class VehicleBoardProjector
{
    private Dictionary<string, VehicleBoardRow> rows = [];

    // Підготовлені рядки для запитів (лише читання)
    public IReadOnlyCollection<VehicleBoardRow> Rows => rows.Values;

    // Повний образ із первинного джерела: стан і ревізія, щойно прочитані зі сховища (FindAsync)
    public static VehicleBoardRow Image(LoadedVehicle loaded)
    {
        var state = loaded.Vehicle.ToState();
        return new VehicleBoardRow(
            state.Id.Value,
            loaded.Revision,
            state.Status,
            state.CurrentBooking?.DriverId.Value,
            state.CurrentMedicalClearance?.IsFit,
            state.CurrentTechnicalClearance?.IsRoadworthy,
            state.ActiveWaybill?.Id.Value);
    }

    // Новіша ревізія замінює рядок, старіша пропускається
    public void Apply(VehicleBoardRow image)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (rows.TryGetValue(image.VehicleId, out var current))
        {
            if (image.Revision < current.Revision)
                return;                                              

            if (image.Revision == current.Revision)
            {
                if (image != current)
                    throw new InvalidDataException("revision_conflict");
                return;                                             
            }
        }

        rows[image.VehicleId] = image;
    }

    // Перебудова з первинного джерела: нове табло будується окремо і замінює старе лише після успіху
    public void Rebuild(IEnumerable<VehicleBoardRow> currentImages)
    {
        var next = new VehicleBoardProjector();
        foreach (var image in currentImages)
            next.Apply(image);
        rows = next.rows;
    }
}
