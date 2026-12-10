using RefLab.Application.Abstractions;
using RefLab.Domain.Patients;

namespace RefLab.Application.Features.Reporting;

/// <summary>
/// Finds the previous result the patient already has for an analyte.
/// </summary>
/// <remarks>
/// <para>
/// The longitudinal function of the laboratory depends on one question: has
/// this patient had this analyte measured before, and what was the value?
/// The answer is read from the order rows themselves — the result of an
/// earlier visit of the same patient — and never from a copy kept beside the
/// current one, so that the previous result and the current result can never
/// disagree.
/// </para>
/// <para>
/// The capture of the patient's history and the report that shows the previous
/// result share this resolver, so that the sheet the laboratory records and
/// the row the report prints always name the same result.
/// </para>
/// </remarks>
internal static class PatientHistoryResolver
{
    /// <summary>
    /// Returns the patient's previous result of the same analyte.
    /// </summary>
    /// <param name="db">The store the orders and the results are read from.</param>
    /// <param name="orderTest">The requested test whose previous result is sought.</param>
    /// <returns>
    /// The most recent earlier result of the same analyte for the same
    /// patient, or <see langword="null"/> when the patient has never had the
    /// analyte measured before.
    /// </returns>
    public static OrderTest? FindPreviousResult(IAppDbContext db, OrderTest orderTest)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(orderTest);

        var order = db.Set<PatientOrder>()
            .FirstOrDefault(candidate => candidate.Id == orderTest.OrderId);

        if (order is null)
        {
            return null;
        }

        // The earlier visits of the same patient. The visits are selected by
        // the database and their dates are compared in the application layer:
        // the visits of one patient are few, and the persistence provider of
        // the SQLite test harness cannot translate a comparison on a
        // DateTimeOffset at all.
        // The patient is compared as the value object it is: the identifier
        // of the patient is stored as a plain GUID, and the persistence
        // engine compares the two converted values.
        var visits = db.Set<PatientOrder>()
            .Where(candidate =>
                candidate.PatientId == order.PatientId &&
                candidate.Id != order.Id)
            .ToArray();

        var previousOrderIds = visits
            .Where(candidate => candidate.RequestDate <= order.RequestDate)
            .Select(candidate => candidate.Id)
            .ToArray();

        if (previousOrderIds.Length == 0)
        {
            return null;
        }

        // Only the rows of the same analyte on those visits are brought back,
        // which is a handful of rows rather than the result set of the
        // laboratory.
        var candidates = db.Set<OrderTest>()
            .Where(candidate =>
                previousOrderIds.Contains(candidate.OrderId) &&
                candidate.TestCode == orderTest.TestCode)
            .ToArray();

        return candidates
            .Where(candidate => candidate.Result is not null)
            .OrderByDescending(candidate => candidate.RequestDate)
            .FirstOrDefault();
    }
}
