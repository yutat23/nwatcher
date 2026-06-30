namespace NWatcher.Core.Network;

public interface IDefaultGatewayProvider
{
    GatewayInfo? GetDefaultGateway();
}

public sealed record GatewayInfo(
    string IpAddress,
    string InterfaceName,
    string InterfaceId,
    int InterfaceIndex,
    int Metric);
