using Microsoft.Extensions.Logging;

namespace RefLab.Infrastructure.Logging;

/// <summary>
/// What the laboratory's log is not allowed to carry.
/// </summary>
/// <remarks>
/// <para>
/// An Entity Framework record carries the values of the records it wrote:
/// the parameters of the command, the values of the row, and the text of
/// the exception that ended the command. A laboratory log that carried
/// those would be a second copy of the laboratory's patient data, and the
/// durable file of the workstation is deliberately not one.
/// </para>
/// <para>
/// The rule therefore lives here, in one place, and every sink of the
/// workstation obeys it: the support log file withholds the text of the
/// record, and the console and the debug output carry no Entity Framework
/// record at all.
/// </para>
/// </remarks>
public static class LogPrivacy
{
    /// <summary>
    /// The category the Entity Framework writes its records under.
    /// </summary>
    public const string EntityFrameworkCategory = "Microsoft.EntityFrameworkCore";

    /// <summary>
    /// Whether a category writes records that may carry the data of the
    /// laboratory.
    /// </summary>
    /// <param name="category">The category of the record.</param>
    /// <returns>
    /// <see langword="true"/> when the category is one that carries record
    /// values; <see langword="false"/> otherwise.
    /// </returns>
    public static bool IsSensitiveCategory(string? category) =>
        !string.IsNullOrWhiteSpace(category) &&
        category.StartsWith(EntityFrameworkCategory, StringComparison.Ordinal);

    /// <summary>
    /// The text a sensitive record is replaced with.
    /// </summary>
    /// <param name="category">The category of the record.</param>
    /// <param name="eventId">The identifier of the event.</param>
    /// <returns>
    /// A line that names the event and carries no value of the record.
    /// </returns>
    public static string Withhold(string category, EventId eventId) =>
        $"Entity Framework event {eventId.Id} {eventId.Name}; details withheld";
}
