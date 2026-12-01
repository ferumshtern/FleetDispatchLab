// спільна перевірка структури і типів для всіх вхідних контрактів
using System.Text.Json;

namespace FleetDispatch.Integration.Validation;

public static class JsonContract
{
    // Структура: JSON-об'єкт, кожне поле рівно один раз, без зайвих і без null; потім типи
    public static T Read<T>(string json, string[] fields)
    {
        using var document = ParseDocument(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new ContractViolationException(ContractErrors.ObjectRequired);

        var names = root.EnumerateObject().Select(p => p.Name).ToList();
        var duplicate = names.GroupBy(n => n).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new ContractViolationException(ContractErrors.DuplicateField, duplicate.Key);

        var unknown = names.FirstOrDefault(n => !fields.Contains(n));
        if (unknown is not null)
            throw new ContractViolationException(ContractErrors.UnknownField, unknown);

        foreach (var field in fields)
        {
            if (!root.TryGetProperty(field, out var value))
                throw new ContractViolationException(ContractErrors.MissingField, field);
            if (value.ValueKind == JsonValueKind.Null)
                throw new ContractViolationException(ContractErrors.NullField, field);
        }

        // Типи значень: рядок замість числа тощо
        try
        {
            return JsonSerializer.Deserialize<T>(json)!;
        }
        catch (JsonException)
        {
            throw new ContractViolationException(ContractErrors.InvalidType);
        }
    }

    // Канонічне подання: увесь нормалізований зміст для порівняння повторів
    public static string Canonical<T>(T message) => JsonSerializer.Serialize(message);

    private static JsonDocument ParseDocument(string json)
    {
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            throw new ContractViolationException(ContractErrors.MalformedJson);
        }
    }
}
