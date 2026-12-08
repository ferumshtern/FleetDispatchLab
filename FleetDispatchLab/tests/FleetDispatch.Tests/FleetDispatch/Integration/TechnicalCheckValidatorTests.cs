// Модульний тест перевірки контракту техогляду (лише TechnicalCheckValidator).
using System.Text.Json.Nodes;
using FleetDispatch.Integration.Validation;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class TechnicalCheckValidatorTests
{
    // Тест. Недопустимі показники техогляду відхиляються з точним кодом причини.
    [Theory]
    [InlineData("OdometerKm", "-1", ContractErrors.InvalidValue)]           // від'ємний пробіг
    [InlineData("FuelLiters", "-5", ContractErrors.InvalidValue)]           // від'ємне паливо
    [InlineData("ResultCode", "\"OK\"", ContractErrors.InvalidResultCode)]  // невідомий код
    public void Parse_InvalidValue_RejectsWithCode(string field, string badValue, string expectedCode)
    {
        // Підготовка: зіпсувати одне поле правильного повідомлення
        var json = TechnicalCheckMessages.Valid();
        json[field] = JsonNode.Parse(badValue);

        // Дія + перевірка: виняток саме з очікуваним кодом
        var error = Assert.Throws<ContractViolationException>(() =>
            TechnicalCheckValidator.Parse(json.ToJsonString(), TestFixture.BaseTime));
        Assert.Equal(expectedCode, error.Code);
    }
}
