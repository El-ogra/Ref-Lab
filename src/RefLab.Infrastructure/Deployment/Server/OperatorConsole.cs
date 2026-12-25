namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The console the installer speaks to the operator through.
/// </summary>
/// <remarks>
/// The seam carries the two things the role needs from the operator: a line
/// of progress, and a secret that must not be echoed. It is here so that the
/// role can be exercised on a build agent that has no console.
/// </remarks>
public interface IOperatorConsole
{
    /// <summary>
    /// Writes a line for the operator.
    /// </summary>
    /// <param name="message">The line.</param>
    void Write(string message);

    /// <summary>
    /// Reads a secret from the operator, without echoing it.
    /// </summary>
    /// <param name="prompt">The prompt shown to the operator.</param>
    /// <returns>The secret.</returns>
    string ReadSecret(string prompt);
}

/// <summary>
/// The console of the installer.
/// </summary>
public sealed class OperatorConsole : IOperatorConsole
{
    /// <inheritdoc />
    public void Write(string message) => Console.WriteLine(message);

    /// <inheritdoc />
    public string ReadSecret(string prompt)
    {
        Console.Write(prompt);

        var builder = new System.Text.StringBuilder();

        while (true)
        {
            var key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (builder.Length > 0)
                {
                    builder.Remove(builder.Length - 1, 1);
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                builder.Append(key.KeyChar);
                Console.Write('*');
            }
        }

        Console.WriteLine();

        return builder.ToString();
    }
}
