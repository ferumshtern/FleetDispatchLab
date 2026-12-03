// вхідна скринька в пам'яті (друга частина класу MemorySession)
using FleetDispatch.Application.Ports;

namespace FleetDispatch.Infrastructure.Persistence;

// Та сама сесія, що й для машин: тому Inbox і стан машини фіксуються одним SaveChangesAsync
public sealed partial class MemorySession : IInbox
{
    // Зафіксовані записи Inbox: MessageId -> канонічний зміст
    private readonly Dictionary<Guid, string> inbox = [];

    // Підготовлені записи Inbox (чекають SaveChangesAsync)
    private readonly Dictionary<Guid, string> stagedInbox = [];

    public Task<string?> FindProcessedAsync(Guid messageId) =>
        Task.FromResult(inbox.TryGetValue(messageId, out var canonical) ? canonical : null);

    public void StageProcessed(InboxEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        stagedInbox[entry.MessageId] = entry.Canonical;
    }

    // Кількість зафіксованих записів (для перевірок)
    public int InboxCount => inbox.Count;

    // Викликається з SaveChangesAsync після запису машин
    private void CommitInbox()
    {
        foreach (var (messageId, canonical) in stagedInbox)
            inbox[messageId] = canonical;
    }
}
