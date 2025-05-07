using WebFareGeneral;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Text.RegularExpressions;



namespace WebFarePlugin
{

  public class CarrierConfigData
  {
    public string CarrierCode;
    public string[] scopes = null;
    public string Url;
    public string AgentID;
    public string Password;
    public string Name;
    public string UserName;
    public string UserPassword;
    public string CompanyID;
    public string CompanyName;
    public string PromoCode;
    public string POS;
    public string Domain;
    public string CertificationPath;
    public string APIKey;
    public string CertificationPW;
    public string CarrierVersion;
    public bool GroupAccount;
    public bool Test;
  }


  public static class PluginConfigData
  {
    static ConcurrentDictionary<string, CarrierConfigData> CarrierConfigDataList = new ConcurrentDictionary<string, CarrierConfigData>();

    public static void ParsePluginConfig(string CarrierCode, string CarrierUrl, string pluginConfigPath, string Version)
    {
      try
      {
        if (CarrierConfigDataList.Count == 0)
        {
          XmlDocument config = new XmlDocument();
          config.Load(pluginConfigPath + "\\" + Assembly.GetExecutingAssembly().GetName().Name + ".config");

          XmlNodeList carriers = config.GetElementsByTagName("Carrier");
          foreach (XmlNode carrier in carriers)
          {
            XmlNode agent = carrier.SelectSingleNode("Agent");
            CarrierConfigData carrierData = new CarrierConfigData()
            {
              CarrierCode = carrier.Attributes["Code"].InnerText,
              scopes = (carrier.Attributes["scopes"].InnerText ?? "").Split(';'),
			  AgentID = agent.Attributes["ID"].InnerText.Trim(),   // ClientID
              Password = agent.Attributes["Password"].InnerText,
              Name = agent.Attributes["Name"]?.InnerText ?? "",
              UserName = agent.Attributes["UserName"]?.InnerText ?? "",
              UserPassword = agent.Attributes["UserPassword"]?.InnerText ?? "",
              CompanyID = agent.Attributes["CompanyID"]?.InnerText ?? "",
              CompanyName = agent.Attributes["CompanyName"]?.InnerText ?? "",
              POS = agent.Attributes["POS"]?.InnerText ?? "",
              PromoCode = agent.Attributes["PromoCode"]?.InnerText ?? "",
							Domain = agent.Attributes["Domain"]?.InnerText ?? "",
							CertificationPath = agent.Attributes["CertificationPath"]?.InnerText ?? "",   // Certification path
							APIKey = agent.Attributes["APIKey"]?.InnerText ?? "",
							CertificationPW = agent.Attributes["CertificationPW"]?.InnerText ?? "",
							Test = (agent.Attributes["Test"]?.InnerText ?? "") == "1",
            };
            CarrierConfigDataList.TryAdd(carrierData.CarrierCode, carrierData);
          }
        }
        if (CarrierConfigDataList.ContainsKey(CarrierCode))
        {
          CarrierConfigDataList[CarrierCode].Url = CarrierUrl;
          CarrierConfigDataList[CarrierCode].CarrierVersion = !string.IsNullOrEmpty(Version) ? Version : CarrierCode;
        }
      }
      catch
      {
      }
    }


    public static CarrierConfigData GetCarrierConfigData(string CarrierCode, Agent agent)
    {
      try
      {
        if (CarrierConfigDataList.ContainsKey(CarrierCode))
        {
          CarrierConfigData ccd = CarrierConfigDataList[CarrierCode];
          CarrierConfigData c = new CarrierConfigData() { CarrierCode = CarrierCode, CarrierVersion = ccd.CarrierVersion, Url = ccd.Url, AgentID = ccd.AgentID.Trim(), Password = ccd.Password, UserName = ccd.UserName, UserPassword = ccd.UserPassword, 
            CompanyID = ccd.CompanyID, CompanyName = ccd.CompanyName, Name = ccd.Name, POS = ccd.POS, PromoCode = ccd.PromoCode, Domain = ccd.Domain,	CertificationPath = ccd.CertificationPath, CertificationPW = ccd.CertificationPW, GroupAccount = false, Test = ccd.Test, scopes = ccd.scopes };
          if (!string.IsNullOrEmpty(agent?.Agent_ID))
          {
            if (!string.IsNullOrWhiteSpace(c.AgentID) && c.AgentID == agent.Agent_ID.Trim())
              c.GroupAccount = true;

            c.AgentID = agent.Agent_ID.Trim();

						if (!string.IsNullOrEmpty(agent.Agent_PWD))
							c.Password = agent.Agent_PWD;

						if (!string.IsNullOrEmpty(agent.Agent_Name))
              c.Name = agent.Agent_Name;

						if (!string.IsNullOrEmpty(agent.Agent_FirstName))  // Domain
							c.Domain = agent.Agent_FirstName;

						if (!string.IsNullOrEmpty(agent.OfficeID))  // POS
              c.POS = agent.OfficeID;

						if (!string.IsNullOrEmpty(agent.Agent_CompanyID))
							c.CompanyID = agent.Agent_CompanyID;

						if (!string.IsNullOrEmpty(agent.Agent_CompanyName))
							c.CompanyName = agent.Agent_CompanyName;

						if (!string.IsNullOrEmpty(agent.API_User))   // Certification path
							c.CertificationPath = agent.API_User;

						if (!string.IsNullOrEmpty(agent.API_PWD))   // Certification password
							c.CertificationPW = agent.API_PWD;

						if (agent?.OptionalSettings?.FirstOrDefault(k => k.Key.ToUpper() == "APIKEY") != null)   // APIKey
							c.APIKey = agent?.OptionalSettings?.FirstOrDefault(k => k.Key.ToUpper() == "APIKEY")?.Value;

						if (agent.CorporateCodes?.ElementAtOrDefault(0) != null)
              c.PromoCode = string.Join(";", agent.CorporateCodes);
          }
          else
          {
            c.GroupAccount = true;

          }
          if (!string.IsNullOrEmpty(c.AgentID))
            return c;
        }
      }
      catch { }
      return null;
    }

    public static CarrierConfigData GetCarrierConfigData(string CarrierCode, Agent[] Agents, out Agent actAgent)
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
            return GetCarrierConfigData(CarrierCode, actAgent);
        }

        // using default agent
        CarrierConfigData ccd = CarrierConfigDataList[CarrierCode];
        CarrierConfigData c = new CarrierConfigData() { CarrierCode = CarrierCode, CarrierVersion = ccd.CarrierVersion, Url = ccd.Url, AgentID = ccd.AgentID, Password = ccd.Password, UserName = ccd.UserName, UserPassword = ccd.UserPassword, 
          CompanyID = ccd.CompanyID, CompanyName = ccd.CompanyName, Name = ccd.Name, POS = ccd.POS, PromoCode = ccd.PromoCode, Test = ccd.Test, Domain = ccd.Domain, CertificationPath = ccd.CertificationPath, APIKey = ccd.APIKey, CertificationPW = ccd.CertificationPW, GroupAccount = true, scopes = ccd.scopes };
        if (!string.IsNullOrEmpty(ccd.AgentID))
        {
          actAgent = new Agent() { CarrierCode = CarrierCode, Agent_ID = ccd.AgentID, Agent_PWD = ccd.Password, API_User = ccd.CertificationPath, API_PWD = ccd.CertificationPW, Agent_CompanyID = ccd.CompanyID, Agent_CompanyName = ccd.CompanyName, Agent_Name = ccd.Name, Agent_FirstName = ccd.Domain, OfficeID = ccd.POS, CorporateCodes = string.IsNullOrEmpty(ccd.PromoCode) ? null : new[] { ccd.PromoCode }, OptionalSettings = string.IsNullOrWhiteSpace(ccd.APIKey) ? null : new KeyValuePair[] { new KeyValuePair() { Key = "APIKEY", Value = ccd.APIKey } } };
          return c;
        }
      }
      catch { }
      return null;
    }

  }

}