using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RefLab.Domain.Configuration;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Persistence.Converters;

namespace RefLab.Infrastructure.Persistence.Configurations;

/// <summary>
/// The mapping of the identity tables.
/// </summary>
/// <remarks>
/// The operator table is the single-site successor of the legacy operator
/// table. The legacy table carried a branch column; the laboratory is now
/// single-site, so the column is not reproduced here.
/// </remarks>
internal static class IdentityConfigurations
{
    /// <summary>Maps the operator account.</summary>
    public static void ConfigureOperator(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Operator>(builder =>
        {
            builder.ToTable("Operators");
            builder.HasKey(@operator => @operator.Id);
            builder.Property(@operator => @operator.Id).ValueGeneratedNever();

            builder.Property(@operator => @operator.Name).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(@operator => @operator.RoleCaption).HasMaxLength(ColumnWidths.Name);
            builder.Property(@operator => @operator.PasswordHash).HasMaxLength(ColumnWidths.Note).IsRequired();
            builder.Property(@operator => @operator.SecurityWordHash).HasMaxLength(ColumnWidths.Note);

            // The ceiling of the discount the operator may grant on an
            // account. It is absent when the laboratory has not set one.
            builder.Property(@operator => @operator.MaximumDiscountPercent)
                .HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);

            var permissions = builder.Property(@operator => @operator.Permissions);

            permissions.HasConversion(new PermissionCollectionConverter())
                .HasColumnName("Permissions")
                .IsRequired();

            permissions.Metadata.SetValueComparer(PersistenceComparers.PermissionCollection);

            builder.HasIndex(@operator => @operator.Name).IsUnique();
        });
    }

    /// <summary>Maps the laboratory settings.</summary>
    public static void ConfigureLaboratorySettings(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<LaboratorySettings>(builder =>
        {
            builder.ToTable("LaboratorySettings");
            builder.HasKey(settings => settings.Id);
            builder.Property(settings => settings.Id).ValueGeneratedNever();

            builder.Property(settings => settings.PaperSize).IsRequired();
            builder.Property(settings => settings.ReportSequenceStart).IsRequired();

            builder.Property(settings => settings.GlobalHeaderText).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.GlobalHeaderSecondaryText).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.ReportFooterText).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.LayoutText).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.DoctorSignature).HasMaxLength(ColumnWidths.Description);
            builder.Property(settings => settings.DoctorName).HasMaxLength(ColumnWidths.Name);
            builder.Property(settings => settings.ThanksText).HasMaxLength(ColumnWidths.Description);
            builder.Property(settings => settings.LabLogoPath).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.ReportLogoPath).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.HeadingMode).IsRequired();
            builder.Property(settings => settings.BackgroundColour).HasMaxLength(ColumnWidths.Short);
            builder.Property(settings => settings.DefaultAccountType).HasMaxLength(ColumnWidths.Short);
            builder.Property(settings => settings.DefaultCurrencyCode).HasMaxLength(ColumnWidths.Short).IsRequired();
            builder.Property(settings => settings.ConnectionReceiptHeader).HasMaxLength(ColumnWidths.Note);
            builder.Property(settings => settings.ConnectionReceiptFooter).HasMaxLength(ColumnWidths.Note);

            // The settlement gate: off unless the laboratory turns it on.
            builder.Property(settings => settings.IsSettlementRequiredForPrinting).IsRequired();

            // The attribute of an antibiotic the culture report prints, and
            // the template the printed documents follow.
            builder.Property(settings => settings.AntibioticDisplayMode).IsRequired();
            builder.Property(settings => settings.ReportTemplateName).HasMaxLength(ColumnWidths.Name);

            // The identity of the laboratory, and the appearance of the
            // documents it prints. Phase 3 maps them; Phase 5 consumes them.
            builder.Property(settings => settings.LaboratoryName).HasMaxLength(ColumnWidths.Name);
            builder.Property(settings => settings.LaboratoryStrapline).HasMaxLength(ColumnWidths.Name);
            builder.Property(settings => settings.LaboratoryNameArabic).HasMaxLength(ColumnWidths.Name);
            builder.Property(settings => settings.LaboratoryContact).HasMaxLength(ColumnWidths.Description);
            builder.Property(settings => settings.HeaderColour).HasMaxLength(ColumnWidths.Short);
            builder.Property(settings => settings.FooterColour).HasMaxLength(ColumnWidths.Short);
            builder.Property(settings => settings.FlagRenderingMode).IsRequired();

            builder.Property(settings => settings.LeftMargin).HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);
            builder.Property(settings => settings.RightMargin).HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);
            builder.Property(settings => settings.TopMargin).HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);
            builder.Property(settings => settings.BottomMargin).HasPrecision(ColumnWidths.PercentagePrecision, ColumnWidths.PercentageScale);

            var printers = builder.Property(settings => settings.Printers);

            printers.HasConversion(new PrinterRoleMapConverter())
                .HasColumnName("Printers")
                .IsRequired();

            printers.Metadata.SetValueComparer(PersistenceComparers.PrinterRoleMap);
        });
    }

    /// <summary>Maps the series the laboratory hands out its numbers from.</summary>
    /// <remarks>
    /// <para>
    /// One row per series: the report numbers and the receipt numbers. The row
    /// carries the last value the series handed out and the origin it started
    /// from, so that the counter survives the restart of a workstation and two
    /// workstations of the same laboratory share one series.
    /// </para>
    /// </remarks>
    public static void ConfigureLaboratorySequence(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<LaboratorySequence>(builder =>
        {
            builder.ToTable("LaboratorySequences");
            builder.HasKey(sequence => sequence.Kind);

            builder.Property(sequence => sequence.Kind).HasMaxLength(ColumnWidths.Short).IsRequired();
            builder.Property(sequence => sequence.Origin).IsRequired();
        });
    }
}
