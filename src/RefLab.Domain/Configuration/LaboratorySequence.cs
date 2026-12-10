using RefLab.Domain.Exceptions;

namespace RefLab.Domain.Configuration;

/// <summary>
/// A series of numbers the laboratory hands out.
/// </summary>
/// <remarks>
/// <para>
/// A sequence row is the persisted counter of one series: the report numbers
/// and the receipt numbers. It exists because a counter held in the memory of
/// one process gives two workstations two series, and the laboratory runs on
/// more than one workstation.
/// </para>
/// <para>
/// The row holds the last value handed out and the origin it started from.
/// The origin is the laboratory's configured start, so that the series can be
/// re-based deliberately; the last value is the counter itself.
/// </para>
/// </remarks>
public sealed class LaboratorySequence
{
    /// <summary>The kind of the report-number series.</summary>
    public const string ReportKind = "Report";

    /// <summary>The kind of the receipt-number series.</summary>
    public const string PaymentKind = "Payment";

    private LaboratorySequence()
    {
    }

    /// <summary>The name of the series, which is also its key.</summary>
    public string Kind { get; private set; } = string.Empty;

    /// <summary>The last number the series handed out.</summary>
    public long LastValue { get; private set; }

    /// <summary>The number the series started from.</summary>
    public int Origin { get; private set; }

    /// <summary>Creates a series row.</summary>
    /// <param name="kind">The name of the series.</param>
    /// <param name="lastValue">The last number the series handed out.</param>
    /// <param name="origin">The number the series started from.</param>
    /// <returns>The series row.</returns>
    public static LaboratorySequence Create(string kind, long lastValue, int origin)
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            throw new InvalidPatientOrderException("A sequence must carry a name.");
        }

        return new LaboratorySequence
        {
            Kind = kind.Trim(),
            LastValue = lastValue,
            Origin = origin,
        };
    }
}
