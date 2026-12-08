namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record BookingAllocation
{
    public WorkOrderId WorkOrderId { get; }
    public DispatchPriority Priority { get; }
    public CrewId CrewId { get; }
    public DriverId DriverId { get; }
    public TimeWindow Window { get; }

    public BookingAllocation(
        WorkOrderId workOrderId,
        DispatchPriority priority,
        CrewId crewId,
        DriverId driverId,
        TimeWindow window)
    {
        WorkOrderId = workOrderId ?? throw new ArgumentNullException(nameof(workOrderId));
        Priority = priority;
        CrewId = crewId ?? throw new ArgumentNullException(nameof(crewId));
        DriverId = driverId ?? throw new ArgumentNullException(nameof(driverId));
        Window = window ?? throw new ArgumentNullException(nameof(window));
    }
}