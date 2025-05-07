using System;
using LogFileWriter;
using WebFareGeneral;
using System.Xml;
using System.Xml.Serialization;
using System.IO;
using System.Text.RegularExpressions;
using System.Text;
using WebFareServer42.InfoService;

namespace WebFareServer
{

  public class XMLTracer
  {
    int m_nWantTrace;
    int m_nThreadID;
    string m_szLogPath;
    string m_szLogName;


    public XMLTracer()
    {
      m_nWantTrace = 0;
      m_nThreadID = 0;
      m_szLogPath = "";
      m_szLogName = "XMLTracer";
    }


    #region Auxilliary functions

    public void SetGlobals(int nTraceValue, string szLogPath, string szLogName, int nThreadID)
    {
      m_nWantTrace = nTraceValue;
      m_szLogPath = szLogPath;
      m_szLogName = szLogName;
      m_nThreadID = nThreadID;
    }

    public static string Serialize(int threadID, Type type, Object obj, bool trace = true)
    {
      try
      {
        if (obj != null)
        {
          XmlSerializer s = new XmlSerializer(type);
          StringBuilder sb = new StringBuilder();
          TextWriter tw = new StringWriter(sb);
          s.Serialize(tw, obj);
          string szXml = sb.ToString();
          CleanXml(ref szXml, threadID, trace);
          return szXml;
        }
      }
      catch (Exception ex)
      {
      }
      return "";
    }

    public static string Serialize(int threadID, Type type, Object obj, int nResult)
    {
      try
      {
        if (obj != null)
        {
          string szXml = Serialize(threadID, type, obj);
          SetResult(ref szXml, nResult);
          return szXml;
        }
      }
      catch (Exception ex)
      {
      }
      return "";
    }


    static void CleanXml(ref string szXml, int threadID, bool trace)
    {
      szXml = Regex.Replace(szXml, @"<\?.*?\?>", "");
      szXml = Regex.Replace(szXml, @"xmlns\:[^\s^>]+", "", RegexOptions.Singleline);
      szXml = Regex.Replace(szXml, @"\r\n", "");
      if (trace)
        szXml = " " + threadID + " TRACE:  " + szXml;
    }

    static void SetResult(ref string szXml, int nResult)
    {
      string[] szTemp = Regex.Split(szXml, @"(<\w+?) (.+)");
      if (szTemp.Length > 2)
        szXml = szTemp[0] + szTemp[1] + @" Result=""" + nResult + @"""" + szTemp[2];
    }

    string MaskData(string xmlRequest)
    {
      string[] temp = Regex.Split(xmlRequest, @"CCOrBankAccountNumber=.([\d\w]+)");
      if (temp.Length > 1 && !string.IsNullOrEmpty(temp[1]))
        xmlRequest = xmlRequest.Replace("\"" + temp[1] + "\"", "\"" + "".PadRight(temp[1].Length, 'X') + "\"");
      temp = Regex.Split(xmlRequest, @"CCSwitchIssueNumberOrCVC=.([\d]+)");
      if (temp.Length > 1 && !string.IsNullOrEmpty(temp[1]))
        xmlRequest = xmlRequest.Replace("\"" + temp[1] + "\"", "\"" + "".PadRight(temp[1].Length, 'X') + "\"");
      temp = Regex.Split(xmlRequest, @"BankCodeNumber=.([\d]+)");
      if (temp.Length > 1 && !string.IsNullOrEmpty(temp[1]))
        xmlRequest = xmlRequest.Replace("\"" + temp[1] + "\"", "\"" + "".PadRight(temp[1].Length, 'X') + "\"");
      return xmlRequest;
    }


    #endregion


    #region WriteXML

    public void WriteFaresRequest(string TransactionID, int threadID, FaresRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(FaresRequest), Request));
      }
      catch
      {
      }
    }

    public void WriteFaresResponses(string TransactionID, int threadID, ResponseFare[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(ResponseFare[]), Responses, nResult));
      }
      catch
      {
      }
    }

    public void WriteCalendarResponses(string TransactionID, int threadID, CalendarResponse[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(CalendarResponse[]), Responses, nResult));
      }
      catch
      {
      }
    }

    public void WriteRoutingRequest(string TransactionID, int threadID, string Origin, string Destination, string CarrierCode, Agent[] Agents, int ReturnCarrierOnly)
    {
      try
      {
        RoutingRequest Request = new RoutingRequest(Origin, Destination, CarrierCode, ReturnCarrierOnly, Agents);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(RoutingRequest), Request));
      }
      catch
      {
      }
    }


    public class RoutingRequest
    {
      public RoutingRequest()
      { }

      public RoutingRequest(string Origin, string Destination, string CarrierCode, int ReturnCarrierOnly, Agent[] Agents)
      {
        this.Origin = Origin;
        this.Destination = Destination;
        this.CarrierCode = CarrierCode;
        this.ReturnCarrierOnly = ReturnCarrierOnly;
        this.Agents = Agents;
      }

      [XmlAttribute]
      public string Origin;
      [XmlAttribute]
      public string Destination;
      [XmlAttribute]
      public string CarrierCode;
      [XmlAttribute]
      public int ReturnCarrierOnly;
      public Agent[] Agents;
    }

    public void WriteRoutingResponse(string TransactionID, int threadID, Routing[] Routings, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Debug", TransactionID, Serialize(threadID, typeof(Routing[]), Routings, nResult));
      }
      catch
      {
      }
    }

    public void WriteRuleRequest(string TransactionID, int threadID, string FareIdentifier, Agent AgentID)
    {
      try
      {
        RuleRequest Request = new RuleRequest(FareIdentifier, AgentID);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(RuleRequest), Request));
      }
      catch
      {
      }
    }


    public class RuleRequest
    {
      public RuleRequest()
      { }

      public RuleRequest(string FareIdentifier, Agent AgentID)
      {
        this.FareIdentifier = FareIdentifier;
        this.AgentID = AgentID;
      }

      [XmlAttribute]
      public string FareIdentifier;
      public Agent AgentID;
    }

    public void WriteRuleResponse(string TransactionID, int threadID, string Rule, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, " " + threadID + " TRACE:  <RuleResponse  Result=\"" + nResult + "\"  Rule=\"" + Rule + "\"  />");
      }
      catch
      {
      }
    }

    public void WriteTermsAndConditionsRequest(string TransactionID, int threadID, string CarrierCode, string LanguageCode, Agent AgentID)
    {
      try
      {
        TermsAndConditionsRequest Request = new TermsAndConditionsRequest(CarrierCode, LanguageCode, AgentID);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(TermsAndConditionsRequest), Request));
      }
      catch
      {
      }
    }


    public class TermsAndConditionsRequest
    {
      public TermsAndConditionsRequest()
      {
      }

      public TermsAndConditionsRequest(string CarrierCode, string LanguageCode, Agent AgentID)
      {
        this.CarrierCode = CarrierCode;
        this.LanguageCode = LanguageCode;
        this.AgentID = AgentID;
      }

      [XmlAttribute]
      public string CarrierCode;
      [XmlAttribute]
      public string LanguageCode;
      public Agent AgentID;
    }


    public void WriteTermsAndConditionsResponse(string TransactionID, int threadID, string TermsAndConditions, string[] TermsAndConditionURLS, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Debug", TransactionID, Serialize(threadID, typeof(string[]), TermsAndConditionURLS, nResult));
      }
      catch
      {
      }
    }

    public void WritePaymentMethodsRequest(string TransactionID, int threadID, DetailRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(DetailRequest), Request));
      }
      catch
      {
      }
    }
    public void WritePaymentMethodsResponse(string TransactionID, int threadID, string CarrierCode, PaymentMethod[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(PaymentMethod[]), Responses, nResult));
      }
      catch (Exception e)
      {

      }
    }

    public void WriteBoardingDetailsRequest(string TransactionID, int threadID, DetailRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(DetailRequest), Request));
      }
      catch
      {
      }
    }

    public void WriteBoardingDetailsResponse(string TransactionID, int threadID, BoardingDetails[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(BoardingDetails[]), Responses, nResult));
      }
      catch
      {
      }
    }


    public void WriteSeatMapsRequest(string TransactionID, int threadID, SeatMapRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(SeatMapRequest), Request));
      }
      catch
      {
      }
    }

    public void WriteSeatMapsResponse(string TransactionID, int threadID, SeatMap[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(SeatMap[]), Responses, nResult));
      }
      catch
      {
      }
    }

    public void WriteAdditionalServicesRequest(string TransactionID, int threadID, ServiceRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(ServiceRequest), Request));
      }
      catch
      {
      }
    }

    public void WriteAdditionalServicesResponse(string TransactionID, int threadID, ServiceResponse[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(ServiceResponse[]), Responses, nResult));
      }
      catch
      {
      }
    }


    public void WriteSummaryLinkPageRequest(string TransactionID, int threadID, SummaryRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(SummaryRequest), Request));
      }
      catch
      {
      }
    }

    public void WriteSummaryLinkPageResponse(string TransactionID, int threadID, string LinkToSummaryPage, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, " " + threadID + " TRACE:  <SummaryLinkPageResponse  Result=\"" + nResult + "\"  LinkToSummaryPage=\"" + LinkToSummaryPage + "\"  />");
      }
      catch
      {
      }
    }

    public string WriteBookingRequest(string TransactionID, int threadID, BookingRequest Request)
    {
      string xmlRequest = "";
      try
      {
        xmlRequest = Serialize(threadID, typeof(BookingRequest), Request);
        xmlRequest = MaskData(xmlRequest);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlRequest);
      }
      catch
      {
      }
      return xmlRequest;
    }


    public void WriteExternalBookingRequest(string TransactionID, int threadID, ExternalBookingRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(ExternalBookingRequest), Request));
      }
      catch
      {
      }
    }


    public string WriteBookingResponse(string TransactionID, int threadID, BookingResponse Response, int nResult)
    {
      string xmlResponse = "";
      try
      {
        xmlResponse = Serialize(threadID, typeof(BookingResponse), Response, nResult);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlResponse);
      }
      catch
      {
      }
      return xmlResponse;
    }

    public string WriteConfirmBookingRequest(string TransactionID, int threadID, ConfirmBookingRequest Request)
    {
      string xmlRequest = "";
      try
      {
        xmlRequest = Serialize(threadID, typeof(ConfirmBookingRequest), Request);
        xmlRequest = MaskData(xmlRequest);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlRequest);
      }
      catch
      {
      }
      return xmlRequest;
    }

    public void WriteGetPNRRequest(string TransactionID, int threadID, BookingIdentifier Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(BookingIdentifier), Request));
      }
      catch
      {
      }
    }

    public void WriteGetPNRResponse(string TransactionID, int threadID, PNR Response, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(PNR), Response, nResult));
      }
      catch
      {
      }
    }


    public void WriteSetAPISRequest(string TransactionID, int threadID, APISRequest Request)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(APISRequest), Request));
      }
      catch
      {
      }
    }


    public void WriteSetAPISResponse(string TransactionID, int threadID, APISResponse[] Responses, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(APISResponse[]), Responses, nResult));
      }
      catch
      {
      }
    }

    public string WriteModifyBookingRequest(string TransactionID, int threadID, ModifyBookingRequest Request)
    {
      string xmlRequest = "";
      try
      {
        xmlRequest = Serialize(threadID, typeof(ModifyBookingRequest), Request);
        xmlRequest = MaskData(xmlRequest);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlRequest);
      }
      catch
      {
      }
      return xmlRequest;
    }

		public string WriteNameChangeRequest(string TransactionID, int threadID, NameChangeRequest Request)
		{
			string xmlRequest = "";
			try
			{
				xmlRequest = Serialize(threadID, typeof(NameChangeRequest), Request);
				xmlRequest = MaskData(xmlRequest);
				LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlRequest);
			}
			catch
			{
			}
			return xmlRequest;
		}

		public string WriteReBookFlightRequest(string TransactionID, int threadID, ReBookRequest Request)
    {
      string xmlRequest = "";
      try
      {
        xmlRequest = Serialize(threadID, typeof(ReBookRequest), Request);
        xmlRequest = MaskData(xmlRequest);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlRequest);
      }
      catch
      {
      }
      return xmlRequest;
    }


    public string WriteReBookFlightResponse(string TransactionID, int threadID, ReBookResponse Response, int nResult)
    {
      string xmlResponse = "";
      try
      {
        xmlResponse = Serialize(threadID, typeof(ReBookResponse), Response, nResult);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlResponse);
      }
      catch
      {
      }
      return xmlResponse;
    }

    public string WriteCancelBookingRequest(string TransactionID, int threadID, CancelRequest Request)
    {
      string xmlRequest = "";
      try
      {
        xmlRequest = Serialize(threadID, typeof(CancelRequest), Request);
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, xmlRequest);
      }
      catch
      {
      }
      return xmlRequest;
    }


    public void WriteCancelBookingResponse(string TransactionID, int threadID, Surcharge Response, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(Surcharge), Response, nResult));
      }
      catch
      {
      }
    }


    public void WriteGetVersionsResponse(string TransactionID, int threadID, VersionResponse Response, int nResult)
    {
      try
      {
        LogWriter.AddToLog(m_szLogName, "Trace", TransactionID, Serialize(threadID, typeof(VersionResponse), Response, nResult));
      }
      catch
      {
      }
    }

    #endregion

  }
}