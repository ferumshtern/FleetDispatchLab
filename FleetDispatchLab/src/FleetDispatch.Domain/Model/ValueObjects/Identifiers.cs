namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record VehicleId
{
    public string Value { get; }

    public VehicleId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Ідентифікатор автомобіля не може бути порожнім.", nameof(value));
        Value = value.Trim().ToUpperInvariant();
    }
}

public sealed record WaybillId
{
    public Guid Value { get; }

    public WaybillId(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("Ідентифікатор дорожнього листа не може бути порожнім.", nameof(value));
        Value = value;
    }
}

public sealed record WorkOrderId
{
    public string Value { get; }

    public WorkOrderId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Номер наряду-допуску не може бути порожнім.", nameof(value));
        Value = value.Trim();
    }
}

public sealed record CrewId
{
    public string Value { get; }

    public CrewId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Ідентифікатор бригади не може бути порожнім.", nameof(value));
        Value = value.Trim();
    }
}

public sealed record DriverId
{
    public string Value { get; }

    public DriverId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Ідентифікатор водія не може бути порожнім.", nameof(value));
        Value = value.Trim();
    }
}

public sealed record MechanicId
{
    public string Value { get; }

    public MechanicId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Ідентифікатор механіка не може бути порожнім.", nameof(value));
        Value = value.Trim();
    }
}