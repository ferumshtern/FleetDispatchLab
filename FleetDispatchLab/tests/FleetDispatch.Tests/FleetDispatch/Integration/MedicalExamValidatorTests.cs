// Модульний тест перевірки контракту медогляду (лише MedicalExamValidator, без сховища й агрегату).
using System.Text.Json.Nodes;
using FleetDispatch.Integration.Validation;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class MedicalExamValidatorTests
{
    private static DateTimeOffset Now => TestFixture.BaseTime;   // 08:00 (+02:00)

    // Тест. Недопустимі значення відхиляються з точним кодом причини.
    // перевіряє: валідатор розрізняє різні порушення і для кожного дає свій код.
    [Theory]
    [InlineData("Version", "2", ContractErrors.UnsupportedVersion)]          // невідома версія
    [InlineData("Version", "\"one\"", ContractErrors.InvalidType)]           // рядок замість числа
    [InlineData("ResultCode", "\"MAYBE\"", ContractErrors.InvalidResultCode)] // код не FIT/UNFIT
    [InlineData("DriverId", "\"\"", ContractErrors.EmptyValue)]              // порожній водій
    [InlineData("ExaminedAtUtc", "\"2026-11-06T09:00:00Z\"", ContractErrors.InvalidTime)]   // огляд з майбутнього
    public void Parse_InvalidValue_RejectsWithCode(string field, string badValue, string expectedCode)
    {
        // Підготовка: зіпсувати одне поле правильного повідомлення
        var json = MedicalExamMessages.Valid();
        json[field] = JsonNode.Parse(badValue);

        // Дія + перевірка: виняток з очікуваним кодом
        var error = Assert.Throws<ContractViolationException>(() =>
            MedicalExamValidator.Parse(json.ToJsonString(), Now));
        Assert.Equal(expectedCode, error.Code);
    }
}
