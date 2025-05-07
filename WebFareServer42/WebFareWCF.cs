using System;
using System.ServiceModel;
using WebFareGeneral;

namespace WebFareServer
{

  [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, IncludeExceptionDetailInFaults = true, ConcurrencyMode = ConcurrencyMode.Multiple)]
  public class WebFareWCF : IWebFares
  {
    private WebFareEngine m_WebFareEngine = null;

    public WebFareWCF()
    {
      m_WebFareEngine = new WebFareEngine();
    }

    public int GetRoutings(string TransactionID, string Origin, string Destination, out Routing[] RoutingResponse, string CarrierCode, Agent[] Agents, int ReturnCarrierOnly, out ResponseInfoDetails ResponseInfo)
    {

      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      RoutingResponse = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetRoutings(TransactionID, Origin, Destination, out RoutingResponse, CarrierCode, Agents, ReturnCarrierOnly, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetRoutingsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetAvailableFares(string TransactionID, FaresRequest Request, out ResponseFare[] Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetAvailableFares(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetAvailableFaresWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetCalendarFares(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetCalendarFaresWCF: " + E.ToString());
      }
      return nResult;
    }


    public int GetPaymentMethods(string TransactionID, out PaymentMethod[] Responses, DetailRequest Request, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetPaymentMethods(TransactionID, out Responses, Request, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetPaymentMethodsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetBoardingDetails(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetBoardingDetailsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetSeatMaps(string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetSeatMaps(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetSeatMapsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetAdditionalServices(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetAdditionalServicesWCF: " + E.ToString());
      }

      return nResult;
    }


    public int GetFareRules(string TransactionID, string FareIdentifier, out string FareRule, string LanguageCode, Agent AgentID, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      FareRule = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetFareRules(TransactionID, FareIdentifier, out FareRule, LanguageCode, AgentID, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetFareRulesWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetTermsAndConditions(string TransactionID, out string TermsAndConditions, string CarrierCode, string LanguageCode, Agent AgentID, out string[] TermsAndConditionsUrls, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      TermsAndConditions = null;
      TermsAndConditionsUrls = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetTermsAndConditions(TransactionID, out TermsAndConditions, CarrierCode, LanguageCode, AgentID, out TermsAndConditionsUrls, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetTermsAndConditionsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetSummaryLinkPage(string TransactionID, SummaryRequest Request, out string LinkToSummaryPage, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      LinkToSummaryPage = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetSummaryLinkPage(TransactionID, Request, out LinkToSummaryPage, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetSummaryLinkPageWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetFareQuote(string TransactionID, BookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetFareQuote(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetFareQuoteWCF: " + E.ToString());
      }

      return nResult;
    }


    public int BookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.BookFlight(TransactionID, FlightToBook, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "BookFlightWCF: " + E.ToString());
      }

      return nResult;
    }

    public int BookExternalFlight(string TransactionID, ExternalBookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.BookExternalFlight(TransactionID, FlightToBook, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "BookFlightWCF: " + E.ToString());
      }

      return nResult;
    }


    public int GetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      ResponsePNR = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetPNR(TransactionID, Request, out ResponsePNR, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetPNRWCF: " + E.ToString());
      }

      return nResult;
    }

    public int ConfirmBooking(string TransactionID, ConfirmBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.ConfirmBooking(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "ConfirmBookingWCF: " + E.ToString());
      }
      return nResult;
    }

    public int ModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.ModifyBooking(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "ModifyBookingWCF: " + E.ToString());
      }

      return nResult;
    }

		public int NameChange(string TransactionID, NameChangeRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
		{
			int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
			Response = null;
			ResponseInfo = null;

			try
			{
				nResult = m_WebFareEngine.NameChange(TransactionID, Request, out Response, out ResponseInfo);
			}
			catch (Exception E)
			{
				LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "NameChangeWCF: " + E.ToString());
			}

			return nResult;
		}

		public int ReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.ReBookFlight(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "ReBookFlightWCF: " + E.ToString());
      }

      return nResult;
    }


    public int CancelBooking(string TransactionID, CancelRequest Request, out Surcharge CancelFee, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      CancelFee = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.CancelBooking(TransactionID, Request, out CancelFee, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "CancelBookingWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetVersions(string TransactionID, out VersionResponse Response)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;

      try
      {
        nResult = m_WebFareEngine.GetVersions(TransactionID, out Response);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetVersionsWCF: " + E.ToString());
      }

      return nResult;
    }
  }


  [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall, IncludeExceptionDetailInFaults = true, ConcurrencyMode = ConcurrencyMode.Multiple)]
  public class CompressedWebFareWCF : IWebFares
  {

    private WebFareEngine m_WebFareEngine = null;

    public CompressedWebFareWCF()
    {
      m_WebFareEngine = new WebFareEngine();
    }

    public int GetRoutings(string TransactionID, string Origin, string Destination, out Routing[] RoutingResponse, string CarrierCode, Agent[] Agents, int ReturnCarrierOnly, out ResponseInfoDetails ResponseInfo)
    {

      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      RoutingResponse = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetRoutings(TransactionID, Origin, Destination, out RoutingResponse, CarrierCode, Agents, ReturnCarrierOnly, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetRoutingsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetAvailableFares(string TransactionID, FaresRequest Request, out ResponseFare[] Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetAvailableFares(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetAvailableFaresWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetCalendarFares(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetCalendarFaresWCF: " + E.ToString());
      }
      return nResult;
    }


    public int GetPaymentMethods(string TransactionID, out PaymentMethod[] Responses, DetailRequest Request, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetPaymentMethods(TransactionID, out Responses, Request, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetPaymentMethodsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetBoardingDetails(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetBoardingDetailsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetSeatMaps(string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetSeatMaps(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetSeatMapsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetAdditionalServices(TransactionID, Request, out Responses, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetAdditionalServicesWCF: " + E.ToString());
      }

      return nResult;
    }


    public int GetFareRules(string TransactionID, string FareIdentifier, out string FareRule, string LanguageCode, Agent AgentID, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      FareRule = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetFareRules(TransactionID, FareIdentifier, out FareRule, LanguageCode, AgentID, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetFareRulesWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetTermsAndConditions(string TransactionID, out string TermsAndConditions, string CarrierCode, string LanguageCode, Agent AgentID, out string[] TermsAndConditionsUrls, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      TermsAndConditions = null;
      TermsAndConditionsUrls = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetTermsAndConditions(TransactionID, out TermsAndConditions, CarrierCode, LanguageCode, AgentID, out TermsAndConditionsUrls, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetTermsAndConditionsWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetSummaryLinkPage(string TransactionID, SummaryRequest Request, out string LinkToSummaryPage, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      LinkToSummaryPage = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetSummaryLinkPage(TransactionID, Request, out LinkToSummaryPage, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetSummaryLinkPageWCF: " + E.ToString());
      }

      return nResult;
    }


    public int GetFareQuote(string TransactionID, BookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetFareQuote(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetFareQuoteWCF: " + E.ToString());
      }

      return nResult;
    }


    public int BookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.BookFlight(TransactionID, FlightToBook, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "BookFlightWCF: " + E.ToString());
      }

      return nResult;
    }

    public int BookExternalFlight(string TransactionID, ExternalBookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.BookExternalFlight(TransactionID, FlightToBook, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "BookFlightWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      ResponsePNR = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.GetPNR(TransactionID, Request, out ResponsePNR, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetPNRWCF: " + E.ToString());
      }

      return nResult;
    }

    public int ConfirmBooking(string TransactionID, ConfirmBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.ConfirmBooking(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "ConfirmBookingWCF: " + E.ToString());
      }
      return nResult;
    }


    public int ModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.ModifyBooking(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "ModifyBookingWCF: " + E.ToString());
      }

      return nResult;
    }

		public int NameChange(string TransactionID, NameChangeRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
		{
			int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
			Response = null;
			ResponseInfo = null;

			try
			{
				nResult = m_WebFareEngine.NameChange(TransactionID, Request, out Response, out ResponseInfo);
			}
			catch (Exception E)
			{
				LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "NameChangeWCF: " + E.ToString());
			}

			return nResult;
		}

		public int ReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.ReBookFlight(TransactionID, Request, out Response, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "ReBookFlightWCF: " + E.ToString());
      }

      return nResult;
    }

    public int CancelBooking(string TransactionID, CancelRequest Request, out Surcharge CancelFee, out ResponseInfoDetails ResponseInfo)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      CancelFee = null;
      ResponseInfo = null;

      try
      {
        nResult = m_WebFareEngine.CancelBooking(TransactionID, Request, out CancelFee, out ResponseInfo);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "CancelBookingWCF: " + E.ToString());
      }

      return nResult;
    }

    public int GetVersions(string TransactionID, out VersionResponse Response)
    {
      int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;

      try
      {
        nResult = m_WebFareEngine.GetVersions(TransactionID, out Response);
      }
      catch (Exception E)
      {
        LogFileWriter.LogWriter.AddToLog("WebFareServer", "ERROR", TransactionID, "GetVersionsWCF: " + E.ToString());
      }

      return nResult;
    }

  }

}