namespace FleetDispatch.Domain.Model.ValueObjects;

public sealed record DamageAct
{
    public string ActNumber { get; }
    public string DefectDescription { get; }
    public DateTimeOffset RecordedAt { get; }

    public DamageAct(string actNumber, string defectDescription, DateTimeOffset recordedAt)
    {
        if (string.IsNullOrWhiteSpace(actNumber))
            throw new ArgumentException("Номер акта пошкоджень обов'язковий.", nameof(actNumber));
        if (string.IsNullOrWhiteSpace(defectDescription))
            throw new ArgumentException("Опис виявленого дефекту обов'язковий.", nameof(defectDescription));

        ActNumber = actNumber.Trim();
        DefectDescription = defectDescription.Trim();
        RecordedAt = recordedAt;
    }
}