using FleetDispatch.Domain.Model.ValueObjects;
using Xunit;

namespace FleetDispatch.Tests;

// Модульний тест об'єкта-значення
public sealed class ValueObjectTests
{
    [Fact]
    public void TimeWindow_SameBounds_AreEqualByValue()
    {
        // Підготовка: два різні об'єкти з однаковими межами
        var first = new TimeWindow(TestFixture.BaseTime, TestFixture.BaseTime.AddHours(4));
        var second = new TimeWindow(TestFixture.BaseTime, TestFixture.BaseTime.AddHours(4));

        // Перевірка: рівні за значенням
        Assert.Equal(first, second);
    }
}
