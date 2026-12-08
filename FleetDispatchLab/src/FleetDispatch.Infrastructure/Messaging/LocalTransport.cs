// зовнішній адаптер доставлення.
// реалізує порт відправника IMessageTransport і "доставляє" повідомлення локальним викликом обробника одержувача.
using FleetDispatch.Integration;
using FleetDispatch.Integration.Contracts;
using MedicalAdmission.Infrastructure.Messaging;

namespace FleetDispatch.Infrastructure.Messaging;

public sealed class LocalTransport(MedicalExamHandler handler) : IMessageTransport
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
