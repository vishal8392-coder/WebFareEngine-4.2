//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.2.4.15   2025-04-24   IP          Logging was updated (Start/Finish) in all Internal function
//   4.2.3.14   2023-11-10   IP          AddErrorToResponseInfo bugfixed
//   4.2.3.13   2023-09-26   IP          AddErrorToResponseInfo fuctions
//   4.2.3.12   2022-03-03   IP          InternalModifyBooking FillPhoneFields is optional
//   4.2.3.11   2021-09-27   IP          Start Getfares threads by CorporateCodes too if Request WithoutLogin == 1 and there are CorporateCodes in the Agent
//   4.2.1.10   2021-05-03   IP          Don't call FillPhoneFields in InternalGetFareQuote if ContactAddress/InvoiceAddress doesn't exist 
//   4.2.1.9    2020-01-04   IP          FillPhoneCodes in InternalGetFareQuote
//   4.2.1.8    2020-11-11   AK          CancelBooking new logfile parameter
//   4.2.1.7    2020-11-10   AK          Added logfile to GetFareQuote
//   4.2.1.6    2020-10-15   AK          LastResponse improvements for booking functions 
//   4.2.0.5    2020-09-15   IP          BuildOandDs(): filtering by RoutingTypeFlag
//   4.2.0.4    2020-09-02   AK          Fill SegmentID in GetPNR
//   4.2.0.3    2020-08-31   IP          Fill new ResponseLegs in CalendarResponses
//   4.2.0.2    2020-08-13   IP          Update MajorCarrier, LegID and SegmentID in ResponseFare
//   4.2.0.1    2020-04-30   IP          Fill old fields for GetFareQuote                                       
//   4.2.0.0    2020-04-29   IP          First release for WFE 4.2                                       
//==============================================================================================================

using System;
using System.EnterpriseServices;
using WebFarePluginSDK;
using WebFareGeneral;
using System.Collections;
using System.Collections.Generic;
using LogFileWriter;
using System.Threading;
using System.Threading.Tasks;
using WebFareCache;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Linq;

#pragma warning disable

[assembly: ApplicationActivation(ActivationOption.Server)]
[assembly: ApplicationAccessControl(false)]
[assembly: ApplicationName("WebFareEngine")]
[assembly: CLSCompliant(true)]

namespace WebFarePlugin
{
  #region Advanced attributes...	

  [ObjectPooling(Enabled = true, MinPoolSize = 20, MaxPoolSize = 200, CreationTimeout = 20000)]
  [EventTrackingEnabled(true)] // else we dont see any statistics inside the component services	
  [JustInTimeActivationAttribute(true)]
  [MustRunInClientContext(false)]
  #endregion

  /// <summary>
  /// This should be the BASE class for ALL plugins
  /// </summary>

  public abstract class WebFareBasePlugin : IWebFarePlugins
  {
    // Read only members - for the response only
    protected ArrayList m_Responses = null;
    protected int m_ErrorCode = 0;

    // Write only members
    // Request class of GetAvailableFares
    protected FaresRequest m_Request = null;
    // Filter parameter for GetRoutings
    protected string m_szOrigin = "";
    protected string m_szDestination = "";

    protected string m_TransactionID = "<unknown>";
    protected Agent[] m_Agents = null;

    // General, as read from the configuration file of the server
    protected string m_szCarrierURL = "";
    protected string m_szCarrierCode = "";
    protected int m_nTimeout = 10;
    protected int m_nFareIncludesTax = 0;
    protected string[] m_TermsURLs;
    protected string m_szLogFilePath = "";
    protected int m_nSecureBooking = 1;
    protected int m_nConfirmBooking = 0;
    protected int m_nMustRegister = 0;
    protected string[] m_PluginSpecifics = null;
    protected int m_nEvaluatedPayment = 0;
    protected int m_nTraceLevel = 0;
    protected int m_nStrictCurrency = 0;

    private string m_prebookLogLevel = "Info";
    private string m_bookLogLevel = "Info";

    public int ErrorCode
    {
      get { return m_ErrorCode; }
    }

    public ArrayList PluginResponses
    {
      get { return m_Responses; }
    }

    public string CarrierCode
    {
      get
      {
        return m_szCarrierCode;
      }
    }

    public string Origin
    {
      set
      {
        m_szOrigin = value;
      }
      get { return m_szOrigin; }
    }

    public string Destination
    {
      set
      {
        m_szDestination = value;
      }
      get { return m_szDestination; }
    }

    public FaresRequest AvailFaresRequest
    {
      set
      {
        m_Request = value;
      }
      get { return m_Request; }
    }

    public string TransactionID
    {
      set
      {
        m_TransactionID = value;
      }
      get { return m_TransactionID; }
    }

    public Agent[] Agents
    {
      set
      {
        m_Agents = value;
      }
      get { return m_Agents; }
    }


    /// <summary>
    /// Function to create a new instcance of a plugin specific getfares object
    /// </summary>
    protected abstract WebFareBaseGetFares NewGetFaresInstance();

    /// <summary>
    /// Function to create a new instance of a plugin specific aux object
    /// </summary>
    protected abstract WebFareBaseAux NewAuxInstance();

    /// <summary>
    /// Function to create a new instance of a plugin specific booking object
    /// </summary>
    protected abstract WebFareBaseBook NewBookInstance();

    // Return the type of the plugin.
    public abstract string TypeName { get; }

    /// <summary>
    /// Function to get the Version of the Plugin
    /// </summary>
    /// <param name="Responses">OUT: true if is an API Plugin, false if it is a Screen Plugin</param>
    /// <returns>the version of the Plugin</returns>
    public abstract string GetVersion(out bool IsAPIPlugin);


    #region Virtual functions to override if neccessary

    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public void SetConfiguration(string szCarrierCode, string szCarrierURL, int nHTTPTimeout,
                                  int nFaresIncludeTaxes, string[] TermsAndConditionsURLs, string szLogFilePath,
                                  int nSecureBooking, int nConfirmBooking, int nMustRegister, string[] PluginSpecifics,
                                  int nEvaluatedPayment, int nTraceLevel, int nStrictCurrency)
    {
      m_nTraceLevel = nTraceLevel;
      m_szCarrierCode = szCarrierCode;
      m_szCarrierURL = szCarrierURL;
      m_nTimeout = nHTTPTimeout;
      m_nFareIncludesTax = nFaresIncludeTaxes;
      m_TermsURLs = TermsAndConditionsURLs;
      m_szLogFilePath = szLogFilePath;
      LogWriter.SetLogLevel(szCarrierCode, m_nTraceLevel);

      m_nEvaluatedPayment = nEvaluatedPayment;
      m_nSecureBooking = nSecureBooking;
      m_nConfirmBooking = nConfirmBooking;
      m_nMustRegister = nMustRegister;
      m_nStrictCurrency = nStrictCurrency;

      if (PluginSpecifics != null)
      {
        // Setting the default
        m_PluginSpecifics = new string[20] { "ADT", "+", "", "0", "0", "FEUR", "", "", "0", "GET", "", ".", "", "", "", "", "", "", "", "" };
        if (PluginSpecifics.Length < m_PluginSpecifics.Length)
        {
          for (int i = 0; i < PluginSpecifics.Length; i++)
            m_PluginSpecifics[i] = PluginSpecifics[i];
        }
        else
          m_PluginSpecifics = PluginSpecifics;
      }
      else
        m_PluginSpecifics = PluginSpecifics;

      WebFareProxy.SetCarrierProxy(szCarrierCode, PluginSpecifics?.ElementAtOrDefault(13), PluginSpecifics?.ElementAtOrDefault(14), PluginSpecifics?.ElementAtOrDefault(15));
    }

    public void InitCache(int nRoutingCacheTimeout, int nTermsCacheTimeout, int nPaymentCacheTimeout, int nBoardingCacheTimeout, string szCacheURI, string szCacheIP, int nCachePort)
    {
      m_nRoutingCacheTimeout = nRoutingCacheTimeout;
      m_nTermsCacheTimeout = nTermsCacheTimeout;
      m_nPaymentCacheTimeout = nPaymentCacheTimeout;
      m_nBoardingCacheTimeout = nBoardingCacheTimeout;
    }



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual void InternalGetRoutings()
    {
      // Defaulting the error code to Unhandled exception
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;

      // Creating the response array
      m_Responses = new ArrayList();

      string method = "GetRoutings", agent = WebFareBaseAux.GetAgent(m_szCarrierCode, m_Agents)?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, m_TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        // Calling the function to retrieve the routings
        m_ErrorCode = AuxRequests.GetRouting(m_szCarrierURL, m_szCarrierCode, m_TransactionID, m_szOrigin, m_szDestination, ref m_Responses, m_nTimeout, GetCache(), m_PluginSpecifics, m_Agents);
      }
      catch (Exception ex)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, m_TransactionID, method, $"Error: {ex.ToString()}");
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, m_TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual void InternalGetAvailableFares()
    {
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      m_Responses = new ArrayList();

      string method = "GetFares", agent = WebFareBaseAux.GetAgent(m_szCarrierCode, m_Request.Agents)?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, m_TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        if (m_Request != null)
        {
          GetFares(false);
        }
        else
          m_ErrorCode = WebFareErrors.ERR_AVAILFARESREQUEST_IS_MISSING;
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, m_TransactionID, method, $"Error: {e.ToString()}");
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, m_TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }
    }


    public virtual int InternalGetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] calendars)
    {
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      calendars = null;
      m_Responses = new ArrayList();

      string method = "GetCalendarFares", agent = WebFareBaseAux.GetAgent(m_szCarrierCode, m_Request.Agents)?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, m_TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        if (m_Request != null)
        {
          GetFares(true);
          if (m_ErrorCode > 0 && m_Responses != null && m_Responses.Count > 0)
            calendars = (CalendarResponse[])m_Responses.ToArray(typeof(CalendarResponse));
        }
        else
          m_ErrorCode = WebFareErrors.ERR_AVAILFARESREQUEST_IS_MISSING;
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, m_TransactionID, method, $"Error: {e.ToString()}");
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, m_TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }
      return m_ErrorCode;
    }


    void GetFares(bool IsCalendarFares)
    {

      try
      {
        // Copy new FaresRequestLeg parameters to the old Outbound/Inbound request parameters
        FaresRequestLeg leg;
        if ((leg = m_Request.RequestLegs?.ElementAtOrDefault(0)) != null)
        {
          m_Request.MultiDepartureCodesOut = (string[])leg.MultiDepartureCodes.Clone();
          m_Request.MultiArrivalCodesOut = (string[])leg.MultiArrivalCodes.Clone();
          m_Request.DepartureDateOut = leg.DepartureDate;
          m_Request.DepartureTimeOut = leg.DepartureTime;
          m_Request.ArrivalDateOut = leg.ArrivalDate;
          m_Request.ArrivalTimeOut = leg.ArrivalTime;
          m_Request.CheckAheadOut = leg.CheckAhead;
          m_Request.CheckBackOut = leg.CheckBack;
          m_Request.TimeWindowOut = leg.TimeWindow;
          m_Request.DepartureRadius = leg.DepartureRadius;
          m_Request.ArrivalRadius = leg.ArrivalRadius;
          m_Request.CabinClass = leg.CabinClass;
          m_Request.ReturnDirectFlightsOnly = leg.ReturnDirectFlightsOnly;
        }
        if ((leg = m_Request.RequestLegs?.ElementAtOrDefault(1)) != null)
        {
          m_Request.MultiDepartureCodesIn = (string[])leg.MultiDepartureCodes.Clone();
          m_Request.MultiArrivalCodesIn = (string[])leg.MultiArrivalCodes.Clone();
          m_Request.DepartureDateIn = leg.DepartureDate;
          m_Request.DepartureTimeIn = leg.DepartureTime;
          m_Request.ArrivalDateIn = leg.ArrivalDate;
          m_Request.ArrivalTimeIn = leg.ArrivalTime;
          m_Request.CheckAheadIn = leg.CheckAhead;
          m_Request.CheckBackIn = leg.CheckBack;
          m_Request.TimeWindowIn = leg.TimeWindow;
        }

        List<string[]> DeparturePack = null;
        SortedList ErrorList = new SortedList();

        int nTimeOut = m_Request.TimeOut > 0 ? m_Request.TimeOut : m_nTimeout;
        if (nTimeOut > 1)
          nTimeOut -= 1;
        var cts = nTimeOut > 0 ? new CancellationTokenSource(nTimeOut * 1000) : new CancellationTokenSource();

        if (BuildOandDs(m_Request, out DeparturePack) > 0)
        {
          if (cts.IsCancellationRequested)
          {
            m_ErrorCode = WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;
            return;
          }

          ArrayList AgentPack = new ArrayList();
          bool bHasEmptyAgent = false;

          if (m_Request.Agents != null)
          {
            foreach (Agent A in m_Request.Agents)
            {
              if (A.CarrierCode == m_szCarrierCode)
              {
                if (A.Request_WithoutLogin < 2)
                {
                  if (A.Request_WithoutLogin == 1 && !string.IsNullOrWhiteSpace(A.CorporateCodes?.ElementAtOrDefault(0)))
                  {
                    AgentPack.Add(new Agent(A) { CorporateCodes = null });
                    foreach (string code in A.CorporateCodes)
                      AgentPack.Add(new Agent(A) { CorporateCodes = new string[] { code } });
                  }
                  else
                    AgentPack.Add(A);
                }
                if (A.Request_WithoutLogin > 0)
                  bHasEmptyAgent = true;
              }
            }
          }

          int nAgentCount = AgentPack.Count;
          if (nAgentCount == 0 || bHasEmptyAgent)
            nAgentCount++;

          try
          {
            List<WebFareBaseGetFares> Avails = new List<WebFareBaseGetFares>();
            WebFareBaseGetFares GetFares = null;
            Agent Agt = null;
            List<Task> tasks = new List<Task>();

            for (int a = 0; a < nAgentCount; a++)
            {
              if (a < AgentPack.Count)
                Agt = (Agent)AgentPack[a];
              else
                Agt = null;

              for (int i = 0; i < DeparturePack.Count; i++)
              {
                GetFares = NewGetFaresInstance();
                GetFares.Init(m_szCarrierURL, m_szCarrierCode, m_Request, nTimeOut, m_nFareIncludesTax, (string[])DeparturePack[i], GetCache(), m_PluginSpecifics, null, Agt, m_TransactionID, IsCalendarFares);
                GetFares.TimeoutToken = cts.Token;
                Avails.Add(GetFares);
                tasks.Add(Task.Factory.StartNew(GetFares.Execute));
              }
            }
            try
            {
              Task.WaitAll(tasks.ToArray(), cts.Token);
            }
            catch { }

            foreach (WebFareBaseGetFares avail in Avails)
            {
              ArrayList ResultList = null;
              int error = avail.GetResult(out ResultList);
              if (error > 0)
                m_Responses.AddRange(ResultList);
              else if (error < 0)
              {
                if (!ErrorList.ContainsKey(error))
                  ErrorList.Add(error, 1);
                else
                {
                  int nCount = (int)ErrorList[error] + 1;
                  ErrorList[error] = nCount;
                }
              }
            }

            // Copy old Outbound/Inbound Flight to new ResponseLegs
            if (IsCalendarFares)
            {
              foreach (CalendarResponse calResp in m_Responses)
              {
                if (calResp == null || calResp.CellFares.Length == 0)
                  continue;
                foreach (ResponseFare fare in calResp.CellFares)
                {
                  if (fare.ResponseLegs?.ElementAtOrDefault(0) == null)
                  {
                    List<FaresResponseLeg> legs = new List<FaresResponseLeg>();
                    for (int i = 0; i < 2; i++)
                    {
                      if (i == 1 && fare.FlightsIn?.ElementAtOrDefault(0) == null)
                        continue;
                      FaresResponseLeg tempLeg = new FaresResponseLeg()
                      {
                        Flights = i == 0 ? fare.FlightsOut : fare.FlightsIn,
                        FreeBaggage = i == 0 ? fare.FreeBaggageOut : fare.FreeBaggageIn,
                        Rules = fare.Rules,
                        IncludedServices = null
                      };
                      legs.Add(tempLeg);
                    }

                    fare.ResponseLegs = legs.ToArray();
                  }

                  //update LegIDs and SegmentIDs, MajorCarrier if required
                  for (int l = 0; l < fare.ResponseLegs.Length; l++)
                  {
                    if (string.IsNullOrWhiteSpace(fare.ResponseLegs[l].LegID))
                      fare.ResponseLegs[l].LegID = (l + 1).ToString();

                    foreach (Flight f in fare.ResponseLegs[l].Flights)
                    {
                      if (string.IsNullOrWhiteSpace(f.MajorCarrier))
                        f.MajorCarrier = fare.CarrierCode;

                      for (int s = 0; s < f.Segments.Length; s++)
                        if (f.Segments[s].SegmentID <= 0)
                          f.Segments[s].SegmentID = s + 1;
                    }
                  }
                }
              }
            }
            else
            {
              foreach (ResponseFare fare in m_Responses)
              {
                if (fare.ResponseLegs?.ElementAtOrDefault(0) == null)
                {
                  List<FaresResponseLeg> legs = new List<FaresResponseLeg>();
                  for (int i = 0; i < 2; i++)
                  {
                    if (i == 1 && fare.FlightsIn?.ElementAtOrDefault(0) == null)
                      continue;
                    FaresResponseLeg tempLeg = new FaresResponseLeg()
                    {
                      Flights = i == 0 ? fare.FlightsOut : fare.FlightsIn,
                      FreeBaggage = i == 0 ? fare.FreeBaggageOut : fare.FreeBaggageIn,
                      Rules = fare.Rules,
                      IncludedServices = null
                    };
                    legs.Add(tempLeg);
                  }

                  fare.ResponseLegs = legs.ToArray();
                }

                //update LegIDs and SegmentIDs, MajorCarrier if required
                for (int l = 0; l < fare.ResponseLegs.Length; l++)
                {
                  if (string.IsNullOrWhiteSpace(fare.ResponseLegs[l].LegID))
                    fare.ResponseLegs[l].LegID = (l + 1).ToString();

                  foreach (Flight f in fare.ResponseLegs[l].Flights)
                  {
                    if (string.IsNullOrWhiteSpace(f.MajorCarrier))
                      f.MajorCarrier = fare.CarrierCode;

                    for (int s = 0; s < f.Segments.Length; s++)
                      if (f.Segments[s].SegmentID <= 0)
                        f.Segments[s].SegmentID = s + 1;
                  }
                }

              }
            }
          }
          catch (Exception ex)
          {
          }

          m_ErrorCode = m_Responses.Count;
          if (m_ErrorCode < 1)
            m_ErrorCode = cts.IsCancellationRequested ? WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED : GetMostError(ErrorList);

        }
        else
          m_ErrorCode = 0;
      }
      catch (Exception ex)
      {
        LogFileWriter.LogWriter.AddToLog(WebFareBaseAux.CreateLogFile(m_szCarrierCode, "Error", m_TransactionID, WebFareBaseAux.GetAgent(m_szCarrierCode, m_Request.Agents)?.Agent_ID, "GetFares"), ex.ToString());
//        DumpToLog("GetAvailableFares: " + ex.ToString(), 1);
      }
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetFareRules(string TransactionID, string FareIdentifier, out string RuleResponse, string szLanguageCode, Agent AgentID, ref ResponseInfoDetails ResponseInfo)
    {
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      RuleResponse = "";
      FillVersion(ref ResponseInfo);

      string method = "GetFareRules", agent = AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        szLanguageCode = "";
        if ((FareIdentifier != null) && (FareIdentifier != ""))
        {
          string[] FareID = FareIdentifier.Split(new char[1] { '|' });
          if ((FareID != null) && (FareID.Length > 3))
            szLanguageCode = FareID[3];
        }
        // Calling the function to retrieve the routings
        m_ErrorCode = AuxRequests.GetFareRule(m_szCarrierURL, m_szCarrierCode, TransactionID, FareIdentifier, out RuleResponse, m_nTimeout, szLanguageCode, m_PluginSpecifics, AgentID);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetPaymentMethods(string TransactionID, DetailRequest Request, out PaymentMethod[] PaymentResponses, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      PaymentResponses = null;
      FillVersion(ref ResponseInfo);

      string method = "GetPaymentMethods", agent = Request?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = AuxRequests.GetPaymentMethods(m_szCarrierURL, m_szCarrierCode, TransactionID, Request, out PaymentResponses, m_nTimeout, GetCache(), m_PluginSpecifics, (m_nSecureBooking > 0), m_nEvaluatedPayment);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, ref ResponseInfoDetails ResponseInfo)
    {
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      FillVersion(ref ResponseInfo);

      string method = "GetBoardingDetails", agent = Request?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = AuxRequests.GetBoardingDetails(m_szCarrierURL, m_szCarrierCode, TransactionID, Request, out Responses, m_nTimeout, GetCache(), m_PluginSpecifics, (m_nSecureBooking > 0));
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetSeatMaps(string szTransactionID, SeatMapRequest Request, out SeatMap[] Response, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      FillVersion(ref ResponseInfo);

      string method = "GetSeatMaps", agent = string.IsNullOrWhiteSpace(Request?.BookingID?.ConfirmationKey) ? Request?.FareID?.AgentID?.Agent_ID : Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, szTransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;
        FillSeatMapRequest(ref Request);
        m_ErrorCode = AuxRequests.GetSeatMaps(m_szCarrierURL, m_szCarrierCode, szTransactionID, Request, out Response, m_nTimeout, m_PluginSpecifics);
        if (m_ErrorCode > 0)
          FillSeatMapPassengers(Request, ref Response);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, szTransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, szTransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }

    public virtual void FillSeatMapRequest(ref SeatMapRequest Request)
    {
      try
      {
        if (Request.Passengers?.ElementAtOrDefault(0) == null)
          Request.Passengers = new[] { new SeatMapPassenger("ADT", "") };
      }
      catch { }
    }

    public virtual void FillSeatMapPassengers(SeatMapRequest Request, ref SeatMap[] Responses)
    {
      if (Request.Passengers == null)
        return;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, ref ResponseInfoDetails ResponseInfo)
    {
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      FillVersion(ref ResponseInfo);

      string method = "GetAdditionalServices", agent = string.IsNullOrWhiteSpace(Request?.BookingID?.ConfirmationKey) ? Request?.FareID?.AgentID?.Agent_ID : Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = AuxRequests.GetAdditionalServices(m_szCarrierURL, m_szCarrierCode, TransactionID, Request, out Responses, m_nTimeout, GetCache(), m_PluginSpecifics);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, m_prebookLogLevel, agent, TransactionID, method, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetFareQuote(string TransactionID, BookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      BookResponse = null;
      FillVersion(ref ResponseInfo);

      string method = "GetFareQuote", agent = FlightToBook.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        if (FlightToBook == null)
          return m_ErrorCode = WebFareErrors.ERR_NO_BOOKING_REQUEST;

        //Fill old FlightIDOut/In
        if (FlightToBook.FlightIdentifiers?.ElementAtOrDefault(0) != null)
          FlightToBook.FlightIdentifierOut = FlightToBook.FlightIdentifiers[0];
        if (FlightToBook.FlightIdentifiers?.ElementAtOrDefault(1) != null)
          FlightToBook.FlightIdentifierIn = FlightToBook.FlightIdentifiers[1];
        //Fill old payment fields
        if (FlightToBook.Payment != null)
        {
          FlightToBook.PaymentIdentifier = FlightToBook.Payment.PaymentIdentifier;
          FlightToBook.CCOrBankAccountHolderFirstName = FlightToBook.Payment.CCOrBankAccountHolderFirstName;
          FlightToBook.CCOrBankAccountHolderLastName = FlightToBook.Payment.CCOrBankAccountHolderLastName;
          FlightToBook.CCOrBankAccountNumber = FlightToBook.Payment.CCOrBankAccountNumber;
          FlightToBook.CCExpiryDate = FlightToBook.Payment.CCExpiryDate;
          FlightToBook.CCSwitchIssueNumberOrCVC = FlightToBook.Payment.CCSwitchIssueNumberOrCVC;
          FlightToBook.CCUserName = FlightToBook.Payment.CCUserName;
          FlightToBook.CCPassword = FlightToBook.Payment.CCPassword;
          FlightToBook.BankCodeNumber = FlightToBook.Payment.BankCodeNumber;
          FlightToBook.CCOrBankCountryCode = FlightToBook.Payment.CCOrBankCountryCode;
          FlightToBook.BankName = FlightToBook.Payment.BankName;
        }
        //Fill old fields of pax
        if (FlightToBook.Passengers != null)
          foreach (Passenger pax in FlightToBook.Passengers)
          {
            if (pax.FrequentFlyerCards?.ElementAtOrDefault(0) != null)
            {
              pax.FrequentFlyerType = pax.FrequentFlyerCards[0].BonusProgramType;
              pax.FrequentFlyerNumber = pax.FrequentFlyerCards[0].BonusProgramNumber;
            }
            if (!string.IsNullOrWhiteSpace(pax.APISDetails?.PassportType))
              pax.IDCardType = pax.APISDetails.PassportType;
            if (!string.IsNullOrWhiteSpace(pax.APISDetails?.PassportNumber))
              pax.IDCardNumber = pax.APISDetails.PassportNumber;
          }

        if (FlightToBook.ContactAddress != null && !FillPhoneFields(ref FlightToBook.ContactAddress))
          return m_ErrorCode = WebFareErrors.ERR_INVALID_PHONE;
        if (FlightToBook.InvoiceAddress != null && !FillPhoneFields(ref FlightToBook.InvoiceAddress))
          return m_ErrorCode = WebFareErrors.ERR_INVALID_PHONE;

        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.GetFareQuote(m_szCarrierURL, m_szCarrierCode, TransactionID, FlightToBook, out BookResponse, m_nTimeout, m_PluginSpecifics, logFile);

      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, m_TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }




    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalBookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      BookResponse = null;
      FillVersion(ref ResponseInfo);

      string method = "BookFlight", agent = FlightToBook?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);

      try
      {
        if (FlightToBook == null)
          return m_ErrorCode = WebFareErrors.ERR_NO_BOOKING_REQUEST;

        LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion}) Name: {FlightToBook.ContactAddress?.LastName} EMail: {FlightToBook.ContactAddress?.EMail}");

        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        //Fill old FlightIDOut/In
        if (FlightToBook.FlightIdentifiers?.ElementAtOrDefault(0) != null)
          FlightToBook.FlightIdentifierOut = FlightToBook.FlightIdentifiers[0];
        if (FlightToBook.FlightIdentifiers?.ElementAtOrDefault(1) != null)
          FlightToBook.FlightIdentifierIn = FlightToBook.FlightIdentifiers[1];
        //Fill old payment fields
        if (FlightToBook.Payment != null)
        {
          FlightToBook.PaymentIdentifier = FlightToBook.Payment.PaymentIdentifier;
          FlightToBook.CCOrBankAccountHolderFirstName = FlightToBook.Payment.CCOrBankAccountHolderFirstName;
          FlightToBook.CCOrBankAccountHolderLastName = FlightToBook.Payment.CCOrBankAccountHolderLastName;
          FlightToBook.CCOrBankAccountNumber = FlightToBook.Payment.CCOrBankAccountNumber;
          FlightToBook.CCExpiryDate = FlightToBook.Payment.CCExpiryDate;
          FlightToBook.CCSwitchIssueNumberOrCVC = FlightToBook.Payment.CCSwitchIssueNumberOrCVC;
          FlightToBook.CCUserName = FlightToBook.Payment.CCUserName;
          FlightToBook.CCPassword = FlightToBook.Payment.CCPassword;
          FlightToBook.BankCodeNumber = FlightToBook.Payment.BankCodeNumber;
          FlightToBook.CCOrBankCountryCode = FlightToBook.Payment.CCOrBankCountryCode;
          FlightToBook.BankName = FlightToBook.Payment.BankName;
        }
        //Fill old fields of pax
        if (FlightToBook.Passengers != null)
          foreach (Passenger pax in FlightToBook.Passengers)
          {
            if (pax.FrequentFlyerCards?.ElementAtOrDefault(0) != null)
            {
              pax.FrequentFlyerType = pax.FrequentFlyerCards[0].BonusProgramType;
              pax.FrequentFlyerNumber = pax.FrequentFlyerCards[0].BonusProgramNumber;
            }
            else if (!string.IsNullOrWhiteSpace(pax.FrequentFlyerNumber))
              pax.FrequentFlyerCards = new BonusProgram[] { new BonusProgram() { BonusProgramType = pax.FrequentFlyerType, BonusProgramNumber = pax.FrequentFlyerNumber } };
            if (!string.IsNullOrWhiteSpace(pax.APISDetails?.PassportType))
              pax.IDCardType = pax.APISDetails.PassportType;
            if (!string.IsNullOrWhiteSpace(pax.APISDetails?.PassportNumber))
              pax.IDCardNumber = pax.APISDetails.PassportNumber;
          }


        if (!FillPhoneFields(ref FlightToBook.ContactAddress))
          return m_ErrorCode = WebFareErrors.ERR_INVALID_PHONE;
        if (!FillPhoneFields(ref FlightToBook.InvoiceAddress))
          return m_ErrorCode = WebFareErrors.ERR_INVALID_PHONE;

        BookRequest.TimeoutToken = (new CancellationTokenSource((FlightToBook.AlarmTimeout > 0 ? FlightToBook.AlarmTimeout : 120) * 1000)).Token;

        m_ErrorCode = BookRequest.BookFlight(m_szCarrierURL, m_szCarrierCode, TransactionID, FlightToBook, out BookResponse, m_nTimeout, m_nFareIncludesTax, m_nSecureBooking, m_nConfirmBooking, m_nMustRegister, logFile, m_PluginSpecifics, m_nStrictCurrency);
        SetLastResponse(TransactionID, ref ResponseInfo, logFile);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalBookExternalFlight(string TransactionID, ExternalBookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      BookResponse = null;
      FillVersion(ref ResponseInfo);

      string method = "BookExternalFlight", agent = FlightToBook?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);

      try
      {
        if (FlightToBook == null)
          return m_ErrorCode = WebFareErrors.ERR_NO_BOOKING_REQUEST;

        LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion}) Name: {FlightToBook.ContactAddress?.LastName} EMail: {FlightToBook.ContactAddress?.EMail}");

        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.BookExternalFlight(m_szCarrierURL, m_szCarrierCode, TransactionID, FlightToBook, out BookResponse, m_nTimeout, m_nFareIncludesTax, m_nSecureBooking, m_nConfirmBooking, m_nMustRegister, logFile, m_PluginSpecifics, m_nStrictCurrency);

      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      ResponsePNR = null;
      FillVersion(ref ResponseInfo);

      string method = "GetPNR", agent = Request?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        if (string.IsNullOrWhiteSpace(Request?.ConfirmationKey))
          return m_ErrorCode = WebFareErrors.ERR_NO_FILEKEY_RECEIVED;

        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.GetPNR(m_szCarrierURL, m_szCarrierCode, TransactionID, Request, out ResponsePNR, m_nTimeout, m_PluginSpecifics);

        //Fill new Flight members from obsolete fields
        if (ResponsePNR?.Flights?.ElementAtOrDefault(0) == null && ResponsePNR?.FlightOut != null)
        {
          List<Flight> fs = new List<Flight>() { ResponsePNR.FlightOut };
          if (ResponsePNR.FlightIn != null)
            fs.Add(ResponsePNR.FlightIn);
          ResponsePNR.Flights = fs.ToArray();
        }
        if (ResponsePNR?.Flights != null)
        {
          foreach (Flight f in ResponsePNR.Flights)
          {
            for (int s = 0; s < f.Segments.Length; s++)
              if (f.Segments[s].SegmentID <= 0)
                f.Segments[s].SegmentID = s + 1;
          }
        }
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalCancelBooking(string TransactionID, CancelRequest Request, out Surcharge CancelFee, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      CancelFee = null;
      FillVersion(ref ResponseInfo);

      string method = "CancelBooking", agent = Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        if (string.IsNullOrWhiteSpace(Request?.BookingID?.ConfirmationKey))
          return m_ErrorCode = WebFareErrors.ERR_NO_BOOKING_DATA;

        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.CancelBooking(m_szCarrierURL, m_szCarrierCode, TransactionID, m_nTimeout, m_PluginSpecifics, Request, out CancelFee, logFile);
        SetLastResponse(TransactionID, ref ResponseInfo, logFile);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalSetAPISInformation(string TransactionID, APISRequest Request, out APISResponse[] Responses, ref ResponseInfoDetails ResponseInfo)
    {
      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Responses = null;
      FillVersion(ref ResponseInfo);

      string method = "SetAPISInformation", agent = Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        if (Request == null)
          return WebFareErrors.ERR_INVALID_APIS_INFORMATION;
        if (Request.BookingID == null)
          return WebFareErrors.ERR_NO_BOOKING_DATA;

        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.SetAPISInfo(m_szCarrierURL, m_szCarrierCode, TransactionID, m_nTimeout, m_PluginSpecifics, Request, out Responses);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      FillVersion(ref ResponseInfo);

      string method = "ReBookFlight", agent = Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.ReBookFlight(m_szCarrierURL, m_szCarrierCode, TransactionID, m_nTimeout, m_PluginSpecifics, Request, out Response, logFile);
        if (m_ErrorCode < 0 && Request.RebookingMode == ReBookRequest.RebookingModeEnum.CONFIRM)
          SetLastResponse(TransactionID, ref ResponseInfo, logFile);

        if (m_ErrorCode >= 0)
        {
          if (Request.RebookingMode == ReBookRequest.RebookingModeEnum.QUERY && Response.QueryResponse != null)
          {
            foreach (ResponseFare fare in Response.QueryResponse)
            {
              if (fare.ResponseLegs?.ElementAtOrDefault(0) == null)
              {
                List<FaresResponseLeg> legs = new List<FaresResponseLeg>();
                FaresResponseLeg tempLeg = new FaresResponseLeg()
                {
                  LegID = Request.LegToModify.ToString(),
                  Flights = Request.LegToModify == 1 ? fare.FlightsOut : fare.FlightsIn,
                  FreeBaggage = Request.LegToModify == 1 ? fare.FreeBaggageOut : fare.FreeBaggageIn,
                  Rules = fare.Rules,
                  IncludedServices = null
                };
                foreach (Flight f in tempLeg.Flights)
                  for (int s = 0; s < f.Segments.Length; s++)
                    f.Segments[s].SegmentID = s + 1;
                legs.Add(tempLeg);

                fare.ResponseLegs = legs.ToArray();
              }
            }
          }
        }
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalConfirmBooking(string TransactionID, ConfirmBookingRequest Request, out BookingResponse Response, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      FillVersion(ref ResponseInfo);

      string method = "ConfirmBooking", agent = Request?.ConfirmationID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        if (!FillPhoneFields(ref Request.ConfirmationID.ContactPerson))
          return m_ErrorCode = WebFareErrors.ERR_INVALID_PHONE;

        BookRequest.TimeoutToken = (new CancellationTokenSource((Request.AlarmTimeout > 0 ? Request.AlarmTimeout : 120) * 1000)).Token;

        m_ErrorCode = BookRequest.ConfirmBooking(m_szCarrierURL, m_szCarrierCode, TransactionID, m_nTimeout, m_PluginSpecifics, Request, out Response, logFile);
        SetLastResponse(TransactionID, ref ResponseInfo, logFile);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse Response, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      FillVersion(ref ResponseInfo);

      string method = "ModifyBooking", agent = Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        if (Request.BookingID.ContactPerson?.Phones?.ElementAtOrDefault(0) != null && !FillPhoneFields(ref Request.BookingID.ContactPerson))
          return m_ErrorCode = WebFareErrors.ERR_INVALID_PHONE;

        m_ErrorCode = BookRequest.ModifyBooking(m_szCarrierURL, m_szCarrierCode, TransactionID, m_nTimeout, m_PluginSpecifics, Request, out Response, logFile);
        SetLastResponse(TransactionID, ref ResponseInfo, logFile);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalNameChange(string TransactionID, NameChangeRequest Request, out BookingResponse Response, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      Response = null;
      FillVersion(ref ResponseInfo);

      string method = "NameChange", agent = Request?.BookingID?.AgentID?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, agent, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        WebFareBaseBook BookRequest = NewBookInstance();
        BookRequest.ResponseInfo = ResponseInfo;
        BookRequest.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;

        m_ErrorCode = BookRequest.NameChange(m_szCarrierURL, m_szCarrierCode, TransactionID, m_nTimeout, m_PluginSpecifics, Request, out Response, logFile);
        SetLastResponse(TransactionID, ref ResponseInfo, logFile);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", agent, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    void SetLastResponse(string TransactionID, ref ResponseInfoDetails ResponseInfo, string logfile)
    {
      try
      {
        if (m_ErrorCode < 0)
        {
          string szLastResponse = WebFareBaseBook.GetLastResponse(TransactionID);
          if (ResponseInfo == null)
            ResponseInfo = new ResponseInfoDetails();
          AddErrorToResponseInfo(ResponseInfo, "LastResponse:" + szLastResponse);
        }
      }
      catch
      {
        LogWriter.AddToLog(logfile, "Storing the last page if the bookingresponse failed.");
      }
      finally
      {
        WebFareBaseBook.EraseLastResponse(TransactionID);
      }
    }



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetSummaryLinkPage(string TransactionID, SummaryRequest Request, out string LinkToSummaryPage, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      LinkToSummaryPage = "";
      FillVersion(ref ResponseInfo);

      if (Request == null)
        return WebFareErrors.ERR_NO_SUMMARY_REQUEST;

      try
      {
        // Creating an AuxEasyJet object, which is performing the action
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;
        m_ErrorCode = AuxRequests.GetSummaryPage(m_szCarrierURL, m_szCarrierCode, TransactionID, Request, out LinkToSummaryPage, m_nTimeout, m_PluginSpecifics);
      }
      catch (Exception ex)
      {
        AddErrorToResponseInfo(ResponseInfo, ex.ToString());
      }

      return m_ErrorCode;
    }

    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    public virtual int InternalGetTermsAndConditions(string TransactionID, out string TermsResponse, string LanguageCode, Agent agent, out string[] TermsURLs, ref ResponseInfoDetails ResponseInfo)
    {

      m_ErrorCode = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
      TermsResponse = "";
      FillVersion(ref ResponseInfo);
      TermsURLs = (string[])m_TermsURLs.Clone();

      string method = "GetTermsAndConditions", AgentID = agent?.Agent_ID;
      if (m_PluginSpecifics?.ElementAtOrDefault(16) != null)
        m_PluginSpecifics[16] = method;
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      string pluginVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
      string logFile = WebFareBaseAux.CreateLogFile(m_szCarrierCode, m_bookLogLevel, TransactionID, AgentID, method);
      LogFileWriter.LogWriter.AddToLog(logFile, $"Starting ({pluginVersion})");

      try
      {
        if ((m_TermsURLs.Length <= 0) || ((m_TermsURLs.Length == 1) && (m_TermsURLs[0] == "")))
          return WebFareErrors.ERR_TERMS_PAGE_UNDEFINED;

        // Creating an AuxEasyJet object, which is performing the GetRoutings action
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.ResponseInfo = ResponseInfo;
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;
        // Calling the function to retrieve the routings
        m_ErrorCode = AuxRequests.GetTermsAndConditions(TransactionID, ref TermsURLs, LanguageCode, m_szCarrierCode, agent, out TermsResponse, m_nTimeout, GetCache(), m_PluginSpecifics);
      }
      catch (Exception e)
      {
        LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", AgentID, TransactionID, method, $"Error: {e.ToString()}");
        AddErrorToResponseInfo(ResponseInfo, e.ToString());
      }
      finally
      {
        sw.Stop();
        LogFileWriter.LogWriter.AddToLog(logFile, $"Finished: {m_ErrorCode} ({sw.ElapsedMilliseconds}ms)");
      }

      return m_ErrorCode;
    }


    void FillVersion(ref ResponseInfoDetails ResponseInfo)
    {
      var v = Assembly.GetExecutingAssembly().GetName();
      ResponseInfo.PluginName = v.Name;
      ResponseInfo.PluginVersion = v.Version.ToString();
    }

    public static void AddErrorToResponseInfo(ResponseInfoDetails ResponseInfo, string errorText)
    {
      if (ResponseInfo == null || string.IsNullOrWhiteSpace(errorText))
        return;
      if (ResponseInfo.ExceptionAndErrorTexts == null)
        ResponseInfo.ExceptionAndErrorTexts = new string[] { errorText };
      else
      {
        List<string> errs = ResponseInfo.ExceptionAndErrorTexts.ToList();
        errs.Add(errorText);
        ResponseInfo.ExceptionAndErrorTexts = errs.ToArray();
      }
    }

    public static void AddErrorToResponseInfo(ResponseInfoDetails ResponseInfo, string[] errorTexts)
    {
      if (ResponseInfo == null || errorTexts?.ElementAtOrDefault(0) == null)
        return;
      if (ResponseInfo.ExceptionAndErrorTexts == null)
        ResponseInfo.ExceptionAndErrorTexts = errorTexts;
      else
      {
        List<string> errs = ResponseInfo.ExceptionAndErrorTexts.ToList();
        errs.AddRange(errorTexts);
        ResponseInfo.ExceptionAndErrorTexts = errs.ToArray();
      }
    }

    #endregion



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************        

    WebFareCacheGlobal m_spCache = null;
    private int m_nRoutingCacheTimeout = 1440;
    private int m_nTermsCacheTimeout = 1440;
    private int m_nPaymentCacheTimeout = 60;
    private int m_nBoardingCacheTimeout = 60;

    private WebFareCacheGlobal CreateCache()
    {
      try
      {
        return new WebFareCache.WebFareCacheGlobal();
      }
      catch
      {
      }
      return null;
    }

    protected WebFareCacheGlobal GetCache()
    {
      if (m_spCache == null)
        m_spCache = CreateCache();

      if (m_spCache != null)
      {
        try
        {
          m_spCache.SetCacheTimeouts(m_nRoutingCacheTimeout, m_nTermsCacheTimeout, m_nPaymentCacheTimeout, m_nBoardingCacheTimeout);
          return m_spCache;
        }
        catch
        {
          m_spCache = null;
        }
      }

      return null;
    }



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************        
    protected void DumpToLog(string szText, int nWriteLog)
    {
#if DEBUG
      // In debug only dump to the view
      Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " " + TypeName + ": " + szText);
#endif
      if (nWriteLog > 0)
      {
        LogWriter.AddToLog(m_szCarrierCode, "Error", m_TransactionID, szText);
      }
    }

    protected int GetMostError(SortedList Errors)
    {
      // No error at all !
      int nResult = 0;

      if ((Errors != null) && (Errors.Count > 0))
      {
        // Counting the errors...
        int nMostOccurence = 0;
        int nTempOccurence = 0;

        nResult = (int)Errors.GetKey(0);
        nMostOccurence = (int)Errors.GetByIndex(0);

        for (int i = 1; i < Errors.Count; i++)
        {
          nTempOccurence = (int)Errors.GetByIndex(i);
          if (nTempOccurence > nMostOccurence)
          {
            nMostOccurence = nTempOccurence;
            nResult = (int)Errors.GetKey(i);
          }
        }

      }

      return nResult;
    }



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************
    protected int BuildOandDs(FaresRequest Request, out List<string[]> DeparturePack)
    {
      int nResult = WebFareErrors.ERR_AVAILFARESREQUEST_IS_MISSING;
      DeparturePack = new List<string[]>();

      if (Request?.RequestLegs?.ElementAtOrDefault(0) != null)
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;
        WebFareCacheGlobal Cache = GetCache();

        // Cycle of legs
        for (int l = 0; l < Request.RequestLegs.Length; l++)
        {
          if (Request.RequestLegs[l]?.MultiDepartureCodes?.ElementAtOrDefault(0) == null || Request.RequestLegs[l]?.MultiArrivalCodes?.ElementAtOrDefault(0) == null)
            continue;

          List<string[]> tempDeparturePack = new List<string[]>();
          // Cycle of departures
          foreach (string dep in Request.RequestLegs[l].MultiDepartureCodes)
          {
            if (string.IsNullOrWhiteSpace(dep) || dep.Length != 3)
              continue;
            // Cycle of arrivals
            foreach (string arr in Request.RequestLegs[l].MultiArrivalCodes)
            {
              if (string.IsNullOrWhiteSpace(arr) || arr.Length != 3)
                continue;

              ArrayList RouteResponse = new ArrayList();
              if (AuxRequests.GetRouting(m_szCarrierURL, m_szCarrierCode, m_TransactionID, dep, arr, ref RouteResponse, m_nTimeout, GetCache(), m_PluginSpecifics, Request.Agents) > WebFareErrors.ERR_SUCCESS)
              {
                if (l == 0)
                {
                  // Add first leg
                  string[] od = new string[Math.Max(Request.RequestLegs.Length * 2, 4)];
                  od[0] = dep;
                  od[1] = arr;
                  od[2] = od[3] = "";  // because of compatibility with old versions 
                  tempDeparturePack.Add(od);
                }
                else
                {
                  // combine with previous legs
                  foreach (string[] ods in DeparturePack)
                  {
                    string[] tods = (string[])ods.Clone();
                    tods[l * 2] = dep;
                    tods[l * 2 + 1] = arr;
                    tempDeparturePack.Add(tods);
                  }
                }
              }

            }
          }
          if (tempDeparturePack.Count == 0)
            return nResult;
          else
            DeparturePack = tempDeparturePack;
        }

        // fliter by RoutingTypeflag
        if (Request.RequestLegs.Length == 2 && Request.RoutingTypeFlag == 0)
        {
          List<string[]> tempDP = DeparturePack.Where(d => d[0] == d[3] && d[1] == d[2]).ToList();
          if (tempDP.Count > 0)
            DeparturePack = tempDP;
        }

        return DeparturePack.Count;
      }

      return nResult;
    }

    /*
    protected int BuildOandDs(FaresRequest Request, out ArrayList DeparturePack)
    {
      int nResult = WebFareErrors.ERR_AVAILFARESREQUEST_IS_MISSING;
      DeparturePack = new ArrayList();

      string[] szPair = null;

      if (Request != null && Request.MultiDepartureCodesOut != null && Request.MultiDepartureCodesOut.Length > 0 && Request.MultiArrivalCodesOut != null && Request.MultiArrivalCodesOut.Length > 0)
      {
        WebFareBaseAux AuxRequests = NewAuxInstance();
        AuxRequests.CarrierVersion = !string.IsNullOrEmpty(m_PluginSpecifics?[10]) ? m_PluginSpecifics[10] : m_szCarrierCode;
        ArrayList RouteResponse = new ArrayList();
        ArrayList NewInbound = new ArrayList();
        WebFareCacheGlobal Cache = GetCache();

        if (Cache != null)
        {
          foreach (string szArr in Request.MultiArrivalCodesOut)
          {
            RouteResponse.Clear();

            if (AuxRequests.GetRouting(m_szCarrierURL, m_szCarrierCode, m_TransactionID, "", szArr, ref RouteResponse, m_nTimeout, GetCache(), m_PluginSpecifics, Request.Agents) > WebFareErrors.ERR_SUCCESS)
              NewInbound.Add(szArr);
          }
        }
        else
          NewInbound.AddRange(Request.MultiArrivalCodesOut);

        if (NewInbound.Count > 0)
        {
          foreach (string szDep in Request.MultiDepartureCodesOut)
          {
            RouteResponse.Clear();

            if ((Cache == null) || (AuxRequests.GetRouting(m_szCarrierURL, m_szCarrierCode, m_TransactionID, szDep, "", ref RouteResponse, m_nTimeout, GetCache(), m_PluginSpecifics, Request.Agents) > WebFareErrors.ERR_SUCCESS))
            {
              foreach (string szArr in NewInbound)
              {
                if (szDep != "" && szArr != "")
                {
                  // Initializie withut OJ
                  szPair = new string[4];
                  szPair[0] = szDep.ToUpper();
                  szPair[1] = szArr.ToUpper();

                  // RoutingTypeflag:
                  // 0 = default, NO OJ
                  // 1 = OJ									
                  if (Request.MultiArrivalCodesIn != null && Request.MultiArrivalCodesIn.Length > 0 && Request.MultiDepartureCodesIn != null && Request.MultiDepartureCodesIn.Length > 0)
                  {
                    if (Request.RoutingTypeFlag == 0)
                    {
                      // No openjaw requested just use the values vice versa
                      szPair[2] = szArr.ToUpper();
                      szPair[3] = szDep.ToUpper();
                      DeparturePack.Add(szPair);
                    }
                    else
                    {
                      // OJ !
                      // Split each outbound pair for ALL inbound pairs,
                      // so normally only for single departures
                      foreach (string szDepIn in Request.MultiDepartureCodesIn)
                      {
                        foreach (string szArrIn in Request.MultiArrivalCodesIn)
                        {
                          if (szDepIn != "" && szArrIn != "")
                            DeparturePack.Add(new string[] { szPair[0], szPair[1], szDepIn.ToUpper(), szArrIn.ToUpper() });
                        }
                      }
                    }
                  }
                  else
                  {
                    // Oneway !!!
                    szPair[2] = "";
                    szPair[3] = "";
                    DeparturePack.Add(szPair);
                  }
                }
              }
            }
          }
        }
        nResult = DeparturePack.Count;
      }
      return nResult;
    }
    */



    ///************************************************************************************************
    /// 
    /// ***********************************************************************************************        
    private static bool FillPhoneFields(ref Person Pers)
    {
      if (Pers == null || Pers.Phones == null || Pers.Phones.Length == 0)
        return false;

      try
      {
        FillPhoneCodes(ref Pers.Phones, Pers.Country);
        return Pers.Phones?.ElementAtOrDefault(0) != null;
      }
      catch
      {
      }
      return false;
    }

    public static void FillPhoneCodes(ref Phone[] phones, string CountryCode)
    {
      // try to find existing phone countrycode
      string GetCountryCode(string phonenumber)
      {
        string ccode = "";

        if (string.IsNullOrWhiteSpace(CountryCode))
          return ccode;
        for (int i = 1; i < 4; i++)
        {
          if (phonenumber.Length < i)
            return ccode;

          string cc = phonenumber.Substring(0, i);
          if (i == 2)
            ccode = cc;   //default 2 char wide countrycode
          for (int x = 0; x < CCMap.GetLength(0); x++)
            if (CCMap[x, 2] == cc)
              return cc;
        }
        return ccode;
      }

      try
      {
        List<Phone> ps = new List<Phone>();
        foreach (Phone ph in phones)
        {
          //Clean codes
          Regex rex = new Regex(@"[^\d]");
          if (!string.IsNullOrWhiteSpace(ph.CountryCode))
          {
            if (Regex.IsMatch(ph.CountryCode, @"[A-Z]{2,}"))
              ph.CountryCode = GetCode(ph.CountryCode, 2);
            ph.CountryCode = rex.Replace(ph.CountryCode, "");
            if (ph.CountryCode.StartsWith("00"))
              ph.CountryCode = ph.CountryCode.Substring(2);   // cut off leader 00
          }
          if (!string.IsNullOrWhiteSpace(ph.PhoneNumber))
          {
            if (ph.PhoneNumber.StartsWith("+"))
            {
              if (string.IsNullOrWhiteSpace(ph.CountryCode))
                ph.CountryCode = GetCountryCode(ph.PhoneNumber.Substring(1));
              ph.PhoneNumber = ph.PhoneNumber.Substring(1 + ph.CountryCode.Length);
            }
            else if (ph.PhoneNumber.StartsWith("00") && string.IsNullOrWhiteSpace(ph.AreaCode))
            {
              if (string.IsNullOrWhiteSpace(ph.CountryCode))
                ph.CountryCode = GetCountryCode(ph.PhoneNumber.Substring(2));
              ph.PhoneNumber = ph.PhoneNumber.Substring(2 + ph.CountryCode.Length);
            }
            ph.PhoneNumber = rex.Replace(ph.PhoneNumber, "");
          }
          if (!string.IsNullOrWhiteSpace(ph.AreaCode))
            ph.AreaCode = rex.Replace(ph.AreaCode, "");

          if (string.IsNullOrWhiteSpace(ph.CountryCode) || string.IsNullOrWhiteSpace(ph.AreaCode))
          {
            //Fill CountryCode
            if (string.IsNullOrWhiteSpace(ph.CountryCode))
            {
              ph.CountryCode = GetCode(CountryCode, 2);
              if (string.IsNullOrWhiteSpace(ph.AreaCode))
              {
                if (ph.PhoneNumber != null && ph.PhoneNumber.Length >= ph.CountryCode.Length && ph.CountryCode == ph.PhoneNumber.Substring(0, ph.CountryCode.Length))
                  ph.PhoneNumber = ph.PhoneNumber.Substring(ph.CountryCode.Length);
              }
              else
              {
                if (ph.AreaCode.Length >= ph.CountryCode.Length && ph.CountryCode == ph.AreaCode.Substring(0, ph.CountryCode.Length))
                  ph.AreaCode = ph.AreaCode.Substring(ph.CountryCode.Length);
              }
            }

            //Fill AreaCode
            if (string.IsNullOrWhiteSpace(ph.AreaCode))
            {
              int nAreaCodeLength = 3;                            //perhapsh it must be changeable in future
              if (ph.PhoneNumber != null && ph.PhoneNumber.Length >= nAreaCodeLength)
              {
                ph.AreaCode = ph.PhoneNumber.Substring(0, nAreaCodeLength);
                ph.PhoneNumber = ph.PhoneNumber.Substring(ph.AreaCode.Length);
              }
            }
          }
          if (!string.IsNullOrEmpty(ph.PhoneNumber) && ph.PhoneNumber.Length >= 3)
            ps.Add(ph);
        }
        phones = ps.ToArray();
      }
      catch { }
    }

    public static string GetCode(string CountryCode, int nCode = 1)
    {
      for (int i = 0; i < CCMap.GetLength(0); i++)
      {
        if (CCMap[i, 0].ToUpper() == CountryCode.ToUpper())
          return CCMap[i, nCode];
      }
      return "";
    }

    #region CCMAP
    static string[,] CCMap = new string[,]
        {
                {"AF","AFG","93"},
                {"AL","ALB","355"},
                {"DZ","DZA","213"},
                {"AS","ASM","1684"},
                {"AD","AND","376"},
                {"AO","AGO","244"},
                {"AI","AIA","1264"},
                {"AQ","ATA","672"},
                {"AG","ATG","1268"},
                {"AR","ARG","54"},
                {"AM","ARM","374"},
                {"AW","ABW","297"},
                {"AU","AUS","61"},
                {"AT","AUT","43"},
                {"AZ","AZE","994"},
                {"BS","BHS","1242"},
                {"BH","BHR","973"},
                {"BD","BGD","880"},
                {"BB","BRB","1246"},
                {"BY","BLR","375"},
                {"BE","BEL","32"},
                {"BZ","BLZ","501"},
                {"BJ","BEN","229"},
                {"BM","BMU","1441"},
                {"BT","BTN","975"},
                {"BO","BOL","591"},
                {"BA","BIH","387"},
                {"BW","BWA","267"},
                {"BR","BRA","55"},
                {"IO","IOT",""},
                {"VG","VGB","1284"},
                {"BN","BRN","673"},
                {"BG","BGR","359"},
                {"BF","BFA","226"},
                {"MM","MMR","95"},
                {"BI","BDI","257"},
                {"KH","KHM","855"},
                {"CM","CMR","237"},
                {"CA","CAN","1"},
                {"CV","CPV","238"},
                {"KY","CYM","1345"},
                {"CF","CAF","236"},
                {"TD","TCD","235"},
                {"CL","CHL","56"},
                {"CN","CHN","86"},
                {"CX","CXR","61"},
                {"CC","CCK","61"},
                {"CO","COL","57"},
                {"KM","COM","269"},
                {"CG","COG","242"},
                {"CD","COD","243"},
                {"CK","COK","682"},
                {"CR","CRC","506"},
                {"HR","HRV","385"},
                {"CU","CUB","53"},
                {"CY","CYP","357"},
                {"CZ","CZE","420"},
                {"DK","DNK","45"},
                {"DJ","DJI","253"},
                {"DM","DMA","1767"},
                {"DO","DOM","1809"},
                {"TL","TLS","670"},
                {"EC","ECU","593"},
                {"EG","EGY","20"},
                {"SV","SLV","503"},
                {"GQ","GNQ","240"},
                {"ER","ERI","291"},
                {"EE","EST","372"},
                {"ET","ETH","251"},
                {"FK","FLK","500"},
                {"FO","FRO","298"},
                {"FJ","FJI","679"},
                {"FI","FIN","358"},
                {"FR","FRA","33"},
                {"PF","PYF","689"},
                {"GA","GAB","241"},
                {"GM","GMB","220"},
                {"GE","GEO","995"},
                {"DE","DEU","49"},
                {"GH","GHA","233"},
                {"GI","GIB","350"},
                {"GR","GRC","30"},
                {"GL","GRL","299"},
                {"GD","GRD","1473"},
                {"GU","GUM","1671"},
                {"GT","GTM","502"},
                {"GN","GIN","224"},
                {"GW","GNB","245"},
                {"GY","GUY","592"},
                {"HT","HTI","509"},
                {"HN","HND","504"},
                {"HK","HKG","852"},
                {"HU","HUN","36"},
                {"IN","IND","91"},
                {"ID","IDN","62"},
                {"IR","IRN","98"},
                {"IQ","IRQ","964"},
                {"IE","IRL","353"},
                {"IM","IMN","44"},
                {"IL","ISR","972"},
                {"IT","ITA","39"},
                {"CI","CIV","225"},
                {"JM","JAM","1876"},
                {"JP","JPN","81"},
                {"JE","JEY",""},
                {"JO","JOR","962"},
                {"KZ","KAZ","7"},
                {"KE","KEN","254"},
                {"KI","KIR","686"},
                {"KW","KWT","965"},
                {"KG","KGZ","996"},
                {"LA","LAO","856"},
                {"LV","LVA","371"},
                {"LB","LBN","961"},
                {"LS","LSO","266"},
                {"LR","LBR","231"},
                {"LY","LBY","218"},
                {"LI","LIE","423"},
                {"LT","LTU","370"},
                {"LU","LUX","352"},
                {"MO","MAC","853"},
                {"MK","MKD","389"},
                {"MG","MDG","261"},
                {"MW","MWI","265"},
                {"MY","MYS","60"},
                {"MV","MDV","960"},
                {"ML","MLI","223"},
                {"MT","MLT","356"},
                {"MH","MHL","692"},
                {"MR","MRT","222"},
                {"MU","MUS","230"},
                {"YT","MYT","262"},
                {"MX","MEX","52"},
                {"FM","FSM","691"},
                {"MD","MDA","373"},
                {"MC","MCO","377"},
                {"MN","MNG","976"},
                {"ME","MNE","382"},
                {"MS","MSR","1664"},
                {"MA","MAR","212"},
                {"MZ","MOZ","258"},
                {"NA","NAM","264"},
                {"NR","NRU","674"},
                {"NP","NPL","977"},
                {"NL","NLD","31"},
                {"AN","ANT","599"},
                {"NC","NCL","687"},
                {"NZ","NZL","64"},
                {"NI","NIC","505"},
                {"NE","NER","227"},
                {"NG","NGA","234"},
                {"NU","NIU","683"},
                {"MP","MNP","1670"},
                {"KP","PRK","850"},
                {"NO","NOR","47"},
                {"OM","OMN","968"},
                {"PK","PAK","92"},
                {"PW","PLW","680"},
                {"PA","PAN","507"},
                {"PG","PNG","675"},
                {"PY","PRY","595"},
                {"PE","PER","51"},
                {"PH","PHL","63"},
                {"PN","PCN","870"},
                {"PL","POL","48"},
                {"PT","PRT","351"},
                {"PR","PRI","1"},
                {"QA","QAT","974"},
                {"RO","ROU","40"},
                {"RU","RUS","7"},
                {"RW","RWA","250"},
                {"BL","BLM","590"},
                {"WS","WSM","685"},
                {"SM","SMR","378"},
                {"ST","STP","239"},
                {"SA","SAU","966"},
                {"SN","SEN","221"},
                {"RS","SRB","381"},
                {"SC","SYC","248"},
                {"SL","SLE","232"},
                {"SG","SGP","65"},
                {"SK","SVK","421"},
                {"SI","SVN","386"},
                {"SB","SLB","677"},
                {"SO","SOM","252"},
                {"ZA","ZAF","27"},
                {"KR","KOR","82"},
                {"ES","ESP","34"},
                {"LK","LKA","94"},
                {"SH","SHN","290"},
                {"KN","KNA","1869"},
                {"LC","LCA","1758"},
                {"MF","MAF","1599"},
                {"PM","SPM","508"},
                {"VC","VCT","1784"},
                {"SD","SDN","249"},
                {"SR","SUR","597"},
                {"SJ","SJM",""},
                {"SZ","SWZ","268"},
                {"SE","SWE","46"},
                {"CH","CHE","41"},
                {"SY","SYR","963"},
                {"TW","TWN","886"},
                {"TJ","TJK","992"},
                {"TZ","TZA","255"},
                {"TH","THA","66"},
                {"TG","TGO","228"},
                {"TK","TKL","690"},
                {"TO","TON","676"},
                {"TT","TTO","1868"},
                {"TN","TUN","216"},
                {"TR","TUR","90"},
                {"TM","TKM","993"},
                {"TC","TCA","1649"},
                {"TV","TUV","688"},
                {"AE","ARE","971"},
                {"UG","UGA","256"},
                {"GB","GBR","44"},
                {"UA","UKR","380"},
                {"UY","URY","598"},
                {"US","USA","1"},
                {"UZ","UZB","998"},
                {"VU","VUT","678"},
                {"VA","VAT","39"},
                {"VE","VEN","58"},
                {"VN","VNM","84"},
                {"VI","VIR","1340"},
                {"WF","WLF","681"},
                {"EH","ESH",""},
                {"YE","YEM","967"},
                {"ZM","ZMB","260"},
                {"ZW","ZWE","263"},
                {"PS","PSE","970"}
        };
    #endregion
  }
}