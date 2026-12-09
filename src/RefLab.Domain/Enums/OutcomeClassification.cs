namespace RefLab.Domain.Enums;

/// <summary>
/// The clinical interpretation a laboratory assigns to one outcome of a
/// qualitative test.
/// </summary>
/// <remarks>
/// <para>
/// The vocabulary of a qualitative test and the interpretation of each of its
/// terms belong to the laboratory that runs the test. A positive hepatitis
/// marker and a positive pregnancy test are both written as the same word, and
/// they are not the same thing clinically. The product therefore never decides
/// what a word means: the laboratory does.
/// </para>
/// </remarks>
public enum OutcomeClassification
{
    /// <summary>The laboratory has not said what the outcome means.</summary>
    Unclassified = 0,

    /// <summary>The outcome is an expected result for the test.</summary>
    Normal = 1,

    /// <summary>The outcome is an unexpected result for the test.</summary>
    Abnormal = 2,

    /// <summary>The outcome is critical and has to be acted upon.</summary>
    Critical = 3,

    /// <summary>The run did not perform, whatever the wording of the outcome is.</summary>
    Invalid = 4,

    /// <summary>The outcome has to be looked at before it is released.</summary>
    NeedsReview = 5,
}
