// перевірка контракту MedicalExamCompletedV1
using FleetDispatch.Integration.Contracts;

namespace FleetDispatch.Integration.Validation;

public static class MedicalExamValidator
{
    private static readonly string[] Fields =
        ["MessageId", "Version", "VehicleId", "DriverId", "ExaminedAtUtc", "ResultCode", "MedWorkerName"];

    public static MedicalExamCompletedV1 Parse(string json, DateTimeOffset now)
    {
        // Структура і типи (спільна перевірка для всіх контрактів)
        var m = JsonContract.Read<MedicalExamCompletedV1>(json, Fields);

        // Предметна допустимість значень
        if (m.Version != 1)
            throw new ContractViolationException(ContractErrors.UnsupportedVersion, "Version");
        if (m.MessageId == Guid.Empty)
            throw new ContractViolationException(ContractErrors.EmptyValue, "MessageId");
        if (string.IsNullOrWhiteSpace(m.VehicleId))
            throw new ContractViolationException(ContractErrors.EmptyValue, "VehicleId");
        if (string.IsNullOrWhiteSpace(m.DriverId))
            throw new ContractViolationException(ContractErrors.EmptyValue, "DriverId");
        if (string.IsNullOrWhiteSpace(m.MedWorkerName))
            throw new ContractViolationException(ContractErrors.EmptyValue, "MedWorkerName");
        if (m.ResultCode is not ("FIT" or "UNFIT"))
            throw new ContractViolationException(ContractErrors.InvalidResultCode, "ResultCode");
        if (m.ExaminedAtUtc == default || m.ExaminedAtUtc > now)
            throw new ContractViolationException(ContractErrors.InvalidTime, "ExaminedAtUtc");

        // Нормалізація: час у UTC
        return m with
        {
            VehicleId = m.VehicleId.Trim(),
            DriverId = m.DriverId.Trim(),
            MedWorkerName = m.MedWorkerName.Trim(),
            ExaminedAtUtc = m.ExaminedAtUtc.ToUniversalTime()
        };
    }

    // Канонічне подання: увесь нормалізований зміст для порівняння повторів
    public static string Canonical(MedicalExamCompletedV1 m) => JsonContract.Canonical(m);
}
