using RefLab.Domain.Patients;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Rules;

/// <summary>
/// The medical background of a patient.
/// </summary>
public sealed class MedicalBackgroundRuleTests
{
    [Fact]
    public void The_imaging_of_the_two_days_before_the_sample_is_recent()
    {
        var on = new DateOnly(2026, 3, 10);

        var imaging = new[]
        {
            PatientImaging.Create(RefLab.Domain.ValueObjects.PatientId.New(), "Ultrasound", on.AddDays(-2)),
            PatientImaging.Create(RefLab.Domain.ValueObjects.PatientId.New(), "X-ray", on.AddDays(-5)),
        };

        var recent = MedicalBackgroundRule.RecentImaging(imaging, on);

        Assert.Single(recent);
        Assert.Equal("Ultrasound", recent[0].Description);
    }

    [Fact]
    public void The_imaging_of_the_day_of_the_sample_is_recent()
    {
        var on = new DateOnly(2026, 3, 10);

        var imaging = new[]
        {
            PatientImaging.Create(RefLab.Domain.ValueObjects.PatientId.New(), "X-ray", on),
        };

        Assert.Single(MedicalBackgroundRule.RecentImaging(imaging, on));
    }

    [Fact]
    public void The_imaging_of_a_later_day_is_not_recent()
    {
        var on = new DateOnly(2026, 3, 10);

        var imaging = new[]
        {
            PatientImaging.Create(RefLab.Domain.ValueObjects.PatientId.New(), "X-ray", on.AddDays(1)),
        };

        Assert.Empty(MedicalBackgroundRule.RecentImaging(imaging, on));
    }
}
