// видавець Outbox техогляду: повторне доставлення зі сталими ідентифікатором і змістом
using TechnicalControl.Infrastructure.Messaging.Outbox;

namespace TechnicalControl.Infrastructure.Messaging;

// Власний порт транспорту контексту:
// успішне завершення = одержувач підтвердив, виняток = підтвердження немає
public interface IMessageTransport
{
    Task SendAsync(string json);
}

public sealed class OutboxPublisher(TechnicalCheckStore store, IMessageTransport transport)
{
    // Одна спроба доставлення; при збої запис лишається недоставленим і спробу можна повторити
    public async Task PublishAsync()
    {
        var item = store.State.Outbox;
        if (item is null || item.Sent)
            return;                             

        await transport.SendAsync(item.Json);    // зафіксований текст: той самий MessageId і зміст
        store.MarkSent(item.MessageId);          // лише після підтвердження
    }
}
