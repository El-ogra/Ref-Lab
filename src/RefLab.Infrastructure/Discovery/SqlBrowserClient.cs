using System.Net;
using System.Net.Sockets;

namespace RefLab.Infrastructure.Discovery;

/// <summary>
/// Asks the laboratory network for the instances of SQL Server it holds, over
/// the socket of the browser.
/// </summary>
/// <remarks>
/// <para>
/// The client sends the broadcast request of the protocol to every address
/// of the local segment and then listens for the answers until the timeout
/// expires. Every machine of the laboratory that runs a browser answers
/// with the instances it holds, and the answers are read and merged.
/// </para>
/// <para>
/// The socket is opened with the broadcast option, because the client does
/// not know the address of the laboratory server — that is the whole point
/// of the mechanism.
/// </para>
/// </remarks>
public sealed class SqlBrowserClient : ISqlBrowserClient
{
    /// <summary>The size of the buffer an answer is read into.</summary>
    private const int BufferSize = 4096;

    /// <inheritdoc />
    public IReadOnlyList<DiscoveredInstance> Discover(
        IReadOnlyList<string> addresses,
        int port,
        TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(addresses);

        if (addresses.Count == 0)
        {
            return Array.Empty<DiscoveredInstance>();
        }

        var found = new List<DiscoveredInstance>();

        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

        socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);

        socket.Bind(new IPEndPoint(IPAddress.Any, 0));

        var request = SqlBrowserProtocol.BroadcastRequest();

        foreach (var address in addresses)
        {
            if (!IPAddress.TryParse(address, out var target))
            {
                continue;
            }

            try
            {
                socket.SendTo(request, new IPEndPoint(target, port));
            }
            catch (SocketException exception)
            {
                // One unreachable address does not stop the discovery: the
                // network of the laboratory may carry more than one segment.
                throw new InvalidOperationException(
                    "The discovery could not reach the address " + address + ": " + exception.Message,
                    exception);
            }
        }

        var deadline = DateTime.UtcNow + timeout;

        var buffer = new byte[BufferSize];

        while (DateTime.UtcNow < deadline)
        {
            var remaining = deadline - DateTime.UtcNow;

            if (remaining <= TimeSpan.Zero)
            {
                break;
            }

            socket.ReceiveTimeout = (int)Math.Max(1, remaining.TotalMilliseconds);

            EndPoint from = new IPEndPoint(IPAddress.Any, port);

            int received;

            try
            {
                received = socket.ReceiveFrom(buffer, ref from);
            }
            catch (SocketException exception) when (exception.SocketErrorCode == SocketError.TimedOut)
            {
                break;
            }
            catch (SocketException exception)
            {
                throw new InvalidOperationException(
                    "The discovery could not read the answer of the network: " + exception.Message,
                    exception);
            }

            var answer = new byte[received];

            Array.Copy(buffer, answer, received);

            try
            {
                found.AddRange(SqlBrowserProtocol.ParseResponse(answer));
            }
            catch (FormatException)
            {
                // An answer that is not an answer of the protocol is ignored:
                // something else on the network answered on the port.
            }
        }

        return found
            .GroupBy(instance => instance.Describe(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
    }
}
