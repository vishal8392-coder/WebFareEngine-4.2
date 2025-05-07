using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.ServiceProcess;
using System.Configuration;
using LogFileWriter;
using System.Reflection;
using System.ServiceModel;
using System.ServiceModel.Configuration;
using System.IO;
using System.Threading;
using System.Linq;



namespace WebFareServer
{
	[RunInstallerAttribute(true)]       

	public class LowCostService : ServiceBase
	{
		                
        ServiceHost[] m_hosts = null;
        private static string m_szLogFilePath = "";               

		public LowCostService()
		{
            CanPauseAndContinue = true;
            CanShutdown = true;
		}

		static void Main(string[] args)
		{

            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[] { new LowCostService() };            
            

#if DEBUG
            ProgramStarter.ProgramConsoleMode programConsole = new ProgramStarter.ProgramConsoleMode(ConsoleMode);
            ProgramStarter.ConsoleMode = programConsole;
            ProgramStarter.Start(args, ServicesToRun);
#else

            System.ServiceProcess.ServiceBase.Run(ServicesToRun);
#endif
		}

        private static void ConsoleMode()
        {            
            ServiceHost[] hosts = null;

            if (InitService(ref hosts))
            {
                for (int i = 0; i < hosts.Length; i++)
                    hosts[i].Open();

                WebFareEngine.m_PluginDefs = (ArrayList)ConfigurationManager.GetSection("plugins");              

                Console.WriteLine("WebFareServer 4.2 (Debug) is running!");
                Console.WriteLine("WebFareServer 4.2:  " + WebFareEngine.m_PluginDefs.Count.ToString() + " Carrier(s) loaded");

                foreach (PluginDefinition plugin in WebFareEngine.m_PluginDefs)
                {
                    string szTemp = plugin.m_CarrierCode;
                    szTemp += ": " + plugin.m_PluginType.Assembly.GetName().Name;
                    szTemp += " version: " + plugin.m_PluginType.Assembly.GetName().Version.ToString();
                    szTemp += " loaded";
                    Console.WriteLine(szTemp);
                }

                Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " Server 4.2: Press any key to close");
                Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " **********************************************");

                Console.ReadLine();

                for (int i = 0; i < hosts.Length; i++)
                {
                    if (hosts[i] != null)
                        hosts[i].Close();
                    hosts[i] = null;
                }
            }
        }		


		/// <summary>
		/// Set things in motion so your service can do its work.
		/// </summary>
		protected override void OnStart(string[] args)
		{
                                    
            try
            {
                if (m_hosts != null)
                {
                    for (int i = 0; i < m_hosts.Length; i++)
                    {
                        if (m_hosts[i] != null)
                            m_hosts[i].Close();
                        m_hosts[i] = null;
                    }
                }

                if (InitService(ref m_hosts))                
                {                    
                    for (int i = 0; i < m_hosts.Length; i++)                    
                        m_hosts[i].Open();                    

                    LogWriter.AddToLog(m_szLogFilePath, "WFE Server 4.2 is running");

                    WebFareEngine.m_PluginDefs = (ArrayList)ConfigurationManager.GetSection("plugins");

                    if (m_szLogFilePath != "")
                    {
                        //Get FileVersion
                        Module[] moduleArray = Assembly.GetExecutingAssembly().GetModules(false);
                        string szVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(moduleArray[0].FullyQualifiedName).FileVersion;

                        LogWriter.AddToLog(m_szLogFilePath, "WFE Server version " + szVersion + " started.");
                        LogWriter.AddToLog(m_szLogFilePath, WebFareEngine.m_PluginDefs.Count.ToString() + " Carrier(s) loaded");

                        foreach (PluginDefinition plugin in WebFareEngine.m_PluginDefs)
                        {
                            string szTemp = plugin.m_CarrierCode;
                            szTemp += ": " + plugin.m_PluginType.Assembly.GetName().Name;
                            szTemp += " version: " + plugin.m_PluginType.Assembly.GetName().Version.ToString();
                            szTemp += " loaded";
                            LogWriter.AddToLog(m_szLogFilePath, szTemp);
                        }
                    }
                }
            }
            catch(Exception ex)
            {
                LogWriter.AddToLog(m_szLogFilePath, ex.ToString());
            }
		}
 
		/// <summary>
		/// Stop this service.
		/// </summary>
		protected override void OnStop()
		{
            if (m_hosts != null)
            {
                for (int i = 0; i < m_hosts.Length; i++)
                {
                    if (m_hosts[i] != null)
                        m_hosts[i].Close();
                    m_hosts[i] = null;
                }
            }
            LogWriter.AddToLog(m_szLogFilePath, "WFE Server 4.2 stopped");                        
		}

        
        private static bool InitService(ref ServiceHost[] hosts)
        {
            bool bRet = false;            

            try
            {                                
                int ret = CheckConfig();
                if (ret == -1)
                    return false;                
                
                LogWriter.WriteTrace = 2;
                m_szLogFilePath = "WebFareServer|Info|<>";

                List<ServiceHost> hs = new List<ServiceHost>();
                var servicesSection = ConfigurationManager.GetSection("system.serviceModel/services") as ServicesSection;
                foreach (ServiceElement service in servicesSection.Services)
                {
                    Type t = service.Name.Contains("CompressedWebFareWCF") ? typeof(CompressedWebFareWCF) : typeof(WebFareWCF);
                    var endpointCollection = service.Endpoints;
                    hs.Add(new ServiceHost(t, (from ServiceEndpointElement item in endpointCollection select item.Address).ToArray()));
                }
                if (hs.Count > 0)
                {
                    hosts = hs.ToArray();
                    bRet = true;
                }
            }
            catch(Exception e)
            {
                bRet = false;
                LogWriter.AddToLog(m_szLogFilePath, e.ToString());     
            }
            return bRet;
        }


        private static int CheckConfig()
        {
            try
            {                

                string configFile = Assembly.GetExecutingAssembly().Location + ".config";
                if (File.Exists(configFile))
                    return 0;
                // create config from old config if possible
                string oldConfigFile = configFile.Replace("WebFareServer42.exe", "WebFareServer40.exe");
                string oldVersion = "";
                if (File.Exists(oldConfigFile))
                    oldVersion = "4.0";
                else
                {
                    oldConfigFile = configFile.Replace("WebFareServer42.exe", "WebFareServer30.exe");
                    if (File.Exists(oldConfigFile))
                        oldVersion = "3.0";
                    else
                        return -1;
                }
                // update the server config at the first run time
                StreamReader s = new StreamReader(oldConfigFile);
                string szConfig = s.ReadToEnd();
                s.Close();                                
                szConfig = szConfig.Replace("WebFareServer " + oldVersion, "WebFareServer 4.2");
                szConfig = szConfig.Replace("WebFareEngine_" + oldVersion, "WebFareEngine_4.2");
                oldVersion = oldVersion.Replace(".", "");                
                szConfig = szConfig.Replace(",WebFareServer" + oldVersion, ",WebFareServer42");
                szConfig = szConfig.Replace(", WebFareServer" + oldVersion, ",WebFareServer42");
                szConfig = szConfig.Replace("7770", "7780");
                szConfig = szConfig.Replace("7771", "7781");
                szConfig = szConfig.Replace("7772", "7782");
                szConfig = szConfig.Replace("7773", "7783");

                StreamWriter w = new StreamWriter(configFile);
                w.Write(szConfig);
                w.Flush();
                w.Close();
                Thread.Sleep(1000);                
                return 1;
            }
            catch
            {
            }            
            return -1;
            
        }
	}
    
}
