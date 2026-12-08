// формування повідомлення в контексті "Технічний контроль"
using System.Text.Json;

namespace TechnicalControl.Integration.Outgoing;

// Передрейсовий техогляд автомобіля. Результат огляду формує зовнішнє повідомлення
public sealed class TechnicalCheck(string vehicleId, string mechanicId, string mechanicName)
{
    // Підготовлене повідомлення: зберігається до підтвердження передавання
    public TechnicalCheckCompletedMessage? Pending { get; private set; }

    public bool IsCompleted { get; private set; }

    public void Complete(bool isRoadworthy, int odometerKm, decimal fuelLiters, DateTimeOffset inspectedAt)
    {
        if (IsCompleted)
            throw new InvalidOperationException("Техогляд уже завершено.");
        if (string.IsNullOrWhiteSpace(vehicleId) || string.IsNullOrWhiteSpace(mechanicId) ||
            string.IsNullOrWhiteSpace(mechanicName))
            throw new InvalidOperationException("Неповні дані техогляду.");
        if (odometerKm < 0 || fuelLiters < 0)
            throw new InvalidOperationException("Пробіг і паливо не можуть бути від'ємними.");

        IsCompleted = true;
        Pending = new TechnicalCheckCompletedMessage(
            Guid.NewGuid(), 1, vehicleId.Trim(), mechanicId.Trim(), inspectedAt.ToUniversalTime(),
            odometerKm, fuelLiters, isRoadworthy ? "ROADWORTHY" : "NOT_ROADWORTHY", mechanicName.Trim());
    }

    // Серіалізація: при повторному передаванні той самий MessageId і зміст
    public string PendingJson() =>
        JsonSerializer.Serialize(Pending ?? throw new InvalidOperationException("Немає повідомлення для передавання."));

    // Одержувач підтвердив приймання — повідомлення більше не зберігається
    public void Acknowledge(Guid messageId)
    {
        if (Pending?.MessageId != messageId)
            throw new InvalidOperationException("Підтвердження не відповідає підготовленому повідомленню.");
        Pending = null;
    }
}
