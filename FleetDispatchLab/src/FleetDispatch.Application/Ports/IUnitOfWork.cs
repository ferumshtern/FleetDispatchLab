namespace FleetDispatch.Application.Ports;

// Одиниця роботи: момент фіксації змін
public interface IUnitOfWork
{
    Task SaveChangesAsync();
}

// Конфлікт ревізій: агрегат змінив хтось інший
public sealed class ConcurrencyConflictException(string message) : Exception(message);
