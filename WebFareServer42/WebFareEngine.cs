using System;
using WebFareGeneral;
using WebFarePluginSDK;
using LogFileWriter;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using System.Configuration;
using System.Text;
using System.Text.RegularExpressions;
using System.Reflection;
using System.ServiceModel;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Net.Mail;
using System.Xml.Serialization;
using WebFareServer42.CountingService;
using WebFareServer42.InfoService;
using Hitchhiker.CacheClient;





namespace WebFareServer
{

    ///************************************************************************************************
    /// 
    /// ********************************************************************************************** 
    public class WebFareEngine : IWebFares
    {

        // global values  
        static NumberFormatInfo nfi = new NumberFormatInfo() { NumberDecimalDigits = 2, NumberDecimalSeparator = "." };
        static string ExcludedAvailCarriers = null;
        static public ArrayList m_PluginDefs = null;
        static string _serverVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        static string _bookingServiceUrl = null;
        static ConcurrentDictionary<string, Routing[]> _carrierRoutings = new ConcurrentDictionary<string, Routing[]>();
#if !DEBUG
    static int _runInitialization = 1;
#else
        static int _runInitialization = 0;
#endif

        // alarm mail
        static string _alarmEMailAddresses = null;
        static SmtpClient _smtpClient = null;
        // booking count
        static int _bookingCountingEnabled = 1;
        static string _userName = null;
        static BasicHttpBinding _bindingCounting = null;
        static EndpointAddress _epaCounting = null;
        // radius search
        static string _infoServiceUri = null;
        static BasicHttpBinding _bindingInfo = null;
        static EndpointAddress _epaInfo = null;
        // TSC
        static int _tscEnabled = 0;
        static string _tscUri = null;
        static int _tscTimeOut = 0;
        const string generatedID = "GENERATED|";
        // settings
        int m_nAllowForeignFares = 1;
        int m_nStrictCurrencyCheck = 1;
        int m_nStrictTransactionCheck = 0;
        int m_nGlobalTimeout = 0;
        string m_szLogFilePath = "";
        int m_nBookingTransfer = 0;
        int m_nReturnAgentPassword = 1;
        // members
        int m_nThreadID = 0;
        string m_TransactionID = "<>";
        XMLTracer m_XMLTracer;

        //#if !DEBUG
        static Timer _timer = new Timer(TimerEvent, null, 15 * 1000, Timeout.Infinite);
        //#endif



        ///************************************************************************************************
        /// 
        /// **********************************************************************************************        
        public WebFareEngine()
        {

            ThreadPool.SetMinThreads(1000, 1000);
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

            m_nAllowForeignFares = PluginSectionHandler.GetAppSettingsValue(config, "AllowForeignFares", 1);
            m_nStrictCurrencyCheck = PluginSectionHandler.GetAppSettingsValue(config, "StrictCurrencyCheck", 1);
            m_nStrictTransactionCheck = PluginSectionHandler.GetAppSettingsValue(config, "StrictTransactionCheck", 0);
            m_nBookingTransfer = PluginSectionHandler.GetAppSettingsValue(config, "BookingTransfer", 0);
            m_nReturnAgentPassword = PluginSectionHandler.GetAppSettingsValue(config, "ReturnAgentPassword", 1);
            m_nGlobalTimeout = PluginSectionHandler.GetAppSettingsValue(config, "Timeout", 0);
            m_szLogFilePath = PluginDefinition.m_szLogFilePath;

            m_nThreadID = Thread.CurrentThread.ManagedThreadId;
            m_XMLTracer = new XMLTracer();
            m_XMLTracer.SetGlobals(PluginDefinition.m_nWriteTrace, PluginDefinition.m_szLogFilePath, "WebFareServer", m_nThreadID);
            LogWriter.WriteTrace = PluginDefinition.m_nWriteTrace;

            // booking transfer
            if (_bookingServiceUrl == null)
                _bookingServiceUrl = PluginSectionHandler.GetAppSettingsValue(config, "BookingService", "");

            // alarm emails
            if (_alarmEMailAddresses == null)
            {
                _alarmEMailAddresses = PluginSectionHandler.GetAppSettingsValue(config, "AlarmEMailAddresses", "");
                _alarmEMailAddresses = _alarmEMailAddresses.Replace(";", ",");
                _smtpClient = new SmtpClient();
            }

            // booking counting
            if (_userName == null)
            {
                _bookingCountingEnabled = PluginSectionHandler.GetAppSettingsValue(config, "RunAsFlightAPIService", 0) == 1 ? 0 : 1;
                _userName = PluginSectionHandler.GetAppSettingsValue(config, "UserName", "WFE4.2");
                if (_bookingCountingEnabled > 0)
                {
                    _bindingCounting = new BasicHttpBinding(BasicHttpSecurityMode.Transport);
                    _bindingCounting.Security.Transport.ClientCredentialType = HttpClientCredentialType.None;
                    _bindingCounting.Security.Transport.ProxyCredentialType = HttpProxyCredentialType.None;
                    _epaCounting = new EndpointAddress("https://statistics.hitchhiker.com/CountingService_1.0");
                }
            }
            // radius search
            if (_infoServiceUri == null)
            {
                _infoServiceUri = PluginSectionHandler.GetAppSettingsValue(config, "InfoService", "");
                if (!string.IsNullOrWhiteSpace(_infoServiceUri))
                {
                    _bindingInfo = new BasicHttpBinding(BasicHttpSecurityMode.None);
                    _bindingInfo.Security.Transport.ClientCredentialType = HttpClientCredentialType.None;
                    _bindingInfo.Security.Transport.ProxyCredentialType = HttpProxyCredentialType.None;
                    _bindingInfo.ReaderQuotas.MaxStringContentLength = int.MaxValue;
                    _bindingInfo.MaxReceivedMessageSize = int.MaxValue;
                    _epaInfo = new EndpointAddress(_infoServiceUri);
                }
            }
            // transaction cache
            if (_tscUri == null)
            {
                _tscUri = PluginSectionHandler.GetAppSettingsValue(config, "CacheService", "");
                if (!string.IsNullOrWhiteSpace(_tscUri))
                {
                    _tscEnabled = PluginSectionHandler.GetAppSettingsValue(config, "EnableCache", 0);
                    _tscTimeOut = PluginSectionHandler.GetAppSettingsValue(config, "CacheTimeOut", 900);
                }
            }

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Ssl3 | SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
            ServicePointManager.ServerCertificateValidationCallback += (se, cert, chain, sslerror) => { return true; };

        }


        public static void TimerEvent(object state)
        {
            if (_runInitialization < 1)
                return;

            try
            {
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);

                if (PluginSectionHandler.GetAppSettingsValue(config, "DisableLoadRoutings", 0) == 1)
                {
                    _timer.Change(Timeout.Infinite, Timeout.Infinite);
                    Interlocked.Exchange(ref _runInitialization, 0);
                    return;
                }

                Routing[] RoutingResponse = null;
                ResponseInfoDetails ResponseInfo = null;
                WebFareEngine wfe = new WebFareEngine();
                wfe.GetRoutings("LoadRoutings", "", "", out RoutingResponse, "", null, 0, out ResponseInfo);
                Interlocked.Exchange(ref _runInitialization, 0);
            }
            catch
            {
            }
        }

        private void FreePlugin(IWebFarePlugins plugin)
        {
            plugin = null;
        }


        ///************************************************************************************************
        /// 
        /// ********************************************************************************************** 
        private int GetOptional(string CarrierCode, ref Agent Agt)
        {
            if (Agt != null && !string.IsNullOrWhiteSpace(Agt.CarrierCode) && Agt.CarrierCode != CarrierCode)
                Agt = null;
            int nOptional = 0;
            if (Agt != null)
                nOptional = Agt.OptionalPlugin;
            if (nOptional > 0)
                nOptional = 1;
            return nOptional;
        }


        private IWebFarePlugins GetPluginForCarrier(string szCarrier, int nOptional)
        {
            // Initializing the response values			
            string szPassword = "";
            PluginDefinition pluginDef = null;

            return GetPluginForCarrier(szCarrier, nOptional, out szPassword, out pluginDef);
        }


        private IWebFarePlugins GetPluginForCarrier(string szCarrier, int nOptional, out string szPassword, out PluginDefinition pluginDef)
        {
            // Initializing the response values
            IWebFarePlugins NewPlugin = null;
            szPassword = "";
            pluginDef = null;

            // It needs a valid carrier code
            if ((szCarrier != null) && (szCarrier.Length > 1))
            {
                PluginDefinition FoundPlugin = null;
                // Steping through all of the Plugin Definitions...
                foreach (PluginDefinition plugin in m_PluginDefs)
                {
                    if (string.Compare(szCarrier, plugin.m_CarrierCode, true) == 0)
                    {
                        FoundPlugin = plugin;
                        if (nOptional == plugin.m_nOptional)
                        {
                            // break out of the loop, this is the correct plugin
                            break;
                        }
                    }
                }

                if (FoundPlugin != null)
                {
                    NewPlugin = FoundPlugin.CreatePlugin(m_nStrictCurrencyCheck);
                    szPassword = FoundPlugin.m_szPassword;
                    pluginDef = FoundPlugin;
                }
            }

            // Returning NULL if the plugin is not found or the plugin
            return NewPlugin;
        }



        private PluginCollection MatchingPlugins(ArrayList Carriers, string szExcludes, out ArrayList FoundCarriers, FaresRequest Request)
        {
            // Creating a new resultlist
            PluginCollection ResultList = new PluginCollection();
            FoundCarriers = new ArrayList();

            bool bIncCarriers = Carriers != null && Carriers.Count > 0;
            if (!bIncCarriers && ExcludedAvailCarriers == null)
            {
                List<PluginDefinition> pd = new List<PluginDefinition>();
                pd.AddRange((PluginDefinition[])m_PluginDefs.ToArray(typeof(PluginDefinition)));
                ExcludedAvailCarriers = string.Join("@", pd.Select(x => !string.IsNullOrEmpty(x.m_PluginSpecifics[9]) && x.m_PluginSpecifics[9].ToLower() == "noavail" ? x.m_CarrierCode : ""));
            }
            szExcludes += ExcludedAvailCarriers;
            bool bExcCarriers = !bIncCarriers && !string.IsNullOrWhiteSpace(szExcludes);
            List<Agent> agents = Request.Agents != null ? Request.Agents.Where(x => x != null && !string.IsNullOrWhiteSpace(x.CarrierCode)).Select(x => x).ToList() : new List<Agent>();

            // Steping through all of the Plugin Definitions...
            foreach (PluginDefinition plugin in m_PluginDefs)
            {
                if ((!bExcCarriers || !szExcludes.Contains(plugin.m_CarrierCode)) && (!bIncCarriers || Carriers.Contains(plugin.m_CarrierCode)))
                {
                    int nTimedOut = plugin.IsTimedOut();
                    if (nTimedOut < 1)
                    {
                        try
                        {
                            if (nTimedOut == 2)
                                DumpText("Info", "Plugin: Carrier " + plugin.m_CarrierCode + " turned on again (too many timeouts).");

                            if (agents.Count(x => x.CarrierCode == plugin.m_CarrierCode) > 0)
                            {
                                for (int i = 0; i < agents.Count; i++)
                                {
                                    if (agents[i].CarrierCode == plugin.m_CarrierCode)
                                    {
                                        if (string.IsNullOrEmpty(agents[i].Agent_ID))
                                            continue;
                                        FaresRequest RequestCopy = CopyFaresRequest(Request, agents[i]);
                                        if (plugin.m_nOptional == 0)
                                        {
                                            RequestCopy.Agents[0].OptionalPlugin = 0;
                                            if (agents[i].OptionalPlugin == 0 || agents[i].OptionalPlugin == 1 && agents[i].Request_WithoutLogin == 2 || agents[i].OptionalPlugin == 2 && agents[i].Request_WithoutLogin == 0)
                                                ResultList.Add(CreatePlugin(plugin, RequestCopy, FoundCarriers));
                                            else if (agents[i].Request_WithoutLogin == 1 && agents[i].OptionalPlugin < 3)
                                            {
                                                RequestCopy.Agents[0].Request_WithoutLogin = agents[i].OptionalPlugin == 1 ? 2 : 0;
                                                ResultList.Add(CreatePlugin(plugin, RequestCopy, FoundCarriers));
                                            }
                                        }
                                        else if (agents[i].OptionalPlugin > 0)
                                        {
                                            RequestCopy.Agents[0].OptionalPlugin = 1;
                                            if (agents[i].OptionalPlugin == 3 || agents[i].OptionalPlugin == 1 && agents[i].Request_WithoutLogin == 0 || agents[i].OptionalPlugin == 2 && agents[i].Request_WithoutLogin == 2)
                                                ResultList.Add(CreatePlugin(plugin, RequestCopy, FoundCarriers));
                                            else if (agents[i].Request_WithoutLogin == 1 && agents[i].OptionalPlugin > 0)
                                            {
                                                RequestCopy.Agents[0].Request_WithoutLogin = agents[i].OptionalPlugin == 1 ? 0 : 2;
                                                ResultList.Add(CreatePlugin(plugin, RequestCopy, FoundCarriers));
                                            }
                                        }
                                    }
                                }
                            }
                            else if (plugin.m_nOptional == 0)
                                ResultList.Add(CreatePlugin(plugin, CopyFaresRequest(Request, null), FoundCarriers));
                        }
                        catch (Exception ex)
                        {
                            DumpText("Error", "Invalid plugin: Carrier " + plugin.m_CarrierCode + " will be ignored:");
                            DumpText("Error", ex.ToString());
                        }
                    }
                }
            }
            return ResultList;
        }

        IWebFarePlugins CreatePlugin(PluginDefinition plugin, FaresRequest request, ArrayList FoundCarriers)
        {
            IWebFarePlugins newPlugin = plugin.CreatePlugin(m_nStrictCurrencyCheck);
            newPlugin.AvailFaresRequest = request;
            FoundCarriers.Add(plugin);
            return newPlugin;
        }


        private PluginCollection MatchingPlugins(string Carrier, Agent[] Agents, out List<PluginDefinition> pluginDefs)
        {
            PluginCollection ResultList = new PluginCollection();
            pluginDefs = new List<PluginDefinition>();

            foreach (PluginDefinition plugin in m_PluginDefs)
            {
                if (string.IsNullOrEmpty(Carrier) || Carrier == plugin.m_CarrierCode)
                {
                    try
                    {
                        int nOptional = 0;
                        if (Agents != null && Agents.Count(x => x.CarrierCode == plugin.m_CarrierCode) > 0)
                            nOptional = Agents.First(x => x.CarrierCode == plugin.m_CarrierCode).OptionalPlugin;

                        if (nOptional == plugin.m_nOptional || nOptional > 1 && plugin.m_nOptional == 1 || _runInitialization > 0)
                        {
                            IWebFarePlugins NewPlugin = plugin.CreatePlugin(m_nStrictCurrencyCheck);
                            ResultList.Add(NewPlugin);
                            pluginDefs.Add(plugin);
                        }
                    }
                    catch (Exception ex)
                    {
                        DumpText("Error", ex.ToString());
                    }
                }
            }
            return ResultList;

        }



        #region Main functions, which can be called from the outside


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetRoutings(string TransactionID, string Origin, string Destination, out Routing[] RoutingResponse, string CarrierCode, Agent[] Agents, int ReturnCarrierOnly, out ResponseInfoDetails ResponseInfo)
        {

            RoutingResponse = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            if (_runInitialization > 0 && TransactionID != "LoadRoutings")
                return 0;

            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetRoutings" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteRoutingRequest(TransactionID, m_nThreadID, Origin, Destination, CarrierCode, Agents, ReturnCarrierOnly);

            int nResult = 0;
            PluginCollection col = null;
            int nResetCache = 0;

            if (!string.IsNullOrWhiteSpace(Origin) && Origin.Length == 3 && Origin.StartsWith("-"))    // Reset carrier routings in caches
            {
                nResetCache = Origin.Substring(2) == "1" ? 1 : (Origin.Substring(2) == "2" ? 2 : 0);     // Origin="--1" reset only in server cache, Origin="--2" reset routings in server cache + transactioncache
                Origin = "";
            }

            if (m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            if (nResult == 0)
            {
                try
                {
                    if (ReturnCarrierOnly > 0)
                    {
                        List<Routing> responses = new List<Routing>();
                        // check for the requested carrier
                        foreach (PluginDefinition plugin in m_PluginDefs)
                        {
                            if (string.IsNullOrEmpty(CarrierCode) || string.Compare(CarrierCode, plugin.m_CarrierCode, true) == 0)
                            {
                                if ((Agents != null) && (Agents.Length > 0))
                                {
                                    foreach (Agent Agt in Agents)
                                    {
                                        Routing route = new Routing();
                                        route.CarrierCode = plugin.m_CarrierCode;
                                        route.AgentID = Agt;
                                        responses.Add(route);
                                    }
                                }
                                else
                                {
                                    Routing route = new Routing();
                                    route.CarrierCode = plugin.m_CarrierCode;
                                    responses.Add(route);
                                }
                            }
                        }
                        nResult = responses.Count;
                        RoutingResponse = responses.ToArray();
                    }
                    else
                    {
                        // Loading all requested carrier-plugins (Empty CarrierCode means for all carrier)
                        List<PluginDefinition> pluginDefs = null;
                        col = MatchingPlugins(CarrierCode, Agents, out pluginDefs);
                        if (col != null)
                        {
                            if (Origin == null) Origin = "";
                            if (Destination == null) Destination = "";

                            if (nResetCache > 0)
                                col.ToArray().ToList().ForEach(x => { _carrierRoutings.TryRemove(x.CarrierCode + x.TypeName, out _); });  // remove carrier routings from server cache

                            // remove expired routings
                            string expiredRoutes = "";
                            for (int i = 0; i < col.Count; i++)
                            {
                                string plid = col[i].CarrierCode + col[i].TypeName;
                                if (IsRoutingExpired(plid))
                                    _carrierRoutings.TryRemove(plid, out _);
                            }

                            if (col.ToArray().Any(x => !_carrierRoutings.ContainsKey(x.CarrierCode + x.TypeName)))
                            {
                                var cts = new CancellationTokenSource(120 * 1000);
                                List<Task> Tasks = new List<Task>();
                                for (int i = 0; i < col.Count; i++)
                                {
                                    int k = i;
                                    IWebFarePlugins plugin = col[k];
                                    string pluginID = plugin.CarrierCode + plugin.TypeName;
                                    if (!_carrierRoutings.ContainsKey(pluginID))
                                    {
                                        string pluginName = GetPluginName(plugin);
                                        plugin.TransactionID = TransactionID;
                                        plugin.Agents = Agents;
                                        plugin.Origin = nResetCache > 0 ? "--1" : "";
                                        plugin.Destination = "";

                                        Tasks.Add(Task.Run(() =>
                                        {
                                            DumpText("Info", "GetRoutings: " + plugin.CarrierCode + " (" + pluginName + ") thread started.");
                                            string pluginNameID = GetPluginNameID(plugin.CarrierCode, pluginName);
                                            string pluginID2 = plugin.CarrierCode + plugin.TypeName;
                                            Routing[] response = null;
                                            int errorCode = 0;
                                            bool cached = false;
                                            Cache tsc = null;
                                            string tscRequest = XMLTracer.Serialize(0, typeof(XMLTracer.RoutingRequest), new XMLTracer.RoutingRequest("", "", plugin.CarrierCode, ReturnCarrierOnly, Agents), false);
                                            int nRequestType = (int)RequestType.Routings;
                                            GetCache<string, Routing[]>(pluginNameID, out tsc, nRequestType, tscRequest, out response, 100);
                                            if (nResetCache == 2 || IsRoutingExpired(response?.ElementAtOrDefault(0)) || (TransactionID == "LoadRoutings" && pluginDefs[k].m_PluginSpecifics[1].Contains("LoadRoutings")))
                                                response = null;
                                            if (response == null)
                                            {
                                                DumpText("Info", "GetRoutings: " + plugin.CarrierCode + " (" + pluginName + ") plugin called.");
                                                plugin.InternalGetRoutings();
                                                errorCode = plugin.ErrorCode;
                                                if (errorCode > 0 && plugin.PluginResponses != null)
                                                {
                                                    response = (Routing[])plugin.PluginResponses.ToArray(typeof(Routing));
                                                    if (m_nReturnAgentPassword == 0)
                                                    {
                                                        foreach (var route in response)
                                                        {
                                                            if (route.AgentID != null)
                                                                route.AgentID.Agent_PWD = "";
                                                        }
                                                    }
                                                }
                                                SetCache<string, Routing[]>(pluginNameID, errorCode, tsc, nRequestType, tscRequest, response);
                                            }
                                            else
                                            {
                                                errorCode = response.Length;
                                                cached = true;
                                            }

                                            DumpText("Info", "GetRoutings: " + plugin.CarrierCode + " (" + pluginName + ") returned " + errorCode.ToString() + (cached ? " (cached)" : ""));
                                            if (errorCode > 0)
                                            {
                                                _carrierRoutings.TryAdd(pluginID, response);
                                                pluginDefs[k].ClearRoutingErrorNb();
                                            }
                                            else
                                                pluginDefs[k].IncrementRoutingErrorNb();

                                        }));
                                    }
                                }

                                try
                                {
                                    Task.WaitAll(Tasks.ToArray(), cts.Token);
                                }
                                catch
                                { }
                            }

                            List<Routing> routings = new List<Routing>();
                            for (int i = 0; i < col.Count; i++)
                            {
                                string pluginID = col[i].CarrierCode + col[i].TypeName;
                                if (_carrierRoutings.ContainsKey(pluginID))
                                {
                                    try
                                    {
                                        routings.AddRange(_carrierRoutings[pluginID].Where(x => (Origin == "" || Origin == x.OriginCode || x.OriginCode == "***") && (Destination == "" || Destination == x.DestinationCode || x.DestinationCode == "***")));
                                    }
                                    catch { }
                                }
                            }

                            RoutingResponse = routings.ToArray();
                            nResult = routings.Count;

                        }
                        else
                            nResult = WebFareErrors.ERR_NO_MATCHING_CARRIER_PLUGIN;
                    }

                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetRoutings: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }

            m_XMLTracer.WriteRoutingResponse(TransactionID, m_nThreadID, RoutingResponse, nResult);
            DumpText("Info", "GetRoutings: Finished: " + nResult.ToString());
            DumpRequestTime("GetRoutings", StartTime);

            return nResult;
        }




        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetAvailableFares(string TransactionID, FaresRequest Request, out ResponseFare[] Response, out ResponseInfoDetails ResponseInfo)
        {

            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            DateTime StartTime = DateTime.Now;
            int nResult = 0;

            if (_runInitialization > 0)
                return 0;

            try
            {
                DumpText("Info", "GetAvailableFares" + " (Server v" + _serverVersion + ")");
                m_XMLTracer.WriteFaresRequest(TransactionID, m_nThreadID, Request);

                // Checking all parameters of GetAvailableFares
                nResult = CheckGetAvailableFaresRequest(ref Request);
                if (nResult == 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                    nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;
            }
            catch
            {
            }

            if (nResult == 0)
            {
                if (Request.TimeOut == 0)
                    Request.TimeOut = m_nGlobalTimeout > 0 ? m_nGlobalTimeout : 10 * 60;
                if (Request.NumberOfFares == 0)
                    Request.AirlineFlexibility = 0;
                PluginCollection col = null;
                bool oneway = Request.RequestLegs != null ? Request.RequestLegs.Length == 1 : string.IsNullOrWhiteSpace(Request.DepartureDateIn) && string.IsNullOrWhiteSpace(Request.ArrivalDateIn);

                try
                {

                    // Loading all requested carrier-plugins
                    ArrayList IntCarrier = Request.CarrierCodes != null ? new ArrayList(Request.CarrierCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.ToUpper().Trim()).ToArray()) : new ArrayList();
                    string ExcludeCarrier = Request.ExcludeCarrierCodes != null ? string.Join("@", Request.ExcludeCarrierCodes.Select(x => x.ToUpper().Trim()).ToArray()) : "";
                    ArrayList PluginList = null;

                    col = MatchingPlugins(IntCarrier, ExcludeCarrier, out PluginList, Request);
                    if (col != null && col.Count > 0)
                    {
                        ConcurrentBag<KeyValuePair<double, ResponseFare>> faresBag = new ConcurrentBag<KeyValuePair<double, ResponseFare>>();
                        var cts = Request.TimeOut > 0 ? new CancellationTokenSource(Request.TimeOut * 1000) : new CancellationTokenSource();
                        List<Task> Tasks = new List<Task>(col.Count);
                        int[] errors = Enumerable.Repeat(WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED, col.Count).ToArray();
                        int routingCallNb = 0;

                        string routingFailed = "";

                        for (int i = 0; i < col.Count; i++)
                        {
                            // check plugin routings
                            int k = i;
                            IWebFarePlugins plugin = col[k];
                            plugin.TransactionID = TransactionID;
                            string pluginName = GetPluginName(plugin);
                            string pluginID = plugin.CarrierCode + plugin.TypeName;

                            var routings = CheckRoutes(pluginID, Request);
                            if (routings == 0)
                            {
                                // no matching route
                                routingFailed += plugin.CarrierCode + "_0" + " ";
                                errors[k] = 0;
                                continue;
                            }
                            if (routings == -1 && (routingCallNb >= 10 || ((PluginDefinition)PluginList[k]).IsNoRouting()))
                            {
                                routingFailed += plugin.CarrierCode + (routingCallNb >= 10 ? "_-10" : "_-1") + " ";
                                errors[k] = 0;
                                continue;
                            }

                            // start plugin threads
                            Tasks.Add(Task.Run(() =>
                            {
                                bool startAvail = true;
                                if (routings == -1)
                                {
                                    // no routings 
                                    routingCallNb++;
                                    Routing[] RoutingResponses = null;
                                    ResponseInfoDetails responseInfo = null;
                                    GetRoutings(TransactionID, "", "", out RoutingResponses, plugin.CarrierCode, plugin.AvailFaresRequest.Agents, 0, out responseInfo);
                                    startAvail = CheckRoutes(pluginID, Request) > 0;
                                }

                                if (startAvail)
                                {
                                    DumpText("Info", "GetAvailableFares: " + plugin.CarrierCode + " (" + pluginName + ") thread started");
                                    string pluginNameID = GetPluginNameID(plugin.CarrierCode, pluginName);
                                    Cache tsc = null;
                                    ResponseFare[] fares = null;
                                    int errorCode = 0;
                                    bool cached = false;
                                    DateTime cacheSetDate = DateTime.Now;
                                    int nRequestType = (int)RequestType.AvailableFares;
                                    if (_tscEnabled > 0)
                                    {
                                        // check TSC cache
                                        try
                                        {
                                            tsc = new Cache(_tscUri, (int)ApplicationType.WebFareEngine41);
                                            if (Request.Cache == null || Request.Cache.MaxCacheAge > 0)
                                            {
                                                int hours = Request.Cache != null ? Request.Cache.MaxCacheAge / 60 : 0;
                                                int minutes = Request.Cache != null ? Request.Cache.MaxCacheAge % 60 : 15;
                                                Hitchhiker.CacheClient.CacheReference.cacheStatus cacheStatus = Hitchhiker.CacheClient.CacheReference.cacheStatus.ok;
                                                fares = tsc.GetCachedValue<FaresRequest, ResponseFare[]>(nRequestType, pluginNameID, plugin.AvailFaresRequest, new TimeSpan(hours, minutes, 0), new TimeSpan(0, 0, _tscTimeOut), out cacheSetDate, ref cacheStatus);
                                                if (fares != null && fares.Count(x => !x.FareIdentifier.StartsWith(generatedID) || (Request.Cache != null && Request.Cache.ReturnEstimatedResults)) == 0)
                                                    fares = null;
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            DumpText("Error", "TSC error: " + ex.ToString());
                                        }
                                    }
                                    if (fares == null)
                                    {
                                        if (_tscEnabled == 0 || Request.Cache == null || Request.Cache.CacheFailRequestMode)
                                        {
                                            // call the plugin
                                            plugin.InternalGetAvailableFares();
                                            errorCode = plugin.ErrorCode;
                                            if (plugin.ErrorCode >= 0 && plugin.PluginResponses != null)
                                            {
                                                fares = (ResponseFare[])plugin.PluginResponses.ToArray(typeof(ResponseFare));
                                                SetCache<FaresRequest, ResponseFare[]>(pluginNameID, errorCode, tsc, nRequestType, plugin.AvailFaresRequest, fares);
                                                if (plugin.ErrorCode > 0)
                                                {
                                                    ((PluginDefinition)PluginList[k]).IncrementAvailNb();
                                                    if (!oneway)
                                                    {
                                                        // set estimated oneway fares
                                                        if (_tscEnabled > 0 && (Request.Cache == null || Request.Cache.StoreValidResultsOnly == false))
                                                        {
                                                            FaresRequest newFareRequest = null;
                                                            ResponseFare[] newFaresResponse = null;
                                                            for (int leg = 1; leg <= 2; leg++)
                                                            {
                                                                if (SplitFares(leg, plugin.AvailFaresRequest, fares, out newFareRequest, out newFaresResponse) > 0)
                                                                    SetCache<FaresRequest, ResponseFare[]>(pluginNameID, errorCode, tsc, nRequestType, newFareRequest, newFaresResponse);
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        errorCode = fares.Length;
                                        cached = true;
                                    }
                                    errors[k] = errorCode;
                                    DumpText("Info", "GetAvailableFares: " + plugin.CarrierCode + " (" + pluginName + ") returned " + errorCode.ToString() + (cached ? " (cached)" : ""));

                                    // check fare responses
                                    if (fares != null && errorCode > 0)
                                    {
                                        foreach (ResponseFare Fare in fares)
                                        {
                                            if (Fare.FareIdentifier.StartsWith(generatedID) && (Request.Cache == null || !Request.Cache.ReturnEstimatedResults))
                                                continue;
                                            double nPrice = 0.0;
                                            if (!ParsePrice(Fare, Request.CurrencyCode, out nPrice))
                                                continue;
                                            if (cached)
                                                Fare.CacheDetails = new CacheResponse(cacheSetDate.ToString("yyyyMMddHHmmss"), Fare.FareIdentifier.StartsWith(generatedID) ? CacheResponse.SourceEnum.ESTIMATED : CacheResponse.SourceEnum.CACHED);
                                            if (Fare.AgentID != null && m_nReturnAgentPassword == 0)
                                                Fare.AgentID.Agent_PWD = "";
                                            faresBag.Add(new KeyValuePair<double, ResponseFare>(nPrice, Fare));
                                        }
                                    }
                                }
                                else
                                    errors[k] = 0;

                            }));
                        }

                        if (routingFailed != "")
                            DumpText("Info", routingFailed + "was rejected by the routing check");

                        try
                        {
                            Task.WaitAll(Tasks.ToArray(), cts.Token);
                        }
                        catch
                        { }

                        // dump errors
                        for (int i = 0; i < errors.Length; i++)
                        {
                            if (errors[i] == WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED)
                            {
                                DumpText("Info", "GetAvailableFares: " + col[i].CarrierCode + " timed out");
                                if (((PluginDefinition)PluginList[i]).SetTimedOut(Request.TimeOut) == 1)
                                    DumpText("Info", "Plugin: Carrier " + col[i].CarrierCode + " turned off (too many timeouts)");
                                if (errors.Length == 1)
                                    nResult = WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;
                            }
                        }

                        if (nResult != WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED)
                        {
                            // sort the response by price
                            nResult = faresBag.Count;
                            List<KeyValuePair<double, ResponseFare>> fareResponses = faresBag.ToList();
                            if (nResult > 0)
                            {
                                if (Request.AirlineFlexibility > 0)
                                {
                                    var carrierGroups = fareResponses.OrderBy(x => x.Value.CarrierCode).ThenBy(y => y.Key).ToLookup(x => x.Value.CarrierCode);
                                    int maxNb = carrierGroups.Max(x => x.Count());
                                    fareResponses = new List<KeyValuePair<double, ResponseFare>>();
                                    for (int i = 0; i < maxNb; i++)
                                    {
                                        foreach (var carrier in carrierGroups)
                                        {
                                            if (i < carrier.Count())
                                                fareResponses.Add(carrier.ElementAt(i));
                                            if (Request.NumberOfFares > 0 && fareResponses.Count >= Request.NumberOfFares)
                                                break;
                                        }
                                        if (Request.NumberOfFares > 0 && fareResponses.Count >= Request.NumberOfFares)
                                            break;
                                    }
                                }
                                fareResponses = (from f in fareResponses orderby f.Key ascending group f by f.Key + f.Value.FareIdentifier into g select g.First()).ToList();
                                nResult = fareResponses.Count;
                            }

                            // Creating the response array                                                        
                            if (Request.NumberOfFares > 0 && nResult > Request.NumberOfFares)
                                nResult = Request.NumberOfFares;
                            Response = fareResponses.Select(x => x.Value).Take(nResult).ToArray();
                            for (int i = 0; i < nResult; i++)
                                TravelTimeCalculation(Response[i]);
                        }
                    }
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetAvailableFares: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }

            try
            {
                DumpText("Debug", "GetAvailableFares: Trace fares.");
                m_XMLTracer.WriteFaresResponses(TransactionID, m_nThreadID, Response, nResult);
                DumpText("Info", "GetAvailableFares: Finished: " + nResult.ToString());
                DumpRequestTime("GetAvailableFares", StartTime);
            }
            catch (Exception ex)
            {
                string errText = ex.ToString();
                ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                DumpText("Error", "GetAvailableFares: " + errText);
                nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            }

            // Returning the number of results or a negative error number
            return nResult;
        }


        bool ParsePrice(ResponseFare Fare, string CurrencyCode, out double nPrice, bool convert = true)
        {
            nPrice = 0.0;
            if (Fare.PaxFares == null || Fare.PaxFares.Length == 0)
                return false;
            foreach (var f in Fare.PaxFares)
            {
                try
                {
                    nPrice = double.Parse(f.EquivFare, nfi) + double.Parse(f.EquivTax, nfi);
                    if (nPrice < 0.0)
                        return false;
                }
                catch
                {
                    return false;
                }
            }
            if (convert)
            {
                try
                {
                    nPrice = double.Parse(Fare.PaxFares[0].Fare, nfi) + double.Parse(Fare.PaxFares[0].Tax, nfi);
                }
                catch
                {
                    try
                    {
                        nPrice = double.Parse(Fare.PaxFares[0].EquivFare, nfi) + double.Parse(Fare.PaxFares[0].EquivTax, nfi) + 1000;
                    }
                    catch
                    {
                        return false;
                    }
                }
            }
            return true;
        }


        int CheckRoutes(string pluginID, FaresRequest Request)
        {
            if (!_carrierRoutings.ContainsKey(pluginID) || IsRoutingExpired(pluginID))
                return -1;
            if (Request.RequestLegs != null)
            {
                foreach (var leg in Request.RequestLegs)
                {
                    if (!_carrierRoutings[pluginID].Any(x => (x.OriginCode == "***" || leg.MultiDepartureCodes.Any(o => x.OriginCode.Contains(o))) && (x.DestinationCode == "***" || leg.MultiArrivalCodes.Any(d => x.DestinationCode.Contains(d)))))
                        return 0;
                }
            }
            else
            {
                if (!_carrierRoutings[pluginID].Any(x => Request.MultiDepartureCodesOut.Contains(x.OriginCode) && Request.MultiArrivalCodesOut.Contains(x.DestinationCode)))
                    return 0;
            }
            return 1;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] Responses, out ResponseInfoDetails ResponseInfo)
        {
            Responses = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            DateTime StartTime = DateTime.Now;
            int nResult = 0;

            try
            {
                DumpText("Info", "GetCalendarFares" + " (Server v" + _serverVersion + ")");
                m_XMLTracer.WriteFaresRequest(TransactionID, m_nThreadID, Request);

                nResult = CheckGetCalendarFaresRequest(ref Request);
                if (nResult == 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                    nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;
                if (nResult >= 0)
                {
                    if (Request.TimeOut == 0)
                        Request.TimeOut = m_nGlobalTimeout > 0 ? m_nGlobalTimeout : 10 * 60;
                    bool oneway = Request.RequestLegs != null ? Request.RequestLegs.Length == 1 : string.IsNullOrWhiteSpace(Request.DepartureDateIn) && string.IsNullOrWhiteSpace(Request.ArrivalDateIn);

                    // Loading all requested carrier-plugins
                    ArrayList IntCarrier = Request.CarrierCodes != null ? new ArrayList(Request.CarrierCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.ToUpper().Trim()).ToArray()) : new ArrayList();
                    string ExcludeCarrier = Request.ExcludeCarrierCodes != null ? string.Join("@", Request.ExcludeCarrierCodes.Select(x => x.ToUpper().Trim()).ToArray()) : "";
                    ArrayList PluginList = null;
                    PluginCollection col = MatchingPlugins(IntCarrier, ExcludeCarrier, out PluginList, Request);

                    if (col != null && col.Count > 0)
                    {
                        ConcurrentBag<KeyValuePair<string, ResponseFare>> fares = new ConcurrentBag<KeyValuePair<string, ResponseFare>>();
                        var cts = Request.TimeOut > 0 ? new CancellationTokenSource(Request.TimeOut * 1000) : new CancellationTokenSource();
                        List<Task> Tasks = new List<Task>(col.Count);
                        int[] errors = Enumerable.Repeat(WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED, col.Count).ToArray();

                        for (int i = 0; i < col.Count; i++)
                        {
                            // check plugin routings
                            int k = i;
                            IWebFarePlugins plugin = col[k];
                            plugin.TransactionID = TransactionID;
                            string pluginName = GetPluginName(plugin);
                            string pluginID = plugin.CarrierCode + plugin.TypeName;

                            // if we already loaded the routes and it does not contain the airports then skip the carrier
                            var routings = CheckRoutes(pluginID, Request);
                            if (routings == 0)
                            {
                                errors[k] = 0;
                                continue;
                            }

                            // start plugin threads
                            Tasks.Add(Task.Run(() =>
                            {
                                ResponseInfoDetails responseInfo = null;
                                bool startAvail = true;
                                if (routings == -1)
                                {
                                    // loaded the routes because they are missing
                                    Routing[] RoutingResponses = null;
                                    GetRoutings(TransactionID, "", "", out RoutingResponses, plugin.CarrierCode, plugin.AvailFaresRequest.Agents, 0, out responseInfo);
                                    startAvail = CheckRoutes(pluginID, Request) > 0;
                                }

                                if (startAvail)
                                {
                                    DumpText("Info", "GetCalendarFares: " + plugin.CarrierCode + " (" + pluginName + ") thread started");
                                    string pluginNameID = GetPluginNameID(plugin.CarrierCode, pluginName);
                                    Cache tsc = null;
                                    CalendarResponse[] calendars = null;
                                    int errorCode = 0;
                                    bool cached = false;
                                    DateTime cacheSetDate = DateTime.Now;
                                    int nRequestType = (int)RequestType.CalendarDisplay;
                                    if (_tscEnabled > 0)
                                    {
                                        // check TSC cache
                                        try
                                        {
                                            tsc = new Cache(_tscUri, (int)ApplicationType.WebFareEngine41);
                                            if (Request.Cache == null || Request.Cache.MaxCacheAge > 0)
                                            {
                                                int hours = Request.Cache != null ? Request.Cache.MaxCacheAge / 60 : 0;
                                                int minutes = Request.Cache != null ? Request.Cache.MaxCacheAge % 60 : 15;
                                                Hitchhiker.CacheClient.CacheReference.cacheStatus cacheStatus = Hitchhiker.CacheClient.CacheReference.cacheStatus.ok;
                                                calendars = tsc.GetCachedValue<FaresRequest, CalendarResponse[]>(nRequestType, pluginNameID, plugin.AvailFaresRequest, new TimeSpan(hours, minutes, 0), new TimeSpan(0, 0, _tscTimeOut), out cacheSetDate, ref cacheStatus);
                                                if (calendars != null && calendars.Count(x => x.CellFares.Count(y => !y.FareIdentifier.StartsWith(generatedID) || (Request.Cache != null && Request.Cache.ReturnEstimatedResults)) > 0) == 0)
                                                    calendars = null;
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            DumpText("Error", "TSC error: " + ex.ToString());
                                        }
                                    }
                                    if (calendars == null)
                                    {
                                        if (_tscEnabled == 0 || Request.Cache == null || Request.Cache.CacheFailRequestMode)
                                        {
                                            // call the plugin
                                            errorCode = plugin.InternalGetCalendarFares(TransactionID, plugin.AvailFaresRequest, out calendars);
                                            if (errorCode >= 0 && calendars != null && calendars.Length > 0)
                                            {
                                                SetCache<FaresRequest, CalendarResponse[]>(pluginNameID, errorCode, tsc, nRequestType, plugin.AvailFaresRequest, calendars);
                                                if (errorCode > 0)
                                                {
                                                    ((PluginDefinition)PluginList[k]).IncrementAvailNb();
                                                    if (!oneway)
                                                    {
                                                        // set estimated oneway fares
                                                        if (_tscEnabled > 0 && (Request.Cache == null || Request.Cache.StoreValidResultsOnly == false))
                                                        {
                                                            for (int leg = 1; leg <= 2; leg++)
                                                            {
                                                                FaresRequest newFareRequest = null;
                                                                CalendarResponse[] cals = new CalendarResponse[calendars.Length];
                                                                for (int j = 0; j < calendars.Length; j++)
                                                                {
                                                                    ResponseFare[] newFaresResponse = null;
                                                                    if (SplitFares(leg, plugin.AvailFaresRequest, calendars[j].CellFares, out newFareRequest, out newFaresResponse) > 0)
                                                                        cals[j] = new CalendarResponse() { CellIDOut = calendars[j].CellIDOut, CellIDIn = calendars[j].CellIDIn, CellFares = newFaresResponse };
                                                                }
                                                                SetCache<FaresRequest, CalendarResponse[]>(pluginNameID, errorCode, tsc, nRequestType, newFareRequest, cals);
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        errorCode = calendars.Length;
                                        cached = true;
                                    }
                                    errors[k] = errorCode;
                                    DumpText("Info", "GetCalendarFares: " + plugin.CarrierCode + " (" + pluginName + ") returned " + errorCode.ToString() + (cached ? " (cached)" : ""));

                                    // check fare responses
                                    if (calendars != null && errorCode > 0)
                                    {
                                        foreach (var calendar in calendars)
                                        {
                                            string key = calendar.CellIDOut + ";" + calendar.CellIDIn;
                                            foreach (ResponseFare Fare in calendar.CellFares)
                                            {
                                                if (Fare.FareIdentifier.StartsWith(generatedID) && (Request.Cache == null || !Request.Cache.ReturnEstimatedResults))
                                                    continue;
                                                double nPrice = 0.0;
                                                if (!ParsePrice(Fare, Request.CurrencyCode, out nPrice, false))
                                                    continue;
                                                if (cached)
                                                    Fare.CacheDetails = new CacheResponse(cacheSetDate.ToString("yyyyMMddHHmmss"), Fare.FareIdentifier.StartsWith(generatedID) ? CacheResponse.SourceEnum.ESTIMATED : CacheResponse.SourceEnum.CACHED);
                                                if (Fare.AgentID != null && m_nReturnAgentPassword == 0)
                                                    Fare.AgentID.Agent_PWD = "";
                                                fares.Add(new KeyValuePair<string, ResponseFare>(key, Fare));
                                            }
                                        }
                                    }
                                }
                                else
                                    errors[k] = 0;
                            }));
                        }

                        try
                        {
                            Task.WaitAll(Tasks.ToArray(), cts.Token);
                        }
                        catch
                        { }

                        // dump errors
                        for (int i = 0; i < errors.Length; i++)
                        {
                            if (errors[i] == WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED)
                            {
                                DumpText("Info", "GetCalendarFares: " + col[i].CarrierCode + " timed out");
                                if (((PluginDefinition)PluginList[i]).SetTimedOut(Request.TimeOut) == 1)
                                    DumpText("Info", "Plugin: Carrier " + col[i].CarrierCode + " turned off (too many timeouts)");
                                if (errors.Length == 1)
                                    nResult = WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;
                            }
                        }

                        if (nResult != WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED)
                        {
                            // sort the response 
                            Dictionary<string, List<KeyValuePair<double, ResponseFare>>> calendarFares = new Dictionary<string, List<KeyValuePair<double, ResponseFare>>>();
                            foreach (var f in fares)
                            {
                                double nPrice = 0.0;
                                if (!ParsePrice(f.Value, Request.CurrencyCode, out nPrice))
                                    continue;
                                if (!calendarFares.ContainsKey(f.Key))
                                    calendarFares[f.Key] = new List<KeyValuePair<double, ResponseFare>>();
                                calendarFares[f.Key].Add(new KeyValuePair<double, ResponseFare>(nPrice, f.Value));
                            }
                            List<CalendarResponse> resp = new List<CalendarResponse>();
                            if (calendarFares.Count > 0)
                            {
                                foreach (var cf in calendarFares.Keys.ToList())
                                {
                                    if (Request.AirlineFlexibility > 0)
                                    {
                                        var carrierGroups = calendarFares[cf].OrderBy(x => x.Value.CarrierCode).ThenBy(y => y.Key).ToLookup(x => x.Value.CarrierCode);
                                        int maxNb = carrierGroups.Max(x => x.Count());
                                        calendarFares[cf] = new List<KeyValuePair<double, ResponseFare>>();
                                        for (int i = 0; i < maxNb; i++)
                                        {
                                            foreach (var carrier in carrierGroups)
                                            {
                                                if (i < carrier.Count())
                                                    calendarFares[cf].Add(carrier.ElementAt(i));
                                                if (Request.NumberOfFares > 0 && calendarFares[cf].Count >= Request.NumberOfFares)
                                                    break;
                                            }
                                            if (Request.NumberOfFares > 0 && calendarFares[cf].Count >= Request.NumberOfFares)
                                                break;
                                        }
                                    }
                                    calendarFares[cf] = calendarFares[cf].OrderBy(x => x.Key).ToList();
                                    if (Request.NumberOfFares > 0 && calendarFares[cf].Count > Request.NumberOfFares)
                                        calendarFares[cf] = calendarFares[cf].Take(Request.NumberOfFares).ToList();
                                    foreach (var item in calendarFares[cf])
                                        TravelTimeCalculation(item.Value);
                                    resp.Add(new CalendarResponse() { CellIDOut = int.Parse(cf.Split(';')[0]), CellIDIn = int.Parse(cf.Split(';')[1]), CellFares = calendarFares[cf].Select(x => x.Value).ToArray() });
                                }
                            }

                            // Creating the response array sorted by cellID
                            nResult = resp.Count;
                            resp = resp.OrderBy(x => x.CellIDOut).ThenBy(y => y.CellIDIn).ToList();
                            Responses = nResult > 0 ? resp.ToArray() : null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                string errText = ex.ToString();
                ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                DumpText("Error", "GetAvailableFares: " + errText);
                nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            }

            DumpText("Info", "GetCalendarFares: Trace fares.");
            m_XMLTracer.WriteCalendarResponses(TransactionID, m_nThreadID, Responses, nResult);
            DumpText("Info", "GetCalendarFares: Finished: " + nResult.ToString());
            DumpRequestTime("GetCalendarFares", StartTime);

            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetFareRules(string TransactionID, string FareIdentifier, out string FareRule, string LanguageCode, Agent AgentID, out ResponseInfoDetails ResponseInfo)
        {
            FareRule = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetFareRules" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteRuleRequest(TransactionID, m_nThreadID, FareIdentifier, AgentID);

            int nResult = 0;
            IWebFarePlugins plugin = null;

            // Check if the fareidentifier is big enough to hold the carrier code
            if ((FareIdentifier == null) || (FareIdentifier.Length < 3) || FareIdentifier.StartsWith(generatedID))
                nResult = WebFareErrors.ERR_INVALID_FARE_ID;
            if (nResult == 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            string CarrierCode = "";
            bool cached = false;

            if (nResult == 0)
            {
                try
                {
                    CarrierCode = FareIdentifier.Split('|')[0];
                    // Get the one and ONLY plugin for this command
                    int nOptional = GetOptional(CarrierCode, ref AgentID);
                    plugin = GetPluginForCarrier(CarrierCode, nOptional);

                    if (plugin != null)
                    {
                        szPluginName = GetPluginName(plugin);
                        string pluginNameID = GetPluginNameID(CarrierCode, szPluginName);
                        Cache tsc = null;
                        int nRequestType = (int)Hitchhiker.CacheClient.RequestType.RuleInfomation;
                        string tscRequest = XMLTracer.Serialize(0, typeof(XMLTracer.RuleRequest), new XMLTracer.RuleRequest(FareIdentifier, AgentID), false);
                        GetCache<string, string>(pluginNameID, out tsc, nRequestType, tscRequest, out FareRule);
                        if (FareRule == null)
                        {
                            nResult = plugin.InternalGetFareRules(TransactionID, FareIdentifier, out FareRule, LanguageCode, AgentID, ref ResponseInfo);
                            SetCache<string, string>(pluginNameID, nResult, tsc, nRequestType, tscRequest, FareRule);
                        }
                        else
                        {
                            nResult = 1;
                            cached = true;
                        }
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_FARE_ID;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetFareRules: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            m_XMLTracer.WriteRuleResponse(TransactionID, m_nThreadID, FareRule, nResult);
            DumpText("Info", "GetFareRules for " + CarrierCode + " (" + szPluginName + "): Finished: " + nResult.ToString() + (cached ? " (cached)" : ""));
            DumpRequestTime("GetFareRules", StartTime);

            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetPaymentMethods(string TransactionID, out PaymentMethod[] Response, DetailRequest Request, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            DateTime StartTime = DateTime.Now;
            string szPluginName = "UNKNOWN";
            DumpText("Info", "GetPaymentMethods" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WritePaymentMethodsRequest(TransactionID, m_nThreadID, Request);

            int nResult = CheckPaymentMethods(Request);
            if (Request.FareIdentifier == null || Request.FareIdentifier.Length < 3 || Request.FareIdentifier.StartsWith(generatedID))
                nResult = WebFareErrors.ERR_INVALID_FARE_ID;
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            if (string.IsNullOrEmpty(Request.CarrierCode))
                Request.CarrierCode = Request.FareIdentifier.Split('|')[0];

            IWebFarePlugins plugin = null;
            bool cached = false;

            if (nResult >= 0)
            {
                try
                {
                    int nOptional = GetOptional(Request.CarrierCode, ref Request.AgentID);
                    plugin = GetPluginForCarrier(Request.CarrierCode, nOptional);
                    if (plugin != null)
                    {
                        szPluginName = GetPluginName(plugin);
                        string pluginNameID = GetPluginNameID(Request.CarrierCode, szPluginName);
                        Cache tsc = null;
                        int nRequestType = (int)Hitchhiker.CacheClient.RequestType.TaxesAndFees;
                        GetCache<DetailRequest, PaymentMethod[]>(pluginNameID, out tsc, nRequestType, Request, out Response);
                        if (Response == null)
                        {
                            nResult = plugin.InternalGetPaymentMethods(TransactionID, Request, out Response, ref ResponseInfo);
                            SetCache<DetailRequest, PaymentMethod[]>(pluginNameID, nResult, tsc, nRequestType, Request, Response);
                        }
                        else
                        {
                            nResult = Response.Length;
                            cached = true;
                        }

                        if (m_nStrictCurrencyCheck == 1 && nResult > 0 && Response != null && Response.Length > 0)
                        {
                            foreach (PaymentMethod P in Response)
                            {
                                if ((P.PaymentFee?.Amount != null && P.PaymentFee.Amount.IndexOf(":") != -1) || (P.BookingFee?.Amount != null && P.BookingFee.Amount.IndexOf(":") != -1))
                                {
                                    Response = new PaymentMethod[0];
                                    nResult = WebFareErrors.ERR_UNKNOWN_CURRENCY;
                                    break;
                                }
                            }
                        }

                    }
                    else
                        nResult = WebFareErrors.ERR_NO_MATCHING_CARRIER_PLUGIN;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetPaymentMethods: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            try
            {
                m_XMLTracer.WritePaymentMethodsResponse(TransactionID, m_nThreadID, Request.CarrierCode, Response, nResult);
                DumpText("Info", "GetPaymentMethods for " + Request.CarrierCode + " (" + szPluginName + "): Finished: " + nResult.ToString() + (cached ? " (cached)" : ""));
                DumpRequestTime("GetPaymentMethods", StartTime);
            }
            catch
            {
            }

            // Returning the number of results or a negative error number
            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, out ResponseInfoDetails ResponseInfo)
        {
            Responses = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetBoardingDetails" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteBoardingDetailsRequest(TransactionID, m_nThreadID, Request);

            int nResult = CheckPaymentMethods(Request);
            if (Request.FareIdentifier == null || Request.FareIdentifier.Length < 3 || Request.FareIdentifier.StartsWith(generatedID))
                nResult = WebFareErrors.ERR_INVALID_FARE_ID;
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            if (string.IsNullOrEmpty(Request.CarrierCode))
                Request.CarrierCode = Request.FareIdentifier.Split('|')[0];

            IWebFarePlugins plugin = null;
            bool cached = false;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.CarrierCode, GetOptional(Request.CarrierCode, ref Request.AgentID));
                    if (plugin != null)
                    {
                        szPluginName = GetPluginName(plugin);
                        string pluginNameID = GetPluginNameID(Request.CarrierCode, szPluginName); ;
                        Cache tsc = null;
                        int nRequestType = (int)Hitchhiker.CacheClient.RequestType.AncillaryServices;
                        GetCache<DetailRequest, BoardingDetails[]>(pluginNameID, out tsc, nRequestType, Request, out Responses);
                        if (Responses == null)
                        {
                            nResult = plugin.InternalGetBoardingDetails(TransactionID, Request, out Responses, ref ResponseInfo);
                            SetCache<DetailRequest, BoardingDetails[]>(pluginNameID, nResult, tsc, nRequestType, Request, Responses);
                        }
                        else
                        {
                            nResult = Responses.Length;
                            cached = true;
                        }
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetBoardingDetails: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            m_XMLTracer.WriteBoardingDetailsResponse(TransactionID, m_nThreadID, Responses, nResult);
            DumpText("Info", "GetBoardingDetails for " + Request.CarrierCode + " (" + szPluginName + ") : Finished: " + nResult.ToString() + (cached ? " (cached)" : ""));
            DumpRequestTime("GetBoardingDetails", StartTime);

            // Returning the number of results or a negative error number
            return nResult;

        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetSeatMaps(string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, out ResponseInfoDetails ResponseInfo)
        {

            Responses = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetSeatMaps" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteSeatMapsRequest(TransactionID, m_nThreadID, Request);

            string carrierCode = "";
            string currencyCode = "";
            Agent agent = null;
            if (string.IsNullOrEmpty(Request.BookingID?.ConfirmationKey))
            {
                if (string.IsNullOrEmpty(Request.FareID?.FareIdentifier) || Request.FareID.FareIdentifier.StartsWith(generatedID))
                    return WebFareErrors.ERR_INVALID_FARE_ID;
                if (string.IsNullOrEmpty(Request.FareID.FlightIdentifiers?.ElementAtOrDefault(0)))
                    return WebFareErrors.ERR_INVALID_FLIGHT_ID;
                carrierCode = !string.IsNullOrEmpty(Request.FareID.CarrierCode) ? Request.FareID?.CarrierCode : Request.FareID.FareIdentifier.Split('|')[0];
                currencyCode = Request.FareID.CurrencyCode;
                agent = Request.FareID.AgentID;
            }
            else
            {
                carrierCode = Request.BookingID.CarrierCode;
                currencyCode = Request.BookingID.CurrencyCode;
                agent = Request.BookingID.AgentID;
            }
            if (string.IsNullOrEmpty(carrierCode))
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;
            if (string.IsNullOrEmpty(currencyCode))
                return WebFareErrors.ERR_INVALID_CURRENCY;

            int nResult = WebFareErrors.ERR_SUCCESS;
            IWebFarePlugins plugin = null;
            bool cached = false;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command                    
                    plugin = GetPluginForCarrier(carrierCode, GetOptional(carrierCode, ref agent));
                    if (plugin != null)
                    {
                        szPluginName = GetPluginName(plugin);
                        string pluginNameID = GetPluginNameID(carrierCode, szPluginName);
                        Cache tsc = null;
                        int nRequestType = (int)Hitchhiker.CacheClient.RequestType.SeatMap;
                        GetCache<SeatMapRequest, SeatMap[]>(pluginNameID, out tsc, nRequestType, Request, out Responses, 0, 15);
                        if (Responses == null)
                        {
                            nResult = plugin.InternalGetSeatMaps(TransactionID, Request, out Responses, ref ResponseInfo);
                            SetCache<SeatMapRequest, SeatMap[]>(pluginNameID, nResult, tsc, nRequestType, Request, Responses);
                        }
                        else
                        {
                            nResult = Responses.Length;
                            cached = true;
                        }
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetSeatMaps: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                // Release the plugin
                FreePlugin(plugin);
            }

            m_XMLTracer.WriteSeatMapsResponse(TransactionID, m_nThreadID, Responses, nResult);
            DumpText("Info", "GetSeatMaps for " + carrierCode + " (" + szPluginName + ") : Finished: " + nResult.ToString() + (cached ? " (cached)" : ""));
            DumpRequestTime("GetSeatMaps", StartTime);

            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************        
        public int GetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, out ResponseInfoDetails ResponseInfo)
        {

            Responses = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetAdditionalServices" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteAdditionalServicesRequest(TransactionID, m_nThreadID, Request);

            string carrierCode = "";
            string currencyCode = "";
            Agent agent = null;
            if (string.IsNullOrEmpty(Request.BookingID?.ConfirmationKey))
            {
                if (string.IsNullOrEmpty(Request.FareID?.FareIdentifier) || Request.FareID.FareIdentifier.StartsWith(generatedID))
                    return WebFareErrors.ERR_INVALID_FARE_ID;
                if (string.IsNullOrEmpty(Request.FareID.FlightIdentifiers?.ElementAtOrDefault(0)))
                    return WebFareErrors.ERR_INVALID_FLIGHT_ID;
                carrierCode = !string.IsNullOrEmpty(Request.FareID.CarrierCode) ? Request.FareID?.CarrierCode : Request.FareID.FareIdentifier.Split('|')[0];
                currencyCode = Request.FareID.CurrencyCode;
                agent = Request.FareID.AgentID;
            }
            else
            {
                carrierCode = Request.BookingID.CarrierCode;
                currencyCode = Request.BookingID.CurrencyCode;
                agent = Request.BookingID.AgentID;
            }
            if (string.IsNullOrEmpty(carrierCode))
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;
            if (string.IsNullOrEmpty(currencyCode))
                return WebFareErrors.ERR_INVALID_CURRENCY;

            int nResult = WebFareErrors.ERR_SUCCESS;
            IWebFarePlugins plugin = null;
            bool cached = false;

            try
            {
                // Get the one and ONLY plugin for this command                    
                plugin = GetPluginForCarrier(carrierCode, GetOptional(carrierCode, ref agent));
                if (plugin != null)
                {
                    szPluginName = GetPluginName(plugin);
                    string pluginNameID = GetPluginNameID(carrierCode, szPluginName);
                    Cache tsc = null;
                    int nRequestType = (int)RequestType.AncillaryServices;
                    GetCache<ServiceRequest, ServiceResponse[]>(pluginNameID, out tsc, nRequestType, Request, out Responses, 0, 15);
                    if (Responses == null)
                    {
                        nResult = plugin.InternalGetAdditionalServices(TransactionID, Request, out Responses, ref ResponseInfo);
                        SetCache<ServiceRequest, ServiceResponse[]>(pluginNameID, nResult, tsc, nRequestType, Request, Responses);
                    }
                    else
                    {
                        nResult = Responses.Length;
                        cached = true;
                    }
                }
                else
                    nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
            }
            catch (Exception ex)
            {
                string errText = ex.ToString();
                ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                DumpText("Error", "GetAdditionalServices: " + errText);
                nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            }

            m_XMLTracer.WriteAdditionalServicesResponse(TransactionID, m_nThreadID, Responses, nResult);
            DumpText("Info", "GetAdditionalServices for " + carrierCode + " (" + szPluginName + ") : Finished: " + nResult.ToString() + (cached ? " (cached)" : ""));
            DumpRequestTime("GetAdditionalServices", StartTime);

            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetFareQuote(string TransactionID, BookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
        {

            ResponseInfo = FillResponseInfo();
            m_TransactionID = TransactionID;
            Response = null;

            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetFareQuote" + " (Server v" + _serverVersion + ")");
            string xmlRequest = m_XMLTracer.WriteBookingRequest(TransactionID, m_nThreadID, Request);

            nResult = CheckBookFlight(ref Request, true);
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            string CarrierCode = Request.FareIdentifier.Split('|')[0];
            IWebFarePlugins plugin = null;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command                    
                    string szPassword = "";
                    PluginDefinition plugindef = null;
                    plugin = GetPluginForCarrier(CarrierCode, GetOptional(CarrierCode, ref Request.AgentID), out szPassword, out plugindef);
                    if (plugin != null)
                    {
                        szPluginName = GetPluginName(plugin);

                        if (Request.ContactAddress != null && string.IsNullOrEmpty(Request.ContactAddress.Password))
                            Request.ContactAddress.Password = szPassword;
                        if (Request.InvoiceAddress != null && string.IsNullOrEmpty(Request.InvoiceAddress.Password))
                            Request.InvoiceAddress.Password = szPassword;

                        // remove unrequested SSRs
                        FilterSSRs(Request, plugindef.m_PluginSpecifics[1]);

                        // Call the booking function of the plugin
                        nResult = plugin.InternalGetFareQuote(TransactionID, Request, out Response, ref ResponseInfo);
                    }
                    else
                        nResult = WebFareErrors.ERR_NO_MATCHING_CARRIER_PLUGIN;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetFareQuote: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }

            m_XMLTracer.WriteBookingResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "GetFareQuote for " + CarrierCode + " (" + szPluginName + ") : Finished: " + nResult.ToString());
            DumpRequestTime("GetFareQuote", StartTime);

            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int BookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
        {

            ResponseInfo = FillResponseInfo();
            m_TransactionID = TransactionID;
            BookingResponse response = Response = null;

            int nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "BookFlight for user " + FlightToBook.UserName + " (Server v" + _serverVersion + ")");
            string xmlRequest = m_XMLTracer.WriteBookingRequest(TransactionID, m_nThreadID, FlightToBook);

            // Initializing with 0
            nResult = CheckBookFlight(ref FlightToBook);
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            string CarrierCode = FlightToBook.FareIdentifier.Split('|')[0];
            IWebFarePlugins plugin = null;
            bool internalBooking = true;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command                    
                    string szPassword = "";
                    PluginDefinition plugindef = null;
                    Agent origAgent = new Agent(FlightToBook.AgentID);
                    plugin = GetPluginForCarrier(CarrierCode, GetOptional(CarrierCode, ref FlightToBook.AgentID), out szPassword, out plugindef);
                    // transfer the booking to a different carrier
                    if (plugin != null && !string.IsNullOrEmpty(plugindef.m_BookingCarrier) && plugindef.m_BookingCarrier != CarrierCode)
                    {
                        origAgent.CarrierCode = plugindef.m_BookingCarrier;
                        plugin = GetPluginForCarrier(plugindef.m_BookingCarrier, GetOptional(plugindef.m_BookingCarrier, ref origAgent), out szPassword, out plugindef);
                        FlightToBook.AgentID = origAgent;
                    }

                    if (plugin != null)
                    {
                        if (string.IsNullOrEmpty(FlightToBook.ContactAddress.Password))
                            FlightToBook.ContactAddress.Password = szPassword;
                        if (string.IsNullOrEmpty(FlightToBook.InvoiceAddress.Password))
                            FlightToBook.InvoiceAddress.Password = szPassword;

                        // remove unrequested SSRs
                        FilterSSRs(FlightToBook, plugindef.m_PluginSpecifics[1]);

                        try
                        {
                            ChannelFactory<IWebFares> channelFactory = null;
                            IWebFares WFE = GetBookingService(ref channelFactory, plugindef.m_PluginSpecifics[12]);
                            if (WFE != null)
                            {
                                // transfer booking request to another WFE server if necessary
                                DumpText("Info", "BookFlight transfer to: " + channelFactory.Endpoint.Address.ToString());
                                nResult = WFE.BookFlight(TransactionID, FlightToBook, out Response, out ResponseInfo);
                                CloseBookingService(ref channelFactory, ref WFE);
                                internalBooking = false;
                            }
                            else
                            {
                                // Call the booking function of the plugin
                                nResult = plugin.InternalBookFlight(TransactionID, FlightToBook, out Response, ref ResponseInfo);
                            }
                        }
                        catch (Exception ex)
                        {
                            DumpText("Error", "BookFlight transfer: " + ex.ToString());
                            nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                        }
                        szPluginName = GetPluginName(plugin);
                    }
                    else
                        nResult = WebFareErrors.ERR_NO_MATCHING_CARRIER_PLUGIN;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "BookFlight for user " + FlightToBook.UserName + " : " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            if (nResult >= 0 && Response != null && string.IsNullOrWhiteSpace(Response.ConfirmationKey))
                nResult = WebFareErrors.ERR_NO_FILEKEY_RECEIVED;

            // send alarm mail if error or warning
            if (FlightToBook.TestBookingMode == 0 && internalBooking)
                SendAlarmMail(CarrierCode, TransactionID, FlightToBook, xmlRequest, Response, nResult, plugin, ResponseInfo);

#if !DEBUG
            if (nResult < 0 )            
                Response = null;            
#endif
            response = Response;
            m_XMLTracer.WriteBookingResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "BookFlight for " + CarrierCode + " (" + szPluginName + "): Finished: " + nResult.ToString());
            DumpRequestTime("BookFlight for user " + FlightToBook.UserName + ": ", StartTime);

#if !DEBUG
            // count the booking
            if (FlightToBook.TestBookingMode == 0 && internalBooking && _bookingCountingEnabled > 0)
                SendBookingStatistics(CarrierCode, TransactionID, FlightToBook, nResult, Response, plugin);
#endif

            if (nResult >= 0 && FlightToBook.AlarmTimeout > 0 && (DateTime.Now - StartTime).TotalSeconds > FlightToBook.AlarmTimeout)
                SendAlarmMail(CarrierCode, TransactionID, FlightToBook, xmlRequest, Response, WebFareErrors.ERR_BOOKING_CLIENT_CONNECTION_CLOSED, plugin, ResponseInfo);

            OperationContext.Current.Channel.Faulted += new EventHandler((object obj, EventArgs er) =>
            {
                if (FlightToBook.TestBookingMode == 0)
                {
                    SendAlarmMail(CarrierCode, TransactionID, FlightToBook, xmlRequest, response, WebFareErrors.ERR_BOOKING_CLIENT_CONNECTION_CLOSED, plugin, null);
                }
            });

            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int BookExternalFlight(string TransactionID, ExternalBookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
        {

            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            int nResult = WebFareErrors.ERR_FUNCTION_NOT_SUPPORTED;
            string CarrierCode = "";
            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "ExternalBookFlight" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteExternalBookingRequest(TransactionID, m_nThreadID, FlightToBook);

            //m_XMLTracer.WriteBookingResponse(TransactionID, Response, nResult);
            DumpText("Info", "BookFlight for " + CarrierCode + " (" + szPluginName + "): Finished: " + nResult.ToString());
            DumpRequestTime("ExternalBookFlight", StartTime);

            // Returning a success or a negative error number
            return nResult;
        }




        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, out ResponseInfoDetails ResponseInfo)
        {
            ResponsePNR = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetPNR" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteGetPNRRequest(TransactionID, m_nThreadID, Request);

            int nResult = 0;
            IWebFarePlugins plugin = null;

            // Check filekey
            if ((Request.ConfirmationKey == null) || (Request.ConfirmationKey.Length < 5))
                nResult = WebFareErrors.ERR_NO_FILEKEY_RECEIVED;
            if (nResult >= 0 && (Request.CurrencyCode == null || Request.CurrencyCode.Length != 3))
                nResult = WebFareErrors.ERR_INVALID_CURRENCY;
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;
            if (string.IsNullOrEmpty(Request.CarrierCode))
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.CarrierCode, GetOptional(Request.CarrierCode, ref Request.AgentID));

                    if (plugin != null)
                    {
                        nResult = plugin.InternalGetPNR(TransactionID, Request, out ResponsePNR, ref ResponseInfo);
                        szPluginName = GetPluginName(plugin);
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetPNR: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            m_XMLTracer.WriteGetPNRResponse(TransactionID, m_nThreadID, ResponsePNR, nResult);
            DumpText("Info", "GetPNR for " + Request.CarrierCode + " (" + szPluginName + ") and filekey " + Request.ConfirmationKey + " : Finished: " + nResult.ToString());
            DumpRequestTime("GetPNR", StartTime);

            // Returning the number of results or a negative error number
            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int ConfirmBooking(string TransactionID, ConfirmBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "ConfirmBooking" + " (Server v" + _serverVersion + ")");
            string xmlRequest = m_XMLTracer.WriteConfirmBookingRequest(TransactionID, m_nThreadID, Request);

            int nResult = WebFareErrors.ERR_SUCCESS;
            nResult = CheckConfirmBooking(ref Request);
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            IWebFarePlugins plugin = null;
            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.ConfirmationID.CarrierCode, GetOptional(Request.ConfirmationID.CarrierCode, ref Request.ConfirmationID.AgentID));
                    if (plugin != null)
                    {
                        nResult = plugin.InternalConfirmBooking(TransactionID, Request, out Response, ref ResponseInfo);
                        szPluginName = GetPluginName(plugin);
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "ConfirmBooking: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }
            if (nResult < 0)
                SendAlarmMail(Request.ConfirmationID.CarrierCode, TransactionID, Request, xmlRequest, Response, nResult, plugin, ResponseInfo);

            m_XMLTracer.WriteBookingResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "ConfirmBooking Finished: " + nResult.ToString());
            DumpRequestTime("ConfirmBooking", StartTime);

            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int ModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "ModifyBooking" + " (Server v" + _serverVersion + ")");
            string xmlRequest = m_XMLTracer.WriteModifyBookingRequest(TransactionID, m_nThreadID, Request);

            int nResult = WebFareErrors.ERR_SUCCESS;
            nResult = CheckModifyBooking(ref Request);
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            IWebFarePlugins plugin = null;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.BookingID.CarrierCode, GetOptional(Request.BookingID.CarrierCode, ref Request.BookingID.AgentID), out string _, out PluginDefinition plugindef);
                    if (plugin != null)
                    {
                        // Fliter SSRs
                        nResult = FilterSSRs(Request, plugindef.m_PluginSpecifics[1]);

                        if (nResult == WebFareErrors.ERR_SUCCESS)
                        {
                            nResult = plugin.InternalModifyBooking(TransactionID, Request, out Response, ref ResponseInfo);
                            szPluginName = GetPluginName(plugin);
                        }
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "ModifyBooking: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }
            if (nResult < 0)
                SendAlarmMail(Request.BookingID.CarrierCode, TransactionID, Request, xmlRequest, Response, nResult, plugin, ResponseInfo);

            m_XMLTracer.WriteBookingResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "ModifyBooking Finished: " + nResult.ToString());
            DumpRequestTime("ModifyBooking", StartTime);

            return nResult;
        }

        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int NameChange(string TransactionID, NameChangeRequest Request, out BookingResponse Response, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "NameChange" + " (Server v" + _serverVersion + ")");
            string xmlRequest = m_XMLTracer.WriteNameChangeRequest(TransactionID, m_nThreadID, Request);

            int nResult = WebFareErrors.ERR_SUCCESS;
            nResult = CheckNameChange(ref Request);
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            IWebFarePlugins plugin = null;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.BookingID.CarrierCode, GetOptional(Request.BookingID.CarrierCode, ref Request.BookingID.AgentID), out string _, out PluginDefinition plugindef);
                    if (plugin != null)
                    {
                        if (nResult == WebFareErrors.ERR_SUCCESS)
                        {
                            nResult = plugin.InternalNameChange(TransactionID, Request, out Response, ref ResponseInfo);
                            szPluginName = GetPluginName(plugin);
                        }
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "NameChange: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }
            if (nResult < 0)
                SendAlarmMail(Request.BookingID.CarrierCode, TransactionID, Request, xmlRequest, Response, nResult, plugin, ResponseInfo);

            m_XMLTracer.WriteBookingResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "NameChange Finished: " + nResult.ToString());
            DumpRequestTime("NameChange", StartTime);

            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int ReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "ReBookFlight" + " (Server v" + _serverVersion + ")");
            string xmlRequest = m_XMLTracer.WriteReBookFlightRequest(TransactionID, m_nThreadID, Request);

            int nResult = WebFareErrors.ERR_SUCCESS;
            nResult = CheckReBookFlight(ref Request);
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            IWebFarePlugins plugin = null;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.BookingID.CarrierCode, GetOptional(Request.BookingID.CarrierCode, ref Request.BookingID.AgentID));
                    if (plugin != null)
                    {
                        nResult = plugin.InternalReBookFlight(TransactionID, Request, out Response, ref ResponseInfo);
                        szPluginName = GetPluginName(plugin);
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "ReBookFlight: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            if (nResult < 0 && Request.RebookingMode == ReBookRequest.RebookingModeEnum.CONFIRM)
                SendAlarmMail(Request.BookingID.CarrierCode, TransactionID, Request, xmlRequest, Response?.ConfirmResponse, nResult, plugin, ResponseInfo);

            m_XMLTracer.WriteReBookFlightResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "ReBookFlight Finished: " + nResult.ToString());
            DumpRequestTime("ReBookFlight", StartTime);

            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int CancelBooking(string TransactionID, CancelRequest Request, out Surcharge Response, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "CancelBooking" + " (Server v" + _serverVersion + ")");
            var xmlRequest = m_XMLTracer.WriteCancelBookingRequest(TransactionID, m_nThreadID, Request);

            int nResult = 0;
            IWebFarePlugins plugin = null;

            // Checking
            if (Request.BookingID?.CarrierCode == null || Request.BookingID.CarrierCode.Length < 2)
                nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
            if (nResult >= 0 && (Request.BookingID?.ConfirmationKey == null || Request.BookingID.ConfirmationKey.Length < 5))
                nResult = WebFareErrors.ERR_INVALID_FILEKEY;
            if (nResult >= 0 && (Request.BookingID?.CurrencyCode == null || Request.BookingID.CurrencyCode.Length < 3))
                nResult = WebFareErrors.ERR_INVALID_CURRENCY;
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            if (nResult >= 0)
            {

                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(Request.BookingID.CarrierCode, GetOptional(Request.BookingID.CarrierCode, ref Request.BookingID.AgentID));

                    if (plugin != null)
                    {
                        nResult = plugin.InternalCancelBooking(TransactionID, Request, out Response, ref ResponseInfo);
                        szPluginName = GetPluginName(plugin);
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "CancelBooking: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }
            if (nResult < 0 && !Request.QuerySurchargeOnly)
                SendAlarmMail(Request.BookingID.CarrierCode, TransactionID, Request, xmlRequest, null, nResult, plugin, ResponseInfo);

            m_XMLTracer.WriteCancelBookingResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "CancelBooking for " + Request.BookingID.CarrierCode + " (" + szPluginName + ") and filekey " + Request.BookingID.ConfirmationKey + " : Finished: " + nResult.ToString());
            DumpRequestTime("CancelBooking", StartTime);

            // Returning the number of results or a negative error number
            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetTermsAndConditions(string TransactionID, out string Response, string CarrierCode, string LanguageCode, Agent AgentID, out string[] TermsAndConditionURLS, out ResponseInfoDetails ResponseInfo)
        {
            Response = null;
            TermsAndConditionURLS = null;
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetTermsAndConditions" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteTermsAndConditionsRequest(TransactionID, m_nThreadID, CarrierCode, LanguageCode, AgentID);

            int nResult = 0;
            if (m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;
            if (string.IsNullOrEmpty(CarrierCode))
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;

            IWebFarePlugins plugin = null;
            bool cached = false;

            if (nResult == 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command                    
                    plugin = GetPluginForCarrier(CarrierCode, GetOptional(CarrierCode, ref AgentID));
                    if (plugin != null)
                    {
                        szPluginName = GetPluginName(plugin);
                        string pluginNameID = GetPluginNameID(CarrierCode, szPluginName);
                        Cache tsc = null;
                        int nRequestType = (int)Hitchhiker.CacheClient.RequestType.TermsAndConditions;
                        string tscRequest = XMLTracer.Serialize(0, typeof(XMLTracer.TermsAndConditionsRequest), new XMLTracer.TermsAndConditionsRequest(CarrierCode, LanguageCode, AgentID), false);
                        string[] Responses = null;
                        GetCache<string, string[]>(pluginNameID, out tsc, nRequestType, tscRequest, out Responses);
                        if (Responses == null)
                        {
                            nResult = plugin.InternalGetTermsAndConditions(TransactionID, out Response, LanguageCode, AgentID, out TermsAndConditionURLS, ref ResponseInfo);
                            SetCache<string, string[]>(pluginNameID, nResult, tsc, nRequestType, tscRequest, TermsAndConditionURLS.Concat(new string[] { Response }).ToArray());
                        }
                        else
                        {
                            nResult = 1;
                            cached = true;
                            if (Responses.Length > 0)
                            {
                                Response = Responses[Responses.Length - 1];
                                if (Responses.Length > 1)
                                    TermsAndConditionURLS = Responses.Take(Responses.Length - 1).ToArray();
                            }
                        }
                    }
                    else
                        nResult = WebFareErrors.ERR_INVALID_CARRIER_CODE;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetTermsAndConditions: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            m_XMLTracer.WriteTermsAndConditionsResponse(TransactionID, m_nThreadID, Response, TermsAndConditionURLS, nResult);
            DumpText("Info", "GetTermsAndConditions for " + CarrierCode + " (" + szPluginName + "): Finished: " + nResult.ToString() + (cached ? " (cached)" : ""));
            DumpRequestTime("GetTermsAndConditions", StartTime);

            // Returning the number of results or a negative error number
            return nResult;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetSummaryLinkPage(string TransactionID, SummaryRequest Request, out string LinkToSummaryPage, out ResponseInfoDetails ResponseInfo)
        {
            LinkToSummaryPage = "";
            m_TransactionID = TransactionID;
            ResponseInfo = FillResponseInfo();

            string szPluginName = "UNKNOWN";
            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetSummaryLinkPage" + " (Server v" + _serverVersion + ")");
            m_XMLTracer.WriteSummaryLinkPageRequest(TransactionID, m_nThreadID, Request);

            int nResult = WebFareErrors.ERR_SUCCESS;

            if (Request == null)
                nResult = WebFareErrors.ERR_NO_SUMMARY_REQUEST;
            if ((Request.FlightIdentifierOut == null) ||
               (Request.FlightIdentifierOut.Length == 0))
                nResult = WebFareErrors.ERR_INVALID_FLIGHT_ID;
            if (Request.FareIdentifier == null || Request.FareIdentifier.Length < 3 || Request.FareIdentifier.StartsWith(generatedID))
                return WebFareErrors.ERR_INVALID_FARE_ID;
            if (Request.NumberOfAdults == 0)
                nResult = WebFareErrors.ERR_MISSING_PASSENGER;
            if (nResult >= 0 && m_nStrictTransactionCheck == 1 && (TransactionID == null || TransactionID == ""))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;
            string CarrierCode = Request.FareIdentifier.Split('|')[0];

            IWebFarePlugins plugin = null;

            if (nResult >= 0)
            {
                try
                {
                    // Get the one and ONLY plugin for this command
                    plugin = GetPluginForCarrier(CarrierCode, 0);
                    if (plugin != null)
                    {
                        // Call the GetSummaryLink function of the plugin
                        nResult = plugin.InternalGetSummaryLinkPage(TransactionID, Request, out LinkToSummaryPage, ref ResponseInfo);
                        szPluginName = GetPluginName(plugin);
                    }
                    else
                        nResult = WebFareErrors.ERR_NO_MATCHING_CARRIER_PLUGIN;
                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetSummaryLinkPage: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
                FreePlugin(plugin);
            }

            m_XMLTracer.WriteSummaryLinkPageResponse(TransactionID, m_nThreadID, LinkToSummaryPage, nResult);
            DumpText("Info", "GetSummaryLinkPage for " + CarrierCode + " (" + szPluginName + "): Finished: " + nResult.ToString());
            DumpRequestTime("GetSummaryLinkPage", StartTime);

            // Returning a success or a negative error number
            return nResult;
        }



        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public int GetVersions(string TransactionID, out VersionResponse Response)
        {
            Response = null;
            m_TransactionID = TransactionID;
            var ResponseInfo = FillResponseInfo();

            DateTime StartTime = DateTime.Now;
            DumpText("Info", "GetVersions");

            int nResult = WebFareErrors.ERR_SUCCESS;
            if (m_nStrictTransactionCheck == 1 && string.IsNullOrEmpty(TransactionID))
                nResult = WebFareErrors.ERR_INVALID_TRANSACTIONID;

            if (nResult >= 0)
            {
                Response = new VersionResponse() { ServerVersion = _serverVersion, WebFareGeneralVersion = Assembly.Load("WebFareGeneral42").GetName().Version.ToString(), WebFarePluginSDKVersion = Assembly.Load("WebFarePluginSDK").GetName().Version.ToString() };

                PluginCollection col = new PluginCollection();
                try
                {
                    foreach (PluginDefinition plugin in m_PluginDefs)
                    {
                        try
                        {
                            col.Add(plugin.CreatePlugin(m_nStrictCurrencyCheck));
                        }
                        catch
                        { }
                    }

                    if (col != null && col.Count > 0)
                    {
                        SortedList PluginNames = new SortedList();
                        foreach (IWebFarePlugins plugin in col)
                        {
                            string szName = plugin.TypeName;
                            if (!PluginNames.ContainsKey(szName))
                            {
                                bool bAPI = false;
                                string szVersion = plugin.GetVersion(out bAPI);
                                szVersion += bAPI ? "1" : "0";
                                PluginNames.Add(szName, szVersion);
                            }
                        }

                        Response.Plugins = new PluginVersion[PluginNames.Count];
                        for (int i = 0; i < PluginNames.Count; i++)
                        {
                            Response.Plugins[i] = new PluginVersion();
                            Response.Plugins[i].PluginName = (string)PluginNames.GetKey(i);
                            string szVersion = (string)PluginNames.GetByIndex(i);
                            Response.Plugins[i].Version = szVersion.Substring(0, szVersion.Length - 1);
                            Response.Plugins[i].API = int.Parse(szVersion.Substring(szVersion.Length - 1, 1));
                        }
                        nResult = PluginNames.Count;
                    }
                    else
                        nResult = 0;

                }
                catch (Exception ex)
                {
                    string errText = ex.ToString();
                    ResponseInfo.ExceptionAndErrorTexts = new[] { errText };
                    DumpText("Error", "GetVersions: " + errText);
                    nResult = WebFareErrors.ERR_UNHANDLED_EXCEPTION;
                }
            }

            m_XMLTracer.WriteGetVersionsResponse(TransactionID, m_nThreadID, Response, nResult);
            DumpText("Info", "GetVersions Finished: " + nResult.ToString());
            DumpRequestTime("GetVersions", StartTime);

            return nResult;
        }


        #endregion



        ///************************************************************************************************
        /// booking transfer
        /// ***********************************************************************************************
        IWebFares GetBookingService(ref ChannelFactory<IWebFares> channelFactory, string szServerUrl)
        {
            if (m_nBookingTransfer == 0)
                return null;

            try
            {
                if (szServerUrl == null)
                    szServerUrl = _bookingServiceUrl;
                if (szServerUrl != "")
                {
                    EndpointAddress address = new EndpointAddress(szServerUrl);
                    bool bTcpBinding = szServerUrl.IndexOf("net.tcp:") != -1;
                    channelFactory = new ChannelFactory<IWebFares>(bTcpBinding ? "endpoint_Tcp" : "endpoint_Http", address);
                    IWebFares WFE = channelFactory.CreateChannel();
                    return WFE;
                }
            }
            catch (Exception ex)
            {
                DumpText("Error", "BookFlight transfer: " + ex.ToString());
            }
            return null;
        }

        void CloseBookingService(ref ChannelFactory<IWebFares> channelFactory, ref IWebFares WFE)
        {
            try
            {
                if (WFE != null)
                {
                    ICommunicationObject channel = WFE as ICommunicationObject;
                    channel.Close();
                    if (channelFactory != null)
                        channelFactory.Close();
                }
            }
            catch (Exception e)
            {
                DumpText("Error", "BookFlight transfer: " + e.ToString());
            }
        }


        ///************************************************************************************************
        ///  Alarm mails
        /// ***********************************************************************************************
        bool SendAlarmMail(string CarrierCode, string TransactionID, object Request, string xmlRequest, BookingResponse Response, int nResult, IWebFarePlugins plugin, ResponseInfoDetails ResponseInfo)
        {

            if (nResult < 0 || !string.IsNullOrEmpty(Response?.WarningCode))
            {
                string[] AlarmEMailAddresses = null;
                string UserName = "", pnr = "", FareIdentifier = "", flight = "";
                string action = "";
                Person person = null;


                if (Request is BookingRequest)
                {
                    var req = Request as BookingRequest;
                    AlarmEMailAddresses = req.AlarmEMailAddresses;
                    UserName = !string.IsNullOrEmpty(req.UserName) ? req.UserName : req.AgentID?.Agent_ID;
                    FareIdentifier = req.FareIdentifier;
                    flight = req.FlightIdentifiers != null ? string.Join(" - ", req.FlightIdentifiers) : $"{req.FlightIdentifierOut} - {req.FlightIdentifierIn}";
                    pnr = Response?.ConfirmationKey;
                    person = req.ContactAddress;
                    action = "BookFlight";
                }
                else if (Request is ReBookRequest)
                {
                    var req = Request as ReBookRequest;
                    AlarmEMailAddresses = req.ConfirmRequest?.AlarmEMailAddresses;
                    UserName = !string.IsNullOrEmpty(req.ConfirmRequest?.UserName) ? req.ConfirmRequest.UserName : req.BookingID?.AgentID?.Agent_ID;
                    FareIdentifier = req.ConfirmRequest?.FareIdentifier;
                    flight = req.ConfirmRequest?.FlightIdentifier;
                    pnr = req.BookingID?.ConfirmationKey;
                    person = req.BookingID?.ContactPerson ?? req.ConfirmRequest?.InvoiceAddress;
                    action = "ReBooklight";
                }
                else if (Request is ConfirmBookingRequest)
                {
                    var req = Request as ConfirmBookingRequest;
                    AlarmEMailAddresses = req.AlarmEMailAddresses;
                    UserName = !string.IsNullOrEmpty(req.UserName) ? req.UserName : req.ConfirmationID?.AgentID?.Agent_ID;
                    pnr = req.ConfirmationID?.ConfirmationKey;
                    person = req.ConfirmationID?.ContactPerson;
                    action = "ConfirmBooking";
                }
                else if (Request is ModifyBookingRequest)
                {
                    var req = Request as ModifyBookingRequest;
                    pnr = req.BookingID?.ConfirmationKey;
                    person = req.BookingID?.ContactPerson;
                    UserName = req.BookingID?.AgentID?.Agent_ID;
                    action = "ModifyBooking";
                }
                else if (Request is CancelRequest)
                {
                    var req = Request as CancelRequest;
                    pnr = req.BookingID?.ConfirmationKey;
                    person = req.BookingID?.ContactPerson;
                    UserName = req.BookingID?.AgentID?.Agent_ID;
                    action = "CancelBooking";
                }
                string contact = $"{person?.FirstName} {person?.LastName} ({person?.EMail})";


                if (!string.IsNullOrEmpty(_alarmEMailAddresses) || AlarmEMailAddresses?.ElementAtOrDefault(0) != null)
                {
                    try
                    {
                        if (_smtpClient == null)
                            _smtpClient = new SmtpClient();
                        if (_smtpClient != null)
                        {
                            MailMessage mail = new MailMessage();
                            if (!string.IsNullOrEmpty(_alarmEMailAddresses))
                                mail.To.Add(_alarmEMailAddresses);
                            if (AlarmEMailAddresses != null)
                            {
                                foreach (string a in AlarmEMailAddresses)
                                    if (!string.IsNullOrEmpty(a))
                                        mail.To.Add(a);
                            }
                            if (mail.To.Count > 0)
                            {
                                string bookingDate = DateTime.Now.ToString("yyyyMMddHHmmss");
                                bool API = false;
                                mail.Subject = $"WFE Alarm ({(nResult >= 0 ? Response?.WarningCode : nResult.ToString())}) :  {CarrierCode}   ({TransactionID})";
                                mail.Body = $"ACTION: {action}\n\nCarrier: {CarrierCode} {(plugin != null ? $"({plugin.TypeName}, {plugin.GetVersion(out API)})" : "")}\nTransactionID: {TransactionID}";
                                mail.Body += $"{(!string.IsNullOrEmpty(pnr) ? $"\nRecordLocator: {pnr}" : "")}";
                                mail.Body += $"\nUser: {UserName}\nServerName: {Environment.MachineName}\nDateTime: {bookingDate}";
                                if (!string.IsNullOrEmpty(Response?.WarningCode))
                                    mail.Body += $"\nWarning: {Response.WarningCode}  ({ErrorText.GetErrorText(int.Parse(Response.WarningCode))})";
                                else
                                    mail.Body += $"\nError: {nResult}  ({ErrorText.GetErrorText(nResult)})";
                                if (!string.IsNullOrWhiteSpace(flight))
                                    mail.Body += $"\nFlight: {flight}";
                                if (!string.IsNullOrWhiteSpace(FareIdentifier))
                                {
                                    string farePrice = FareIdentifier.Split('|')[11];
                                    mail.Body += $"\nFare: {farePrice.Insert(farePrice.Length - 2, ".")}";
                                }
                                if (person != null)
                                    mail.Body += $"\nContact: {contact}";

                                string respInfo = "";
                                if (ResponseInfo?.ExceptionAndErrorTexts?.ElementAtOrDefault(0) != null)
                                    foreach (string err in ResponseInfo.ExceptionAndErrorTexts)
                                        if (!string.IsNullOrWhiteSpace(err) && !err.Contains("LastResponse:"))
                                            respInfo += err + "\n";

                                if (!string.IsNullOrWhiteSpace(respInfo))
                                    mail.Body += $"\nResponseInfo: {respInfo}";

                                UnicodeEncoding uniEncoding = new UnicodeEncoding();
                                if (!string.IsNullOrEmpty(xmlRequest))
                                {
                                    xmlRequest = xmlRequest.Substring(xmlRequest.IndexOf("<"));
                                    byte[] buffer = uniEncoding.GetBytes(xmlRequest);
                                    MemoryStream st = new MemoryStream(buffer, 0, buffer.Length);
                                    Attachment att = new Attachment(st, "Request" + bookingDate + ".xml", "text/xml");
                                    mail.Attachments.Add(att);
                                }
                                string xmlResponse = nResult >= 0 ? XMLTracer.Serialize(m_nThreadID, typeof(BookingResponse), Response, nResult) : "<BookingResponse/>";
                                if (!string.IsNullOrEmpty(xmlResponse))
                                {
                                    xmlResponse = xmlResponse.Substring(xmlResponse.IndexOf("<"));
                                    byte[] buffer = uniEncoding.GetBytes(xmlResponse);
                                    MemoryStream st = new MemoryStream(buffer, 0, buffer.Length);
                                    Attachment att = new Attachment(st, "Response" + bookingDate + ".xml", "text/xml");
                                    mail.Attachments.Add(att);
                                }
                                string LastResponse = ResponseInfo?.ExceptionAndErrorTexts?.FirstOrDefault(x => x.Contains("LastResponse:"));
                                if (LastResponse != null)
                                    LastResponse = LastResponse.Replace("LastResponse:", "");
                                if (string.IsNullOrEmpty(LastResponse))
                                    LastResponse = Response?.NotesAndInformation;
                                if (!string.IsNullOrEmpty(LastResponse))
                                {
                                    byte[] buffer = uniEncoding.GetBytes(LastResponse);
                                    MemoryStream st = new MemoryStream(buffer, 0, buffer.Length);
                                    Attachment att = new Attachment(st, (API ? "LastResponsePage" + bookingDate + ".xml" : "LastResponsePage" + bookingDate + ".html"), (API ? "text/xml" : "text/plain"));
                                    mail.Attachments.Add(att);
                                }
                                _smtpClient.Send(mail);
                                return true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }
            return false;
        }


        ///************************************************************************************************
        /// Booking counting
        /// ***********************************************************************************************
        int SendBookingStatistics(string CarrierCode, string TransactionID, BookingRequest FlightToBook, int nResult, BookingResponse Response, IWebFarePlugins plugin)
        {
            try
            {
                string countingFilePath = m_szLogFilePath + "/WebFareServerStat.log";
                CountingClient countingClient = null;
                try
                {
                    countingClient = new CountingClient(_bindingCounting, _epaCounting);
                    string version = countingClient.GetVersion();
                }
                catch (Exception ex)
                {
                    countingClient = null;
                }

                CountingDetails3 details = new CountingDetails3() { BookingDateTime = DateTime.Now, Source = "WebFare", ClientApplication = "WFE 4.2", ServerName = Environment.MachineName, LegCarrier = CarrierCode, TransactionID = TransactionID, User = _userName, NumberOfPax = FlightToBook.Passengers.Length };
                details.FareSource = FlightToBook.AgentID != null && !string.IsNullOrEmpty(FlightToBook.AgentID.Agent_ID) ? "Agent" : "Published";
                details.SubModuleName = plugin.TypeName;
                bool bAPI = false;
                details.SubModuleVersion = plugin.GetVersion(out bAPI);
                try
                {
                    details.IPAddress = Dns.GetHostEntry(Dns.GetHostName()).AddressList.Where(ip => ip.AddressFamily == AddressFamily.InterNetwork).Select(ip => ip.ToString()).FirstOrDefault() ?? "";
                }
                catch
                { }
                try
                {
                    if (nResult >= 0 && Response != null)
                    {
                        details.ErrorCode = 0;
                        details.RecordLocator = Response.ConfirmationKey;
                        details.SourceCurrency = Response.Currency;
                        details.TargetCurrency = FlightToBook.Currency;
                        details.TotalFare = 0.0;
                        try
                        {
                            details.TotalFare = double.Parse(Response.TotalPrice, nfi);
                        }
                        catch
                        { }
                        details.NumberOfSegments = Response.Segments.Length;
                        details.LegDeparture = Response.Segments[0].DepartureCode;
                        details.LegArrival = Response.Segments[Response.Segments.Length - 1].ArrivalCode;
                        if (details.LegArrival == details.LegDeparture && Response.Segments.Length > 1)
                            details.LegArrival = Response.Segments[Response.Segments.Length / 2 - 1].ArrivalCode;
                        details.LegDepartureDate = DateTime.ParseExact(Response.Segments[0].DepartureDate, "yyyyMMdd", CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        details.ErrorCode = nResult - 5000;
                        details.NumberOfSegments = FlightToBook.FlightIdentifiers != null ? FlightToBook.FlightIdentifiers.Length : (string.IsNullOrEmpty(FlightToBook.FlightIdentifierIn) ? 1 : 2);
                    }
                }
                catch
                { }
                if (countingClient != null)
                {
                    string resp = countingClient.CountBooking3(details);
                    if (File.Exists(countingFilePath))
                    {
                        var lines = File.ReadLines(countingFilePath);
                        XmlSerializer s = new XmlSerializer(typeof(CountingDetails3));
                        foreach (var line in lines)
                        {
                            TextReader tr = new StringReader(line);
                            details = (CountingDetails3)s.Deserialize(tr);
                            resp = countingClient.CountBooking3(details);
                        }
                        File.Delete(countingFilePath);
                    }
                }
                else
                {
                    XmlSerializer s = new XmlSerializer(typeof(CountingDetails3));
                    StringBuilder sb = new StringBuilder();
                    TextWriter tw = new StringWriter(sb);
                    s.Serialize(tw, details);
                    string szXml = sb.ToString();
                    szXml = Regex.Replace(szXml, @"<\?.+?\?>", "");
                    szXml = szXml.Replace("\r\n", "");
                    string[] lines = new string[] { szXml };
                    File.AppendAllLines(countingFilePath, lines);
                    FileInfo fi = new FileInfo(countingFilePath);
                    if (fi.CreationTime.AddDays(1) < DateTime.Now)
                    {
                        if (_smtpClient != null)
                        {
                            MailMessage mail = new MailMessage();
                            mail.To.Add(_alarmEMailAddresses);
                            mail.Subject = "WFE Alarm: Booking Counting Service is not available!";
                            mail.Body = "Booking Counting Service is not available for WebFareEngine 4.2 at " + Environment.MachineName;
                            _smtpClient.Send(mail);
                        }
                    }
                }
                return 1;
            }
            catch
            {
            }

            return 0;
        }



        ///************************************************************************************************
        /// TSC cache functions
        /// ***********************************************************************************************
        static string GetPluginName(IWebFarePlugins plugin)
        {
            bool apiPlugin = false;
            string version = plugin.GetVersion(out apiPlugin);
            return plugin.TypeName + " v" + version;
        }

        static string GetPluginNameID(string carrierCode, string pluginName)
        {
            int ind = pluginName.LastIndexOf('.');
            if (ind >= 0)
                pluginName = carrierCode + " " + pluginName.Substring(0, ind);
            return pluginName;
        }


        int GetCache<typeRequest, typeResponse>(string pluginNameID, out Cache tsc, int nRequestType, typeRequest tscRequest, out typeResponse tscResponse, int hours = 1, int minutes = 0)
        {
            tsc = null;
            tscResponse = default(typeResponse);
            if (_tscEnabled > 0)
            {
                try
                {
                    tsc = new Cache(_tscUri, (int)Hitchhiker.CacheClient.ApplicationType.WebFareEngine41);
                    tscResponse = tsc.GetCachedValue<typeRequest, typeResponse>(nRequestType, pluginNameID, tscRequest, new TimeSpan(hours, minutes, 0), new TimeSpan(0, 0, _tscTimeOut));
                }
                catch (Exception ex)
                {
                    DumpText("Error", "TSC error: " + ex.ToString());
                }
            }
            return 0;
        }

        int SetCache<typeRequest, typeResponse>(string pluginNameID, int nResult, Cache tsc, int nRequestType, typeRequest tscRequest, typeResponse tscResponse)
        {
            if (_tscEnabled > 0 && tsc != null)
            {
                try
                {
                    if (tscResponse != null && nResult >= 0)
                        tsc.SetCache<typeRequest, typeResponse>(nRequestType, pluginNameID, tscRequest, tscResponse);
                    else
                        tsc.Discard<typeRequest>(nRequestType, pluginNameID, tscRequest);
                }
                catch (Exception ex)
                {
                    DumpText("Error", "TSC error: " + ex.ToString());
                }
            }
            return 0;
        }


        int SplitFares(int leg, FaresRequest fareRequest, ResponseFare[] faresResponse, out FaresRequest newFareRequest, out ResponseFare[] newFaresResponse)
        {
            newFareRequest = null;
            newFaresResponse = null;

            try
            {
                // copy general data
                newFareRequest = CopyFaresRequest(fareRequest, null);
                newFareRequest.Agents = fareRequest.Agents;
                newFaresResponse = new ResponseFare[faresResponse.Length];
                for (int i = 0; i < faresResponse.Length; i++)
                {
                    ResponseFare old = faresResponse[i];
                    newFaresResponse[i] = new ResponseFare() { AdditionalInformation = old.AdditionalInformation, AgentID = old.AgentID, CarrierCode = old.CarrierCode, Currency = old.Currency, PluginName = old.PluginName, PluginVersion = old.PluginVersion, Requirements = old.Requirements, SupportedFunctions = old.SupportedFunctions };
                    newFaresResponse[i].FareIdentifier = generatedID + faresResponse[i].FareIdentifier;
                    newFaresResponse[i].AdditionalInformation = "Fare generated for estimations only";
                }

                // construct fare request
                if (fareRequest.RequestLegs != null)
                {
                    var reqleg = fareRequest.RequestLegs[leg - 1];
                    newFareRequest.RequestLegs = new[] { reqleg };
                }
                else
                {
                    if (leg == 2)
                    {
                        newFareRequest.ArrivalDateOut = fareRequest.ArrivalDateIn;
                        newFareRequest.ArrivalTimeOut = fareRequest.ArrivalTimeIn;
                        newFareRequest.CheckAheadOut = fareRequest.CheckAheadIn;
                        newFareRequest.CheckBackOut = fareRequest.CheckBackIn;
                        newFareRequest.DepartureDateOut = fareRequest.DepartureDateIn;
                        newFareRequest.DepartureTimeOut = fareRequest.DepartureTimeIn;
                        newFareRequest.MultiArrivalCodesOut = fareRequest.MultiArrivalCodesIn;
                        newFareRequest.MultiDepartureCodesOut = fareRequest.MultiDepartureCodesIn;
                        newFareRequest.StopoverOut = fareRequest.StopoverIn;
                        newFareRequest.TimeWindowOut = fareRequest.TimeWindowIn;
                    }
                    newFareRequest.ArrivalDateIn = null;
                    newFareRequest.ArrivalTimeIn = null;
                    newFareRequest.CheckAheadIn = 0;
                    newFareRequest.CheckBackIn = 0;
                    newFareRequest.DepartureDateIn = null;
                    newFareRequest.DepartureTimeIn = null;
                    newFareRequest.MultiArrivalCodesIn = null;
                    newFareRequest.MultiDepartureCodesIn = null;
                    newFareRequest.StopoverIn = null;
                    newFareRequest.TimeWindowIn = 0;
                }

                // construct fare response
                for (int i = 0; i < faresResponse.Length; i++)
                {
                    if (faresResponse[i].ResponseLegs != null)
                    {
                        var respleg = faresResponse[i].ResponseLegs[leg - 1];
                        newFaresResponse[i].ResponseLegs = new FaresResponseLeg[] { respleg };
                        newFaresResponse[i].PaxFares = respleg.Flights[0].LegPaxFares;
                    }
                    else
                    {
                        newFaresResponse[i].PaxFares = new FaresResponsePassenger[faresResponse[i].PaxFares.Length];
                        newFaresResponse[i].FlightsOut = leg == 1 ? faresResponse[i].FlightsOut : faresResponse[i].FlightsIn;
                        newFaresResponse[i].FreeBaggageOut = leg == 1 ? faresResponse[i].FreeBaggageOut : faresResponse[i].FreeBaggageIn;
                        for (int j = 0; j < faresResponse[i].PaxFares.Length; j++)
                        {
                            newFaresResponse[i].PaxFares[j] = new FaresResponsePassenger() { PassType = faresResponse[i].PaxFares[j].PassType, DOB = faresResponse[i].PaxFares[j].DOB };
                            newFaresResponse[i].PaxFares[j].EquivFare = (leg == 1 ? faresResponse[i].FlightsOut : faresResponse[i].FlightsIn)[0].LegPaxFares[j].EquivFare;
                            newFaresResponse[i].PaxFares[j].EquivTax = (leg == 1 ? faresResponse[i].FlightsOut : faresResponse[i].FlightsIn)[0].LegPaxFares[j].EquivTax;
                            newFaresResponse[i].PaxFares[j].Fare = (leg == 1 ? faresResponse[i].FlightsOut : faresResponse[i].FlightsIn)[0].LegPaxFares[j].Fare;
                            newFaresResponse[i].PaxFares[j].Tax = (leg == 1 ? faresResponse[i].FlightsOut : faresResponse[i].FlightsIn)[0].LegPaxFares[j].Tax;
                        }
                    }
                }
            }
            catch
            {
                return 0;
            }
            return 1;
        }


        ///************************************************************************************************
        /// check functions
        /// ***********************************************************************************************        
        private int CheckGetAvailableFaresRequest(ref FaresRequest Request)
        {
            if (Request == null)
                return WebFareErrors.ERR_AVAILFARESREQUEST_IS_MISSING;

            if (Request.Paxes == null)
                return WebFareErrors.ERR_INVALID_PAXES;
            //if ( Request.Paxes.Count(x => x == null || string.IsNullOrWhiteSpace(x.PassType) || !"ADT,CHD,INF".Contains(x.PassType)) > 0)
            if (Request.Paxes.Any(x => x == null || string.IsNullOrWhiteSpace(x.PassType)))
                return WebFareErrors.ERR_INVALID_PAX_TYPE;

            Request.Paxes = Request.Paxes.OrderBy(x => x.PassType).ToArray();
            if (Request.Paxes[0].NumberOfPassenger < 1)
                Request.Paxes[0].NumberOfPassenger = 1;

            if (Request.CurrencyCode == null || Request.CurrencyCode.Length != 3)
                return WebFareErrors.ERR_INVALID_CURRENCY;
            if (Request.LanguageCode == null || Request.LanguageCode.Length != 2)
                return WebFareErrors.ERR_INVALID_LANGUAGE_CODE;

            if (Request.RequestLegs != null)
            {
                //  Allow more than 2 legs.  IP 20210601
                //                if (Request.RequestLegs.Length > 2)
                //                    return WebFareErrors.ERR_TOO_MANY_REQUESTED_LEG;
                foreach (var leg in Request.RequestLegs)
                {
                    if ((leg.DepartureDate == null || leg.DepartureDate.Length != 8) && (leg.ArrivalDate == null || leg.ArrivalDate.Length != 8))
                        return WebFareErrors.ERR_INVALID_DEPARTURE_DATE;
                    if (leg.MultiDepartureCodes?.ElementAtOrDefault(0) == null || leg.MultiDepartureCodes[0].Length < 3)
                        return WebFareErrors.ERR_INVALID_DEPARTURE_AIRPORT;
                    if (leg.MultiArrivalCodes?.ElementAtOrDefault(0) == null || leg.MultiArrivalCodes[0].Length < 3)
                        return WebFareErrors.ERR_INVALID_ARRIVAL_AIRPORT;

                    leg.MultiDepartureCodes = CheckAirportCodes(leg.MultiDepartureCodes);
                    leg.MultiArrivalCodes = CheckAirportCodes(leg.MultiArrivalCodes);
                    leg.MultiDepartureCodes = CheckAirportCodes(leg.MultiDepartureCodes);
                    leg.MultiArrivalCodes = CheckAirportCodes(leg.MultiArrivalCodes);

                    CheckRadiusSearch(ref leg.MultiDepartureCodes, ref leg.MultiArrivalCodes, leg.DepartureRadius, leg.ArrivalRadius);

                    if (leg.CabinClass < 0) leg.CabinClass = 0;
                    if (leg.CheckAhead < 0) leg.CheckAhead = 0;
                    if (leg.CheckBack < 0) leg.CheckBack = 0;
                    if (leg.DepartureTime == null) leg.DepartureTime = "";
                }
            }
            else
            {
                if ((Request.DepartureDateOut == null || Request.DepartureDateOut.Length != 8) && (Request.ArrivalDateOut == null || Request.ArrivalDateOut.Length != 8))
                    return WebFareErrors.ERR_INVALID_DEPARTURE_DATE;
                if (Request.MultiDepartureCodesOut?.ElementAtOrDefault(0) == null || Request.MultiDepartureCodesOut[0].Length < 3)
                    return WebFareErrors.ERR_INVALID_DEPARTURE_AIRPORT;
                if (Request.MultiArrivalCodesOut?.ElementAtOrDefault(0) == null || Request.MultiArrivalCodesOut[0].Length < 3)
                    return WebFareErrors.ERR_INVALID_ARRIVAL_AIRPORT;

                Request.MultiDepartureCodesOut = CheckAirportCodes(Request.MultiDepartureCodesOut);
                Request.MultiArrivalCodesOut = CheckAirportCodes(Request.MultiArrivalCodesOut);
                Request.MultiDepartureCodesIn = CheckAirportCodes(Request.MultiDepartureCodesIn);
                Request.MultiArrivalCodesIn = CheckAirportCodes(Request.MultiArrivalCodesIn);

                if (Request.CabinClass < 0)
                    Request.CabinClass = 0;

                // The optional parameter...
                if (Request.CheckAheadOut < 0)
                    Request.CheckAheadOut = 0;

                if (Request.CheckBackOut < 0)
                    Request.CheckBackOut = 0;

                if (Request.DepartureTimeOut == null)
                    Request.DepartureTimeOut = "";

                // If the DepartureTimeIn is NOT set or empty
                // it is a oneway request, but if the parameter 
                // is set it has to be valid
                if (!string.IsNullOrWhiteSpace(Request.DepartureDateIn) || !string.IsNullOrWhiteSpace(Request.ArrivalDateIn))
                {
                    // It's a roundtrip, now all parameter for roundtrip have to be set
                    if ((Request.DepartureDateIn == null || Request.DepartureDateIn.Length != 8) && (Request.ArrivalDateIn == null || Request.ArrivalDateIn.Length != 8))
                        return WebFareErrors.ERR_INVALID_RETURN_DATE;
                    if (Request.MultiDepartureCodesIn?.ElementAtOrDefault(0) == null || Request.MultiDepartureCodesIn[0].Length < 3)
                        return WebFareErrors.ERR_INVALID_DEPARTURE_AIRPORT;
                    if (Request.MultiArrivalCodesIn?.ElementAtOrDefault(0) == null || Request.MultiArrivalCodesIn[0].Length < 3)
                        return WebFareErrors.ERR_INVALID_ARRIVAL_AIRPORT;

                    // The optional parameter...
                    if (Request.CheckAheadIn < 0)
                        Request.CheckAheadIn = 0;
                    if (Request.CheckBackIn < 0)
                        Request.CheckBackIn = 0;
                    if (Request.DepartureTimeIn == null)
                        Request.DepartureTimeIn = "";
                }

                CheckRadiusSearch(ref Request.MultiDepartureCodesOut, ref Request.MultiArrivalCodesOut, ref Request.MultiDepartureCodesIn, ref Request.MultiArrivalCodesIn, Request.DepartureRadius, Request.ArrivalRadius);
            }

            if (Request.RoutingTypeFlag < 0 || Request.RoutingTypeFlag > 2)
                return WebFareErrors.ERR_INVALID_ROUTING_TYPE_FLAG;

            return 0;
        }


        private int CheckGetCalendarFaresRequest(ref FaresRequest Request)
        {
            int ret = CheckGetAvailableFaresRequest(ref Request);
            if (ret < 0)
                return ret;

            if (Request.RequestLegs != null)
            {
                if (Request.RequestLegs.Length > 2)
                    return WebFareErrors.ERR_FUNCTION_NOT_SUPPORTED;
                foreach (var leg in Request.RequestLegs)
                {
                    if (leg.CheckBack == 0 && leg.CheckAhead == 0)
                        return WebFareErrors.ERR_DURATION_NOT_ALLOWED;
                }
            }
            else
            {
                if (Request.CheckBackOut == 0 && Request.CheckAheadOut == 0)
                    return WebFareErrors.ERR_DURATION_NOT_ALLOWED;
                if (!string.IsNullOrWhiteSpace(Request.DepartureDateIn) || !string.IsNullOrWhiteSpace(Request.ArrivalDateIn))
                {
                    if (Request.CheckBackIn == 0 && Request.CheckAheadIn == 0)
                        return WebFareErrors.ERR_DURATION_NOT_ALLOWED;
                }
            }
            return 0;
        }

        string[] CheckAirportCodes(string[] airports)
        {
            try
            {
                if (airports != null && airports.Length > 0)
                {
                    List<string> listAirports = new List<string>(airports.Length);
                    foreach (var airport in airports)
                    {
                        if (airport != null && airport.Length == 3 && !listAirports.Contains(airport))
                            listAirports.Add(airport);
                    }
                    airports = listAirports.ToArray();
                }
            }
            catch
            {
            }
            return airports;
        }

        public static string GetValueRegex(string szSource, string szRegexString, int Index = 1)
        {
            if ((szSource == null) || (szRegexString == null))
                return "";
            try
            {
                string[] Parts = Regex.Split(szSource, szRegexString, RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (Index >= 0)
                    return (Parts.Length > Index) ? Parts[Index] : "";
                else if ((Index + Parts.Length) >= 0)
                    return Parts[Parts.Length + Index];
                else
                    return "";
            }
            catch
            {
                return "";
            }
        }


        private bool IsRoutingExpired(Routing route)
        {
            // return true, if routing exists in memory cache and expired
            try
            {
                string exp = GetValueRegex(route?.Extensions, @"expiry=(\d{8} \d{4})");
                if (!string.IsNullOrWhiteSpace(exp))
                {
                    DateTime expdate = DateTime.ParseExact(exp, "yyyyMMdd HHmm", CultureInfo.InvariantCulture);
                    if (expdate < DateTime.Now)
                        return true;
                }
            }
            catch { }
            return false;
        }

        private bool IsRoutingExpired(string pluginID)
        {
            // return true, if routing exists in memory cache and expired
            try
            {
                if (_carrierRoutings.ContainsKey(pluginID))
                {
                    _carrierRoutings.TryGetValue(pluginID, out Routing[] routes);
                    return IsRoutingExpired(routes?.FirstOrDefault());
                }
            }
            catch { }
            return false;
        }

        private static bool IsCreditCardValid(string cardNumber)
        {
            string number = Regex.Replace(cardNumber, @"[^\d]", "");
            if (number.Length < 13 || number.Length > 16)
                return false;

            int i;
            for (i = number.Length + 1; i <= 16; i++)
                number = number.Insert(0, "0");

            int multiplier, digit, sum, total = 0;
            for (i = 1; i <= 16; i++)
            {
                multiplier = 1 + (i % 2);
                digit = int.Parse(number.Substring(i - 1, 1));
                sum = digit * multiplier;
                if (sum > 9)
                    sum -= 9;
                total += sum;
            }
            return (total % 10 == 0);
        }


        private static bool CheckCreditCardCodes(string szPaymentIdentifier, ref string szCCNumber)
        {

            if ("AG,AF,INV".Contains(szPaymentIdentifier.ToUpper()) || szPaymentIdentifier.ToUpper() == "INVOICE" || szPaymentIdentifier.ToUpper() == "CASH" || szPaymentIdentifier.ToUpper() == "CHECK")
            {
                if ("AG,AF".Contains(szPaymentIdentifier.ToUpper()) || szPaymentIdentifier.ToUpper() == "CASH" || szPaymentIdentifier.ToUpper() == "CHECK")
                    szCCNumber = "";
                return true;
            }

            szCCNumber = CleanString(ref szCCNumber, true);

            int nLength = szCCNumber.Length;

            if (nLength < 3)
                return false;

            if (String.Compare(szPaymentIdentifier, "AX", true) == 0)
                return ((nLength == 15) &&
                    Regex.IsMatch(szCCNumber, "^(34|37)") &&
                    IsCreditCardValid(szCCNumber));

            if (String.Compare(szPaymentIdentifier, "CA", true) == 0)
                return ((nLength == 16) &&
                    Regex.IsMatch(szCCNumber, "^(22|23|24|25|26|27|50|51|52|53|54|55)") &&
                    IsCreditCardValid(szCCNumber));

            if (String.Compare(szPaymentIdentifier, "VI", true) == 0)
                return ((nLength == 16) &&
                    Regex.IsMatch(szCCNumber, "^(4)") &&
                    IsCreditCardValid(szCCNumber));

            if (String.Compare(szPaymentIdentifier, "DC", true) == 0)
            {
                if (Regex.IsMatch(szCCNumber, "^(300|301|302|303|304|305|36|38|39)"))
                    return ((nLength == 14) && IsCreditCardValid(szCCNumber));
                else if (Regex.IsMatch(szCCNumber, "^(2014|2149)"))
                    return ((nLength == 15) && IsCreditCardValid(szCCNumber));
                else
                    return false;
            }

            return true;
        }



        private static string CleanString(ref string Src, bool bRemoveSpaces)
        {
            if (Src == null)
                Src = "";

            Src = Src.Trim();

            Regex r = new Regex(@"&#(\d+);");
            string[] szSplit = r.Split(Src);

            if (szSplit.Length > 1)
            {
                try
                {
                    int nToll = int.Parse(szSplit[1]);
                    Src = r.Replace(Src, "%" + nToll.ToString("X"));
                }
                catch
                {
                }
            }

            Src = Src.Replace("&", "+");
            Src = Src.Replace("?", ".");
            Src = Src.Replace("/", "-");
            Src = Src.Replace("\\", "-");

            if (bRemoveSpaces)
                Src = Src.Replace(" ", "");

            return Src;
        }


        private int CheckPaymentMethods(DetailRequest Request)
        {

            // Check the language code
            if ((Request.LanguageCode == null) ||
                (Request.LanguageCode.Length != 2))
                return WebFareErrors.ERR_INVALID_LANGUAGE_CODE;

            // Check the currency code
            if ((Request.CurrencyCode == null) ||
                (Request.CurrencyCode.Length != 3))
                return WebFareErrors.ERR_INVALID_CURRENCY;

            // return 0 as success
            return 0;
        }


        int CheckBookingPassengers(ref Passenger[] Passengers, bool modifyBook = false)
        {

            if (Passengers?.ElementAtOrDefault(0) != null)
            {
                int nCount = Passengers.Length;
                int nResult = 0;
                for (int i = 0; i < nCount; i++)
                {
                    var pax = Passengers[i];
                    if (pax != null)
                    {
                        nResult = CheckPassenger(ref pax, nCount, modifyBook);
                        if (nResult < 0)
                            return nResult;
                    }
                    else
                        return WebFareErrors.ERR_MISSING_PASSENGER;
                }
                Passengers = Passengers.OrderBy(x => x.PassType).ToArray();
            }
            return 0;
        }

        int CheckNameChangePassengers(ref NameChangePassenger[] Passengers, bool modifyBook = false)
        {

            if (Passengers?.ElementAtOrDefault(0) != null)
            {
                int nCount = Passengers.Length;
                int nResult = 0;
                for (int i = 0; i < nCount; i++)
                {
                    var pax = Passengers[i];
                    if (pax != null)
                    {
                        nResult = CheckNameChangePassenger(ref pax);
                        if (nResult < 0)
                            return nResult;
                    }
                    else
                        return WebFareErrors.ERR_MISSING_PASSENGER;
                }
                Passengers = Passengers.OrderBy(x => x.PassType).ToArray();
            }
            return 0;
        }


        public bool IsValidDob(string szDate)
        {
            try
            {
                DateTime dDate = DateTime.ParseExact(szDate, "yyyyMMdd", null);
                TimeSpan diff = DateTime.Now - dDate;
                int nAge = (int)(diff.TotalDays / 365.25);
                if (nAge < 0 || nAge > 120)
                    return false;
            }
            catch
            {
                return false;
            }

            return true;
        }


        private int CheckPassenger(ref Passenger Pax, int nMaxNumber, bool modifyBook = false)
        {
            try
            {
                if (CleanString(ref Pax.LastName, false).Length == 0)
                    return WebFareErrors.ERR_INVALID_LASTNAME;
                if (CleanString(ref Pax.FirstName, false).Length == 0)
                    return WebFareErrors.ERR_INVALID_FIRSTNAME;
                //if ( Pax.PassType == null || Pax.PassType.Length == 0 || !"ADT,CHD,INF".Contains(Pax.PassType))                            
                if (Pax.PassType == null || Pax.PassType.Length == 0)
                    return WebFareErrors.ERR_INVALID_PAX_TYPE;

                if (!modifyBook)
                {
                    Pax.DOB = !string.IsNullOrWhiteSpace(Pax.DOB) ? Pax.DOB : Pax.APISDetails?.DateOfBirth;
                    if (!string.IsNullOrWhiteSpace(Pax.DOB) && !IsValidDob(Pax.DOB))
                        return WebFareErrors.ERR_INVALID_DAY_OF_BIRTH;

                    // Checking Infants and children
                    if ("CHD INF".Contains(Pax.PassType))
                    {
                        if (string.IsNullOrWhiteSpace(Pax.DOB))
                            return WebFareErrors.ERR_INVALID_DAY_OF_BIRTH;
                        if (Pax.PassType == "INF" && (Pax.TravelsWith > nMaxNumber || Pax.TravelsWith < 1))
                            return WebFareErrors.ERR_INVALID_TRAVELSWITH;
                    }
                }

                // Setting the default values for the optionals
                if (string.IsNullOrWhiteSpace(Pax.Title))
                {
                    if (string.IsNullOrWhiteSpace(Pax.Gender) || Pax.Gender.ToUpper() == "M")
                        Pax.Title = "MR";
                    else if (Pax.Gender.ToUpper() == "F")
                        Pax.Title = "MRS";
                }
                Pax.FrequentFlyerNumber = Pax.FrequentFlyerNumber == null ? "" : Pax.FrequentFlyerNumber.Trim();

                if (Pax.BoardingDetails != null)
                {
                    if (Pax.BoardingDetails.Length > 2)
                        return WebFareErrors.ERR_INVALID_BOARDING_DETAIL;
                    if (Pax.BoardingDetails.Length == 2 && Pax.BoardingDetails[0] != null && Pax.BoardingDetails[1] != null && (Pax.BoardingDetails[0].LegIndex == 0 || Pax.BoardingDetails[1].LegIndex == 0))
                        return WebFareErrors.ERR_INVALID_BOARDING_DETAIL;
                    //          if (Pax.BoardingDetails.Length == 1 && Pax.BoardingDetails[0] != null && Pax.BoardingDetails[0].LegIndex == 2)
                    //            return WebFareErrors.ERR_INVALID_BOARDING_DETAIL;
                }

                if (CheckAPISDetails(ref Pax) < 0)
                    return WebFareErrors.ERR_INVALID_APIS_INFORMATION;

                if (Pax.SeatReservations != null && Pax.SeatReservations.Length > 0 && Pax.SeatReservations[0] != null && Pax.SeatReservations[0].SegmentIndex <= 0)
                    return WebFareErrors.ERR_INVALID_SEAT_DETAIL;
                return 0;
            }
            catch { }
            return WebFareErrors.ERR_INVALID_PAXES;
        }

        private int CheckNameChangePassenger(ref NameChangePassenger Pax)
        {
            try
            {
                if (CleanString(ref Pax.LastName, false).Length == 0)
                    return WebFareErrors.ERR_INVALID_LASTNAME;
                if (CleanString(ref Pax.NewLastName, false).Length == 0)
                    return WebFareErrors.ERR_INVALID_LASTNAME;
                if (CleanString(ref Pax.FirstName, false).Length == 0)
                    return WebFareErrors.ERR_INVALID_FIRSTNAME;
                if (CleanString(ref Pax.NewFirstName, false).Length == 0)
                    return WebFareErrors.ERR_INVALID_FIRSTNAME;
                //if ( Pax.PassType == null || Pax.PassType.Length == 0 || !"ADT,CHD,INF".Contains(Pax.PassType))                            
                if (Pax.PassType == null || Pax.PassType.Length == 0)
                    return WebFareErrors.ERR_INVALID_PAX_TYPE;

                if (!string.IsNullOrWhiteSpace(Pax.DOB) && !IsValidDob(Pax.DOB))
                    return WebFareErrors.ERR_INVALID_DAY_OF_BIRTH;
                if (!string.IsNullOrWhiteSpace(Pax.NewDOB) && !IsValidDob(Pax.NewDOB))
                    return WebFareErrors.ERR_INVALID_DAY_OF_BIRTH;

                return 0;
            }
            catch { }
            return WebFareErrors.ERR_INVALID_PAXES;
        }

        private int CheckPerson(ref Person SinglePerson)
        {
            CleanString(ref SinglePerson.Address1, false);
            CleanString(ref SinglePerson.City, false);
            CleanString(ref SinglePerson.ZIP, true);
            CleanString(ref SinglePerson.Country, true);
            SinglePerson.Country = SinglePerson.Country.ToUpper();
            if (CleanString(ref SinglePerson.EMail, true).Length == 0)
                return WebFareErrors.ERR_INVALID_EMAIL;
            CleanString(ref SinglePerson.FirstName, false);
            CleanString(ref SinglePerson.LastName, false);

            if (SinglePerson.LastName == "")
                SinglePerson.LastName = SinglePerson.FirstName;

            if (SinglePerson.FirstName == "")
                SinglePerson.FirstName = SinglePerson.LastName;

            if (SinglePerson.Phones != null)
            {
                foreach (var phone in SinglePerson.Phones)
                {
                    if (phone != null)
                    {
                        CleanString(ref phone.AreaCode, true);
                        CleanString(ref phone.CountryCode, true);
                        CleanString(ref phone.PhoneNumber, true);
                    }
                }
            }

            // Optional parameter
            CleanString(ref SinglePerson.Region, false);
            CleanString(ref SinglePerson.Address2, false);
            CleanString(ref SinglePerson.Address3, false);
            CleanString(ref SinglePerson.IDCardNumber, true);

            return 0;
        }


        private int CheckAPISDetails(ref Passenger Pax)
        {
            try
            {
                if (Pax.APISDetails == null)
                    return 0;

                var apis = Pax.APISDetails;
                if (CleanString(ref apis.LastName, false).Length == 0)
                    Pax.APISDetails.LastName = Pax.LastName;
                if (CleanString(ref apis.FirstName, false).Length == 0)
                    Pax.APISDetails.FirstName = Pax.FirstName;
                CleanString(ref apis.MiddleName, false);
                if (string.IsNullOrEmpty(apis.Gender))
                    Pax.APISDetails.Gender = Pax.Gender;
                if (apis.DateOfBirth == null || apis.DateOfBirth.Length != 8)
                    Pax.APISDetails.DateOfBirth = Pax.DOB;

                CleanString(ref apis.PlaceOfBirth, false);
                CleanString(ref apis.Nationality, true);
                if (apis.Nationality != null)
                    apis.Nationality = apis.Nationality.ToUpper();
                CleanString(ref apis.Country, true);
                if (apis.Country != null)
                    apis.Country = apis.Country.ToUpper();
                CleanString(ref apis.State, false);
                CleanString(ref apis.City, false);
                CleanString(ref apis.ZIP, true);
                CleanString(ref apis.Details, false);
                CleanString(ref apis.PassportNumber, true);
                CleanString(ref apis.PassportCountry, true);
                if (apis.PassportCountry != null)
                    apis.PassportCountry = apis.PassportCountry.ToUpper();
                CleanString(ref apis.PassportExpiryDate, true);
                if (!string.IsNullOrEmpty(apis.PassportExpiryDate) && apis.PassportExpiryDate.Length != 8)
                    return WebFareErrors.ERR_INVALID_APIS_INFORMATION;
                CleanString(ref apis.PassportIssueDate, true);
                if (!string.IsNullOrEmpty(apis.PassportIssueDate) && apis.PassportIssueDate.Length != 8)
                    return WebFareErrors.ERR_INVALID_APIS_INFORMATION;
                CleanString(ref apis.VisaNumber, true);
                CleanString(ref apis.VisaAppliedCountry, true);
                if (apis.VisaAppliedCountry != null)
                    apis.VisaAppliedCountry = apis.VisaAppliedCountry.ToUpper();
                CleanString(ref apis.VisaPlaceOfIssue, false);
                CleanString(ref apis.VisaDateOfIssue, true);
                if (!string.IsNullOrEmpty(apis.VisaDateOfIssue) && apis.VisaDateOfIssue.Length != 8)
                    return WebFareErrors.ERR_INVALID_APIS_INFORMATION;

                return 0;
            }
            catch { }
            return WebFareErrors.ERR_INVALID_APIS_INFORMATION;
        }



        private int CheckBookFlight(ref BookingRequest FlightToBook, bool fareQuote = false)
        {
            try
            {
                if (FlightToBook == null)
                    return WebFareErrors.ERR_NO_BOOKING_REQUEST;

                // Check if the fareidentifier is big enough to hold the carrier code
                if (FlightToBook.FareIdentifier == null || FlightToBook.FareIdentifier.Length < 3 || FlightToBook.FareIdentifier.StartsWith(generatedID))
                    return WebFareErrors.ERR_INVALID_FARE_ID;
                string[] FareID = FlightToBook.FareIdentifier.Split('|');
                if (FareID == null || FareID.Length < 11)
                    return WebFareErrors.ERR_INVALID_FARE_ID;

                if (FlightToBook.FlightIdentifiers != null)
                {
                    //Allow more than 2 legs: IP 20210601
                    //                    if (FlightToBook.FlightIdentifiers.Length > 2)
                    //                        return WebFareErrors.ERR_FUNCTION_NOT_SUPPORTED;
                    if (FlightToBook.FlightIdentifiers.Any(x => x == null || x.Length < 3))
                        return WebFareErrors.ERR_INVALID_FLIGHT_ID;
                }
                else
                {
                    if (FlightToBook.FlightIdentifierOut == null || FlightToBook.FlightIdentifierOut.Length < 3)
                        return WebFareErrors.ERR_INVALID_FLIGHT_ID;
                    bool bOneway = string.IsNullOrEmpty(FareID[9]);
                    if (!bOneway && string.IsNullOrEmpty(FlightToBook.FlightIdentifierIn))
                        return WebFareErrors.ERR_INVALID_FLIGHT_ID;
                    if (bOneway && !string.IsNullOrEmpty(FlightToBook.FlightIdentifierIn))
                        return WebFareErrors.ERR_INVALID_FARE_ID;
                }

                // Check the language code
                if (CleanString(ref FlightToBook.LanguageCode, true).Length != 2)
                    return WebFareErrors.ERR_INVALID_LANGUAGE_CODE;

                if (FlightToBook.ContactAddress != null)
                {
                    int nResult = CheckPerson(ref FlightToBook.ContactAddress);
                    if (nResult < 0)
                        return nResult;
                    if (FlightToBook.InvoiceAddress != null)
                        FillInvoiceAddress(ref FlightToBook.InvoiceAddress, FlightToBook.ContactAddress);
                    else
                        FlightToBook.InvoiceAddress = FlightToBook.ContactAddress;
                }
                else if (!fareQuote)
                    return WebFareErrors.ERR_MISSING_CONTACT_PERSON;

                if (FlightToBook.BookingOnHold < 0 || FlightToBook.BookingOnHold > 3)
                    return WebFareErrors.ERR_UNABLE_TO_CREATE_ONHOLD_BOOKING;

                if (FlightToBook.Passengers?.ElementAtOrDefault(0) == null && !fareQuote)
                    return WebFareErrors.ERR_MISSING_PASSENGER;
                int ret = CheckBookingPassengers(ref FlightToBook.Passengers);
                if (ret < 0)
                    return ret;

                // Optional,CC and Bank stuff
                if (FlightToBook.Payment?.PaymentIdentifier != null)
                {
                    ret = CheckBookingPayment(ref FlightToBook.Payment);
                    if (ret < 0)
                        return ret;
                }
                else
                {
                    CleanString(ref FlightToBook.CCSwitchIssueNumberOrCVC, true);
                    CleanString(ref FlightToBook.BankCodeNumber, true);
                    CleanString(ref FlightToBook.CCExpiryDate, true);

                    CleanString(ref FlightToBook.CCOrBankAccountHolderLastName, false);
                    CleanString(ref FlightToBook.CCOrBankAccountHolderFirstName, false);

                    if (CleanString(ref FlightToBook.PaymentIdentifier, true).Length < 2 && FlightToBook.BookingOnHold == 0 && !fareQuote)
                        return WebFareErrors.ERR_INVALID_PAYMENT;

                    if (!string.IsNullOrEmpty(FlightToBook.PaymentIdentifier))
                    {
                        if (!"AG,AF,INV".Contains(FlightToBook.PaymentIdentifier.ToUpper()) && FlightToBook.PaymentIdentifier.ToUpper() != "INVOICE" && FlightToBook.PaymentIdentifier.ToUpper() != "CASH" && FlightToBook.PaymentIdentifier.ToUpper() != "CHECK")
                        {
                            if (FlightToBook.CCOrBankAccountHolderLastName.Length == 0 && FlightToBook.CCOrBankAccountHolderFirstName.Length > 0)
                            {
                                FlightToBook.CCOrBankAccountHolderLastName = FlightToBook.CCOrBankAccountHolderFirstName;
                                FlightToBook.CCOrBankAccountHolderFirstName = "";
                            }
                            if (FlightToBook.CCOrBankAccountHolderLastName.Length == 0 && FlightToBook.BookingOnHold == 0 && !fareQuote)
                                return WebFareErrors.ERR_INVALID_CC_HOLDER;
                            if (FlightToBook.BankCodeNumber.Length == 0 && FlightToBook.CCExpiryDate.Length < 4 && FlightToBook.BookingOnHold == 0 && !fareQuote)
                                return WebFareErrors.ERR_INVALID_CCEXPDATE_OR_BANKCODE;
                            if (CheckCardExpDate(FlightToBook.CCExpiryDate) < 0 && FlightToBook.BookingOnHold == 0 && !fareQuote)
                                return WebFareErrors.ERR_INVALID_CCEXPDATE_OR_BANKCODE;
                            if (!CheckCreditCardCodes(FlightToBook.PaymentIdentifier, ref FlightToBook.CCOrBankAccountNumber))
                            {
                                if (FlightToBook.BookingOnHold == 0 && !fareQuote)
                                    return WebFareErrors.ERR_INVALID_CC_OR_BANKACC_NUMBER;
                            }
                        }
                        else
                            FlightToBook.CCOrBankAccountNumber = "";
                    }
                }

                return 0;
            }
            catch { }
            return WebFareErrors.ERR_NO_BOOKING_REQUEST;
        }



        private int CheckReBookFlight(ref ReBookRequest Request)
        {
            if (Request == null)
                return WebFareErrors.ERR_NO_BOOKING_DATA;
            if (Request.CurrencyCode == null || Request.CurrencyCode.Length != 3)
                return WebFareErrors.ERR_INVALID_CURRENCY;
            if (Request.BookingID?.ConfirmationKey == null || Request.BookingID.ConfirmationKey.Length < 5)
                return WebFareErrors.ERR_NO_BOOKING_DATA;
            if (Request.BookingID.CarrierCode == null || Request.BookingID.CarrierCode.Length < 2)
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;
            //  Allow more than 2 legs.   IP 20210601
            //            if (Request.LegToModify != 1 && Request.LegToModify != 2)
            //                return WebFareErrors.ERR_NO_BOOKING_DATA;
            if (Request.RebookingMode == ReBookRequest.RebookingModeEnum.QUERY && (Request.NewDepartureDate == null || Request.NewDepartureDate.Length != 8))
                return WebFareErrors.ERR_INVALID_DEPARTURE_DATE;
            if (Request.RebookingMode == ReBookRequest.RebookingModeEnum.CONFIRM && Request.ConfirmRequest == null)
                return WebFareErrors.ERR_NO_BOOKING_DATA;

            if (Request.RebookingMode == ReBookRequest.RebookingModeEnum.CONFIRM)
            {
                if (string.IsNullOrEmpty(Request.ConfirmRequest.FareIdentifier) || Request.ConfirmRequest.FareIdentifier.StartsWith(generatedID))
                    return WebFareErrors.ERR_INVALID_FARE_ID;
                if (string.IsNullOrEmpty(Request.ConfirmRequest.FlightIdentifier))
                    return WebFareErrors.ERR_INVALID_FLIGHT_ID;

                if (Request.ConfirmRequest.InvoiceAddress != null)
                {
                    int nResult = CheckPerson(ref Request.ConfirmRequest.InvoiceAddress);
                    if (nResult < 0)
                        return nResult;
                }

                int ret = CheckBookingPayment(ref Request.ConfirmRequest.Payment);
                if (ret < 0)
                    return ret;

            }

            return 0;
        }

        private int CheckConfirmBooking(ref ConfirmBookingRequest Request)
        {

            if (Request?.ConfirmationID?.ConfirmationKey == null || Request.ConfirmationID.ConfirmationKey.Length < 5)
                return WebFareErrors.ERR_NO_BOOKING_DATA;
            if (Request.ConfirmationID.CurrencyCode == null || Request.ConfirmationID.CurrencyCode.Length != 3)
                return WebFareErrors.ERR_INVALID_CURRENCY;
            if (Request.ConfirmationID.CarrierCode == null || Request.ConfirmationID.CarrierCode.Length < 2)
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;

            if (Request.ConfirmationID.ContactPerson == null)
                return WebFareErrors.ERR_INVALID_CONTACT_PERSON;
            int nResult = CheckPerson(ref Request.ConfirmationID.ContactPerson);
            if (nResult < 0)
                return nResult;

            int ret = CheckBookingPayment(ref Request.Payment);
            if (ret < 0)
                return ret;

            return 0;
        }

        private int CheckModifyBooking(ref ModifyBookingRequest Request)
        {

            if (Request?.BookingID?.ConfirmationKey == null || Request.BookingID.ConfirmationKey.Length < 5)
                return WebFareErrors.ERR_NO_BOOKING_DATA;
            //if (Request.BookingID.CurrencyCode == null || Request.BookingID.CurrencyCode.Length != 3)
            //  return WebFareErrors.ERR_INVALID_CURRENCY;
            if (Request.BookingID.CarrierCode == null || Request.BookingID.CarrierCode.Length < 2)
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;

            if (Request.BookingID.ContactPerson != null)
            {
                int nResult = CheckPerson(ref Request.BookingID.ContactPerson);
                if (nResult < 0)
                    return nResult;
            }

            int ret = CheckBookingPassengers(ref Request.Passengers, true);
            if (ret < 0)
                return ret;

            ret = CheckBookingPayment(ref Request.Payment);
            if (ret < 0)
                return ret;

            return 0;
        }

        private int CheckNameChange(ref NameChangeRequest Request)
        {

            if (Request?.BookingID?.ConfirmationKey == null || Request.BookingID.ConfirmationKey.Length < 5)
                return WebFareErrors.ERR_NO_BOOKING_DATA;
            //if (Request.BookingID.CurrencyCode == null || Request.BookingID.CurrencyCode.Length != 3)
            //  return WebFareErrors.ERR_INVALID_CURRENCY;
            if (Request.BookingID.CarrierCode == null || Request.BookingID.CarrierCode.Length < 2)
                return WebFareErrors.ERR_INVALID_CARRIER_CODE;

            int ret = CheckNameChangePassengers(ref Request.Passengers, true);
            if (ret < 0)
                return ret;

            return 0;
        }


        int CheckBookingPayment(ref BookingPayment Payment)
        {
            if (Payment?.PaymentIdentifier != null)
            {
                CleanString(ref Payment.CCSwitchIssueNumberOrCVC, true);
                CleanString(ref Payment.BankCodeNumber, true);
                CleanString(ref Payment.CCExpiryDate, true);
                CleanString(ref Payment.CCOrBankAccountHolderLastName, false);
                CleanString(ref Payment.CCOrBankAccountHolderFirstName, false);
                if (CleanString(ref Payment.PaymentIdentifier, true).Length < 2)
                    return WebFareErrors.ERR_INVALID_PAYMENT;

                if (!"AG,AF,INV".Contains(Payment.PaymentIdentifier.ToUpper()) && Payment.PaymentIdentifier.ToUpper() != "INVOICE" && Payment.PaymentIdentifier.ToUpper() != "CASH" && Payment.PaymentIdentifier.ToUpper() != "CHECK")
                {
                    if (Payment.CCOrBankAccountHolderLastName.Length == 0 && Payment.CCOrBankAccountHolderFirstName.Length > 0)
                    {
                        Payment.CCOrBankAccountHolderLastName = Payment.CCOrBankAccountHolderFirstName;
                        Payment.CCOrBankAccountHolderFirstName = "";
                    }
                    if (Payment.CCOrBankAccountHolderLastName.Length == 0)
                        return WebFareErrors.ERR_INVALID_CC_HOLDER;

                    if (Payment.BankCodeNumber.Length == 0 && Payment.CCExpiryDate.Length < 4)
                        return WebFareErrors.ERR_INVALID_CCEXPDATE_OR_BANKCODE;
                    if (CheckCardExpDate(Payment.CCExpiryDate) < 0)
                        return WebFareErrors.ERR_INVALID_CCEXPDATE_OR_BANKCODE;
                }

                if (!CheckCreditCardCodes(Payment.PaymentIdentifier, ref Payment.CCOrBankAccountNumber))
                    return WebFareErrors.ERR_INVALID_CC_OR_BANKACC_NUMBER;
            }
            return 0;
        }


        int CheckCardExpDate(string expDate)
        {
            try
            {
                if (!string.IsNullOrEmpty(expDate))
                {
                    DateTime dt = new DateTime(int.Parse("20" + expDate.Substring(2, 2)), int.Parse(expDate.Substring(expDate.Length > 4 ? 4 : 0, 2)), 1);
                    dt = dt.AddMonths(1);
                    dt = dt.AddDays(-1);
                    if (dt < DateTime.Now)
                        return WebFareErrors.ERR_INVALID_CCEXPDATE_OR_BANKCODE;
                }
            }
            catch
            {
                return WebFareErrors.ERR_INVALID_CCEXPDATE_OR_BANKCODE;
            }
            return 0;
        }

        void FillInvoiceAddress(ref Person InvoiceAddress, Person ContactAddress)
        {
            if (!string.IsNullOrEmpty(InvoiceAddress?.IDCardType) && InvoiceAddress.IDCardType == "GST")
                return;

            if (CleanString(ref InvoiceAddress.FirstName, false).Length == 0)
                InvoiceAddress.FirstName = ContactAddress.FirstName;

            if (CleanString(ref InvoiceAddress.LastName, false).Length == 0)
                InvoiceAddress.LastName = ContactAddress.LastName;

            if (CleanString(ref InvoiceAddress.Address1, false).Length == 0)
            {
                InvoiceAddress.Address1 = ContactAddress.Address1;
                InvoiceAddress.Address2 = ContactAddress.Address2;
                InvoiceAddress.Address3 = ContactAddress.Address3;
            }
            if (CleanString(ref InvoiceAddress.City, false).Length == 0)
            {
                InvoiceAddress.City = ContactAddress.City;
                InvoiceAddress.ZIP = ContactAddress.ZIP;
            }

            if (CleanString(ref InvoiceAddress.Country, true).Length == 0)
                InvoiceAddress.Country = ContactAddress.Country;
            InvoiceAddress.Country = InvoiceAddress.Country.ToUpper();

            if (CleanString(ref InvoiceAddress.EMail, true).Length == 0)
                InvoiceAddress.EMail = ContactAddress.EMail;

            if (InvoiceAddress.Phones != null)
            {
                foreach (var phone in InvoiceAddress.Phones)
                {
                    if (phone != null)
                    {
                        CleanString(ref phone.AreaCode, true);
                        CleanString(ref phone.CountryCode, true);
                        CleanString(ref phone.PhoneNumber, true);
                    }
                }
            }

        }


        void FilterSSRs(BookingRequest Request, string CodeAddon)
        {
            if (CodeAddon.ToUpper().Contains("SSR=TRUE"))
                return;

            // Filter SSRs from global service requests
            if (Request.Services != null && Request.Services.Any(s => s.Extensions != null && s.Extensions.ToUpper().Contains("SSR")))
                Request.Services = Request.Services.Where(s => s.Extensions == null || !s.Extensions.ToUpper().Contains("SSR")).ToArray();

            // Filter SSRs from passenger service requests
            if (Request.Passengers != null)
            {
                foreach (Passenger pax in Request.Passengers)
                    if (pax?.Services != null && pax.Services.Any(s => s.Extensions != null && s.Extensions.ToUpper().Contains("SSR")))
                        pax.Services = pax.Services.Where(s => s.Extensions == null || !s.Extensions.ToUpper().Contains("SSR")).ToArray();
            }
        }


        int FilterSSRs(ModifyBookingRequest Request, string CodeAddon)
        {
            if (CodeAddon.ToUpper().Contains("SSR=TRUE"))
                return WebFareErrors.ERR_SUCCESS;

            int svcCount = 0;

            // Filter SSRs from global service requests
            if (Request.Services != null)
            {
                if (Request.Services.Any(s => s.Extensions != null && s.Extensions.ToUpper().Contains("SSR")))
                    Request.Services = Request.Services.Where(s => s.Extensions == null || !s.Extensions.ToUpper().Contains("SSR")).ToArray();
                svcCount += Request.Services.Length;
            }

            // Filter SSRs from passenger service requests
            if (Request.Passengers != null)
            {
                foreach (Passenger pax in Request.Passengers)
                    if (pax.Services != null)
                    {
                        if (pax.Services.Any(s => s.Extensions != null && s.Extensions.ToUpper().Contains("SSR")))
                            pax.Services = pax.Services.Where(s => s.Extensions == null || !s.Extensions.ToUpper().Contains("SSR")).ToArray();
                        svcCount += pax.Services.Length;
                    }
            }

            if (Request.ModificationActions == ModifyBookingRequest.ModifyTypeEnum.SERVICE && svcCount == 0)
                return WebFareErrors.ERR_UNABLE_TO_ADD_SERVICES;

            return WebFareErrors.ERR_SUCCESS;
        }


        FaresRequest CopyFaresRequest(FaresRequest Src, Agent Agt)
        {
            FaresRequest Tgt = new FaresRequest(Src);

            if (Agt != null && !string.IsNullOrEmpty(Agt.Agent_ID))
                Tgt.Agents = new[] { new Agent(Agt) };

            return Tgt;

        }

        ResponseInfoDetails FillResponseInfo()
        {
            return new ResponseInfoDetails() { InterfaceVersion = "4.2", ServerVersion = _serverVersion, ResponseDateTime = DateTime.Now, TransactionID = m_TransactionID, MachineName = Environment.MachineName, ListenPort = OperationContext.Current != null ? OperationContext.Current.IncomingMessageProperties.Via.Port.ToString() : "" };
        }



        void TravelTimeCalculation(ResponseFare Fare)
        {
            try
            {
                if (Fare.ResponseLegs != null)
                {
                    foreach (var leg in Fare.ResponseLegs)
                        TravelTimeCalculation(leg.Flights);
                }
                else
                {
                    for (int leg = 0; leg < 2; leg++)
                    {
                        TravelTimeCalculation(leg == 0 ? Fare.FlightsOut : Fare.FlightsIn);
                        if (Fare.FlightsIn == null)
                            break;
                    }
                }
            }
            catch { }
        }


        void TravelTimeCalculation(Flight[] flights)
        {
            try
            {
                if (flights?.ElementAtOrDefault(0) != null)
                {
                    foreach (var flight in flights)
                    {
                        if (flight.Segments.Length == 1)
                        {
                            if (flight.Segments[0].TravelTime == 0 && flight.LegTravelTime > 0)
                            {
                                flight.Segments[0].TravelTime = flight.LegTravelTime;
                                continue;
                            }
                            if (flight.Segments[0].TravelTime > 0 && flight.LegTravelTime == 0)
                            {
                                flight.LegTravelTime = flight.Segments[0].TravelTime;
                                continue;
                            }
                        }
                        int legtime = 0;
                        for (int i = 0; i < flight.Segments.Length; i++)
                        {
                            Segment segment = flight.Segments[i];
                            if (segment.TravelTime == 0)
                                segment.TravelTime = TravelTimeCalc.CalcDiff(segment.DepartureCode, segment.DepartureDate, segment.DepartureTime, segment.ArrivalCode, segment.ArrivalDate, segment.ArrivalTime);
                            if (flight.LegTravelTime == 0)
                            {
                                if (segment.TravelTime == 0)
                                    break;
                                legtime += segment.TravelTime;
                                if (i > 0)
                                {
                                    DateTime dtStart = DateTime.ParseExact(flight.Segments[i - 1].ArrivalDate + flight.Segments[i - 1].ArrivalTime, "yyyyMMddHHmm", CultureInfo.InvariantCulture);
                                    DateTime dtEnd = DateTime.ParseExact(flight.Segments[i].DepartureDate + flight.Segments[i].DepartureTime, "yyyyMMddHHmm", CultureInfo.InvariantCulture);
                                    legtime += (int)dtEnd.Subtract(dtStart).TotalMinutes;
                                }
                            }
                        }
                        if (flight.LegTravelTime == 0)
                            flight.LegTravelTime = legtime;
                    }
                }
            }
            catch { }
        }


        ///************************************************************************************************
        /// Radius functions
        /// ***********************************************************************************************
        private void RadiusSearch(ref string[] AirportCodes, double Radius, InformationServiceClient infoClient)
        {
            try
            {
                if ((AirportCodes != null) && (AirportCodes.Length > 0))
                {
                    List<string> ResultAirports = new List<string>(AirportCodes);
                    foreach (string Airport in AirportCodes)
                    {
                        if (infoClient != null)
                        {
                            RadiusSearchRequest req = new RadiusSearchRequest() { OriginLocationCode = Airport, Distance = Radius, UseKm = true, RestrictByCountryBorders = true, TransactionID = m_TransactionID };
                            RadiusSearchResponse resp = infoClient.DoRadiusSearch(req);
                            if (resp?.Result == null)
                            {
                                DumpText("Error", "No InfoService result: " + Airport);
                                continue;
                            }
                            foreach (var location in resp.Result)
                            {
                                if (!ResultAirports.Contains(location.LocationCode))
                                {
                                    ResultAirports.Add(location.LocationCode);
                                    //DumpText("Info", location.LocationCode);
                                }
                            }
                        }
                    }
                    AirportCodes = ResultAirports.ToArray();
                }
            }
            catch (Exception e)
            {
                DumpText("Error", "Exception calling radius client: " + e.ToString());
            }
        }

        void CheckRadiusSearch(ref string[] DepartureAirportCodesOut, ref string[] ArrivalAirportCodesOut, ref string[] DepartureAirportCodesIn, ref string[] ArrivalAirportCodesIn, int DepartureRadius, int ArrivalRadius)
        {
            try
            {
                if ((DepartureRadius + ArrivalRadius) > 0)
                {
                    InformationServiceClient infoClient = !string.IsNullOrEmpty(_infoServiceUri) ? new InformationServiceClient(_bindingInfo, _epaInfo) : null;
                    if (infoClient != null)
                    {
                        if (DepartureRadius > 0)
                        {
                            RadiusSearch(ref DepartureAirportCodesOut, DepartureRadius, infoClient);
                            RadiusSearch(ref ArrivalAirportCodesIn, DepartureRadius, infoClient);
                        }
                        if (ArrivalRadius > 0)
                        {
                            RadiusSearch(ref ArrivalAirportCodesOut, ArrivalRadius, infoClient);
                            RadiusSearch(ref DepartureAirportCodesIn, ArrivalRadius, infoClient);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                DumpText("Error", "Exception initializing radius client: " + e.ToString());
            }

        }

        void CheckRadiusSearch(ref string[] DepartureAirportCodes, ref string[] ArrivalAirportCodes, int DepartureRadius, int ArrivalRadius)
        {
            try
            {
                if ((DepartureRadius + ArrivalRadius) > 0)
                {
                    InformationServiceClient infoClient = !string.IsNullOrEmpty(_infoServiceUri) ? new InformationServiceClient(_bindingInfo, _epaInfo) : null;
                    if (infoClient != null)
                    {
                        if (DepartureRadius > 0)
                            RadiusSearch(ref DepartureAirportCodes, DepartureRadius, infoClient);
                        if (ArrivalRadius > 0)
                            RadiusSearch(ref ArrivalAirportCodes, ArrivalRadius, infoClient);
                    }
                }
            }
            catch (Exception e)
            {
                DumpText("Error", "Exception initializing radius client: " + e.ToString());
            }

        }

        ///************************************************************************************************
        /// Dump functions
        /// ***********************************************************************************************
        private void DumpText(string szLogLevel, string szDump)
        {
#if DEBUG
            Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " Server (" + m_nThreadID.ToString() + "): " + szDump);
#endif
            if (LogWriter.WriteTrace > 0)
            {
                StringBuilder DumpMe = new StringBuilder(" ");
                DumpMe.Append(m_nThreadID.ToString());
                DumpMe.Append(" ");
                DumpMe.Append(szDump);
                LogWriter.AddToLog("WebFareServer", szLogLevel, m_TransactionID, DumpMe.ToString());
            }
        }

        private void DumpRequestTime(string szRequest, DateTime StartTime)
        {
            TimeSpan Span = DateTime.Now - StartTime;

            StringBuilder Dump = new StringBuilder(szRequest);
            Dump.Append(": ");
            Dump.Append(Span.TotalSeconds.ToString(nfi));
            Dump.Append(" seconds.");

            DumpText("Info", Dump.ToString());
        }

    }
}