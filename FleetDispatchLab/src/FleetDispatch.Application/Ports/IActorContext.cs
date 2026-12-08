using FleetDispatch.Domain.Model.ValueObjects;

namespace FleetDispatch.Application.Ports;

// Хто виконує дію (довірене джерело, не від клієнта)
public interface IActorContext
{
    Actor CurrentActor { get; }
}

// Поточний час (довірене джерело)
public interface IClock
{
    DateTimeOffset Now { get; }
}
