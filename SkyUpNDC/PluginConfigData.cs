using WebFareGeneral;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Xml;



namespace WebFarePlugin
{

    public class CarrierConfigData
    {
        public string CarrierCode;
        public string Url;
        public string Agent_ID;
        public string Agent_Name;
        public string Agent_FirstName;
        public string Agent_CompanyName;
        public string API_User;
        public string OfficeID;

        //Origin-Destination service url (Availabiity comes from another url)
        public string ODUrl;

        //Origin-Destination ftp data
        public string ODHost;           //="iflycloud-fra-sftp.ibsplc.aero"
        public string ODUser;           //="FCPRDREAD"
        public string ODPassword;       //="6fM{r7B9"
        public string ODFile;           //="EDF-FULL.zip"

        //TransactionCache
        public string CacheServiceUrl = "";

        public string Test = "";
    }

    /*
    <Carrier Code = "XC" >
        < Agent Agent_ID="Guest EN" Agent_Name="Guest Website" Agent_FirstName="Demo" API_User="XQ-Guest EN" OfficeID="DE|FRA" />
    </Carrier>
    */

    public static class PluginConfigData
    {
        static ConcurrentDictionary<string, CarrierConfigData> CarrierConfigDataList = null;

        public static void ParsePluginConfig(string CarrierCode, string CarrierUrl, string pluginConfigPath, string Version)
        {
            try
            {
                if (CarrierConfigDataList == null || CarrierConfigDataList.Count == 0)
                {
                    XmlDocument config = new XmlDocument();
                    string fileName = pluginConfigPath + "\\" + Assembly.GetExecutingAssembly().GetName().Name + ".config";
                    config.Load(fileName);

                    CarrierConfigDataList = new ConcurrentDictionary<string, CarrierConfigData>();
                    XmlNodeList carriers = config.GetElementsByTagName("Carrier");
                    foreach (XmlNode carrier in carriers)
                    {
                        XmlNode agent = carrier.SelectSingleNode("Agent");
                        CarrierConfigData carrierData = new CarrierConfigData()
                        {
                            CarrierCode = carrier.Attributes["Code"].InnerText,
                            Agent_ID = agent.Attributes["Agent_ID"].InnerText,
                            Agent_Name = agent.Attributes["Agent_Name"].InnerText,
                            Agent_FirstName = agent.Attributes["Agent_FirstName"].InnerText,
                            Agent_CompanyName = agent.Attributes["Agent_CompanyName"]?.InnerText,
                            API_User = agent.Attributes["API_User"]?.InnerText ?? "",
                            OfficeID = agent.Attributes["OfficeID"]?.InnerText ?? "",

                            //OD for Freebird only
                            ODUrl = agent.Attributes["ODUrl"]?.InnerText ?? "",
                            ODHost = agent.Attributes["ODHost"]?.InnerText ?? "",
                            ODUser = agent.Attributes["ODUser"]?.InnerText ?? "",
                            ODPassword = agent.Attributes["ODPassword"]?.InnerText ?? "",
                            ODFile = agent.Attributes["ODFile"]?.InnerText ?? "",
                            CacheServiceUrl = agent.Attributes["CacheService"]?.InnerText ?? "",
                            Test = agent.Attributes["Test"]?.InnerText,
                        };
                        CarrierConfigDataList.TryAdd(carrierData.CarrierCode, carrierData);
                    }
                }
                if (CarrierConfigDataList != null && CarrierConfigDataList.ContainsKey(CarrierCode))
                {
                    CarrierConfigDataList[CarrierCode].Url = CarrierUrl;
                }
            }
            catch
            {
            }
        }


        public static CarrierConfigData GetCarrierConfigData(string CarrierCode, string url, Agent agent)
        {
            CarrierConfigData ccd;
            try
            {
                if (CarrierConfigDataList == null || !CarrierConfigDataList.ContainsKey(CarrierCode))
                {
                    ccd = new CarrierConfigData()
                    {
                        CarrierCode = CarrierCode,
                        Url = url,
                        Agent_ID = agent.Agent_ID,
                        Agent_Name = agent.Agent_Name,
                        Agent_FirstName = agent.Agent_FirstName,
                        Agent_CompanyName = agent.Agent_CompanyName,
                        API_User = agent.API_User,
                        OfficeID = agent.OfficeID,
                    };
                    return ccd;
                }
                else
                {
                    ccd = CarrierConfigDataList[CarrierCode];
                    if (agent == null)
                        return ccd;

                    CarrierConfigData c = new CarrierConfigData()
                    {
                        CarrierCode = CarrierCode,
                        Url = ccd.Url,
                        Agent_ID = ccd.Agent_ID,
                        Agent_Name = ccd.Agent_Name,
                        Agent_FirstName = ccd.Agent_FirstName,
                        Agent_CompanyName = ccd.Agent_CompanyName,
                        API_User = ccd.API_User,
                        OfficeID = ccd.OfficeID,
                        ODUrl = ccd.ODUrl,
                        ODHost = ccd.ODHost,
                        ODUser = ccd.ODUser,
                        ODPassword = ccd.ODPassword,
                        ODFile = ccd.ODFile,
                        CacheServiceUrl = ccd.CacheServiceUrl,
                        Test = ccd.Test,
                    };

                    if (!string.IsNullOrEmpty(agent?.Agent_ID))
                    {
                        c.Agent_ID = agent.Agent_ID;
                        //if (!string.IsNullOrEmpty(agent.Agent_Name))
                        c.Agent_Name = agent.Agent_Name;
                        if (!string.IsNullOrEmpty(agent.API_User))
                            c.API_User = agent.API_User;

                        if (!string.IsNullOrEmpty(agent.Agent_Name))
                            c.Agent_Name = agent.Agent_Name;

                        if (!string.IsNullOrEmpty(agent.Agent_FirstName))
                            c.Agent_FirstName = agent.Agent_FirstName;

                        if (!string.IsNullOrEmpty(agent.Agent_CompanyName))
                            c.Agent_CompanyName = agent.Agent_CompanyName;

                        if (!string.IsNullOrEmpty(agent.API_User))
                            c.API_User = agent.API_User;

                        if (!string.IsNullOrEmpty(agent.OfficeID))
                            c.OfficeID = agent.OfficeID;

                        if (!string.IsNullOrEmpty(agent.Extensions))
                            c.ODUrl = agent.Extensions;
                    }
                    if (!string.IsNullOrEmpty(c.Agent_ID))
                        return c;
                }
            }
            catch { }
            return null;
        }

        public static CarrierConfigData GetCarrierConfigData(string CarrierCode, string url, Agent[] Agents, out Agent actAgent)
        {
            actAgent = null;

            try
            {
                if (Agents != null && Agents.Length > 0)
                {
                    actAgent = Agents.FirstOrDefault(x => !string.IsNullOrEmpty(x?.Agent_ID) && x.CarrierCode == CarrierCode);
                    if (actAgent == null)
                        actAgent = Agents.FirstOrDefault(x => !string.IsNullOrEmpty(x?.Agent_ID) && string.IsNullOrEmpty(x.CarrierCode));
                    if (actAgent != null)
                    {
                        CarrierConfigData ccd = GetCarrierConfigData(CarrierCode, url, actAgent);
                        actAgent = new Agent()
                        {
                            CarrierCode = CarrierCode,
                            Agent_ID = ccd.Agent_ID,
                            Agent_Name = ccd.Agent_Name,
                            Agent_FirstName = ccd.Agent_FirstName,
                            Agent_CompanyName = ccd.Agent_CompanyName,
                            API_User = ccd.API_User,
                            OfficeID = ccd.OfficeID,
                        };
                        return ccd;
                    }
                }
                // using default agent
                return DefaultAgent(CarrierCode, out actAgent);
            }
            catch { }
            return null;
        }

        public static CarrierConfigData DefaultAgent(string CarrierCode, out Agent actAgent)
        {
            // using default agent
            actAgent = null;

            if (CarrierConfigDataList.ContainsKey(CarrierCode))
            {
                CarrierConfigData ccd = CarrierConfigDataList[CarrierCode];
                CarrierConfigData c = new CarrierConfigData()
                {
                    CarrierCode = CarrierCode,
                    Url = ccd.Url,
                    Agent_ID = ccd.Agent_ID,
                    Agent_Name = ccd.Agent_Name,
                    Agent_FirstName = ccd.Agent_FirstName,
                    Agent_CompanyName = ccd.Agent_CompanyName,
                    API_User = ccd.API_User,
                    OfficeID = ccd.OfficeID,
                    ODUrl = ccd.ODUrl,
                    ODHost = ccd.ODHost,
                    ODUser = ccd.ODUser,
                    ODPassword = ccd.ODPassword,
                    ODFile = ccd.ODFile,
                    CacheServiceUrl = ccd.CacheServiceUrl,
                    Test = ccd.Test,
                };

                
                if (!string.IsNullOrEmpty(ccd.Agent_ID))
                {
                    actAgent = new Agent()
                    {
                        CarrierCode = CarrierCode,
                        Agent_ID = ccd.Agent_ID,
                        Agent_Name = ccd.Agent_Name,
                        Agent_FirstName = ccd.Agent_FirstName,
                        Agent_CompanyName = ccd.Agent_CompanyName,
                        API_User = ccd.API_User,
                        OfficeID = ccd.OfficeID
                    };
                    return c;
                }
            }
            return null;
        }

    }


}