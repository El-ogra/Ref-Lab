using System.Net;
using System.Net.Sockets;
using System.Text;
using RefLab.Infrastructure.Discovery;

namespace RefLab.Infrastructure.Tests.Discovery;

/// <summary>
/// The client of the SQL Server Browser, exercised against a local responder.
/// </summary>
/// <remarks>
/// The socket of the discovery is the one part of the mechanism that a
/// build agent can exercise: a responder is opened on the loopback
/// interface, the client asks it, and the answer is read. The check proves
/// that the request is the one of the protocol and that the answer is read
/// into the instance it names.
/// </remarks>
public sealed class SqlBrowserClientTests
{
    [Fact]
    public async Task The_client_reads_the_instances_that_answer()
    {
        using var responder = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));

        var port = ((IPEndPoint)responder.Client.LocalEndPoint!).Port;

        byte[] received = Array.Empty<byte>();

        var answering = Task.Run(() =>
        {
            var remote = new IPEndPoint(IPAddress.Any, port);

            received = responder.Receive(ref remote);

            var answer = Answer(
                "ServerName;LABSERVER;InstanceName;REFLAB;IsClustered;No;Version;16.0.1000;tcp;1433;;",
                port);

            responder.Send(answer, answer.Length, remote);
        });

        var found = new SqlBrowserClient().Discover(
            new[] { "127.0.0.1" },
            port,
            TimeSpan.FromSeconds(5));

        await answering;

        var instance = Assert.Single(found);

        Assert.Equal("LABSERVER", instance.ServerName);
        Assert.Equal("REFLAB", instance.InstanceName);

        // The request that reached the responder is the one of the
        // protocol: a single byte that asks for every instance.
        Assert.Equal(new byte[] { SqlBrowserProtocol.BroadcastAllInstances }, received);
    }

    /// <summary>
    /// Builds an answer of the browser.
    /// </summary>
    private static byte[] Answer(string text, int port)
    {
        var payload = Encoding.Latin1.GetBytes(text);

        var answer = new byte[payload.Length + 3];

        answer[0] = SqlBrowserProtocol.Response;
        answer[1] = (byte)((payload.Length >> 8) & 0xFF);
        answer[2] = (byte)(payload.Length & 0xFF);

        Array.Copy(payload, 0, answer, 3, payload.Length);

        return answer;
    }
}
