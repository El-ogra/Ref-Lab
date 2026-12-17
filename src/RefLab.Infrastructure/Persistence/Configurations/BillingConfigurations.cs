using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RefLab.Domain.Billing;
using RefLab.Domain.Patients;

namespace RefLab.Infrastructure.Persistence.Configurations;

/// <summary>
/// The mapping of the billing tables.
/// </summary>
internal static class BillingConfigurations
{
    /// <summary>Maps the payment receipt.</summary>
    public static void ConfigurePayment(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Payment>(builder =>
        {
            builder.ToTable("Payments");
            builder.HasKey(payment => payment.Id);
            builder.Property(payment => payment.Id).ValueGeneratedNever();

            builder.Property(payment => payment.LegacyOrderIdentifier).HasMaxLength(ColumnWidths.OrderIdentifier);
            builder.Property(payment => payment.ReferringPartyCode).HasMaxLength(ColumnWidths.Short);
            builder.Property(payment => payment.TestSimpleName).HasMaxLength(ColumnWidths.Name);
            builder.Property(payment => payment.TreatingPhysicianCode).HasMaxLength(ColumnWidths.Short);
            builder.Property(payment => payment.Comment).HasMaxLength(ColumnWidths.Note);

            // Phase 3 maps the operator of a payment: the identifier is the
            // stable reference and the name is the readable snapshot. The
            // receipt number is unique, because it is the number the cash desk
            // prints.
            builder.Property(payment => payment.OperatorId);
            builder.Property(payment => payment.OperatorName).HasMaxLength(ColumnWidths.Name);

            // The amendment of a payment is recorded on the receipt itself.
            builder.Property(payment => payment.AmendedBy).HasMaxLength(ColumnWidths.Name);
            builder.Property(payment => payment.AmendedByOperatorId);
            builder.Property(payment => payment.AmendedAt);

            builder.HasOne<PatientOrder>()
                .WithMany()
                .HasForeignKey(payment => payment.OrderId)
                .HasPrincipalKey(order => order.Id)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(payment => payment.OrderId);
            builder.HasIndex(payment => payment.PaidDate);
            builder.HasIndex(payment => payment.Number).IsUnique();

            builder.OwnsOne(payment => payment.Amount, money =>
                money.ConfigureMoney("Amount"));
        });
    }

    /// <summary>Maps the price list.</summary>
    public static void ConfigurePriceList(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<PriceList>(builder =>
        {
            builder.ToTable("PriceLists");
            builder.HasKey(price => price.Id);
            builder.Property(price => price.Id).ValueGeneratedNever();

            builder.Property(price => price.TestSimpleName).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(price => price.PriceListName).HasMaxLength(ColumnWidths.Name).IsRequired();

            builder.Property(price => price.Price)
                .HasPrecision(ColumnWidths.MoneyPrecision, ColumnWidths.MoneyScale);

            // The logical key of a price list is the analyte together with the
            // list it is priced in, so the same analyte cannot be priced twice
            // in the same list.
            builder.HasIndex(price => new { price.TestSimpleName, price.PriceListName })
                .IsUnique();
        });
    }

    /// <summary>Maps the referring party.</summary>
    public static void ConfigureReferringParty(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<ReferringParty>(builder =>
        {
            builder.ToTable("ReferringParties");
            builder.HasKey(party => party.Id);
            builder.Property(party => party.Id).ValueGeneratedNever();

            builder.Property(party => party.Code).HasMaxLength(ColumnWidths.Short).IsRequired();
            builder.Property(party => party.Name).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(party => party.ContactPersonCode).HasMaxLength(ColumnWidths.Short);
            builder.Property(party => party.ContactPersonName).HasMaxLength(ColumnWidths.Name);
            builder.Property(party => party.City).HasMaxLength(ColumnWidths.Name);
            builder.Property(party => party.Address).HasMaxLength(ColumnWidths.Description);
            builder.Property(party => party.Phone).HasMaxLength(ColumnWidths.Short);
            builder.Property(party => party.Mobile).HasMaxLength(ColumnWidths.Short);
            builder.Property(party => party.Fax).HasMaxLength(ColumnWidths.Short);
            builder.Property(party => party.Email).HasMaxLength(ColumnWidths.Name);
            builder.Property(party => party.Website).HasMaxLength(ColumnWidths.Name);
            builder.Property(party => party.PriceMethod).HasMaxLength(ColumnWidths.Short);
            builder.Property(party => party.ContactPhone).HasMaxLength(ColumnWidths.Short);
            builder.Property(party => party.TreatingPhysicianCode).HasMaxLength(ColumnWidths.Short);

            builder.Property(party => party.SpecialLimit)
                .HasPrecision(ColumnWidths.MoneyPrecision, ColumnWidths.MoneyScale);

            // The kind of the party on the register: an external party, a
            // laboratory or an individual physician.
            builder.Property(party => party.Kind);

            builder.HasIndex(party => party.Code).IsUnique();

            builder.OwnsOne(party => party.CommissionRate, percentage =>
                percentage.ConfigurePercentage("CommissionRate"));
        });
    }

    /// <summary>Maps the treating physician.</summary>
    public static void ConfigureTreatingPhysician(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<TreatingPhysician>(builder =>
        {
            builder.ToTable("TreatingPhysicians");
            builder.HasKey(physician => physician.Id);
            builder.Property(physician => physician.Id).ValueGeneratedNever();

            builder.Property(physician => physician.Code).HasMaxLength(ColumnWidths.Short).IsRequired();
            builder.Property(physician => physician.Name).HasMaxLength(ColumnWidths.Name).IsRequired();
            builder.Property(physician => physician.Phone).HasMaxLength(ColumnWidths.Short);

            builder.HasIndex(physician => physician.Code).IsUnique();
        });
    }
}
