using System.Text;

namespace RefLab.Infrastructure.Discovery;

/// <summary>
/// The SQL Server Resolution Protocol, the protocol of the SQL Server
/// Browser.
/// </summary>
/// <remarks>
/// <para>
/// The browser of SQL Server listens on the UDP port 1434 and answers a
/// request with the instances of the machine it runs on. The request is a
/// single byte: 0x01 asks for every instance of every machine of the
/// network, 0x03 asks for one named instance. The answer is a byte 0x05, a
/// two-byte length, and a text that names the instances — the machine, the
/// instance, the version and the port of the engine.
/// </para>
/// <para>
/// This is the documented protocol of the product, and it is the primary
/// mechanism of the discovery of the laboratory (decision 21.16): the client
/// asks the network for the instances and the network answers with their
/// names, so that the operator types nothing at all.
/// </para>
/// </remarks>
public static class SqlBrowserProtocol
{
    /// <summary>The request that asks for every instance of the network.</summary>
    public const byte BroadcastAllInstances = 0x01;

    /// <summary>The request that asks for every instance of one machine.</summary>
    public const byte UnicastAllInstances = 0x02;

    /// <summary>The request that asks for one named instance.</summary>
    public const byte UnicastInstance = 0x03;

    /// <summary>The byte that opens an answer of the protocol.</summary>
    public const byte Response = 0x05;

    /// <summary>The UDP port the browser of SQL Server listens on.</summary>
    public const int Port = 1434;

    /// <summary>
    /// The request that asks the network for every instance it holds.
    /// </summary>
    /// <returns>The bytes of the request.</returns>
    public static byte[] BroadcastRequest() => new[] { BroadcastAllInstances };

    /// <summary>
    /// Reads the instances of an answer of the browser.
    /// </summary>
    /// <param name="response">The bytes that were received.</param>
    /// <returns>The instances the answer named.</returns>
    /// <exception cref="FormatException">
    /// The answer is not an answer of the protocol.
    /// </exception>
    /// <remarks>
    /// The text of the answer is read as Latin-1, which maps every byte to
    /// the character of the same value. The names of the instances are
    /// written by the engine in the code page of the server, and the
    /// laboratory's own instance is named in ASCII; reading the bytes
    /// without a code page keeps the reader free of a dependency on the
    /// locale of the workstation.
    /// </remarks>
    public static IReadOnlyList<DiscoveredInstance> ParseResponse(byte[] response)
    {
        if (response is null || response.Length < 3)
        {
            throw new FormatException(
                "The answer of the SQL Server Browser was too short to be read.");
        }

        if (response[0] != Response)
        {
            throw new FormatException(
                "The answer of the SQL Server Browser was not an answer of the protocol.");
        }

        var size = (response[1] << 8) | response[2];

        if (size <= 0 || 3 + size > response.Length)
        {
            // The browser of some versions of the product announces a length
            // that is longer than the answer it sends. The answer is read as
            // far as it goes rather than refused.
            size = response.Length - 3;
        }

        var text = Encoding.Latin1.GetString(response, 3, size);

        return ParseInstances(text);
    }

    /// <summary>
    /// Reads the instances of the text of an answer.
    /// </summary>
    /// <param name="text">The text of the answer.</param>
    /// <returns>The instances the answer named.</returns>
    public static IReadOnlyList<DiscoveredInstance> ParseInstances(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<DiscoveredInstance>();
        }

        var instances = new List<DiscoveredInstance>();

        var tokens = text.Split(';');

        string? server = null;
        string? instance = null;
        string? version = null;
        int? port = null;

        for (var index = 0; index < tokens.Length; index++)
        {
            var token = tokens[index].Trim();

            switch (token)
            {
                case "ServerName":
                    server = ValueAt(tokens, ref index);
                    break;

                case "InstanceName":
                    instance = ValueAt(tokens, ref index);
                    break;

                case "Version":
                    version = ValueAt(tokens, ref index);
                    break;

                case "tcp":
                    port = PortOf(ValueAt(tokens, ref index));
                    break;
            }

            // The blocks of the answer are separated by an empty token.
            if (token.Length == 0 && instance is not null)
            {
                instances.Add(new DiscoveredInstance(server ?? string.Empty, instance, version ?? string.Empty, port));

                server = null;
                instance = null;
                version = null;
                port = null;
            }
        }

        if (instance is not null)
        {
            instances.Add(new DiscoveredInstance(server ?? string.Empty, instance, version ?? string.Empty, port));
        }

        return instances;
    }

    /// <summary>
    /// The value that follows a token.
    /// </summary>
    private static string? ValueAt(string[] tokens, ref int index)
    {
        if (index + 1 >= tokens.Length)
        {
            return null;
        }

        index++;

        return tokens[index].Trim();
    }

    /// <summary>
    /// The port of an answer, when it names one.
    /// </summary>
    private static int? PortOf(string? value) =>
        int.TryParse(value, out var port) ? port : null;
}
