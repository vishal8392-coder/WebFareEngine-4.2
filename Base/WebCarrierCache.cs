//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.0.0.1    2016-07-11   AK          Modified the routing cache to hold the routing date periods    
//   4.0.0.2    2017-10-20   AK          Improved cache solutions                                    
//   4.0.0.3    2018-01-02   AK          MemoryCache integration
//==============================================================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;
using WebFareGeneral;


namespace WebFareCache
{

  public class WebCarrierCache
  {
    public string m_szCarrierCode = "";
    Dictionary<string, MemoryCache> m_Caches = new Dictionary<string, MemoryCache>() { { "Routings", new MemoryCache("Routings") }, { "Terms", new MemoryCache("Terms") }, { "Payments", new MemoryCache("Payments") }, { "Boardings", new MemoryCache("Boardings") }, { "Services", new MemoryCache("Services") } };

    private int m_nRoutingCacheTimeout = 1440;
    private int m_nTermsCacheTimeout = 1440;
    private int m_nPaymentCacheTimeout = 1440;
    private int m_nBoardingDetailsCacheTimeout = 1440;
    private int m_nAdditionalServicesCacheTimeout = 1440;


    public WebCarrierCache(string szCarrier, int nRoutingCacheTimeout, int nTermsCacheTimeout, int nPaymentCacheTimeout, int nBoardingDetailsCacheTimeout)
    {
      m_szCarrierCode = szCarrier;
      m_nRoutingCacheTimeout = nRoutingCacheTimeout;
      m_nTermsCacheTimeout = nTermsCacheTimeout;
      m_nPaymentCacheTimeout = nPaymentCacheTimeout;
      m_nBoardingDetailsCacheTimeout = nBoardingDetailsCacheTimeout;
    }



    public int GetRouting(string szOrigin, string szDestination, Agent[] Agents, ref ArrayList Responses, out int nCounter)
    {

      nCounter = 0;
      string agent = "noagent";
      var routes = m_Caches["Routings"].GetCacheItem(agent);
      Dictionary<string, Dictionary<string, Routing>> routings = routes?.Value as Dictionary<string, Dictionary<string, Routing>>;

      if (routings != null)
      {
        if (szOrigin == "")
        {
          foreach (var orig in routings)
          {
            foreach (var v in orig.Value)
            {
              if (szDestination == "" || v.Value.DestinationCode == "***" || v.Value.DestinationCode.Contains(szDestination))
                Responses.Add(v.Value);
            }
          }
        }
        else
        {
          if (routings.ContainsKey(szOrigin))
          {
            if (szDestination == "")
            {
              foreach (var v in routings[szOrigin])
                Responses.Add(v.Value);
            }
            else
            {
              if (routings[szOrigin].ContainsKey(szDestination))
                Responses.Add(routings[szOrigin][szDestination]);
            }
          }
					if (routings.ContainsKey("***"))
					{
						if (szDestination == "")
						{
							foreach (var v in routings["***"])
								Responses.Add(v.Value);
						}
						else
						{
							if (routings["***"].ContainsKey(szDestination))
								Responses.Add(routings["***"][szDestination]);
							if (routings["***"].ContainsKey("***"))
								Responses.Add(routings["***"]["***"]);
						}
					}
				}
				return Responses.Count;
      }
      return -1001;

    }


    public int FillRouting(ArrayList Routings)
    {
      if (Routings.Count > 0)
      {
        Dictionary<string, Dictionary<string, Routing>> routings = new Dictionary<string, Dictionary<string, Routing>>();
        foreach (Routing r in Routings)
        {
          if (!routings.ContainsKey(r.OriginCode))
            routings.Add(r.OriginCode, new Dictionary<string, Routing>());
          if (!routings[r.OriginCode].ContainsKey(r.DestinationCode))
            routings[r.OriginCode].Add(r.DestinationCode, r);
        }
        string agent = "noagent";
        m_Caches["Routings"].Remove(agent, CacheEntryRemovedReason.Removed);
				m_Caches["Routings"].AddOrGetExisting(agent, routings, DateTimeOffset.Now + new TimeSpan(0, m_nRoutingCacheTimeout, 0));
			}
			return Routings.Count;
    }


    public int GetTerms(string szLanguageCode, ref string szTermsResponse, out int nCounter)
    {
      szTermsResponse = "";
      nCounter = 0;
      var terms = m_Caches["Terms"].GetCacheItem(szLanguageCode);
      szTermsResponse = terms?.Value as string ?? "";
      return szTermsResponse == "" ? -1001 : 1;
    }


    public int AddTerm(string szLanguageCode, string szTermsResponse)
    {
      if (!string.IsNullOrEmpty(szTermsResponse))
      {
        var cache = m_Caches["Terms"];
        cache.AddOrGetExisting(szLanguageCode, szTermsResponse, DateTimeOffset.Now + new TimeSpan(0, m_nTermsCacheTimeout, 0));
        return 1;
      }
      return 0;
    }


    public int GetPaymentMethods(string szPaymentIdentifier, out PaymentMethod[] Methods, out int nCounter)
    {
      Methods = null;
      nCounter = 0;
      var payments = m_Caches["Payments"].GetCacheItem(szPaymentIdentifier);
      Methods = payments?.Value as PaymentMethod[];
      return Methods == null ? -1001 : Methods.Length;
    }


    public int AddPaymentMethods(string szPaymentIdentifier, PaymentMethod[] Methods)
    {
      if (Methods != null && Methods.Length > 0)
      {
        var cache = m_Caches["Payments"];
        cache.AddOrGetExisting(szPaymentIdentifier, Methods, DateTimeOffset.Now + new TimeSpan(0, m_nPaymentCacheTimeout, 0));
        return 1;
      }
      return 0;
    }


    public int GetBoardingDetails(string szBoardingIdentifier, out BoardingDetails[] Methods, out int nCounter)
    {
      Methods = null;
      nCounter = 0;
      var boardings = m_Caches["Boardings"].GetCacheItem(szBoardingIdentifier);
      Methods = boardings?.Value as BoardingDetails[];
      return Methods == null ? -1001 : Methods.Length;
    }

    public int AddBoardingDetails(string szBoardingIdentifier, BoardingDetails[] Methods)
    {
      if (Methods != null && Methods.Length > 0)
      {
        var cache = m_Caches["Boardings"];
        cache.AddOrGetExisting(szBoardingIdentifier, Methods, DateTimeOffset.Now + new TimeSpan(0, m_nBoardingDetailsCacheTimeout, 0));
        return 1;
      }
      return 0;
    }

    public int GetAdditionalServices(string serviceIndentifier, out ServiceResponse[] Services, out int nCounter)
    {
      Services = null;
      nCounter = 0;
      var services = m_Caches["Services"].GetCacheItem(serviceIndentifier);
      Services = services?.Value as ServiceResponse[];
      return Services == null ? -1001 : Services.Length;
    }

    public int AddAdditionalServices(string serviceIndentifier, ServiceResponse[] Services)
    {
      if (Services != null && Services.Length > 0)
      {
        var cache = m_Caches["Services"];
        cache.AddOrGetExisting(serviceIndentifier, Services, DateTimeOffset.Now + new TimeSpan(0, m_nAdditionalServicesCacheTimeout, 0));
        return 1;
      }
      return 0;
    }
  }

}