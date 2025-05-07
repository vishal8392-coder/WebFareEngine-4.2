using System;
using System.EnterpriseServices;
using System.Runtime.Remoting;
using System.Reflection;
using System.Collections;
using System.Threading;
using System.Configuration;
using System.ServiceModel;
using System.Globalization;

namespace WebFarePlugin
{

    [ServiceContract(Name="IConvertCurrency")]
    public interface IWebCurrency
    {       
        [OperationContract(Name = "ConvertCurrency")]
        double ConvertCurrency(string SourceCurrency, string TargetCurrency, double SourceValue, TimeSpan CacheDuration);
    }



	/// <summary>
	/// Summary description for CurrencyConverter.
	/// The one and only class to handle currency conversions.
	/// </summary>
	public class CurrencyConverter
	{
        static NumberFormatInfo nfi = new NumberFormatInfo() { NumberDecimalDigits = 2, NumberDecimalSeparator = "." };
        static string m_currencyUrl = null;
        private static IWebCurrency m_currencyService = null;
        private static ChannelFactory<IWebCurrency> m_channelFactory = null;
        public static int CurrencyCacheTimeout = 12;
        static TimeSpan _tsCacheTimeout = new TimeSpan(CurrencyCacheTimeout, 0, 0);    
        
        
		public CurrencyConverter()
		{		   
		}

        ~CurrencyConverter()
        {
            try
            {
                if (m_currencyService != null)
                {
                    ICommunicationObject channel = m_currencyService as ICommunicationObject;
                    channel.Close();
                    if (m_channelFactory != null)
                        m_channelFactory.Close();
                }
                m_channelFactory = null;
                m_currencyService = null;
            }
            catch
            {                
            }
        }

        public static void CreateCurrencyClient()
        {
            if (m_currencyUrl == null)
            {
                string[] szTemp = ConfigurationManager.AppSettings.GetValues("CurrencyService");               
                if (szTemp != null && szTemp.Length > 0 && szTemp[0] != null && szTemp[0].Length > 0)
                    m_currencyUrl = szTemp[0];
                if (string.IsNullOrWhiteSpace(m_currencyUrl))
                {
                    m_currencyUrl = "";
                    return;
                }
                string[] szCache = ConfigurationManager.AppSettings.GetValues("CurrencyCacheTimeout");
                try
                {
                    CurrencyCacheTimeout = Convert.ToInt32( szCache[0]);
                }
                catch
                {
                    CurrencyCacheTimeout = 12;
                }
                _tsCacheTimeout = new TimeSpan(CurrencyCacheTimeout, 0, 0);
                EndpointAddress address = new EndpointAddress(m_currencyUrl);
                if (m_currencyUrl.IndexOf("net.tcp:") != -1)
                {
                    NetTcpBinding tcpBinding = new NetTcpBinding();
                    tcpBinding.Security.Mode = SecurityMode.None;
                    tcpBinding.Security.Transport.ClientCredentialType = TcpClientCredentialType.None;
                    tcpBinding.Security.Message.ClientCredentialType = MessageCredentialType.None;
                    m_channelFactory = new ChannelFactory<IWebCurrency>(tcpBinding);
                }
                else
                {
                    BasicHttpBinding httpBinding = new BasicHttpBinding();
                    httpBinding.Security.Transport.ClientCredentialType = HttpClientCredentialType.None;
                    httpBinding.SendTimeout = new TimeSpan(0, 0, 30);
                    m_channelFactory = new ChannelFactory<IWebCurrency>(httpBinding);
                }
                m_channelFactory.Endpoint.Name = "CurrencyServer2013.http";
                m_channelFactory.Endpoint.Contract.Name = "Currency2013.IConvertCurrency";
                m_currencyService = m_channelFactory.CreateChannel(address);
            }
        }


        public static int TranslateCurrency(double dValue, out double dResult, string szSrcCurrency, string szTargetCurrency)
        {
            dResult = dValue;
            int result = -1;

            if (szSrcCurrency != null && (szSrcCurrency.Length == 3) && szTargetCurrency != null && (szTargetCurrency.Length == 3))
            {
                if (szSrcCurrency == szTargetCurrency || dValue == 0.0)
                    result = 1;
                else
                {
                    try
                    {
                        CreateCurrencyClient();
                    }
                    catch (Exception ex)
                    {
                        if (m_channelFactory != null)
                            m_channelFactory.Close();
                        m_channelFactory = null;
                        m_currencyService = null;                        
                    }

                    if (m_currencyService != null)
                    {
                        try
                        {
                            dResult = m_currencyService.ConvertCurrency(szSrcCurrency.ToUpper(), szTargetCurrency.ToUpper(), dValue, _tsCacheTimeout);
                            result = 1;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex.Message);                            
                        }
                    }                    
                }                                    
            }            
            return result;
        }

        
        /// <summary>
        /// Function to translate the currency. 
        /// </summary>
        /// <param name="szPrice">Price to be translated</param>
        /// <param name="szSrcCurrency">Requested currency</param>
        /// <param name="szTargetCurrency">Target currency</param>
        /// <returns>The converted price, or the error message received</returns>
        public static string TranslateCurrency(string szPrice, string szSrcCurrency, string szTargetCurrency)
        {
            // Default: Storing the price as result
            string szResult = szPrice;
            if (szSrcCurrency != null && (szSrcCurrency.Length == 3) && szTargetCurrency != null && (szTargetCurrency.Length == 3) )
            {
                if (szSrcCurrency != szTargetCurrency)
                {
                    try
                    {
                        double dValue = Convert.ToDouble(szPrice, nfi);
                        double dResult = dValue;
                        int nres = TranslateCurrency(dValue, out dResult, szSrcCurrency, szTargetCurrency);
                        if (nres > 0)
                            szResult = dResult.ToString("F2", nfi);
                        else
                            szResult = "Invalid: Unknown exchange rate: " + szSrcCurrency + " to " + szTargetCurrency + ".";
                    }
                    catch
                    {
                        szResult = "Invalid: error happened during conversion";
                    }
                }
            }
            else
                szResult = "Invalid: Unknown currency";
            return szResult;
        }

                
	}
}
