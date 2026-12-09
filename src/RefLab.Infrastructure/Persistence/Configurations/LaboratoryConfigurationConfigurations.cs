using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RefLab.Domain.ClinicalKnowledge;

namespace RefLab.Infrastructure.Persistence.Configurations;

/// <summary>
/// The mapping of the configurations a laboratory maintains for itself.
/// </summary>
/// <remarks>
/// <para>
/// These tables hold the configuration of the laboratory that owns the
/// installation: the vocabulary of its qualitative tests, the coagulation
/// calibration of its own reagents, and the way it obtains a haematocrit.
/// They are not clinical reference data and they are not copied from another
/// laboratory: a row exists because the laboratory created it and approved it.
/// </para>
/// </remarks>
internal static class LaboratoryConfigurationConfigurations
{
    /// <summary>Maps the outcome vocabulary of the qualitative tests.</summary>
    public static void ConfigureTestOutcome(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<TestOutcome>(builder =>
        {
            builder.ToTable("TestOutcomes");
            builder.HasKey(outcome => outcome.Id);
            builder.Property(outcome => outcome.Id).ValueGeneratedNever();

            builder.Property(outcome => outcome.OutcomeText).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(outcome => outcome.Classification).IsRequired();
            builder.Property(outcome => outcome.DisplayOrder).IsRequired();
            builder.Property(outcome => outcome.IsActive).IsRequired();
            builder.Property(outcome => outcome.ReviewState).IsRequired();
            builder.Property(outcome => outcome.Origin).IsRequired();
            builder.Property(outcome => outcome.ApprovedBy).HasMaxLength(ColumnWidths.Name);

            builder.HasIndex(outcome => outcome.TestCode);
        });
    }

    /// <summary>Maps the coagulation configuration of the laboratory.</summary>
    public static void ConfigureCoagulationProfile(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<CoagulationProfile>(builder =>
        {
            builder.ToTable("CoagulationProfiles");
            builder.HasKey(profile => profile.Id);
            builder.Property(profile => profile.Id).ValueGeneratedNever();

            builder.Property(profile => profile.Name).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(profile => profile.InstrumentManufacturer).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.InstrumentModel).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.ReagentManufacturer).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.ReagentProduct).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.ReagentLotNumber).HasMaxLength(ColumnWidths.Short);
            builder.Property(profile => profile.MeanNormalProthrombinTimeUnit).HasMaxLength(ColumnWidths.Short);
            builder.Property(profile => profile.MeasurementMethod).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.SourceDocument).HasMaxLength(ColumnWidths.Description);
            builder.Property(profile => profile.ApprovedBy).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.InternationalSensitivityIndex)
                .HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);
            builder.Property(profile => profile.MeanNormalProthrombinTime)
                .HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);
            builder.Property(profile => profile.ReviewState).IsRequired();

            builder.HasIndex(profile => profile.ReagentLotNumber);
        });
    }

    /// <summary>Maps the haematocrit configuration of the laboratory.</summary>
    public static void ConfigureHaematocritProfile(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<HaematocritProfile>(builder =>
        {
            builder.ToTable("HaematocritProfiles");
            builder.HasKey(profile => profile.Id);
            builder.Property(profile => profile.Id).ValueGeneratedNever();

            builder.Property(profile => profile.Name).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(profile => profile.Method).IsRequired();
            builder.Property(profile => profile.MultiplierUnit).HasMaxLength(ColumnWidths.Short);
            builder.Property(profile => profile.SourceDocument).HasMaxLength(ColumnWidths.Description);
            builder.Property(profile => profile.ApprovedBy).HasMaxLength(ColumnWidths.Name);
            builder.Property(profile => profile.HaemoglobinMultiplier)
                .HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);
            builder.Property(profile => profile.ReviewState).IsRequired();
        });
    }
}
