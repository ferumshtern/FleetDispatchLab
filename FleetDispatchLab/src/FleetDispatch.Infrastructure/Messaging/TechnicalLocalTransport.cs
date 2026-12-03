// зовнішній адаптер доставлення техогляду.
// Реалізує порт відправника Технічний контроль і доставляє повідомлення локальним викликом обробника одержувача.
using FleetDispatch.Integration;
using FleetDispatch.Integration.Contracts;
using TechnicalControl.Infrastructure.Messaging;

namespace FleetDispatch.Infrastructure.Messaging;

public sealed class TechnicalLocalTransport(TechnicalCheckHandler handler) : IMessageTransport
{
    // імітація: одержувач уже застосував факт, але відповідь не дійшла до відправника
    public bool LoseNextAcknowledgement { get; set; }

    // Що відповів одержувач на останню спробу (Applied чи Duplicate)
    public Receipt? LastReceipt { get; private set; }

    public async Task SendAsync(string json)
    {
        LastReceipt = await handler.HandleAsync(json);

        if (LoseNextAcknowledgement)
        {
            LoseNextAcknowledgement = false;
            throw new IOException("Підтвердження одержувача втрачено.");
        }
    }
}
