using System;
using System.ComponentModel;
using System.ServiceProcess;
using System.Configuration.Install;
using System.Management;



namespace WebFareServer
{
    [RunInstallerAttribute(true)]
    public class CustomInstaller : Installer
    {
        private ServiceInstaller m_serviceInstaller;
        private ServiceProcessInstaller m_processInstaller;
        private string m_sServiceName = installHelper.BuildServiceName();

        public CustomInstaller()
        {
            m_processInstaller = new ServiceProcessInstaller();
            m_serviceInstaller = new ServiceInstaller();

            // Service will run under system account
            m_processInstaller.Account = ServiceAccount.LocalSystem;

            // Service will have Start Type of Automatic
            m_serviceInstaller.StartType = ServiceStartMode.Automatic;


            //serviceInstaller.Description = "";
            m_serviceInstaller.DisplayName = m_sServiceName;
            m_serviceInstaller.ServiceName = m_sServiceName;

            //serviceInstaller.AfterInstall += new InstallEventHandler(StartService);            
            m_serviceInstaller.Committed += new InstallEventHandler(UpdateServiceConfig);
            m_serviceInstaller.Committed += new InstallEventHandler(StartService);

            Installers.Add(m_serviceInstaller);
            Installers.Add(m_processInstaller);
        }

        private void UpdateServiceConfig(object sender, InstallEventArgs e)
        {
            // Enable interactive mode (Interact With Desktop)
            int ret;
            ManagementBaseObject inParams = null;
            ManagementObject srvc = new ManagementObject("Win32_Service=\"" + m_sServiceName + "\"");
            inParams = srvc.GetMethodParameters("Change");
            inParams["DesktopInteract"] = true;
            ManagementBaseObject outParams = srvc.InvokeMethod("Change", inParams, null);

            if ((ret = Convert.ToInt32(outParams.Properties["ReturnValue"].Value)) != 0)
                Console.WriteLine("Failed to set option: {0}", ret);
            else
                Console.WriteLine("Option set");

            //StartService(sender, e);
        }


        private void StartService(object sender, InstallEventArgs e)
        {
            try
            {
                ServiceController controller = new ServiceController(m_sServiceName);
                controller.Start();
                controller.Close();
            }
            catch (Exception E)
            {
                Console.WriteLine(E.ToString());
                Console.ReadLine();
            }
        }
    }


    public static class SelfInstaller
    {
        private static readonly string _exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
        public static bool InstallMe()
        {
            try
            {
                ManagedInstallerClass.InstallHelper(new string[] { _exePath });
            }
            catch
            {
                return false;
            }
            return true;
        }

        public static bool UninstallMe()
        {
            try
            {
                ManagedInstallerClass.InstallHelper(new string[] { "/u", _exePath });
            }
            catch
            {
                return false;
            }
            return true;
        }
    }

    public static class WinServiceController
    {        
        static System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();
        static Version ServiceVersion = assembly.GetName().Version;
            
        static string sFrindlyName = System.IO.Path.GetFileName(assembly.GetName().CodeBase);
        private static readonly string _ServiceName = installHelper.BuildServiceName();

        public static string StartService()
        {
            try
            {
                ServiceController controller = new ServiceController(_ServiceName);
                controller.WaitForStatus(ServiceControllerStatus.Stopped, new TimeSpan(0,1,0) );
                
                controller.Start();
                controller.Close();
            }
            catch (Exception E)
            {
                Console.WriteLine(E.ToString());
                Console.ReadLine();
            }
            return "Started successfull";
        }

        public static string StopService()
        {
            try
            {
                ServiceController controller = new ServiceController(_ServiceName);                
                controller.Stop();
                controller.Close();
            }
            catch (Exception E)
            {
                Console.WriteLine(E.ToString());
                Console.ReadLine();
            }
            return "Stoped successfull";
        }

        public static string RestartService()
        {
            try
            {             
                StopService();
                StartService();               
            }
            catch (Exception E)
            {
                Console.WriteLine(E.ToString());
                Console.ReadLine();
            }

            return "Restarted successfull";
        }

        public static string GetServiceInfo()
        {
            ServiceControllerStatus serviceStatus = ServiceControllerStatus.Stopped;
            try
            {
                ServiceController controller = new ServiceController(_ServiceName);
                serviceStatus = controller.Status;
                controller.Close();                
            }
            catch (Exception E)
            {
                Console.WriteLine(E.ToString());
                Console.ReadLine();
            }
            return serviceStatus.ToString();
        }
    }

    public static class installHelper
    {
        public static string BuildServiceName()
        {
            System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();
            Version ServiceVersion = assembly.GetName().Version;

            string sFrindlyName = System.IO.Path.GetFileName(assembly.GetName().CodeBase);
            string sServiceName = string.Format("{0}_V{1}.{2}",
                sFrindlyName.Substring(0, sFrindlyName.LastIndexOf('.')),
                ServiceVersion.Major, ServiceVersion.Minor);

            sServiceName = "WebFareEngine_4.2";
            return sServiceName;
        }
    }

    public static class ProgramStarter
    {
        public delegate void ProgramConsoleMode();
        static ProgramConsoleMode m_ConsoleMode;
        public static ProgramConsoleMode ConsoleMode { get { return m_ConsoleMode; } set { m_ConsoleMode = value; } }

        private static void ConsoleHelp()
        {
            Console.WriteLine("[-option]");
            Console.WriteLine("");
            Console.WriteLine("-i or -install: installs the service");
            Console.WriteLine("-u or -uninstall: uninstalls the service");
            Console.WriteLine("-h or -help: shows this screen");
            Console.WriteLine("-c or -console: runs service in console mode");
            Console.WriteLine("-s or -status: get the status about the service");
            Console.WriteLine("-t or -start: start the service");
            Console.WriteLine("-p or -stop: stop the service");
            Console.WriteLine("-r or -restart: restart the service");
            Console.WriteLine("press any key to continue.");
            Console.ReadLine();
        }
       

        public static void Start(string[] args, ServiceBase[] ServicesToRun)
        {
            

            string sResult = "";
            if (args != null && args.Length == 1 && args[0].Length > 1
               && (args[0][0] == '-' || args[0][0] == '/'))
            {
                switch (args[0].Substring(1).ToLower())
                {
                    default:
                        break;
                    case "install":
                    case "i":
                        SelfInstaller.InstallMe();
                        break;
                    case "uninstall":
                    case "u":
                        SelfInstaller.UninstallMe();
                        break;
                    case "help":
                    case "h":
                        ConsoleHelp();
                        break;
                    case "c":
                    case "console":
                        m_ConsoleMode();
                        break;
                    case "s":
                    case "status":
                        sResult = WinServiceController.GetServiceInfo();
                        break;
                    case "t":
                    case "start":
                        sResult = WinServiceController.StartService();
                        break;
                    case "p":
                    case "stop":
                        sResult = WinServiceController.StopService();
                        break;
                    case "r":
                    case "restart":
                        sResult = WinServiceController.RestartService();
                        break;
                }
            }
            else
            {                
                ServiceBase.Run(ServicesToRun);
            }

            Console.WriteLine(sResult);
            Console.ReadLine();

        }
    }
}
