// вихідна скринька (Outbox) відправника та її збереження в пам'яті
using MedicalAdmission.Integration.Outgoing;

namespace MedicalAdmission.Infrastructure.Messaging.Outbox;

// Запис Outbox: незмінні ідентифікатор і зміст повідомлення + позначка «доставлено»
public sealed record OutboxItem(Guid MessageId, string Json, bool Sent);

// Зафіксований стан відправника: результат огляду і запис Outbox змінюються лише разом
public sealed record SenderState(string? ResultCode, OutboxItem? Outbox);

public sealed class MedicalExamStore
{
    public SenderState State { get; private set; } = new(null, null);

    // Предметна зміна (огляд завершено) і запис Outbox фіксуються одним присвоєнням
    public void SaveCompleted(MedicalExam exam)
    {
        var message = exam.Pending ?? throw new InvalidOperationException("Огляд ще не завершено.");
        var item = new OutboxItem(message.MessageId, exam.PendingJson(), Sent: false);
        State = new SenderState(message.ResultCode, item);
    }

    // Позначка "доставлено" - лише після підтвердження одержувача
    public void MarkSent(Guid messageId)
    {
        var item = State.Outbox;
        if (item?.MessageId != messageId)
            throw new InvalidOperationException("У скриньці немає такого повідомлення.");
        State = State with { Outbox = item with { Sent = true } };
    }
}
