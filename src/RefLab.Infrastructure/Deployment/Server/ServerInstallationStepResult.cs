namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>What a step of the server role did.</summary>
public enum ServerInstallationOutcome
{
    /// <summary>The step carried out its work.</summary>
    Completed,

    /// <summary>
    /// The step found the work already done, and changed nothing.
    /// </summary>
    /// <remarks>
    /// This is the outcome that makes the role re-runnable: a repeated run
    /// reports every step as already satisfied and loses nothing.
    /// </remarks>
    AlreadySatisfied,

    /// <summary>The step could not be carried out.</summary>
    Failed,

    /// <summary>The step was not applicable.</summary>
    Skipped,
}

/// <summary>
/// The outcome of one step of the server role.
/// </summary>
/// <param name="Step">The key of the step.</param>
/// <param name="Title">What the step was.</param>
/// <param name="Outcome">What the step did.</param>
/// <param name="Detail">
/// What the step did, in plain words. It never carries a credential.
/// </param>
public sealed record ServerInstallationStepResult(
    string Step,
    string Title,
    ServerInstallationOutcome Outcome,
    string Detail);
