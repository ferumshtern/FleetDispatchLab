// еталонне повідомлення TechnicalCheckCompletedV1
using System.Text.Json.Nodes;

namespace FleetDispatch.Tests;

internal static class TechnicalCheckMessages
{
    public static readonly Guid MessageId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static JsonObject Valid() => new()
    {
        ["MessageId"] = MessageId.ToString(),
        ["Version"] = 1,
        ["VehicleId"] = "AA-1042-KX",
        ["MechanicId"] = "MECH-07",
        ["InspectedAtUtc"] = TestFixture.BaseTime.AddMinutes(-15).ToString("O"),
        ["OdometerKm"] = 45200,
        ["FuelLiters"] = 60.5m,
        ["ResultCode"] = "ROADWORTHY",
        ["MechanicName"] = "Бондар Т."
    };
}
