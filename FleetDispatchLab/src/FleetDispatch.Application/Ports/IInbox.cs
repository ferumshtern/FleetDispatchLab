// вихідний порт вхідної скриньки (Inbox) одержувача
namespace FleetDispatch.Application.Ports;

// Запис про оброблене повідомлення: ідентифікатор + канонічний зміст
public sealed record InboxEntry(Guid MessageId, string Canonical);

// Вхідна скринька: які повідомлення вже застосовано.
// Запис лише готується (Stage) і фіксується IUnitOfWork разом із предметним ефектом.
public interface IInbox
{
    // Канонічний зміст уже обробленого повідомлення або null, якщо воно нове
    Task<string?> FindProcessedAsync(Guid messageId);

    // Підготувати запис (ще не записує)
    void StageProcessed(InboxEntry entry);
}
