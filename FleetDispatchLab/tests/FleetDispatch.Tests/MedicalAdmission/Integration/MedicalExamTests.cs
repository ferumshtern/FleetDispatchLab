// Модульні тести сторони відправника (Медичний допуск): лише клас MedicalExam, без FleetDispatch.
using MedicalAdmission.Integration.Outgoing;
using Xunit;

namespace FleetDispatch.Tests;

public sealed class MedicalExamTests
{
    private static MedicalExam NewExam() => new("AA-1042-KX", "DRV-01", "Ковальчук Г.");

    // Тест 1, Завершений огляд формує повідомлення версії 1.
    // перевіряє: відправник правильно перетворює свій факт на зовнішнє повідомлення —
    // версія 1, новий MessageId, код FIT замість true, час огляду в UTC.
    [Fact]
    public void Complete_FormsVersion1Message()
    {
        var exam = NewExam();

        exam.Complete(isFit: true, TestFixture.BaseTime.AddMinutes(-20));

        var message = exam.Pending!;
        Assert.Equal(1, message.Version);                              // версія контракту
        Assert.NotEqual(Guid.Empty, message.MessageId);                // повідомлення має ідентифікатор
        Assert.Equal("FIT", message.ResultCode);                       // bool - погоджений код
        Assert.Equal(TimeSpan.Zero, message.ExaminedAtUtc.Offset);     // час факту в UTC
    }

    // Тест 2, Підтвердження звільняє повідомлення.
    // перевіряє: після Acknowledge з правильним MessageId відправник більше не зберігає повідомлення
    // (до підтвердження воно лишається в Pending і його можна надіслати повторно).
    [Fact]
    public void Acknowledge_MatchingId_ClearsPending()
    {
        var exam = NewExam();
        exam.Complete(true, TestFixture.BaseTime);

        exam.Acknowledge(exam.Pending!.MessageId);

        Assert.Null(exam.Pending);
    }
}
