// еталонне повідомлення MedicalExamCompletedV1.
using System.Text.Json.Nodes;

namespace FleetDispatch.Tests;

internal static class MedicalExamMessages
{
    public static readonly Guid MessageId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    // Медогляд DRV-01 для AA-1042-KX о 07:40 (за 20 хв до BaseTime), придатний
    public static JsonObject Valid() => new()
    {
        ["MessageId"] = MessageId.ToString(),
        ["Version"] = 1,
        ["VehicleId"] = "AA-1042-KX",
        ["DriverId"] = "DRV-01",
        ["ExaminedAtUtc"] = TestFixture.BaseTime.AddMinutes(-20).ToString("O"),
        ["ResultCode"] = "FIT",
        ["MedWorkerName"] = "Ковальчук Г."
    };

    public static string ValidJson() => Valid().ToJsonString();
}
