// формування повідомлення в контексті "Медичний допуск"
using System.Text.Json;

namespace MedicalAdmission.Integration.Outgoing;

// Медогляд водія перед рейсом. Результат огляду формує зовнішнє повідомлення
public sealed class MedicalExam(string vehicleId, string driverId, string medWorkerName)
{
    // Підготовлене повідомлення: зберігається до підтвердження передавання
    public MedicalExamCompletedMessage? Pending { get; private set; }

    public bool IsCompleted { get; private set; }

    public void Complete(bool isFit, DateTimeOffset examinedAt)
    {
        if (IsCompleted)
            throw new InvalidOperationException("Медогляд уже завершено.");
        if (string.IsNullOrWhiteSpace(vehicleId) || string.IsNullOrWhiteSpace(driverId) ||
            string.IsNullOrWhiteSpace(medWorkerName))
            throw new InvalidOperationException("Неповні дані медогляду.");

        IsCompleted = true;
        Pending = new MedicalExamCompletedMessage(
            Guid.NewGuid(), 1, vehicleId.Trim(), driverId.Trim(),
            examinedAt.ToUniversalTime(), isFit ? "FIT" : "UNFIT", medWorkerName.Trim());
    }

    // Серіалізація: при повторному передаванні той самий MessageId і зміст
    public string PendingJson() =>
        JsonSerializer.Serialize(Pending ?? throw new InvalidOperationException("Немає повідомлення для передавання."));

    // Одержувач підтвердив приймання — повідомлення більше не зберігаємо
    public void Acknowledge(Guid messageId)
    {
        if (Pending?.MessageId != messageId)
            throw new InvalidOperationException("Підтвердження не відповідає підготовленому повідомленню.");
        Pending = null;
    }
}
