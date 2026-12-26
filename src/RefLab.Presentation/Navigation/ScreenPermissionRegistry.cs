using RefLab.Domain.Identity;

namespace RefLab.Presentation.Navigation;

/// <summary>
/// The permissions each screen of the laboratory requires.
/// </summary>
/// <remarks>
/// <para>
/// The Application layer refuses every operation an operator is not entitled
/// to, and it has always done so. What it could not do is stop the screen
/// from being opened: until this table existed, every screen was visible and
/// navigable to every signed-in operator, the refusal arrived after the click
/// as a generic error, and the screen itself disclosed which patient data the
/// laboratory holds. This table is the screen-level half of the same rule.
/// </para>
/// <para>
/// <b>The table is derived from the code, not invented.</b> Every entry below
/// is the set of permissions of the permission-bearing requests the screen's
/// own view model sends. The contract test
/// <c>ScreenPermissionContractTests</c> re-derives the same sets from the
/// source of the repository and fails when the table and the code disagree,
/// so the table cannot drift away from the requests it describes.
/// </para>
/// <para>
/// <b>The rule is "at least one".</b> An operator who holds one of the
/// permissions of a screen may open it, because the screen is the working
/// surface of that permission. The Application layer still refuses each
/// individual operation the operator is not entitled to, so nothing is opened
/// to anybody by this table that the request layer would not allow anyway.
/// </para>
/// <para>
/// <b>A screen whose own requests carry no permission is never gated.</b> The
/// test catalogue, the audit trail, the about screen and the sign-in screen
/// send no permission-bearing request, so there is nothing to refuse and the
/// screens stay open to every signed-in operator. The general patient search
/// is one of them: it carries no permission and therefore never appears in
/// this table, which is the deliberate exception recorded in the Phase 1
/// completion record. The follow-up register — the case list of the reception
/// desk — does carry <see cref="Permission.SearchPatients"/>, and the
/// reception desk is gated by it.
/// </para>
/// <para>
/// <b>The audit screen is a deliberate exception of the same kind, and it
/// is a deliberate one.</b> The screen carries the attendance of the
/// operators, which every operator records for themselves at the beginning
/// and at the end of a shift, and gating the screen would take that away
/// from the bench. The two records the screen discloses about the whole
/// laboratory — the print audit of every document the laboratory has issued
/// and the attendance register of every operator — are refused in the
/// handler that serves them, by the permission that governs them, so that
/// the data is never disclosed to an operator who may not see it. The
/// refusal of the screen-level gate would not have protected anything that
/// the refusal of the request does not already protect, and it would have
/// removed a function the laboratory uses every day.
/// </para>
/// </remarks>
public static class ScreenPermissionRegistry
{
    private static readonly IReadOnlyDictionary<string, Permission[]> Required =
        new Dictionary<string, Permission[]>(StringComparer.Ordinal)
        {
            // The patient work screen: the bench. Registering and searching
            // for a patient, ordering the tests, entering and reviewing the
            // results, printing the report and handing the case over.
            [ScreenKeys.PatientWork] = new[]
            {
                Permission.RegisterPatient,
                Permission.EditPatient,
                Permission.SearchPatients,
                Permission.OrderTests,
                Permission.EnterResults,
                Permission.ReviewResults,
                Permission.PrintReports,
                Permission.HandOverResults,
                Permission.ManageAccounting,
            },

            // The catalogue administration workspace: the test catalogue, the
            // reference ranges and the clinical knowledge of the laboratory.
            [ScreenKeys.CatalogueAdministration] = new[]
            {
                Permission.ManageTestCatalogue,
                Permission.ManageReferenceRanges,
                Permission.ManageSettings,
            },

            // The send-out queue: the samples the laboratory sends out and
            // settles.
            [ScreenKeys.SendOut] = new[] { Permission.ManageAccounting },

            // The microbiology and farm-results screen.
            [ScreenKeys.Microbiology] = new[]
            {
                Permission.EnterResults,
                Permission.ManageTestCatalogue,
            },

            // The accounting and cash desk: the payments, the stock take and
            // the invoice of the patient.
            [ScreenKeys.Accounting] = new[]
            {
                Permission.ManageAccounting,
                Permission.HandOverResults,
                Permission.PrintReports,
            },

            // The parties and pricing screen.
            [ScreenKeys.PartiesPricing] = new[] { Permission.ManagePricing },

            // The report setup screen: the printers and the layout of the
            // report.
            [ScreenKeys.ReportSetup] = new[] { Permission.ManageSettings },

            // The laboratory settings screen.
            [ScreenKeys.LaboratorySettings] = new[] { Permission.ManageSettings },

            // The operator administration screen.
            [ScreenKeys.OperatorAdministration] = new[] { Permission.ManageOperators },

            // The statistics and performance screen.
            [ScreenKeys.Statistics] = new[] { Permission.ViewStatistics },

            // The reception desk: the follow-up register of the cases of the
            // period. The general patient search is not part of this screen
            // and carries no permission, so it is not part of this table.
            [ScreenKeys.Reception] = new[] { Permission.SearchPatients },
        };

    /// <summary>
    /// The permissions the screen requires.
    /// </summary>
    /// <param name="screenKey">The key of the screen.</param>
    /// <returns>
    /// The permissions of the requests the screen's own view model sends. The
    /// list is empty for a screen whose own requests carry no permission, and
    /// for a screen that is not registered.
    /// </returns>
    public static IReadOnlyList<Permission> RequiredBy(string screenKey)
    {
        if (string.IsNullOrWhiteSpace(screenKey))
        {
            return Array.Empty<Permission>();
        }

        return Required.TryGetValue(screenKey, out var permissions)
            ? permissions
            : Array.Empty<Permission>();
    }

    /// <summary>
    /// Whether the screen is gated at all.
    /// </summary>
    /// <param name="screenKey">The key of the screen.</param>
    /// <returns>
    /// <see langword="true"/> when the screen requires at least one
    /// permission; <see langword="false"/> when its own requests carry none,
    /// and when the screen is not registered.
    /// </returns>
    public static bool IsGated(string screenKey) => RequiredBy(screenKey).Count > 0;
}
