// вхідний адаптер техогляду: перевірка - повтор - переклад - застосування
using FleetDispatch.Application.Ports;
using FleetDispatch.Application.Services;
using FleetDispatch.Integration.Contracts;
using FleetDispatch.Integration.Translation;
using FleetDispatch.Integration.Validation;

namespace FleetDispatch.Integration;

public sealed class TechnicalCheckHandler(ClearanceIntakeService service, IInbox inbox, IClock clock)   // служба прийому + Inbox
{
    public async Task<Receipt> HandleAsync(string json)
    {
        // 1. Перевірка контракту
        var message = TechnicalCheckValidator.Parse(json, clock.Now);
        var canonical = TechnicalCheckValidator.Canonical(message);

        // 2. Повтор чи конфлікт — за записом Inbox у сховищі (а не за словником у пам'яті)
        var previous = await inbox.FindProcessedAsync(message.MessageId);
        if (previous is not null)
            return previous == canonical ? Receipt.Duplicate : throw new MessageConflictException(message.MessageId);

        // 3. Переклад у локальні типи
        var local = TechnicalCheckTranslator.ToLocal(message);

        // 4. Предметний ефект і запис Inbox фіксуються разом (одна SaveChangesAsync)
        await service.RecordTechnicalClearanceAsync(local.VehicleId, local.Clearance, local.Mechanic,
            new InboxEntry(message.MessageId, canonical));

        return Receipt.Applied;
    }
}
