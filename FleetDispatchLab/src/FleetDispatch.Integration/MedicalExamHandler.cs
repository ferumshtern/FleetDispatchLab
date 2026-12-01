// вхідний адаптер: перевірка - повтор - переклад - застосування
using FleetDispatch.Application.Ports;
using FleetDispatch.Application.Services;
using FleetDispatch.Integration.Contracts;
using FleetDispatch.Integration.Translation;
using FleetDispatch.Integration.Validation;

namespace FleetDispatch.Integration;

public sealed class MedicalExamHandler(DispatchService service, IClock clock)
{
    // Оброблені повідомлення: MessageId - канонічний зміст (лише в пам'яті)
    private readonly Dictionary<Guid, string> processed = [];

    public async Task<Receipt> HandleAsync(string json)
    {
        // 1. Перевірка контракту
        var message = MedicalExamValidator.Parse(json, clock.Now);
        var canonical = MedicalExamValidator.Canonical(message);

        // 2. Повтор: той самий зміст — Duplicate, інший зміст — конфлікт
        if (processed.TryGetValue(message.MessageId, out var previous))
            return previous == canonical ? Receipt.Duplicate : throw new MessageConflictException(message.MessageId);

        // 3. Переклад у локальні типи
        var local = MedicalExamTranslator.ToLocal(message);

        // 4. Застосування через прикладну службу (правила — в агрегаті)
        await service.RecordMedicalClearanceAsync(local.VehicleId, local.Clearance, local.Medic);

        // 5. Позначка оброблено — лише після успішної фіксації
        processed[message.MessageId] = canonical;
        return Receipt.Applied;
    }
}
