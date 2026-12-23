using System.Globalization;

namespace RefLab.Application.Abstractions;

/// <summary>
/// The culture the laboratory operates in.
/// </summary>
/// <remarks>
/// <para>
/// The dates, the numbers and the amounts of a document are written in the
/// form the laboratory operates them in. The provider carries that form, and
/// it is an abstraction rather than a constant so that the presentation layer
/// can hand the culture of the language the operator has chosen to the
/// documents it prints.
/// </para>
/// <para>
/// A laboratory that does not choose a culture prints in the invariant form,
/// which is the form the documents of the product have carried since the
/// first release and is therefore the default of the Application layer.
/// </para>
/// </remarks>
public interface ICultureProvider
{
    /// <summary>The culture the laboratory operates in.</summary>
    CultureInfo Current { get; }
}
