using System;
using System.Configuration;
using System.Xml;
using System.Text.RegularExpressions;
using WebFarePluginSDK;
using System.Collections;
using Microsoft.Win32;
using System.Windows.Forms;
using System.Threading;


namespace WebFareServer
{
	/// <summary>
	/// Simple class to easily use the registry
	/// </summary>
	public class RegistryLocalMachine
	{
        private RegistryKey m_Registry;

		public RegistryLocalMachine()
		{
			Reset();
		}

		public void Reset()
		{
			try
			{
                if (m_Registry != null)
				    m_Registry.Close();
			}
			catch
			{
			}
			m_Registry = Registry.LocalMachine;
			m_Registry = m_Registry.OpenSubKey( "Software", true );
		}        

		public int OpenSubKeys( string szKey )
		{
			char[] cSplit=new char[1]{'\\'};
			string[] Keys=szKey.Split(cSplit);
			if( Keys.Length <= 1 )
			{
				cSplit[0]='/';
				Keys=szKey.Split(cSplit);
			}

			foreach( string SingleKey in Keys )
			{
				try
				{
					m_Registry = m_Registry.CreateSubKey( SingleKey );
				}
				catch(Exception e)
				{
					Console.WriteLine("Unable to create key " + SingleKey + ": " + e.ToString());
				}

				if( m_Registry == null )
					return -1;
			}

			return 0;
		}
       
		public int OpenSubKeys( string szKey, bool bWriteAccess )
		{
			char[] cSplit=new char[1]{'\\'};
			string[] Keys=szKey.Split(cSplit);
			if( Keys.Length <= 1 )
			{
				cSplit[0]='/';
				Keys=szKey.Split(cSplit);
			}

			foreach( string SingleKey in Keys )
			{
				try
				{
					m_Registry = m_Registry.OpenSubKey( SingleKey, bWriteAccess );
				}
				catch(Exception e)
				{
					Console.WriteLine("Unable to open key " + SingleKey + ": " + e.ToString());
				}

				if( m_Registry == null )
					return -1;
			}

			return 0;
		}

		public string ReadValue( string szKey, string szDefault )
		{
			string szResult = "";
			string szDummy="@NO KEY IS SET AT ALL@";

			try
			{
				szResult = (String)m_Registry.GetValue( szKey, szDummy );
			}
			catch
			{
				szResult = szDummy;

			}

			if( szResult == szDummy )
			{
				szResult = szDefault;
				try
				{
					m_Registry.SetValue( szKey, szDefault );
				}
				catch
				{
				}
			}

			return szResult;
		}

		public int ReadValue( string szKey, int nDefault )
		{
			int nResult = 0;
			int nDummy=-255;

			try
			{
				nResult = (int)m_Registry.GetValue( szKey, nDummy );
			}
			catch
			{
				nResult = nDummy;

			}

			if( nResult == nDummy )
			{
				nResult = nDefault;
				try
				{
					m_Registry.SetValue( szKey, nDefault );
				}
				catch
				{
				}
			}

			return nResult;
		}


        public static RegistryKey OpenSubKey(string szKey, bool bWriteAccess)
        {
            RegistryKey NewKey = Registry.LocalMachine;
            NewKey = NewKey.OpenSubKey("Software", true);

            char[] cSplit = new char[1] { '\\' };
            string[] Keys = szKey.Split(cSplit);
            if (Keys.Length <= 1)
            {
                cSplit[0] = '/';
                Keys = szKey.Split(cSplit);
            }

            foreach (string SingleKey in Keys)
            {
                try
                {
                    NewKey = NewKey.OpenSubKey(SingleKey, bWriteAccess);
                }
                catch (Exception)
                {
                }
            }

            return NewKey;
        }

        public static RegistryKey CreateSubKeys(string szKey)
        {
            RegistryKey NewKey = Registry.LocalMachine;
            NewKey = NewKey.OpenSubKey("Software", true);

            char[] cSplit = new char[1] { '\\' };
            string[] Keys = szKey.Split(cSplit);
            if (Keys.Length <= 1)
            {
                cSplit[0] = '/';
                Keys = szKey.Split(cSplit);
            }

            foreach (string SingleKey in Keys)
            {
                try
                {
                    NewKey = NewKey.CreateSubKey(SingleKey);
                }
                catch (Exception)
                {                    
                }
            }

            return NewKey;
        }

        public static int CopyKeys(string szKeyFrom, string szKeyTo, bool copyValues=false)
        {            
            if (OpenSubKey(szKeyTo, false) != null)            
                return 1;                                    
            RegistryKey RegistryFrom = OpenSubKey(szKeyFrom, false);
            if (RegistryFrom == null)
                return 0;
            RegistryKey RegistryTo = CreateSubKeys(szKeyTo);
            if (RegistryTo == null)
                return -1;

            try
            {
                string[] szNames = RegistryFrom.GetValueNames();
                if (copyValues)
                {
                    foreach (string szName in szNames)
                    {
                        Object obj = RegistryFrom.GetValue(szName);
                        RegistryValueKind rvk = RegistryFrom.GetValueKind(szName);
                        RegistryTo.SetValue(szName, obj, rvk);
                    }
                }
                szNames = RegistryFrom.GetSubKeyNames();                      
                foreach (string szName in szNames)
                {
                    CopyKeys(szKeyFrom + "\\" + szName, szKeyTo + "\\" + szName,true);
                }
                return 1;
            }
            catch
            {

            }
            return -1;
        }
		
	}


	/// <summary>
	/// A class to hold the information of a plugin
	/// </summary>
	public class PluginDefinition
	{
		#region Parameter for global settings
		// Static parameter to the log file path
		static public string	m_szLogFilePath="";
		static public int		m_nWriteTrace=0;
        static public string    m_szFullTraceCarriers = "";

        public static int m_nMaxNumberOfTimeOuts = 0;
        public static int m_nTimeoutPercent = 0;
        public static int m_nTimedOutDelay = 0;
        public static int m_nTimeoutMinimum = 0;

        #endregion

        #region Parameter to read from the plugin section
        // URL to the main page of the plugin
        public string m_CarrierURL;
		// CarrierCode 
		public string m_CarrierCode;
		// Type of the plugin
		public Type   m_PluginType;

		// Optional setting of the plugin
		// 0 = default
		// 1 = optional agency plugin
		public int	  m_nOptional=0;

		// Type of the plugin
		public int	  m_nTimeout;

		// If the tax is already added to the fare
		public int  	  m_nTaxAddedToFare;

		// URLs to terms and conditions, which are NOT standarised
		public string[] m_TermsURLs;

		// parameter for the cache timeouts in minutes
		public int		m_nRoutingCacheTimeout;
		public int		m_nTermsCacheTimeout;
		public int		m_nPaymentCacheTimeout;
        public int      m_nBoardingCacheTimeout;

		// Parameter to specify the cache object
		public string	m_szCacheServiceObjectURI;
		public string	m_szCacheIP;
		public int		m_nCachePort;

		// Booking parameter
		// Parameter if the booking should be done on a secure page
		public int		m_nSecureBooking;
		// Parameter if there is an additional confirm page before the booing succeeds
		public int		m_nConfirmBooking;
		// Parameter if the client has to register before booking
		public int		m_nMustRegister;

		// Array of the three different pax codes
		// Currently: 
		// Index	0 = Adult passenger type (default is ADT)
		//			1 = Passenger addon between the different pax types in navitaire (default is +)
		//			2 = Fare category (default is empty)
		public string[]	m_PluginSpecifics = null;

		// Parameter to store the information if the booking has to be
		// done with a real flight or with a fake
		public int		m_nEvaluatedPayment=0;
		public int		m_nSinglePaxPayment=0;
		public int		m_nSingleSegmentPayment=0;

		// New parameter to store a default password
		public string	m_szPassword="";

		// New parameter to booking carrier transfer
		public string	m_BookingCarrier = "";

		private int     m_nTimedOut = 0;
        private float   m_nStopTimedOut;
        private int     m_nAvailNb = 0;
        private int		m_nRoutingErrorNb = 0;

        public int SetTimedOut(int requestedTimeout)
        {
            int nOK = 0;
            if (m_nMaxNumberOfTimeOuts > 0 && m_nTimedOutDelay > 0 && requestedTimeout > 0 && requestedTimeout > m_nTimeoutMinimum)
            {
                Interlocked.Increment(ref m_nTimedOut);
                if (m_nTimedOut >= m_nMaxNumberOfTimeOuts)
                {
                    if (m_nTimeoutPercent == 0 || m_nAvailNb == 0 || (double)m_nTimedOut / m_nAvailNb > (double)m_nTimeoutPercent / 100)
                    {
                        DateTime Temp = DateTime.Now.AddMinutes(m_nTimedOutDelay);
                        Interlocked.Exchange(ref m_nStopTimedOut, (float)Temp.ToOADate());
                        nOK = 1;
                    }
                }
            }
            return nOK;
        }

        public int IsTimedOut()
        {
            int nOK = 0;
            if (m_nMaxNumberOfTimeOuts > 0 && m_nTimedOut >= m_nMaxNumberOfTimeOuts)
            {
                if (m_nTimeoutPercent == 0 || m_nAvailNb == 0 || (double)m_nTimedOut / m_nAvailNb > (double)m_nTimeoutPercent / 100)
                {
                    if (m_nStopTimedOut > DateTime.Now.ToOADate())
                        nOK = 1;
                    else
                    {
                        Interlocked.Exchange(ref m_nTimedOut, 0);
                        Interlocked.Exchange(ref m_nAvailNb, 0);
                        nOK = 2;
                    }
                }
            }
            return nOK;
        }

        public void IncrementAvailNb()
        {
            if (m_nMaxNumberOfTimeOuts > 0 && m_nTimedOutDelay > 0)
                Interlocked.Increment(ref m_nAvailNb);
        }


        public void IncrementRoutingErrorNb()
        {
            Interlocked.Increment(ref m_nRoutingErrorNb);
        }

        public void ClearRoutingErrorNb()
        {
            Interlocked.Exchange(ref m_nRoutingErrorNb, 0);
        }

        public bool IsNoRouting()
        {
            return m_nRoutingErrorNb > 10;
        }

        #endregion

        /// <summary>
        /// Function to create a plugin and storing these information
        /// </summary>
        /// <returns>A plugin SDK Interface</returns>
        public IWebFarePlugins CreatePlugin(int StrictCurrencyCheck = 1 ,int WriteTrace = 0)
		{
			IWebFarePlugins plugin = null;

			// Creating a new instance
			plugin = (IWebFarePlugins)Activator.CreateInstance(m_PluginType);			

			// Storing the configuration values            
            int writeTrace = m_szFullTraceCarriers.Contains(m_CarrierCode) ? 6 : m_nWriteTrace;
            if (WriteTrace > 0)
                writeTrace = WriteTrace;
			plugin.SetConfiguration(m_CarrierCode,m_CarrierURL,m_nTimeout,m_nTaxAddedToFare, m_TermsURLs, m_szLogFilePath, m_nSecureBooking, m_nConfirmBooking, m_nMustRegister, m_PluginSpecifics, m_nEvaluatedPayment, writeTrace, StrictCurrencyCheck);

			// Initializing the cache values
            plugin.InitCache(m_nRoutingCacheTimeout, m_nTermsCacheTimeout, m_nPaymentCacheTimeout, m_nBoardingCacheTimeout,m_szCacheServiceObjectURI, m_szCacheIP, m_nCachePort);

			return plugin;
		}


        public string[] GetPluginSpecifics()
        {
            return m_PluginSpecifics;
        }
	}


	/// <summary>
	/// This class implements IConfigurationSectionHandler and allows
	/// us to parse the "plugin" XML nodes found inside App.Config
	/// and return a PluginCollection object
	/// </summary>
	public class PluginSectionHandler:IConfigurationSectionHandler
	{
		public PluginSectionHandler()
		{
		}
        
		#region IConfigurationSectionHandler Members

		static private int GetBoolIntegerFromNode( XmlNode node, string szToken, bool bDefault )
		{
			int nResult = 0;
			if( bDefault )
				nResult = 1;

			string szValue=GetStringFromNode( node, szToken, "" );

			if(( szValue != null ) && ( szValue.Length > 0 ))
			{
				if(( String.Compare( szValue, "1" ) == 0 )||
					( String.Compare( szValue, "Y", true ) == 0 )||
					( String.Compare( szValue, "YES", true ) == 0 ))
					nResult = 1;
				else
					nResult = 0;
			}

			return nResult;
		}


		static private int GetIntegerFromNode( XmlNode node, string szToken, int nDefault )
		{
			int nResult = nDefault;
			string szValue=GetStringFromNode( node, szToken, "" );

			if(( szValue != null )&&( szValue.Length > 0 ))
			{
				try
				{
					nResult = int.Parse( szValue );
				}
				catch( FormatException )
				{
				}
			}

			return nResult;
		}

		static private string GetStringFromNode( XmlNode node, string szToken, string szDefault )
		{
			string szResult=szDefault;

			if( node != null )
			{
				try
				{
                    if (node.Attributes[szToken] != null)
					    szResult = node.Attributes[szToken].Value;
				}
				catch
				{ 
				}
			}

			return szResult;

		}

		static private string[] ReadTermsUrls( XmlNode node )
		{
			if( node == null )
				return null;

			string[] Result = null;

			try
			{
				// The first and in between each node one for whitespaces
				// So first substract the first one
				// Not after SP 1: int	nCount = node.ChildNodes.Count-1;
				int	nCount = node.ChildNodes.Count;
				if( nCount > 0 )
				{
					// Not after SP 1: Divide by two, to get only the nodes not the whitespace stuff
					// nCount/=2;
					Result = new string[nCount];

					int nTerm = 0;
					// Stepping through each second term
					// Not after SP 1: for(int i=1; i<node.ChildNodes.Count; i+=2)
					for(int i=0; i<node.ChildNodes.Count; i++)
					{
						// Store the inner text into the array
						Result[nTerm] = node.ChildNodes[i].InnerText;
						if(( Result[nTerm] != null ) && ( Result[nTerm] != "" ))
							Result[nTerm] = Result[nTerm].Replace( "~Connector~", "&" );
						nTerm++;
					}
				}
				else
				{
					// No children found, perhaps the terms are stored as an attribute
					Result = new string[1];
					Result[0]=GetStringFromNode( node, "termsurl", "" ); 
					if(( Result[0] != null ) && ( Result[0] != "" ))
						Result[0] = Result[0].Replace( "~Connector~", "&" );
				}

			}
			catch
			{
				Result = null;
			}

			return Result;
		}

		static private PluginDefinition ReadNode( XmlNode node )
		{
			if( node == null || node.NodeType == XmlNodeType.Comment)
				return null;

			string szCarrier="";

			PluginDefinition plugin = null;

			try
			{
				// First get the carrier, if this fails it not a correct
				// Plugin definition and shouldn't create a new instance
				// of the PluginDefinitions
				szCarrier=node.Attributes["carrier"].Value;

				if( szCarrier.Length > 0 )
				{
					// Create a new instance of the plugin
					plugin=new PluginDefinition();

					// Store the type into a variable for a later creation
					// of the plugin
					plugin.m_PluginType = Type.GetType( node.Attributes["type"].Value );

					if( plugin.m_PluginType != null ) 
					{
						plugin.m_CarrierCode = szCarrier.ToUpper();						
						plugin.m_BookingCarrier = GetStringFromNode(node, "BookingCarrier", "");

						// Store the info into the definition class
						plugin.m_CarrierURL = node.Attributes["url"].Value;
						if(( plugin.m_CarrierURL != null ) && ( plugin.m_CarrierURL.Length > 0 ))
							plugin.m_CarrierURL = plugin.m_CarrierURL.Replace( "~Connector~", "&" );

						plugin.m_nOptional = GetIntegerFromNode( node, "Optional", 0 );
						plugin.m_szPassword = GetStringFromNode( node, "Password", "" );

						#region Read the booking settings
						plugin.m_nMustRegister = GetIntegerFromNode( node, "MustRegister", 0 );
						plugin.m_nSecureBooking = GetIntegerFromNode( node, "SecureBooking", 1 );
						plugin.m_nConfirmBooking = GetIntegerFromNode( node, "ConfirmBooking", 0 );
						#endregion

						#region Read the advanced optional setting
						plugin.m_nTaxAddedToFare = GetIntegerFromNode( node, "FareIncludesTax", -1);
						if( plugin.m_nTaxAddedToFare == -1 )
						{
							plugin.m_nTaxAddedToFare = GetIntegerFromNode( node, "fareincludesTax", -1);
							if( plugin.m_nTaxAddedToFare == -1 )
								plugin.m_nTaxAddedToFare = GetIntegerFromNode( node, "fareincludestax", 0);
						}
							
						plugin.m_nTimeout = GetIntegerFromNode( node, "timeout", -1 );
						if( plugin.m_nTimeout == -1 )
							plugin.m_nTimeout = GetIntegerFromNode( node, "Timeout", 10 );

						plugin.m_nEvaluatedPayment = GetIntegerFromNode( node, "EvaluatedPayment", 0 );
                        #endregion

                        #region Plugin specific settings
                        #region Here a short description of the PluginSpecifics
                        /******************************************************************************
							* Ind	Default	Name					Type			
							* 
							* 0	ADT		AdtCode					String
							*	=	Code of the adult passenger (Navitaire)
							* 
							* 1	+		CodeAddon				String
							*	=	Separator of passenger types (Navitaire)
							* 
							* 2			FareCategory			String
							*	=	Fare category to book the flight, only for some specific Navitaire carrier. 
							* 
							* 3	0		SingleSegmentPayment	0/1
							*	=	Flag 0/1 if the payment surcharge is for each segment (1) or for the whole flight (0).
							* 
							* 4	0		SinglePaxPayment		0/1
							*	=	Flag 0/1 if the payment surcharge is for each passenger (1) or for all (0).
							* 
							* 5	FEUR	CurrencyMode			String
							*	=	Value which has to be added in Mode for Naviatire. Has influcence on the price !
							* 
							* 6			PluginConfigurationFile	String
							*	=	Path and filename to a plugin specific configuration file.
							* 
							* 7			FareReferer				String
							*	=	URL which has to be used as a referer.
							* 
							* 8			Tolerance				Integer
							*	=	Value to specifiy if a tolerance has to be set or not.
							* 
							* 9			RequestMethod			String
							*	=	How the page should be accessed, using GET or POST.
							* 
							* 10			Version					String
							*	=	Should define differences of pages within multiple carrier plugins.
                            * 11			DecimalSeparator		String
							*	=	Contains the decimal sparator in the booking requests	
                            *	
                            * 12    BookingService          String
                            * =     Contains the url of the booking WFE server
                            * 
                            * 13    ProxyAddress          String
                            * =     Contains the address of the webrequest proxy
							* 
                            * 14    ProxyUser          String
                            * =     Contains the user of the webrequest proxy

                            * 135   ProxyPassword          String
                            * =     Contains the pwd of the webrequest proxy

							******************************************************************************/
                        #endregion

                        plugin.m_PluginSpecifics = new string[20]{"ADT", "+", "", "0", "0", "FEUR", Application.StartupPath, "", "0", "GET", "", ".", "", "", "", "", "", "", "", ""};

						plugin.m_PluginSpecifics[0] = GetStringFromNode( node, "AdtCode", plugin.m_PluginSpecifics[0] );
						plugin.m_PluginSpecifics[1] = GetStringFromNode( node, "CodeAddon", plugin.m_PluginSpecifics[1] );

						plugin.m_PluginSpecifics[2] = GetStringFromNode( node, "FareCategory", plugin.m_PluginSpecifics[2] );
						if(( plugin.m_PluginSpecifics[2] != null ) && ( plugin.m_PluginSpecifics[2] != "" ))
							plugin.m_PluginSpecifics[2] = plugin.m_PluginSpecifics[2].Replace( "~Connector~", "&" );
						
			  			plugin.m_PluginSpecifics[3] = GetStringFromNode( node, "SingleSegmentPayment", plugin.m_PluginSpecifics[3] );
						plugin.m_PluginSpecifics[4] = GetStringFromNode( node, "SinglePaxPayment", plugin.m_PluginSpecifics[4] );

						plugin.m_PluginSpecifics[5] = GetStringFromNode( node, "CurrencyMode", plugin.m_PluginSpecifics[5] );
						if(( plugin.m_PluginSpecifics[5] != null ) && ( plugin.m_PluginSpecifics[5] != "" ))
							plugin.m_PluginSpecifics[5] = plugin.m_PluginSpecifics[5].Replace( "~Connector~", "&" );

						plugin.m_PluginSpecifics[6] = GetStringFromNode( node, "PluginConfigurationFile", plugin.m_PluginSpecifics[6] );

						plugin.m_PluginSpecifics[7] = GetStringFromNode( node, "FareReferer", plugin.m_PluginSpecifics[7] );
						if(( plugin.m_PluginSpecifics[7] != null ) && ( plugin.m_PluginSpecifics[7] != "" ))
							plugin.m_PluginSpecifics[7] = plugin.m_PluginSpecifics[7].Replace( "~Connector~", "&" );

						plugin.m_PluginSpecifics[8] = GetStringFromNode( node, "Tolerance", plugin.m_PluginSpecifics[8] );
						plugin.m_PluginSpecifics[9] = GetStringFromNode( node, "RequestMethod", plugin.m_PluginSpecifics[9] );
						plugin.m_PluginSpecifics[10] = GetStringFromNode( node, "Version", plugin.m_PluginSpecifics[10] );
						plugin.m_PluginSpecifics[11] = GetStringFromNode( node, "DecimalSeparator", plugin.m_PluginSpecifics[11] );
                        plugin.m_PluginSpecifics[12] = GetStringFromNode(node, "BookingService", plugin.m_PluginSpecifics[12]);                        
                        plugin.m_PluginSpecifics[12] = node.Attributes["BookingService"] == null ? null : GetStringFromNode(node, "BookingService", plugin.m_PluginSpecifics[12]);
                        plugin.m_PluginSpecifics[13] = GetStringFromNode(node, "ProxyAddress", plugin.m_PluginSpecifics[13]);
                        plugin.m_PluginSpecifics[14] = GetStringFromNode(node, "ProxyUser", plugin.m_PluginSpecifics[14]);
                        plugin.m_PluginSpecifics[15] = GetStringFromNode(node, "ProxyPassword", plugin.m_PluginSpecifics[15]);
                        #endregion

                        plugin.m_TermsURLs = ReadTermsUrls( node );
					}else
						plugin = null;
				}
			}
			catch(Exception ex)
			{
				if(szCarrier != "")
					Console.WriteLine("Server:WebFareEngine: Loading Plugin: " + szCarrier + ": " + ex.ToString());
				//Catch any exceptions but continue iterating for more plugins
				plugin = null;
			}

			return plugin;
		}


		/// <summary>
		/// Iterate through all the child nodes
		///	of the XMLNode that was passed in and create instances
		///	of the specified Types by reading the attribite values of the nodes
		///	we use a try/Catch here because some of the nodes
		///	might contain an invalid reference to a plugin type
		///	</summary>
		/// <param name="parent"></param>
		/// <param name="configContext"></param>
		/// <param name="section">The XML section we will iterate against</param>
		/// <returns></returns>
		public object Create(object parent, object configContext, System.Xml.XmlNode section)
		{
			// 
			ArrayList plugins = new ArrayList();

			string szCarrier="";
			PluginDefinition plugin=null;
			
            Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);            

			#region Reading the cache timeouts in minutes
			
            int nRoutingCacheTimeout = GetAppSettingsValue(config, "RoutingCacheTimeout", 1440);
            int nTermsCacheTimeout = GetAppSettingsValue(config, "TermsCacheTimeout", 1440);
            int nPaymentCacheTimeout = GetAppSettingsValue(config, "PaymentCacheTimeout", 60); 
            int nBoardingCacheTimeout = GetAppSettingsValue(config, "BoardingCacheTimeout", 1440); 

			// Old, obsolte settings
			string	szCacheServiceObjectURI	=	"WebFareCache";
			string	szCacheIP				=	"localhost";
			int		nCachePort				=	8888;
         
			#endregion

			#region Reading the Global settings            
                                    
            PluginDefinition.m_nMaxNumberOfTimeOuts = GetAppSettingsValue(config, "MaxNumberOfTimeOuts", 10);
            PluginDefinition.m_nTimeoutPercent = GetAppSettingsValue(config, "TimeoutPercent", 10);
            PluginDefinition.m_nTimedOutDelay = GetAppSettingsValue(config, "TimedOutDelay", 20);

            PluginDefinition.m_szLogFilePath = GetNLogValue(config, "logDir", Application.StartupPath);
            string trace = GetNLogValue(config, "WriteTrace", "Trace").ToLower();
            int writeTrace = 0;
            if (trace == "error")
                writeTrace = 1;
            if ( trace == "info" )
                writeTrace = 2;
            else if (trace == "trace")
                writeTrace = 3;
            else if (trace == "debug")
                writeTrace = 4;            
            PluginDefinition.m_nWriteTrace = writeTrace;
            PluginDefinition.m_szFullTraceCarriers = GetNLogValue(config, "IndividualDebugLevelForCarrier", "");
            			
			#endregion

            RegistryLocalMachine rk = new RegistryLocalMachine();            
			rk.OpenSubKeys( "HitchHiker\\WebFareServer 4.2\\Carrier" );

			foreach(XmlNode node in section.ChildNodes)
			{
				plugin = ReadNode( node );
				if(( plugin != null )&&( plugin.m_CarrierCode.Length > 0 ))
				{
					if( rk.ReadValue( plugin.m_CarrierCode, 1 ) > 0 )
					{
						plugin.m_nRoutingCacheTimeout=nRoutingCacheTimeout;
						plugin.m_nTermsCacheTimeout=nTermsCacheTimeout;
						plugin.m_nPaymentCacheTimeout=nPaymentCacheTimeout;
                        plugin.m_nBoardingCacheTimeout=nBoardingCacheTimeout;                        

						plugin.m_szCacheServiceObjectURI = szCacheServiceObjectURI;
						plugin.m_szCacheIP = szCacheIP;
						plugin.m_nCachePort = nCachePort;

						plugins.Add( plugin );
					}
					else
					{
						Console.WriteLine("Server:WebFareEngine: Loading Plugin: " + szCarrier + ": turned off.");
					}
				} 
			}

			for( int i=0; i < plugins.Count; i++ )
			{
				plugin = (PluginDefinition)plugins[i];

				if(( plugin != null )&&( plugin.m_CarrierCode.Length > 0 ))
				{
					rk.Reset();
					if( rk.OpenSubKeys( "HitchHiker\\WebFareServer 4.2\\Carrier\\" + plugin.m_CarrierCode, true ) == 0 )
					{
						string szPassword = rk.ReadValue( "Password", "" );
						if( szPassword != "" )
							plugin.m_szPassword = szPassword;
					}

				}
			}

			return plugins;
		}


        public static string GetAppSettingsValue(Configuration config, string key, string defaultValue)
        {            
            try
            {                
                return config.AppSettings.Settings[key].Value;            
            }
            catch { }
            return defaultValue;
        }

        public static int GetAppSettingsValue(Configuration config, string key, int defaultValue)
        {
            try
            {
                return int.Parse(config.AppSettings.Settings[key].Value);
            }
            catch { }
            return defaultValue;
        }

        public static string GetNLogValue(Configuration config, string key, string defaultValue)
        {
            try
            {
                string xml = config.Sections["nlog"].SectionInformation.GetRawXml();
                Regex r = new Regex(@"variable name=."+key+@".\s+value=.([^""]+)");
                string[] temp = r.Split(xml);
                if (temp.Length > 1)
                    return temp[1];
            }
            catch { }
            return defaultValue;
        }

		#endregion
	}
}

