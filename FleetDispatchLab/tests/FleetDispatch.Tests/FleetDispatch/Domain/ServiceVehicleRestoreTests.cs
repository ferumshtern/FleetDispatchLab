using FleetDispatch.Domain.Model.Entities;
using Xunit;

namespace FleetDispatch.Tests;

// Модульний тест Restore
public sealed class ServiceVehicleRestoreTests
{
    [Fact]
    public void Restore_InTransitWithoutWaybill_Throws()
    {
        // Підготовка: зіпсований знімок — у рейсі, але без дорожнього листа
        var broken = TestFixture.InTransit().ToState() with { ActiveWaybill = null };

        // Дія + перевірка
        Assert.Throws<InvalidOperationException>(() => ServiceVehicle.Restore(broken));
    }
}
