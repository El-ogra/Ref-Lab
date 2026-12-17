using RefLab.Domain.Enums;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;
using RefLab.Domain.ValueObjects;

namespace RefLab.Domain.Patients;

/// <summary>
/// A single test requested on a patient order, together with its result and
/// its whole audit trail.
/// </summary>
/// <remarks>
/// <para>
/// Legacy evidence: <c>patienttest</c> carries 46 columns and is the
/// transactional centre of the legacy system. It holds the requested test, the
/// frozen reference range, up to five result slots, the lifecycle flags
/// <c>resultfinsh</c>, <c>resultreview</c>, <c>resultprint</c>, <c>give</c>,
/// <c>sentout</c> and <c>send</c>, the pricing fields, the operational fields
/// and a complete audit set (<c>edituser</c>/<c>editdate</c>,
/// <c>prevuser</c>/<c>prevdate</c>, <c>printuser</c>/<c>printdate</c>,
/// <c>printnum</c>, <c>taslimuser</c>/<c>taslimdate</c>).
/// </para>
/// <para>
/// Every one of those flags is preserved verbatim. The additional lifecycle
/// state exposed by <see cref="State"/> is a projection, never a replacement.
/// </para>
/// <para>
/// <b>Phase 3 schema note (P3-04) - the operator identifiers are added in
/// Phase 3, not in this phase.</b> The Phase 3 migration adds five nullable
/// <c>int</c> columns to the <c>OrderTests</c> table:
/// <c>CreatedByOperatorId</c>, <c>EditedByOperatorId</c>,
/// <c>PreviousUserOperatorId</c>, <c>PrintedByOperatorId</c> and
/// <c>HandedOverByOperatorId</c>. They carry the stable reference of the
/// operator of the matching audit name, so that a rename of the operator
/// cannot break the historical chain. The order rows that already exist carry
/// no operator identifier; the migration backfills them as unknown - a null
/// identifier - and records that it did so, so that a backfilled row is never
/// mistaken for an attribution that was actually made.
/// </para>
/// <para>
/// Until Phase 3 adds the columns, the five properties are excluded from the
/// Entity Framework Core model, so that this phase makes no schema change.
/// </para>
/// </remarks>
public sealed class OrderTest
{
    private OrderTest()
    {
    }

    /// <summary>The identity of the requested test.</summary>
    public Guid Id { get; private set; }

    /// <summary>The order the test belongs to.</summary>
    public Guid OrderId { get; private set; }

    /// <summary>The requested test code.</summary>
    public int TestCode { get; private set; }

    /// <summary>The simplified analyte name, denormalised for reporting.</summary>
    public string TestSimpleName { get; private set; } = string.Empty;

    /// <summary>The abbreviation, denormalised for reporting.</summary>
    public string? TestAbbreviation { get; private set; }

    /// <summary>The test name, denormalised for reporting.</summary>
    public string? TestName { get; private set; }

    /// <summary>The history name, denormalised for reporting.</summary>
    public string? HistoryName { get; private set; }

    /// <summary>The measurement unit, denormalised for reporting.</summary>
    public string? TestUnit { get; private set; }

    /// <summary>The clinical sub-group the test belongs to.</summary>
    public int SubGroupCode { get; private set; }

    /// <summary>
    /// The parent test code when this test is a member of a test group.
    /// </summary>
    /// <remarks>
    /// Legacy evidence: <c>patienttestgroup</c> mirrors <c>patienttest</c> but
    /// is keyed by two codes — <c>maintestcode</c> and <c>testcode</c>. It is
    /// the only many-to-many structure in the legacy schema.
    /// </remarks>
    public int? MainTestCode { get; private set; }

    /// <summary>The ordering position of the test within the order.</summary>
    public int ArrangementNumber { get; private set; }

    /// <summary>The date the test was requested.</summary>
    public DateTimeOffset RequestDate { get; private set; }

    /// <summary>The entered result.</summary>
    public ResultValue? Result { get; private set; }

    /// <summary>The additional result slots <c>resultt1</c> to <c>resultt4</c>.</summary>
    public IReadOnlyList<string?> AdditionalResults { get; private set; } = Array.Empty<string?>();

    /// <summary>The reference range that was in force when the test was ordered.</summary>
    public ReferenceSnapshot? ReferenceSnapshot { get; private set; }

    /// <summary>Legacy <c>resultfinsh</c> — the result entry is complete.</summary>
    public bool IsResultFinished { get; private set; }

    /// <summary>Legacy <c>resultreview</c> — the result has been confirmed.</summary>
    public bool IsResultReviewed { get; private set; }

    /// <summary>Legacy <c>resultprint</c> — the result has been printed.</summary>
    public bool IsResultPrinted { get; private set; }

    /// <summary>Legacy <c>give</c> — the result has been handed over.</summary>
    public bool IsGiven { get; private set; }

    /// <summary>Legacy <c>sentout</c> — the send-out sample has been settled.</summary>
    public bool IsSentOut { get; private set; }

    /// <summary>Legacy <c>send</c> — the sample has been dispatched.</summary>
    public bool IsSent { get; private set; }

    /// <summary>Legacy <c>printwith</c> — the test is printed with its group.</summary>
    public bool PrintWithGroup { get; private set; }

    /// <summary>Legacy <c>RESULTCASEPRINT</c> — the printed case style.</summary>
    public string? ResultCasePrint { get; private set; }

    /// <summary>
    /// Whether the specimen was taken outside the laboratory.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The reference system carries this as the standard comment of a result:
    /// the printed report shows <c>Comment : Sample taken outside lab.</c>
    /// when the specimen was collected away from the laboratory.
    /// </para>
    /// <para>
    /// The flag is recorded here rather than only as free text, so that the
    /// report can print the laboratory's own wording of it, and so that a
    /// laboratory can tell the two cases apart when it reads its own data.
    /// It is orthogonal to the result state machine: it survives every
    /// transition and gates none of them.
    /// </para>
    /// </remarks>
    public bool SampleTakenOutsideLab { get; private set; }

    /// <summary>The price charged for the test.</summary>
    public Money? Price { get; private set; }

    /// <summary>
    /// The price method the price came from.
    /// </summary>
    /// <remarks>
    /// The price method records whether the test was charged from the price
    /// list of the contracting party or from the catalogue patient price.
    /// It is carried on the order row so that the fallback is visible on the
    /// order, on the invoice and in the stock take, and so that a laboratory
    /// can see at a glance which of its prices were contracted and which were
    /// not.
    /// </remarks>
    public string? PriceMethod { get; private set; }

    /// <summary>Legacy <c>testpriceout</c> — the send-out price.</summary>
    public decimal? OutPrice { get; private set; }

    /// <summary>Legacy <c>testpriceoutmadfo</c> — the send-out price before discount.</summary>
    public decimal? OutPriceBeforeDiscount { get; private set; }

    /// <summary>The external laboratory the sample was referred to.</summary>
    public string? OtherLabName { get; private set; }

    /// <summary>Legacy <c>testtime</c> — the turnaround time in minutes.</summary>
    public int? TestTime { get; private set; }

    /// <summary>Legacy <c>Timeout</c> — the per-test timeout.</summary>
    public string? Timeout { get; private set; }

    /// <summary>Legacy <c>Taketime</c> — the time actually taken.</summary>
    public int? TakeTime { get; private set; }

    /// <summary>Legacy <c>commentx</c> — the free-text result comment.</summary>
    public string? Comment { get; private set; }

    /// <summary>Legacy <c>loggroup</c> — the login group the test is filed under.</summary>
    public string? LogGroup { get; private set; }

    /// <summary>The operator who created the order row.</summary>
    public string? CreatedBy { get; private set; }

    /// <summary>
    /// The identifier of the operator who created the order row.
    /// </summary>
    /// <remarks>
    /// The stable reference of the operator who created the row, stored
    /// beside the readable name so that a rename cannot break the historical
    /// chain. The column is added in Phase 3 (P3-04); the property is
    /// excluded from the Entity Framework Core model until then.
    /// </remarks>
    public int? CreatedByOperatorId { get; private set; }

    /// <summary>The moment the order row was created.</summary>
    public DateTimeOffset? CreatedAt { get; private set; }

    /// <summary>The operator who last amended the order row.</summary>
    public string? EditedBy { get; private set; }

    /// <summary>
    /// The identifier of the operator who last amended the order row.
    /// </summary>
    /// <remarks>
    /// The stable reference of the amending operator. The column is added in
    /// Phase 3 (P3-04); the property is excluded from the Entity Framework
    /// Core model until then.
    /// </remarks>
    public int? EditedByOperatorId { get; private set; }

    /// <summary>The moment the order row was last amended.</summary>
    public DateTimeOffset? EditedAt { get; private set; }

    /// <summary>Legacy <c>prevuser</c> — the operator before the last amendment.</summary>
    public string? PreviousUser { get; private set; }

    /// <summary>
    /// The identifier of the operator before the last amendment.
    /// </summary>
    /// <remarks>
    /// The stable reference of the previous operator. The column is added in
    /// Phase 3 (P3-04); the property is excluded from the Entity Framework
    /// Core model until then.
    /// </remarks>
    public int? PreviousUserOperatorId { get; private set; }

    /// <summary>Legacy <c>prevdate</c> — the moment before the last amendment.</summary>
    public DateTimeOffset? PreviousAt { get; private set; }

    /// <summary>Legacy <c>printuser</c> — the operator who printed the result.</summary>
    public string? PrintedBy { get; private set; }

    /// <summary>
    /// The identifier of the operator who printed the result.
    /// </summary>
    /// <remarks>
    /// The stable reference of the printing operator. The column is added in
    /// Phase 3 (P3-04); the property is excluded from the Entity Framework
    /// Core model until then.
    /// </remarks>
    public int? PrintedByOperatorId { get; private set; }

    /// <summary>Legacy <c>printdate</c> — the moment the result was printed.</summary>
    public DateTimeOffset? PrintedAt { get; private set; }

    /// <summary>Legacy <c>printnum</c> — the report sequence number.</summary>
    public long? PrintNumber { get; private set; }

    /// <summary>Legacy <c>taslimuser</c> — the operator who handed the result over.</summary>
    public string? HandedOverBy { get; private set; }

    /// <summary>
    /// The identifier of the operator who handed the result over.
    /// </summary>
    /// <remarks>
    /// The stable reference of the handing-over operator. The column is added
    /// in Phase 3 (P3-04); the property is excluded from the Entity Framework
    /// Core model until then.
    /// </remarks>
    public int? HandedOverByOperatorId { get; private set; }

    /// <summary>Legacy <c>taslimdate</c> — the moment the result was handed over.</summary>
    public DateTimeOffset? HandedOverAt { get; private set; }

    /// <summary>
    /// The lifecycle state of the result, derived from the legacy flags.
    /// </summary>
    public ResultState State
    {
        get
        {
            if (IsGiven)
            {
                return ResultState.Delivered;
            }

            if (IsResultPrinted)
            {
                return ResultState.Printed;
            }

            if (IsResultReviewed)
            {
                return ResultState.Reviewed;
            }

            return IsResultFinished ? ResultState.Entered : ResultState.NotEntered;
        }
    }

    /// <summary>
    /// The clinical classification of the entered result, or
    /// <see langword="null"/> when no classification is possible.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A numeric result is classified against the reference interval that was
    /// frozen onto the order row. A textual result is classified against the
    /// outcome vocabulary the laboratory configured for its test, and the
    /// interpretation is frozen onto the row when the result is entered, so that
    /// a later change to the vocabulary never rewrites a reported result.
    /// </para>
    /// <para>
    /// A textual result that the laboratory never configured a wording for is
    /// unclassified. It is not normal and it is not abnormal: the product does
    /// not decide what a word means.
    /// </para>
    /// </remarks>
    public ResultClassification? Classification =>
        Result is not null && !Result.IsNumeric
            ? QualitativeClassification ?? ResultClassification.Unclassified
            : ResultClassificationPolicy.Classify(Result, ReferenceSnapshot);

    /// <summary>
    /// The interpretation the laboratory assigned to a textual result.
    /// </summary>
    public ResultClassification? QualitativeClassification { get; private set; }

    /// <summary>The send-out settlement state.</summary>
    public SendOutState SendOutState => IsSentOut
        ? SendOutState.Settled
        : IsSent
            ? SendOutState.Dispatched
            : SendOutState.Pending;

    /// <summary>Creates a requested test.</summary>
    /// <exception cref="InvalidPatientOrderException">
    /// The test code is not positive or the order identity is empty.
    /// </exception>
    public static OrderTest Create(
        Guid orderId,
        int testCode,
        string testSimpleName,
        int subGroupCode,
        DateTimeOffset requestDate,
        string createdBy,
        int arrangementNumber = 0,
        int? mainTestCode = null,
        int? createdByOperatorId = null)
    {
        if (orderId == Guid.Empty)
        {
            throw new InvalidPatientOrderException("A requested test must belong to an order.");
        }

        if (testCode <= 0)
        {
            throw new InvalidPatientOrderException("A requested test must carry a positive test code.");
        }

        if (string.IsNullOrWhiteSpace(testSimpleName))
        {
            throw new InvalidPatientOrderException("A requested test must carry the analyte name.");
        }

        if (string.IsNullOrWhiteSpace(createdBy))
        {
            throw new InvalidPatientOrderException("A requested test must record the operator who created it.");
        }

        return new OrderTest
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            TestCode = testCode,
            TestSimpleName = testSimpleName.Trim(),
            SubGroupCode = subGroupCode,
            MainTestCode = mainTestCode,
            ArrangementNumber = arrangementNumber,
            RequestDate = requestDate,
            CreatedBy = createdBy.Trim(),
            CreatedByOperatorId = createdByOperatorId,
            CreatedAt = requestDate,
            AdditionalResults = new string?[4],
        };
    }

    /// <summary>
    /// Enters the result value and marks the entry as complete.
    /// </summary>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been confirmed as reviewed.
    /// </exception>
    public void EnterResult(ResultValue result, DateTimeOffset at, string editedBy) =>
        EnterResult(result, at, editedBy, null, null);

    /// <summary>
    /// Enters the result value, with the interpretation of a textual result.
    /// </summary>
    /// <param name="result">The entered value.</param>
    /// <param name="at">When the value was entered.</param>
    /// <param name="editedBy">Who entered it.</param>
    /// <param name="qualitativeClassification">
    /// The interpretation the laboratory assigned to a textual result, when the
    /// result is textual.
    /// </param>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been confirmed as reviewed.
    /// </exception>
    public void EnterResult(
        ResultValue result,
        DateTimeOffset at,
        string editedBy,
        ResultClassification? qualitativeClassification,
        int? editedByOperatorId = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (IsResultReviewed)
        {
            throw new InvalidPatientOrderException(
                "A result that has been confirmed as reviewed cannot be amended.");
        }

        Result = result;
        QualitativeClassification = qualitativeClassification;
        IsResultFinished = true;
        RecordAmendment(editedBy, at, editedByOperatorId);
    }

    /// <summary>
    /// Writes one of the additional result slots.
    /// </summary>
    /// <param name="slotIndex">The slot to write, between 0 and 3.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="at">When the value was written.</param>
    /// <param name="editedBy">Who wrote it.</param>
    /// <param name="editedByOperatorId">The identifier of the operator who wrote it.</param>
    /// <exception cref="InvalidPatientOrderException">
    /// The slot is outside the range, or the result has already been released.
    /// </exception>
    public void SetAdditionalResult(
        int slotIndex,
        string? value,
        DateTimeOffset at,
        string editedBy,
        int? editedByOperatorId = null)
    {
        if (slotIndex is < 0 or > 3)
        {
            throw new InvalidPatientOrderException(
                "An additional result slot must be between 0 and 3.");
        }

        RequireNotReleased();

        var slots = AdditionalResults.ToArray();
        slots[slotIndex] = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        AdditionalResults = slots;

        RecordAmendment(editedBy, at, editedByOperatorId);
    }

    /// <summary>Attaches the frozen reference range to the order row.</summary>
    /// <param name="snapshot">The reference range that was captured.</param>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been released.
    /// </exception>
    /// <remarks>
    /// The snapshot is frozen onto the row when the test is ordered, and it is
    /// the range the printed report is classified against. A result that has
    /// already been reviewed, printed or handed over may no longer be
    /// reclassified against another range in place: the sanctioned refresh
    /// path of Phase 2 (P2-08) must go through this mutator, so that it
    /// satisfies this guard rather than bypassing it.
    /// </remarks>
    public void AttachReferenceSnapshot(ReferenceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        RequireNotReleased();

        ReferenceSnapshot = snapshot;
    }

    /// <summary>
    /// Attaches a freshly resolved reference range to the row through the
    /// sanctioned refresh path.
    /// </summary>
    /// <param name="snapshot">The range that was resolved for the patient.</param>
    /// <param name="at">When the refresh was performed.</param>
    /// <param name="refreshedBy">Who performed the refresh.</param>
    /// <param name="overrideReleasedResult">
    /// Whether the operator explicitly accepts the reclassification of a
    /// result that has already been released.
    /// </param>
    /// <remarks>
    /// <para>
    /// The refresh <b>satisfies the release guard rather than stepping around
    /// it</b>: a result that has been reviewed, printed or handed over keeps
    /// the range it was reported against, and the guard refuses the refresh.
    /// Only an explicit override, given by the operator and recorded in the
    /// audit trail of the row, sets the refusal aside.
    /// </para>
    /// <para>
    /// The guard itself is unchanged and still guards every other mutator of
    /// the row. The refresh is not a way around it; it is the one path on
    /// which the laboratory may, deliberately and on the record, move a
    /// released result onto the range that applies now.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been released and no override was given.
    /// </exception>
    public void AttachRefreshedReferenceSnapshot(
        ReferenceSnapshot snapshot,
        DateTimeOffset at,
        string refreshedBy,
        bool overrideReleasedResult)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (!overrideReleasedResult)
        {
            RequireNotReleased();
        }

        ReferenceSnapshot = snapshot;

        RecordAmendment(refreshedBy, at);
    }

    /// <summary>
    /// Confirms the result as reviewed.
    /// </summary>
    /// <exception cref="InvalidPatientOrderException">No result has been entered yet.</exception>
    public void ConfirmReviewed(DateTimeOffset at, string reviewedBy, int? reviewedByOperatorId = null)
    {
        if (!IsResultFinished || Result is null)
        {
            throw new InvalidPatientOrderException("A result must be entered before it can be reviewed.");
        }

        IsResultReviewed = true;
        RecordAmendment(reviewedBy, at, reviewedByOperatorId);
    }

    /// <summary>
    /// Records that the result has been printed.
    /// </summary>
    /// <exception cref="ResultNotReviewedException">
    /// The result has not been confirmed as reviewed.
    /// </exception>
    public void MarkPrinted(
        string printedBy,
        DateTimeOffset at,
        long printNumber,
        int? printedByOperatorId = null)
    {
        RequireReviewed();

        IsResultPrinted = true;
        PrintedBy = printedBy.Trim();
        PrintedByOperatorId = printedByOperatorId;
        PrintedAt = at;
        PrintNumber = printNumber;
    }

    /// <summary>
    /// Records that the result has been handed over.
    /// </summary>
    /// <exception cref="ResultNotReviewedException">
    /// The result has not been confirmed as reviewed.
    /// </exception>
    public void MarkGiven(string handedOverBy, DateTimeOffset at, int? handedOverByOperatorId = null)
    {
        RequireReviewed();

        IsGiven = true;
        HandedOverBy = handedOverBy.Trim();
        HandedOverByOperatorId = handedOverByOperatorId;
        HandedOverAt = at;
    }

    /// <summary>Records that the sample has been dispatched to the external laboratory.</summary>
    public void MarkSent()
    {
        IsSent = true;
    }

    /// <summary>Records that the send-out sample has been settled.</summary>
    public void MarkSentOut()
    {
        IsSentOut = true;
    }

    /// <summary>
    /// Sets the send-out destination and the send-out prices.
    /// </summary>
    /// <param name="otherLabName">The external laboratory the sample was referred to.</param>
    /// <param name="outPrice">The cost price of the send-out.</param>
    /// <param name="outPriceBeforeDiscount">The cost price before the discount.</param>
    /// <param name="at">When the prices were set.</param>
    /// <param name="editedBy">Who set the prices.</param>
    /// <param name="editedByOperatorId">The identifier of the operator who set the prices.</param>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been released.
    /// </exception>
    /// <remarks>
    /// The send-out prices are money-bearing, so the change records an
    /// amendment on the row in the same way that the price of the test does.
    /// </remarks>
    public void ConfigureSendOut(
        string? otherLabName,
        decimal? outPrice,
        decimal? outPriceBeforeDiscount,
        DateTimeOffset at,
        string editedBy,
        int? editedByOperatorId = null)
    {
        RequireNotReleased();

        OtherLabName = string.IsNullOrWhiteSpace(otherLabName) ? null : otherLabName.Trim();
        OutPrice = outPrice;
        OutPriceBeforeDiscount = outPriceBeforeDiscount;

        RecordAmendment(editedBy, at, editedByOperatorId);
    }

    /// <summary>
    /// Sets the price charged for the test.
    /// </summary>
    /// <param name="price">The price charged.</param>
    /// <param name="at">When the price was set.</param>
    /// <param name="editedBy">Who set the price.</param>
    /// <param name="editedByOperatorId">
    /// The identifier of the operator who set the price.
    /// </param>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been released.
    /// </exception>
    /// <remarks>
    /// A price change is a money-bearing change, and it therefore records an
    /// amendment on the row: who changed the price and when. The row's own
    /// amendment trail is the laboratory's record of what was done to the
    /// order.
    /// </remarks>
    public void SetPrice(
        Money price,
        DateTimeOffset at,
        string editedBy,
        int? editedByOperatorId = null,
        string? priceMethod = null)
    {
        ArgumentNullException.ThrowIfNull(price);

        RequireNotReleased();

        Price = price;

        if (priceMethod is not null)
        {
            PriceMethod = priceMethod.Trim();
        }

        RecordAmendment(editedBy, at, editedByOperatorId);
    }

    /// <summary>Sets the free-text result comment.</summary>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been released.
    /// </exception>
    public void SetComment(string? comment, DateTimeOffset at, string editedBy, int? editedByOperatorId = null)
    {
        RequireNotReleased();

        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        RecordAmendment(editedBy, at, editedByOperatorId);
    }

    /// <summary>
    /// Records whether the specimen was taken outside the laboratory.
    /// </summary>
    public void SetSampleTakenOutsideLab(
        bool takenOutsideLab,
        DateTimeOffset at,
        string editedBy,
        int? editedByOperatorId = null)
    {
        RequireNotReleased();

        SampleTakenOutsideLab = takenOutsideLab;
        RecordAmendment(editedBy, at, editedByOperatorId);
    }

    /// <summary>Sets the denormalised reporting snapshots.</summary>
    public void SetReportingSnapshots(
        string? testName = null,
        string? testAbbreviation = null,
        string? historyName = null,
        string? testUnit = null,
        string? logGroup = null)
    {
        RequireNotReleased();

        TestName = Normalize(testName);
        TestAbbreviation = Normalize(testAbbreviation);
        HistoryName = Normalize(historyName);
        TestUnit = Normalize(testUnit);
        LogGroup = Normalize(logGroup);
    }

    /// <summary>Sets the operational timing fields.</summary>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been released.
    /// </exception>
    public void SetTiming(int? testTime, string? timeout, int? takeTime)
    {
        RequireNotReleased();

        TestTime = testTime;
        Timeout = Normalize(timeout);
        TakeTime = takeTime;
    }

    /// <summary>
    /// Throws when the result is not eligible for release.
    /// </summary>
    /// <exception cref="ResultNotReviewedException">The result is not reviewed.</exception>
    public void RequireReviewed()
    {
        if (!IsResultReviewed)
        {
            throw new ResultNotReviewedException(TestCode);
        }
    }

    /// <summary>
    /// Throws when the result has already been released.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A result that has been reviewed, printed or handed over has been
    /// reported to the patient. The read side of the lifecycle was protected
    /// by <see cref="RequireReviewed"/>; this guard protects the write side,
    /// so that a released result may no longer have its value, its unit, its
    /// price, its state or its reference snapshot changed in place.
    /// </para>
    /// <para>
    /// Every mutator of the row calls this guard, so that the rule cannot be
    /// forgotten on one of them. The sanctioned amendment path of Phase 2
    /// (P2-08) must satisfy this guard rather than bypass it.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidPatientOrderException">
    /// The result has already been reviewed, printed or handed over.
    /// </exception>
    public void RequireNotReleased()
    {
        if (IsResultReviewed || IsResultPrinted || IsGiven)
        {
            throw new InvalidPatientOrderException(
                $"Test {TestCode} has already been released and cannot be amended.");
        }
    }

    private void RecordAmendment(string editedBy, DateTimeOffset at, int? editedByOperatorId = null)
    {
        PreviousUser = EditedBy;
        PreviousUserOperatorId = EditedByOperatorId;
        PreviousAt = EditedAt;
        EditedBy = editedBy.Trim();
        EditedByOperatorId = editedByOperatorId;
        EditedAt = at;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
