using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace NWatcher.Core.Network;

public sealed class SystemDefaultGatewayProvider : IDefaultGatewayProvider
{
    private const uint NoError = 0;

    public GatewayInfo? GetDefaultGateway()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        try
        {
            var result = GetBestRoute(0, 0, out var route);
            if (result != NoError || route.ForwardNextHop == 0)
            {
                return null;
            }

            var networkInterface = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(item => GetIpv4Index(item) == route.ForwardIfIndex);
            if (networkInterface is null)
            {
                return null;
            }

            var addressBytes = BitConverter.GetBytes(route.ForwardNextHop);
            var address = new IPAddress(addressBytes).ToString();
            var metric = route.ForwardMetric1 > int.MaxValue
                ? int.MaxValue
                : (int)route.ForwardMetric1;

            return new GatewayInfo(
                address,
                networkInterface.Name,
                networkInterface.Id,
                (int)route.ForwardIfIndex,
                metric);
        }
        catch (NetworkInformationException)
        {
            return null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    private static uint? GetIpv4Index(NetworkInterface networkInterface)
    {
        try
        {
            return (uint?)networkInterface.GetIPProperties().GetIPv4Properties()?.Index;
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetBestRoute(
        uint destinationAddress,
        uint sourceAddress,
        out MibIpForwardRow bestRoute);

    [StructLayout(LayoutKind.Sequential)]
    private struct MibIpForwardRow
    {
        public uint ForwardDestination;
        public uint ForwardMask;
        public uint ForwardPolicy;
        public uint ForwardNextHop;
        public uint ForwardIfIndex;
        public uint ForwardType;
        public uint ForwardProtocol;
        public uint ForwardAge;
        public uint ForwardNextHopAutonomousSystem;
        public uint ForwardMetric1;
        public uint ForwardMetric2;
        public uint ForwardMetric3;
        public uint ForwardMetric4;
        public uint ForwardMetric5;
    }
}
