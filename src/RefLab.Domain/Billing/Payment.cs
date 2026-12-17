using RefLab.Domain.Exceptions;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Billing;

/// <summary>
/// A payment received against a patient order.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>payment</c> carries 10 columns — <c>patientid</c>,
/// <c>paiddate</c>, <c>type</c>, <c>gehah</c>, <c>testsimp</c>, <c>money</c>,
/// <c>mowzaf</c>, <c>editdate</c>, <c>comment</c> and <c>paymentnum</c>.
/// The value domain of <c>type</c> is not established, so it is carried as the
/// legacy integer code.
/// </para>
/// <para>
/// <b>Phase 3 schema note (P3-04) — the operator columns are added in Phase 3,
/// not in this phase.</b> The Phase 3 migration adds two nullable columns to
/// the <c>Payments</c> table:
/// </para>
/// <list type="bullet">
/// <item>
/// <description>
/// <c>Payments.OperatorId</c> — <c>int NULL</c>. The identifier of the
/// operator who took the payment. It is the stable reference: a rename of the
/// operator does not break the historical chain.
/// </description>
/// </item>
/// <item>
/// <description>
/// <c>Payments.OperatorName</c> — <c>nvarchar(128) NULL</c>. The readable
/// snapshot of the operator's name at the moment the payment was taken.
/// </description>
/// </item>
/// </list>
/// <para>
/// The payments that already exist carry no operator. The migration backfills
/// every existing row as an unknown operator — a null identifier and the name
/// <c>unknown</c> — and it records in the migration that it did so, so that a
/// backfilled row is never mistaken for an attribution that was actually made.
/// </para>
/// <para>
/// Until Phase 3 adds the columns, both properties are excluded from the
/// Entity Framework Core model, so that this phase makes no schema change and
/// the model snapshot stays in step with the migration.
/// </para>
/// </remarks>
public sealed class Payment
{
    private Payment()
    {
    }

    /// <summary>The identity of the payment.</summary>
    public Guid Id { get; private set; }

    /// <summary>The order the payment settles.</summary>
    public Guid OrderId { get; private set; }

    /// <summary>The legacy composite identifier of the order being settled.</summary>
    public string? LegacyOrderIdentifier { get; private set; }

    /// <summary>The date the payment was received.</summary>
    public DateTimeOffset PaidDate { get; private set; }

    /// <summary>Legacy <c>type</c> — the payment type code.</summary>
    public int Type { get; private set; }

    /// <summary>Legacy <c>gehah</c> — the referring party code.</summary>
    public string? ReferringPartyCode { get; private set; }

    /// <summary>Legacy <c>testsimp</c> — the analyte the payment relates to.</summary>
    public string? TestSimpleName { get; private set; }

    /// <summary>The amount received.</summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>Legacy <c>mowzaf</c> — the treating physician code.</summary>
    public string? TreatingPhysicianCode { get; private set; }

    /// <summary>Legacy <c>editdate</c> — the moment the payment was recorded.</summary>
    public DateTimeOffset? RecordedAt { get; private set; }

    /// <summary>Legacy <c>comment</c>.</summary>
    public string? Comment { get; private set; }

    /// <summary>Legacy <c>paymentnum</c> — the receipt sequence number.</summary>
    public long Number { get; private set; }

    /// <summary>
    /// The identifier of the operator who took the payment.
    /// </summary>
    /// <remarks>
    /// The stable reference of the operator. It is stored beside the readable
    /// name so that a later rename of the operator cannot break the historical
    /// chain of the cash desk, and so that the <c>unknown</c> fallback of the
    /// backfilled rows is never ambiguous.
    /// <para>
    /// The column is added in Phase 3 (P3-04); see the note on the type.
    /// </para>
    /// </remarks>
    public int? OperatorId { get; private set; }

    /// <summary>
    /// The name of the operator who took the payment, as it was at the moment
    /// the payment was taken.
    /// </summary>
    /// <remarks>
    /// The readable snapshot of the operator, so that the payments ledger can
    /// be read without joining the operator table.
    /// <para>
    /// The column is added in Phase 3 (P3-04); see the note on the type.
    /// </para>
    /// </remarks>
    public string? OperatorName { get; private set; }

    /// <summary>Creates a payment.</summary>
    /// <param name="orderId">The order the payment settles.</param>
    /// <param name="paidDate">The moment the money was taken.</param>
    /// <param name="amount">The amount received.</param>
    /// <param name="number">The receipt sequence number.</param>
    /// <param name="type">The legacy payment type code.</param>
    /// <param name="referringPartyCode">The legacy referring party code.</param>
    /// <param name="testSimpleName">The analyte the payment relates to.</param>
    /// <param name="treatingPhysicianCode">The legacy treating physician code.</param>
    /// <param name="legacyOrderIdentifier">The legacy composite order identifier.</param>
    /// <param name="operatorId">The identifier of the operator who took the payment.</param>
    /// <param name="operatorName">The name of the operator who took the payment.</param>
    /// <exception cref="InvalidPaymentException">
    /// The order identity is empty, the amount is missing or the amount is
    /// negative.
    /// </exception>
    public static Payment Create(
        Guid orderId,
        DateTimeOffset paidDate,
        Money amount,
        long number,
        int type = 0,
        string? referringPartyCode = null,
        string? testSimpleName = null,
        string? treatingPhysicianCode = null,
        string? legacyOrderIdentifier = null,
        int? operatorId = null,
        string? operatorName = null)
    {
        if (orderId == Guid.Empty)
        {
            throw new InvalidPaymentException("A payment must settle an order.");
        }

        ArgumentNullException.ThrowIfNull(amount);

        // The value object already refuses a negative amount. The factory
        // refuses it again, so that no payment can be created with a negative
        // amount however the amount was built.
        if (amount.Amount < 0m)
        {
            throw new InvalidPaymentException(
                $"A payment cannot be negative. Received {amount.Amount}.");
        }

        return new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            LegacyOrderIdentifier = legacyOrderIdentifier,
            PaidDate = paidDate,
            Type = type,
            ReferringPartyCode = Normalize(referringPartyCode),
            TestSimpleName = Normalize(testSimpleName),
            Amount = amount,
            TreatingPhysicianCode = Normalize(treatingPhysicianCode),
            RecordedAt = paidDate,
            Number = number,
            OperatorId = operatorId,
            OperatorName = Normalize(operatorName),
        };
    }

    /// <summary>
    /// The name of the operator who last amended the payment.
    /// </summary>
    /// <remarks>
    /// The amendment of a payment is a money-bearing change at the cash
    /// desk, and it is recorded on the receipt itself: the operator who took
    /// the money and the operator who last changed it are both on the row.
    /// </remarks>
    public string? AmendedBy { get; private set; }

    /// <summary>The identifier of the operator who last amended the payment.</summary>
    public int? AmendedByOperatorId { get; private set; }

    /// <summary>The moment the payment was last amended.</summary>
    public DateTimeOffset? AmendedAt { get; private set; }

    /// <summary>Records the receipt comment.</summary>
    public void SetComment(string? comment) =>
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    /// <summary>
    /// Amends the amount of the payment and the comment recorded with it.
    /// </summary>
    /// <param name="amount">The amended amount.</param>
    /// <param name="comment">The amended comment.</param>
    /// <param name="at">When the payment was amended.</param>
    /// <param name="amendedBy">Who amended the payment.</param>
    /// <param name="amendedByOperatorId">The identifier of the operator who amended the payment.</param>
    /// <exception cref="InvalidPaymentException">The amount is negative.</exception>
    /// <remarks>
    /// The receipt number of the payment is never changed by an amendment:
    /// the number is the identity of the receipt on the paper the patient
    /// holds.
    /// </remarks>
    public void Amend(
        Money amount,
        string? comment,
        DateTimeOffset at,
        string amendedBy,
        int? amendedByOperatorId = null)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (amount.Amount < 0m)
        {
            throw new InvalidPaymentException(
                $"A payment cannot be negative. Received {amount.Amount}.");
        }

        Amount = amount;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        AmendedBy = amendedBy.Trim();
        AmendedByOperatorId = amendedByOperatorId;
        AmendedAt = at;
    }

    /// <summary>
    /// Records the operator who took the payment.
    /// </summary>
    /// <remarks>
    /// The identifier is the stable reference and the name is the readable
    /// snapshot of the same operator, exactly as the rest of the laboratory
    /// records an audit identity.
    /// </remarks>
    /// <param name="operatorId">The identifier of the operator.</param>
    /// <param name="operatorName">The name of the operator.</param>
    public void SetOperator(int? operatorId, string? operatorName)
    {
        OperatorId = operatorId;
        OperatorName = Normalize(operatorName);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
