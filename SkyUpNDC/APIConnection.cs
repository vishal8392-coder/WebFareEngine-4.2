using System;
using System.ServiceModel;
using System.ServiceModel.Channels;

using LogFileWriter;
using WebFareIBSNDCAPI.IBSAPI;

//see https://ibsndcdeveloperportal.atlassian.net/wiki/spaces/INDP/pages/705069057/Order+Selling+API+Flows

namespace WebFarePlugin.IBSNDCAPI
{
    public class APIConnection
    {
        public string URL = "https://u5stg.ibsplc.aero/iRes_NdcRes_WS/services/NdcResService172SOAPPort";
        public string TransactionID = "";
        public string Carrier = "U5";
        public bool InBooking = false;
        public string Mask = "";

        public NdcResService17_2PortClient client;
        string LogLevel;

        string API_ACCESS_KEY = "U5-HITCHHIKER-HITCHHIKER-56LX!hg!amp!";

        public string SenderName = "HITCHHIKER";
        public string SenderAgentOwner = "DEU500001";
        public string SenderAgentUserID = "001";
        public string RecipientAirlineID = "U5";
        public string RecipientName = "skyup";

        public string POSCountry = "MT";
        public string POSCity = "MLA";

        public string SessionID = "";

        public APIConnection()
        {
            SessionID = Guid.NewGuid().ToString();
        }

        public int Init(string TransactionID, CarrierConfigData config, bool InBooking, int timeout = 120, string Mask = "")
        {
            LogLevel = InBooking ? "Info" : "Trace";

            this.TransactionID = TransactionID;
            this.Carrier = config.CarrierCode;
            this.URL = config.Url;
            this.API_ACCESS_KEY = config.API_User;
            this.SenderAgentUserID = config.Agent_ID;
            this.SenderAgentOwner = config.Agent_Name;
            this.SenderName = config.Agent_FirstName;
            this.RecipientAirlineID = config.CarrierCode;
            this.RecipientName = config.Agent_CompanyName;

            string[] POS = config.OfficeID.Split('|');
            this.POSCountry = POS.Length > 0 ? POS[0] : "";
            this.POSCity = POS.Length > 1 ? POS[1] : "";

            this.InBooking = InBooking;
            this.Mask = Mask;

            client = CreateAPI(TransactionID, Carrier, URL, InBooking, timeout);
            return 0;
        }


        public NdcResService17_2PortClient CreateAPI(string TransactionID, string carrier, string url, bool inBooking = false, int timeout = 120)
        {
            bool secure = url.IndexOf("https:") > -1;

            ProxyData proxy = WebFareProxy.GetProxyData(carrier, 0);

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

            NdcResService17_2PortClient API = new NdcResService17_2PortClient(binding, new EndpointAddress(url));
            endpoint = API.Endpoint;

            if (endpoint == null)
                return null;

            client = API;
            SetTimeout(timeout);

            if (LogWriter.IsTraceEnabled(carrier) || inBooking)
                endpoint.Behaviors.Add(new MessageTraceBehavior(carrier, TransactionID, Mask, inBooking, ""));

            LogFileWriter.LogWriter.AddToLog(Carrier, (inBooking ? "Info" : "Trace"), TransactionID, "CLIENT_SESSION_ID:" + SessionID);
            endpoint.Behaviors.Add(new HttpHeaderEndpointBehavior("CLIENT_SESSION_ID", SessionID));

            return client;
        }

        public void SetTimeout(int timeout)
        {
            int h = timeout / 3600;
            int m = (timeout - h * 3600) / 60;
            int s = timeout - h * 3600 - m * 60;

            var receiveTimeout = new TimeSpan(h, m, s);
            client.Endpoint.Binding.ReceiveTimeout = client.Endpoint.Binding.SendTimeout = receiveTimeout;
        }

        MsgPartiesType ComposePartyB2C()
        {
            AgentUserSenderType sender = new AgentUserSenderType() { AgentUserID = new AgentUserTypeAgentUserID() { Value = SenderAgentUserID }, Name = SenderName };
            ORA_AirlineRecipientType recipient = new ORA_AirlineRecipientType() { AirlineID = new AirlineID() { Value = RecipientAirlineID }, Name = RecipientName };
            MsgPartiesType party = new MsgPartiesType()
            {
                Sender = new MsgPartiesTypeSender() { Item = sender },
                Recipient = new MsgPartiesTypeRecipient() { Item = recipient }
            };
            return party;
        }

        MsgPartiesType ComposeParty()
        {
            AgentUserSenderType sender = new AgentUserSenderType(); 
            sender.OtherIDs = new AgencyCoreRepTypeOtherID[] { new AgencyCoreRepTypeOtherID { Description = "Booking Channel ID", Value = SenderName } };
            sender.AgentUserID = new AgentUserTypeAgentUserID() { Owner = SenderAgentOwner, Value = SenderAgentUserID };
            sender.Name = SenderName;

            ORA_AirlineRecipientType recipient = new ORA_AirlineRecipientType() { AirlineID = new AirlineID() { Value = RecipientAirlineID }, Name = RecipientName };
            MsgPartiesType party = new MsgPartiesType()
            {
                Sender = new MsgPartiesTypeSender() { Item = sender },
                Recipient = new MsgPartiesTypeRecipient() { Item = recipient }
            };
            return party;
        }

        public shopAirResponse AirShopping(AirShoppingRQ req)

        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };

                //req.PointOfSale.RequestTime = new PointOfSaleTypeRequestTime() { Value = DateTime.Now, Zone = "CET" };

                 req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    shopAirResponse resp = client.shopAir(new shopAirRequest() { AirShoppingRQ = req });
                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public listServicesResponse ServiceList(ServiceListRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty(); ORA_AirlineRecipientType recipient = new ORA_AirlineRecipientType() { AirlineID = new AirlineID() { Value = RecipientAirlineID }, Name = RecipientName };

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    listServicesResponse resp = client.listServices(new listServicesRequest() { ServiceListRQ = req });
                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public getBaggageChargeResponse BaggageCharges(BaggageChargesRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty(); ORA_AirlineRecipientType recipient = new ORA_AirlineRecipientType() { AirlineID = new AirlineID() { Value = RecipientAirlineID }, Name = RecipientName };

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    getBaggageChargeResponse resp = client.getBaggageCharge(new getBaggageChargeRequest() { BaggageChargesRQ = req });
                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }


        public showSeatAvailabilityResponse SeatAvailList(SeatAvailabilityRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    showSeatAvailabilityResponse resp = client.showSeatAvailability(new showSeatAvailabilityRequest { SeatAvailabilityRQ = req });
                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public offerPriceResponse OfferPrice(OfferPriceRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    offerPriceResponse resp = client.offerPrice(new offerPriceRequest { OfferPriceRQ = req });

                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public orderCancelResponse OrderCancel(OrderCancelRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    orderCancelResponse resp = client.orderCancel(new orderCancelRequest { OrderCancelRQ = req });
                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public createOrderResponse OrderCreate(OrderCreateRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    createOrderResponse resp = client.createOrder(new createOrderRequest { OrderCreateRQ = req });
                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public createOrderResponse OrderRetrieve(OrderRetrieveRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    createOrderResponse resp = client.retrieveOrder(new retrieveOrderRequest { OrderRetrieveRQ = req });

                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public orderReshopResponse OrderReshop(OrderReshopRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    orderReshopResponse resp = client.orderReshop(new orderReshopRequest { OrderReshopRQ = req });

                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }

        public createOrderResponse OrderChange(OrderChangeRQ req)
        {
            try
            {
                req.Version = "17.2";
                req.Document = new MsgDocumentType() { Name = "NDC", ReferenceVersion = "17.2" };
                req.PointOfSale = new PointOfSaleType() { Location = new PointOfSaleTypeLocation() { CountryCode = new CountryCode() { Value = POSCountry }, CityCode = new CityCode() { Value = POSCity } } };
                req.Party = ComposeParty();

                using (new OperationContextScope(client.InnerChannel))
                {
                    MessageHeader AccessKey = MessageHeader.CreateHeader("api_access_key", "", API_ACCESS_KEY);
                    OperationContext.Current.OutgoingMessageHeaders.Add(AccessKey);

                    var resp = client.orderChange(new orderChangeRequest { OrderChangeRQ = req });

                    return resp;
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(Carrier, "Error", TransactionID, ex.ToString());
            }
            return null;
        }


    }

}

