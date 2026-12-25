using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace RefLab.Infrastructure.Discovery;

/// <summary>
/// The addresses of the local network, for the broadcast of the discovery.
/// </summary>
/// <remarks>
/// The discovery asks the local segment, so it needs the broadcast address
/// of that segment. The addresses are read from the interfaces of the
/// machine, and the limited broadcast address is added as well, because a
/// segment whose mask is not known still answers it.
/// </remarks>
public static class LocalNetwork
{
    /// <summary>The limited broadcast address, which every segment answers.</summary>
    public const string LimitedBroadcast = "255.255.255.255";

    /// <summary>
    /// The addresses the discovery asks.
    /// </summary>
    /// <returns>
    /// The broadcast address of every segment of the machine, and the limited
    /// broadcast address.
    /// </returns>
    public static IReadOnlyList<string> BroadcastAddresses()
    {
        var addresses = new List<string>();

        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            foreach (var unicast in networkInterface.GetIPProperties().UnicastAddresses)
            {
                if (unicast.Address.AddressFamily != AddressFamily.InterNetwork)
                {
                    continue;
                }

                var broadcast = BroadcastOf(unicast.Address, unicast.PrefixLength);

                if (broadcast is not null && !addresses.Contains(broadcast))
                {
                    addresses.Add(broadcast);
                }
            }
        }

        if (!addresses.Contains(LimitedBroadcast))
        {
            addresses.Add(LimitedBroadcast);
        }

        return addresses;
    }

    /// <summary>
    /// The broadcast address of an address and a prefix length.
    /// </summary>
    /// <param name="address">The address of the interface.</param>
    /// <param name="prefixLength">The length of the prefix of the interface.</param>
    /// <returns>The broadcast address, or <see langword="null"/> when the prefix is not usable.</returns>
    public static string? BroadcastOf(IPAddress address, int prefixLength)
    {
        if (prefixLength < 0 || prefixLength > 32)
        {
            return null;
        }

        var bytes = address.GetAddressBytes();

        var broadcast = new byte[bytes.Length];

        for (var index = 0; index < bytes.Length; index++)
        {
            var bits = Math.Clamp(prefixLength - (index * 8), 0, 8);

            var mask = bits == 0 ? 0 : (byte)(0xFF << (8 - bits));

            broadcast[index] = (byte)(bytes[index] | (byte)~mask);
        }

        return new IPAddress(broadcast).ToString();
    }
}
