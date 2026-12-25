using System.Text;
using RefLab.Infrastructure.Discovery;

namespace RefLab.Infrastructure.Tests.Discovery;

/// <summary>
/// The protocol of the SQL Server Browser, which is the primary mechanism of
/// the discovery of the laboratory (decision 21.16).
/// </summary>
public sealed class SqlBrowserProtocolTests
{
    [Fact]
    public void The_request_asks_the_network_for_every_instance()
    {
        var request = SqlBrowserProtocol.BroadcastRequest();

        Assert.Equal(new byte[] { SqlBrowserProtocol.BroadcastAllInstances }, request);
        Assert.Equal(1434, SqlBrowserProtocol.Port);
    }

    [Fact]
    public void An_answer_is_read_into_the_instances_it_names()
    {
        var answer = Answer("ServerName;LABSERVER;InstanceName;REFLAB;IsClustered;No;Version;16.0.1000;tcp;1433;;");

        var instances = SqlBrowserProtocol.ParseResponse(answer);

        var instance = Assert.Single(instances);

        Assert.Equal("LABSERVER", instance.ServerName);
        Assert.Equal("REFLAB", instance.InstanceName);
        Assert.Equal("16.0.1000", instance.Version);
        Assert.Equal(1433, instance.TcpPort);
        Assert.Equal("LABSERVER\\REFLAB", instance.Describe());
    }

    [Fact]
    public void An_answer_that_names_several_instances_is_read_into_all_of_them()
    {
        var answer = Answer(
            "ServerName;LABSERVER;InstanceName;REFLAB;IsClustered;No;Version;16.0.1000;tcp;1433;;"
            + "ServerName;OTHER;InstanceName;SQLEXPRESS;IsClustered;No;Version;15.0.2000;tcp;1434;;");

        var instances = SqlBrowserProtocol.ParseResponse(answer);

        Assert.Equal(2, instances.Count);
        Assert.Equal("REFLAB", instances[0].InstanceName);
        Assert.Equal("SQLEXPRESS", instances[1].InstanceName);
    }

    [Fact]
    public void An_answer_that_is_not_an_answer_of_the_protocol_is_refused()
    {
        Assert.Throws<FormatException>(() => SqlBrowserProtocol.ParseResponse(new byte[] { 0x01, 0x00, 0x00 }));

        Assert.Throws<FormatException>(() => SqlBrowserProtocol.ParseResponse(new byte[] { 0x05 }));
    }

    /// <summary>
    /// Builds an answer of the browser.
    /// </summary>
    private static byte[] Answer(string text)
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
