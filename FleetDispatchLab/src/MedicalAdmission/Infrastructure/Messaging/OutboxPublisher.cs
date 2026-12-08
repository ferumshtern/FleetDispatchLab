// видавець Outbox: повторне доставлення зі сталими ідентифікатором і змістом
using MedicalAdmission.Infrastructure.Messaging.Outbox;

namespace MedicalAdmission.Infrastructure.Messaging;

// Порт транспорту: успішне завершення = одержувач підтвердив, виняток = підтвердження немає
public interface IMessageTransport
{
    Task SendAsync(string json);
}

public sealed class OutboxPublisher(MedicalExamStore store, IMessageTransport transport)
{
    // Одна спроба доставлення; при збої запис лишається недоставленим і спробу можна повторити
    public async Task PublishAsync()
    {
        var item = store.State.Outbox;
        if (item is null || item.Sent)
            return;                              // немає що надсилати

        await transport.SendAsync(item.Json);    // зафіксований текст: той самий MessageId і зміст
        store.MarkSent(item.MessageId);          // лише після підтвердження
    }
}
