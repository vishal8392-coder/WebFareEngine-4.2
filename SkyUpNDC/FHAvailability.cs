using System;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;

using LogFileWriter;
using WebFareGeneral;
using WebFareIBSNDCAPI.FHAvailAPI;

namespace WebFarePlugin.IBSNDCAPI
{
    public class FHAvailAPI
    {
        public static AvailabilityPortClient CreateAPI(string TransactionID, CarrierConfigData config, int timeout = 120)
        {
            bool secure = config.ODUrl.IndexOf("https:") > -1;

            ProxyData proxy = WebFareProxy.GetProxyData(config.ODUrl, 0);

            BasicHttpsBinding basicHttpsBinding = new BasicHttpsBinding();
            basicHttpsBinding.Security.Transport.ClientCredentialType = HttpClientCredentialType.None;
            basicHttpsBinding.Security.Transport.ProxyCredentialType = HttpProxyCredentialType.None;
            basicHttpsBinding.ReaderQuotas.MaxStringContentLength = int.MaxValue;
            basicHttpsBinding.MaxReceivedMessageSize = int.MaxValue;
            if (!string.IsNullOrWhiteSpace(proxy?.ProxyAddress))
            {
                basicHttpsBinding.UseDefaultWebProxy = false;
                basicHttpsBinding.ProxyAddress = new Uri("http://" + proxy?.ProxyAddress);
            }
            BasicHttpBinding basicHttpBinding = new BasicHttpBinding(BasicHttpSecurityMode.None);
            basicHttpBinding.Security.Transport.ClientCredentialType = HttpClientCredentialType.None;
            basicHttpBinding.Security.Transport.ProxyCredentialType = HttpProxyCredentialType.None;
            basicHttpBinding.ReaderQuotas.MaxStringContentLength = int.MaxValue;
            basicHttpBinding.MaxReceivedMessageSize = int.MaxValue;
            if (!string.IsNullOrWhiteSpace(proxy?.ProxyAddress))
            {
                basicHttpBinding.UseDefaultWebProxy = false;
                basicHttpBinding.ProxyAddress = new Uri("http://" + proxy?.ProxyAddress);
            }

            System.ServiceModel.Channels.Binding binding = secure ? basicHttpsBinding as System.ServiceModel.Channels.Binding : basicHttpBinding as System.ServiceModel.Channels.Binding;

            System.ServiceModel.Description.ServiceEndpoint endpoint = null;

            AvailabilityPortClient API = new AvailabilityPortClient(binding, new EndpointAddress(config.ODUrl));
            endpoint = API.Endpoint;

            if (endpoint == null)
                return null;

            int h = timeout / 3600;
            int m = (timeout - h * 3600) / 60;
            int s = timeout - h * 3600 - m * 60;

            var receiveTimeout = new TimeSpan(h, m, s);
            endpoint.Binding.ReceiveTimeout = endpoint.Binding.SendTimeout = receiveTimeout;

            if (LogWriter.IsTraceEnabled(config.CarrierCode))
                endpoint.Behaviors.Add(new MessageTraceBehavior(config.CarrierCode, TransactionID, "", false, ""));

            return API;
        }

        public static List<Routing> GetRoutings(string TransactionID, CarrierConfigData config, int timeout = 120)
        {
            List<Routing> routeList = new List<Routing>();
            AvailabilityPortClient client = CreateAPI(TransactionID, config, timeout);
            if (client == null)
                return null;

            RetrieveOandDPairsRS RS;
            RetrieveOandDPairsRQ RQ = new RetrieveOandDPairsRQ()
            {
                AirlineCode = config.CarrierCode,
                BookingChannel = new BookingChannelKeyType()
                {
                    ChannelType = "API",
                    Channel = "HITCH",
                    Locale = "en_US"
                }
            };



            using (new OperationContextScope(client.InnerChannel))
            {
                MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", config.API_User);
                OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);
                RS = client.getAllOandDPairs(RQ);
            }

            foreach (var OD in RS.OandDPairs)
                routeList.Add(new Routing() { CarrierCode = config.CarrierCode, OriginCode = OD.Origin.AirportCode, DestinationCode = OD.Destination.AirportCode });

            return routeList;
        }
    }
}