// перевірка контракту TechnicalCheckCompletedV1
using FleetDispatch.Integration.Contracts;

namespace FleetDispatch.Integration.Validation;

public static class TechnicalCheckValidator
{
    private static readonly string[] Fields =
    [
        "MessageId", "Version", "VehicleId", "MechanicId", "InspectedAtUtc",
        "OdometerKm", "FuelLiters", "ResultCode", "MechanicName"
    ];

    public static TechnicalCheckCompletedV1 Parse(string json, DateTimeOffset now)
    {
        // Структура і типи (спільна перевірка для всіх контрактів)
        var m = JsonContract.Read<TechnicalCheckCompletedV1>(json, Fields);

        // Предметна допустимість значень
        if (m.Version != 1)
            throw new ContractViolationException(ContractErrors.UnsupportedVersion, "Version");
        if (m.MessageId == Guid.Empty)
            throw new ContractViolationException(ContractErrors.EmptyValue, "MessageId");
        if (string.IsNullOrWhiteSpace(m.VehicleId))
            throw new ContractViolationException(ContractErrors.EmptyValue, "VehicleId");
        if (string.IsNullOrWhiteSpace(m.MechanicId))
            throw new ContractViolationException(ContractErrors.EmptyValue, "MechanicId");
        if (string.IsNullOrWhiteSpace(m.MechanicName))
            throw new ContractViolationException(ContractErrors.EmptyValue, "MechanicName");
        if (m.OdometerKm < 0)
            throw new ContractViolationException(ContractErrors.InvalidValue, "OdometerKm");
        if (m.FuelLiters < 0)
            throw new ContractViolationException(ContractErrors.InvalidValue, "FuelLiters");
        if (m.ResultCode is not ("ROADWORTHY" or "NOT_ROADWORTHY"))
            throw new ContractViolationException(ContractErrors.InvalidResultCode, "ResultCode");
        if (m.InspectedAtUtc == default || m.InspectedAtUtc > now)
            throw new ContractViolationException(ContractErrors.InvalidTime, "InspectedAtUtc");

        // Нормалізація: час у UTC
        return m with
        {
            VehicleId = m.VehicleId.Trim(),
            MechanicId = m.MechanicId.Trim(),
            MechanicName = m.MechanicName.Trim(),
            InspectedAtUtc = m.InspectedAtUtc.ToUniversalTime()
        };
    }

    // Канонічне подання: увесь нормалізований зміст для порівняння повторів
    public static string Canonical(TechnicalCheckCompletedV1 m) => JsonContract.Canonical(m);
}
