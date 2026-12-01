// Модульний тест сторони відправника (Технічний контроль)
using TechnicalControl.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class TechnicalCheckTests
{
    // Тест. Завершений техогляд формує повідомлення версії 1.
    // Перевіряє: версія 1, новий MessageId, код ROADWORTHY замість true, пробіг у повідомленні, час у UTC.
    [Fact]
    public void Complete_FormsVersion1Message()
    {
        // Підготовка
        var check = new TechnicalCheck("AA-1042-KX", "MECH-07", "Бондар Т.");

        // Дія
        check.Complete(isRoadworthy: true, 45200, 60m, TestFixture.BaseTime.AddMinutes(-15));

        // Перевірка
        var message = check.Pending!;
        Assert.Equal(1, message.Version);                              // версія контракту
        Assert.NotEqual(Guid.Empty, message.MessageId);                // повідомлення має ідентифікатор
        Assert.Equal("ROADWORTHY", message.ResultCode);                // bool - погоджений код
        Assert.Equal(45200, message.OdometerKm);                       // показник передано
        Assert.Equal(TimeSpan.Zero, message.InspectedAtUtc.Offset);    // час факту в UTC
    }
}
