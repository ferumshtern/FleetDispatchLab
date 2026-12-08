// порушення контракту з кодом причини
namespace FleetDispatch.Integration.Validation;

// Код — для програмної обробки й тестів, Field — яке поле порушене
public sealed class ContractViolationException(string code, string? field = null)
    : Exception(field is null ? $"Порушення контракту: {code}" : $"Порушення контракту: {code} ({field})")
{
    public string Code { get; } = code;
    public string? Field { get; } = field;
}

// Перелік кодів порушень
public static class ContractErrors
{
    public const string MalformedJson = "malformed_json";
    public const string ObjectRequired = "object_required";
    public const string DuplicateField = "duplicate_field";
    public const string UnknownField = "unknown_field";
    public const string MissingField = "missing_field";
    public const string NullField = "null_field";
    public const string InvalidType = "invalid_type";
    public const string UnsupportedVersion = "unsupported_version";
    public const string EmptyValue = "empty_value";
    public const string InvalidValue = "invalid_value";  
    public const string InvalidResultCode = "invalid_result_code";
    public const string InvalidTime = "invalid_time";
}
