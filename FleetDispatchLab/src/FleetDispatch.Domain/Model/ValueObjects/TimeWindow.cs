namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record TimeWindow
{
    public DateTimeOffset StartAt { get; }
    public DateTimeOffset EndAt { get; }

    public TimeWindow(DateTimeOffset startAt, DateTimeOffset endAt)
    {
        if (startAt >= endAt)
            throw new ArgumentException("Початок часового слота має передувати його завершенню.");

        StartAt = startAt;
        EndAt = endAt;
    }

    // ЛР4: виправлено — перевіряє перетин з 00:00–05:00 кожної доби (ловить і 23:00–06:00)
    public bool TouchesCurfewHours()
    {
        var end = EndAt.ToOffset(StartAt.Offset);

        for (var day = StartAt.Date; day <= end.Date; day = day.AddDays(1))
        {
            var curfewStart = new DateTimeOffset(day, StartAt.Offset);   // 00:00 цієї доби
            var curfewEnd = curfewStart.AddHours(5);                      // 05:00 цієї доби

            if (StartAt < curfewEnd && end > curfewStart)
                return true;
        }

        return false;
    }
}