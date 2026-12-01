namespace FleetDispatch.Integration.Contracts;

// Квитанція обробки повідомлення
public enum Receipt { Applied, Duplicate }

// Той самий MessageId прийшов з іншим змістом
public sealed class MessageConflictException(Guid messageId)
    : Exception($"Повідомлення {messageId} вже оброблено з іншим змістом.")
{
    public Guid MessageId { get; } = messageId;
}