using System.Net.NetworkInformation;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace NWatcher.Core.Network;

public sealed record GatewayInfo(string IpAddress, string InterfaceName, int Metric);

public static class NetworkGatewayHelper
{
    /// <summary>
    /// システムのすべてのゲートウェイのIPアドレスを取得します。
    /// IPv4のゲートウェイを優先的に取得し、メトリック順にソートします。
    /// </summary>
    /// <returns>ゲートウェイ情報のリスト。見つからない場合は空のリスト。</returns>
    public static IReadOnlyList<GatewayInfo> GetAllGatewayAddresses()
    {
        var gateways = new List<GatewayInfo>();

        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up
                          && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .OrderBy(ni => GetInterfaceMetric(ni))
                .ToList();

            foreach (var ni in interfaces)
            {
                var properties = ni.GetIPProperties();
                var metric = GetInterfaceMetric(ni);

                // IPv4のゲートウェイを取得
                foreach (var gateway in properties.GatewayAddresses
                    .Where(ga => ga.Address.AddressFamily == AddressFamily.InterNetwork))
                {
                    if (gateway.Address != null)
                    {
                        gateways.Add(new GatewayInfo(
                            gateway.Address.ToString(),
                            ni.Name,
                            metric));
                    }
                }
            }

            // IPv4が見つからない場合、IPv6も含める
            if (gateways.Count == 0)
            {
                foreach (var ni in interfaces)
                {
                    var properties = ni.GetIPProperties();
                    var metric = GetInterfaceMetric(ni);

                    foreach (var gateway in properties.GatewayAddresses)
                    {
                        if (gateway.Address != null)
                        {
                            gateways.Add(new GatewayInfo(
                                gateway.Address.ToString(),
                                ni.Name,
                                metric));
                        }
                    }
                }
            }
        }
        catch
        {
            // エラーが発生した場合は空のリストを返す
        }

        // メトリック順にソート（メトリックが低いほど優先度が高い）
        return gateways.OrderBy(g => g.Metric).ThenBy(g => g.IpAddress).ToList();
    }

    /// <summary>
    /// システムのデフォルトゲートウェイのIPアドレスを取得します。
    /// 複数のゲートウェイがある場合、メトリックが最も低い（優先度が高い）ものを返します。
    /// </summary>
    /// <returns>デフォルトゲートウェイのIPアドレス（文字列）。見つからない場合はnull。</returns>
    public static string? GetDefaultGatewayIpAddress()
    {
        var gateways = GetAllGatewayAddresses();
        return gateways.FirstOrDefault()?.IpAddress;
    }

    private static int GetInterfaceMetric(NetworkInterface ni)
    {
        try
        {
            var properties = ni.GetIPProperties();
            
            // IPv4プロパティのIndexを使用（順序を決定）
            var ipv4Properties = properties.GetIPv4Properties();
            if (ipv4Properties != null)
            {
                return ipv4Properties.Index;
            }
            
            return int.MaxValue;
        }
        catch
        {
            return int.MaxValue;
        }
    }

}
