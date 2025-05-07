//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.0.0.1    2016-07-11   AK          Modified the routing cache to hold the routing date periods            
//   4.0.0.2    2017-10-20   AK          Improved cache solutions                                    
//   4.0.0.3    2018-03-26   AK          WFE 4.1 functions                                    
//==============================================================================================================

using WebFareGeneral;
using System.Collections;
using System.Collections.Concurrent;


namespace WebFareCache
{
	
	public class WebFareCacheGlobal
	{		
		
		// The static list containing all the cache information
		// over all instances of the plugin
        
        static ConcurrentDictionary<string, WebCarrierCache> m_CarrierCaches = null;

		private int					m_nRoutingCacheTimeout = 1440;  // minutes
		private int					m_nTermsCacheTimeout = 1440;
        private int                 m_nPaymentCacheTimeout = 1440;
        private int                 m_nBoardingCacheTimeout = 1440;

        public WebFareCacheGlobal()
        {
            // Initializing it by the first call of the constructor
            if (m_CarrierCaches == null)
            {
                // Creating a sorted list for the carrier specific results
                m_CarrierCaches = new ConcurrentDictionary<string, WebCarrierCache>();
            }
        }

        public void SetCacheTimeouts(int nRoutingCacheTimeout, int nTermsCacheTimeout, int nPaymentCacheTimeout, int nBoardinCacheTimeout)
        {
            m_nRoutingCacheTimeout = nRoutingCacheTimeout;
            m_nTermsCacheTimeout = nTermsCacheTimeout;
            m_nPaymentCacheTimeout = nPaymentCacheTimeout;
            m_nBoardingCacheTimeout = nBoardinCacheTimeout;
        }


        private string GetError( int nError )
		{
			if( nError == 0 )
				return "Nothing found";
			else if( nError == -1001 )
				return "Cache is empty or expired";
			else if( nError < 0 )
				return "err#" + nError.ToString();
			else
				return nError.ToString() + " result(s) returned.";
		}

		
        private WebCarrierCache GetCarrierCache(string szCarrierCode)
        {            
            try
            {                             
                if (!m_CarrierCaches.ContainsKey(szCarrierCode))                    
                {
                    // Create a new cache object and add it to the static list                    
                    m_CarrierCaches.TryAdd(szCarrierCode, new WebCarrierCache(szCarrierCode, m_nRoutingCacheTimeout, m_nTermsCacheTimeout, m_nPaymentCacheTimeout, m_nBoardingCacheTimeout));
                }
                return m_CarrierCaches[szCarrierCode];               
            }
            catch
            {               
            }                     
            return null;
        }				
		
		
        public int GetRouting(string szCarrierCode, string szOrigin, string szDestination, Agent[] Agents, ref ArrayList Responses)
        {
            // Set the default error
            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);
            int nCounter = 0;                       
            if (CarrierCache != null)
                nResult = CarrierCache.GetRouting(szOrigin, szDestination, Agents, ref Responses, out nCounter);                       
            return nResult;
        }

        
        public void FillRouting(string szCarrierCode, ArrayList Routings)
        {            
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);            
            // Fill the routings into the Cache object
            if (CarrierCache != null)
                nCounter = CarrierCache.FillRouting(Routings);           
        }        

                
        public int GetTerms(string szCarrierCode, string szLanguageCode, ref string szTermsResponse)
        {
            // Set the default error
            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);                       
            if (CarrierCache != null)
                nResult = CarrierCache.GetTerms(szLanguageCode, ref szTermsResponse, out nCounter);
            
            // Number of found terms or a negative error code
            return nResult;
        }

        
        public void FillTerms(string szCarrierCode, string szLanguageCode, string szTermsResponse)
        {           
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);            
            if (CarrierCache != null)
                nCounter = CarrierCache.AddTerm(szLanguageCode, szTermsResponse);            
        }
        
       
        public int GetPaymentMethods(string szCarrierCode, string szPaymentIndentifier, out PaymentMethod[] Methods)
        {            
            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            Methods = null;
            int nCounter = 0;            
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);            
            if (CarrierCache != null)
                nResult = CarrierCache.GetPaymentMethods(szPaymentIndentifier, out Methods, out nCounter);                       
            return nResult;
        }

        public void FillPaymentMethods(string szCarrierCode, string szPaymentIndentifier, PaymentMethod[] Methods)
        {            
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);                       
            if (CarrierCache != null)
                nCounter = CarrierCache.AddPaymentMethods(szPaymentIndentifier, Methods);            
        }
      
       
        public int GetBoardingDetails(string szCarrierCode, string szBoardingIndentifier, out BoardingDetails[] Methods)
        {            
            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            Methods = null;
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);
            if (CarrierCache != null)
                nResult = CarrierCache.GetBoardingDetails(szBoardingIndentifier, out Methods, out nCounter);                        
            return nResult;
        }

       
        public void FillBoardingDetails(string szCarrierCode, string szBoardingIndentifier, BoardingDetails[] Methods)
        {            
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);
            if (CarrierCache != null)
                nCounter = CarrierCache.AddBoardingDetails(szBoardingIndentifier, Methods);            
        }

        public int GetAdditionalServices(string szCarrierCode, string serviceIndentifier, out ServiceResponse[] Services)
        {
            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            Services = null;
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);
            if (CarrierCache != null)
                nResult = CarrierCache.GetAdditionalServices(serviceIndentifier, out Services, out nCounter);
            return nResult;
        }


        public void FillAdditionalServices(string szCarrierCode, string serviceIndentifier, ServiceResponse[] Services)
        {
            int nCounter = 0;
            WebCarrierCache CarrierCache = GetCarrierCache(szCarrierCode);
            if (CarrierCache != null)
                nCounter = CarrierCache.AddAdditionalServices(serviceIndentifier, Services);
        }

    }
}
