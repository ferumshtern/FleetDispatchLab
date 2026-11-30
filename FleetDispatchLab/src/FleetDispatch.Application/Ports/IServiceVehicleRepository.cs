using FleetDispatch.Domain.Model.Entities;
using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Application.Ports;

// Агрегат + ревізія, з якою його прочитали
public sealed record LoadedVehicle(ServiceVehicle Vehicle, long Revision);

// Сховище коренів агрегату: лише операції, потрібні сценарію
public interface IServiceVehicleRepository
{
    Task<LoadedVehicle?> FindAsync(VehicleId id);

    // Підготувати зміну (ще не записує)
    void Stage(ServiceVehicle vehicle, long expectedRevision);
}
