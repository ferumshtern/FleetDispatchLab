namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record Actor
{
    public string Name { get; }
    public Role Role { get; }

    public Actor(string name, Role role)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я учасника не може бути порожнім.", nameof(name));
        Name = name.Trim();
        Role = role;
    }
}

public static class Guard
{
    public static void RoleIs(Actor actor, params ReadOnlySpan<Role> allowedRoles)
    {
        ArgumentNullException.ThrowIfNull(actor);

        foreach (var role in allowedRoles)
        {
            if (actor.Role == role)
                return;
        }

        throw new InvalidOperationException(
            $"Роль '{actor.Role}' не має повноважень для виконання цієї операції.");
    }
}