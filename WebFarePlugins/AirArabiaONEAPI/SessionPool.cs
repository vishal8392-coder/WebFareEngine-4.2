using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;


namespace WebFarePlugin.AirArabiaONEAPI
{   

    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public class SessionData       
    {        
        public string            SessionID;        
        public DateTime          SessionEnd;
        public CarrierConfigData ConfigData;

        public SessionData(CarrierConfigData configData, string sessionID = "", int lifeTime = 1400)
        {
            ConfigData = configData;
            SessionID = sessionID;            
            SessionEnd = DateTime.Now.AddMinutes(lifeTime);
        }

        public virtual void FreeSession()
        {
            //APIConnection.APICall(ConfigData, "FreeSession", "Logout", "", 10, SessionID);
        }
    }


    public class SessionPool    
    {
        Dictionary<string, MemoryCache> SessionList = null;

        public SessionPool()
        {
            SessionList = new Dictionary<string, MemoryCache>();            
        }

        public SessionData GetSession(string carrierCode, string agentID)
        {
            try
            {
                MemoryCache Sessions = GetSessions(carrierCode, agentID);
                lock (Sessions)
                {
                    if (Sessions.GetCount() > 0)
                    {
                        string key = Sessions.Last().Key;
                        SessionData session = (SessionData)Sessions[key];
                        Sessions.Remove(key);
                        return session;
                    }
                }
            }
            catch
            { }
            return null;
        }

        public void AddSession(string carrierCode, SessionData sessionData)
        {
            try
            {
                if (sessionData.SessionEnd > DateTime.Now)
                {
                    MemoryCache Sessions = GetSessions(carrierCode, sessionData.ConfigData.AgentID);
                    CacheItemPolicy policy = new CacheItemPolicy() { AbsoluteExpiration = sessionData.SessionEnd, RemovedCallback = OnCacheEntryRemoved };
                    Sessions.Add(sessionData.SessionID, sessionData, policy);
                }
            }
            catch
            { }
        }



        MemoryCache GetSessions(string carrierCode, string agentID)
        {            
            MemoryCache Sessions = null;
            lock (SessionList)
            {
                if (!SessionList.TryGetValue(carrierCode + agentID, out Sessions))
                {
                    Sessions = new MemoryCache(carrierCode + agentID);
                    SessionList.Add(carrierCode + agentID, Sessions);
                }
            }
            return Sessions;
        }

        void OnCacheEntryRemoved(CacheEntryRemovedArguments args)
        {
            if (args.RemovedReason == CacheEntryRemovedReason.Expired)
            {
                ((SessionData)args.CacheItem.Value).FreeSession();
            }
        }
               

    }
    
}