using System.EnterpriseServices;
using WebFareGeneral;
using System.Reflection;


namespace WebFarePlugin.IBSNDCAPI
{
	[ObjectPooling(Enabled = true, MinPoolSize = 50, MaxPoolSize = 100, CreationTimeout = 20000)]

    public class WebFareIBSNDCAPI : WebFareBasePlugin
	{
		/// <summary> 
		/// Function to create a new instcance of a plugin specific getfares object
		/// </summary>
		protected override WebFareBaseGetFares NewGetFaresInstance()
		{
            return new GetFaresIBSNDCAPI();
		}


		/// <summary>
		/// Function to create a new instance of a plugin specific aux object
		/// </summary>
		protected override WebFareBaseAux NewAuxInstance()
		{
            return new AuxIBSNDCAPI();
		}

		/// <summary>
		/// Function to create a new instance of a plugin specific booking object
		/// </summary>
		protected override WebFareBaseBook NewBookInstance()
		{
            return new BookIBSNDCAPI();
		}


		/// <summary>
		/// Hardcoded return the type of the plugin. 
		/// </summary>
		public override string TypeName 
		{
            get { return "IBSNDCAPI"; } 
		}


        public override void InternalGetRoutings()
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            base.InternalGetRoutings();
        }

        public override void InternalGetAvailableFares()
        {                    
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            base.InternalGetAvailableFares();
        }

        public override int InternalGetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] calendars)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetCalendarFares(TransactionID, Request, out calendars);
        }

        public override int InternalGetFareRules(string TransactionID, string FareIdentifier, out string RuleResponse, string languageCode, Agent AgentID, ref  ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetFareRules(TransactionID, FareIdentifier, out RuleResponse, languageCode, AgentID, ref responseInfo);
        }

        public override int InternalGetPaymentMethods(string TransactionID, DetailRequest Request, out PaymentMethod[] PaymentResponses, ref ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetPaymentMethods(TransactionID, Request, out PaymentResponses, ref responseInfo);
        }

        public override int InternalGetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, ref ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetBoardingDetails(TransactionID, Request, out Responses, ref responseInfo);
        }


        public override int InternalGetSeatMaps(string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, ref ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetSeatMaps(TransactionID, Request, out Responses, ref responseInfo);
        }


        public override int InternalBookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalBookFlight(TransactionID, FlightToBook, out BookResponse, ref responseInfo);
        }

        public override int InternalGetFareQuote(string TransactionID, BookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails responseInfo)
        {
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetFareQuote(TransactionID, FlightToBook, out BookResponse, ref responseInfo);
        }

        public override int InternalGetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, ref ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetPNR(TransactionID, Request, out ResponsePNR, ref responseInfo);
        }

        public override int InternalCancelBooking(string TransactionID, CancelRequest Request, out Surcharge CancelFee, ref ResponseInfoDetails responseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalCancelBooking(TransactionID, Request, out CancelFee, ref responseInfo);
        }

        public override int InternalConfirmBooking(string TransactionID, ConfirmBookingRequest Request, out BookingResponse BookResponse, ref ResponseInfoDetails ResponseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalConfirmBooking(TransactionID, Request, out BookResponse, ref ResponseInfo);
        }

        public override int InternalModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse BookResponse, ref ResponseInfoDetails ResponseInfo)
        {
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalModifyBooking(TransactionID, Request, out BookResponse, ref ResponseInfo);
        }

        public override int InternalReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, ref ResponseInfoDetails ResponseInfo)
        {            
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalReBookFlight(TransactionID, Request, out Response, ref ResponseInfo);
        }

        public override int InternalGetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, ref ResponseInfoDetails ResponseInfo)
        {
            PluginConfigData.ParsePluginConfig(m_szCarrierCode, m_szCarrierURL, m_PluginSpecifics[6], m_PluginSpecifics[10]);
            return base.InternalGetAdditionalServices(TransactionID, Request, out Responses, ref ResponseInfo);
        }



        public override string GetVersion(out bool IsAPIPlugin)
        {
            IsAPIPlugin = true;
            return Assembly.GetExecutingAssembly().GetName().Version.ToString();
        }

    }
}
