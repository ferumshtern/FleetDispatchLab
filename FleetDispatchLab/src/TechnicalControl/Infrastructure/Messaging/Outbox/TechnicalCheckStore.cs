// вихідна скринька (Outbox) відправника "Технічний контроль" та її збереження в пам'яті
using TechnicalControl.Integration.Outgoing;

namespace TechnicalControl.Infrastructure.Messaging.Outbox;

// Запис Outbox: незмінні ідентифікатор і зміст повідомлення + позначка "доставлено"
public sealed record OutboxItem(Guid MessageId, string Json, bool Sent);

// Зафіксований стан відправника: результат техогляду і запис Outbox змінюються лише разом
public sealed record SenderState(string? ResultCode, OutboxItem? Outbox);

public sealed class TechnicalCheckStore
{
    public SenderState State { get; private set; } = new(null, null);

    // Предметна зміна (техогляд завершено) і запис Outbox фіксуються одним присвоєнням
    public void SaveCompleted(TechnicalCheck check)
    {
        var message = check.Pending ?? throw new InvalidOperationException("Техогляд ще не завершено.");
        var item = new OutboxItem(message.MessageId, check.PendingJson(), Sent: false);
        State = new SenderState(message.ResultCode, item);
    }

    // Позначка "доставлено" — лише після підтвердження одержувача
    public void MarkSent(Guid messageId)
    {
        var item = State.Outbox;
        if (item?.MessageId != messageId)
            throw new InvalidOperationException("У скриньці немає такого повідомлення.");
        State = State with { Outbox = item with { Sent = true } };
    }
}
