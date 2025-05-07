//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.0.0.5    2018-01-11   AK          Integrated multiply proxy handling
//==============================================================================================================

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;



namespace WebFarePlugin
{
    public class ProxyData
    {
        public string ProxyAddress;
        public string ProxyUser;
        public string ProxyPassword;
    }

    public static class WebFareProxy
    {
        public static ConcurrentDictionary<string, ProxyData[]> CarrierProxyData = new ConcurrentDictionary<string, ProxyData[]>();

        
        public static void SetCarrierProxy(string carrierCode, string proxyAddresses, string proxyUsers, string proxyPasswords)
        {
            try
            {
                var sp = new[] { '|' };
                var addrs = (proxyAddresses ?? "").Split(sp, StringSplitOptions.RemoveEmptyEntries);
                var users = (proxyUsers ?? "").Split(sp);
                var pwds = (proxyPasswords ?? "").Split(sp);
                List<ProxyData> proxies = new List<ProxyData>();
                for (int i = 0; i < addrs.Length; i++)
                    proxies.Add(new ProxyData() { ProxyAddress = addrs[i], ProxyUser = users.ElementAtOrDefault(i) ?? "", ProxyPassword = pwds.ElementAtOrDefault(i) ?? "" });
                if (proxies.Count > 0)
                    CarrierProxyData[carrierCode] = proxies.ToArray();
            }
            catch { }
        }

        public static ProxyData GetProxyData(string carrierCode, int index)
        {
            try
            {
                if (CarrierProxyData.ContainsKey(carrierCode) && CarrierProxyData[carrierCode] != null && CarrierProxyData[carrierCode].Length > 0)
                    return index < CarrierProxyData[carrierCode].Length ? CarrierProxyData[carrierCode][index] : CarrierProxyData[carrierCode].Last();
            }
            catch { }
            return null;
        }
    }
}