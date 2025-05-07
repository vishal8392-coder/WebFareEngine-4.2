using System;
using LogFileWriter;
using System.Net;
using System.Xml.Serialization;
using System.Text;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.ServiceModel;
using static System.Net.Mime.MediaTypeNames;
using System.Web.UI.WebControls;
using System.Threading;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Globalization;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Runtime.Remoting.Messaging;
using System.Net.Http;

namespace WebFarePlugin.AirArabiaONEAPI
{
	public class APIConnection
  {
    static SessionPool SessionPool = new SessionPool();
    static int reqCounter = 0;

    public static void AddSession(string CarrierCode, SessionData SessionData)
    {
      if (SessionData != null)
      {
        SessionPool.AddSession(CarrierCode, SessionData);
      }
    }
        public static string ConvertToFormUrlEncoded(object obj)
        {
            if (obj == null) return "";

            var properties = obj.GetType().GetProperties()
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)  // ✅ Ignore indexers
                .Select(p =>
                {
                    var value = p.GetValue(obj);
                    return value != null ? $"{Uri.EscapeDataString(p.Name)}={Uri.EscapeDataString(value.ToString())}" : null;
                })
                .Where(p => p != null);  // ✅ Remove null values

            return string.Join("&", properties);
        }


        //public static object APICall(
        //  CarrierConfigData configData, string transactionID, string method, object Request,
        //  int nTimeout, ref SessionData sessionData, int actionState = 0, string logfile = "",
        //  string mask = "", string extraPar = "")
        //{
        //    try
        //    {
        //        var InBooking = actionState == 1;

        //        // ✅ Ensure sessionData is available before making API calls
        //        if ("AO".Contains(configData.CarrierVersion) && sessionData == null && method != "Login")
        //        {
        //            sessionData = actionState != 1 ? SessionPool.GetSession(configData.CarrierCode, configData.AgentID) : null;
        //            if (sessionData == null)
        //            {
        //                Console.WriteLine("🔑 SessionData is NULL, performing login...");
        //                var loginResponse = APICall(configData, transactionID, "Login", "", nTimeout, ref sessionData, 0, logfile);

        //                if (sessionData == null || string.IsNullOrEmpty(sessionData.SessionID))
        //                {
        //                    Console.WriteLine("❌ Login failed! Cannot proceed.");
        //                    return null;
        //                }
        //                Console.WriteLine("✅ Login successful! SessionData updated.");
        //            }
        //        }

        //        if ("AO".Contains(configData.CarrierVersion))
        //        {
        //            string xml= "";
        //            string url = configData.Url;
        //            var httpMethod = WebRequester1.Send.POST;
        //            string content = "application/json";
        //            string accept = "*/*";

        //            switch (method)
        //            {
        //                case "Login":
        //                    xml = $"{{\"login\":\"{configData.AgentID}\",\"password\":\"{configData.Password}\"}}";
        //                    url = "https://aero-suite-stage4-airarabia.isaaviation.net/api/auth/authenticate";
        //                    break;

        //                case "Flight":
        //                    if (Request == null)
        //                    {
        //                        Console.WriteLine("🚨 Error: Flight request is null.");
        //                        return null;
        //                    }

        //                    // ✅ Use JSON Serialization for Request
        //                    xml = JsonConvert.SerializeObject(Request, Formatting.Indented);

        //                    //xml = $"{{\r\n\r\n\"searchOnds\": [\r\n\r\n{{\r\n\r\n\"origin\": {{\r\n\r\n\"code\": \"SHJ\",\r\n\r\n\"locationType\": \"AIRPORT\"\r\n\r\n}},\r\n\r\n\"destination\": {{\r\n\r\n\"code\": \"COK\",\r\n\r\n\"locationType\": \"AIRPORT\"\r\n\r\n}},\r\n\r\n\"searchStartDate\": \"2025-04-18\",\r\n\r\n\"searchEndDate\": \"2025-04-18\",\r\n\r\n\"preferredDate\": \"2025-04-18\",\r\n\r\n\"bookingType\": \"NORMAL\",\r\n\r\n\"cabinClass\": \"Y\",\r\n\r\n\"ondRef\": \"SHJ/COK\",\r\n\r\n\"interlineQuoteDetails\": null\r\n\r\n}}\r\n\r\n],\r\n\r\n\"paxCounts\": [\r\n\r\n{{\r\n\r\n\"count\": 1,\r\n\r\n\"paxType\": \"ADT\"\r\n\r\n}},\r\n\r\n{{\r\n\r\n\"count\": 0,\r\n\r\n\"paxType\": \"CHD\"\r\n\r\n}},\r\n\r\n{{\r\n\r\n\"count\": 0,\r\n\r\n\"paxType\": \"INF\"\r\n\r\n}}\r\n\r\n],\r\n\r\n\"isReturn\": false,\r\n\r\n\"currencyCode\": \"AED\",\r\n\r\n\"cabinClass\": \"Y\",\r\n\r\n\"metaData\": {{\r\n\r\n\"agentCode\": \"AABCMN8317\",\r\n\r\n\"country\": \"AE\",\r\n\r\n\"station\": \"SHJ\",\r\n\r\n\"salesChannel\": \"OTA\",\r\n\r\n\"otherMetaData\": [\r\n\r\n{{\r\n\r\n\"metaDataKey\": \"SKIP_OND_MERGE\",\r\n\r\n\"metaDataValue\": \"false\"\r\n\r\n}}\r\n\r\n]\r\n\r\n}}\r\n\r\n}}";


        //                    url = "https://aero-search-api-service-stage4-airarabia.isaaviation.net/aerosearch.FlightService/findOndWiseFlightCombinations";
        //                    break;
        //            }

        //            Console.WriteLine($"🔍 Request URL: {url}");
        //            Console.WriteLine($"🔍 Request Body:\n{xml}");

        //            // ✅ Ensure sessionData is valid before setting headers
        //            if (method != "Login" && (sessionData == null || string.IsNullOrEmpty(sessionData.SessionID)))
        //            {
        //                Console.WriteLine("❌ Error: sessionData is NULL after login. Cannot proceed.");
        //                return null;
        //            }

        //            // ✅ Use WebRequester1 to Send Requests
        //            WebRequester1 r = new WebRequester1(configData.CarrierCode, transactionID, InBooking);
        //            r.ContentType = content;
        //            r.Accept = accept;
        //            r.AddToSpecialHeaders("Connection", new[] { "Keep-Alive" });

        //            // ✅ Set Authorization Header Correctly
        //            if (method != "Login")
        //            {
        //                r.AddToSpecialHeaders("Authorization", "Bearer " + sessionData.SessionID);
        //            }

        //            if (method == "Flight")
        //            {
        //                r.AddToSpecialHeaders("X-AERO-USERID", configData.AgentID);
        //                r.AddToSpecialHeaders("X-AERO-AGENT-CODE", configData.AgentCode);
        //                r.AddToSpecialHeaders("X-AERO-SALES-CHANNEL", "OTA");
        //                r.AddToSpecialHeaders("X-AERO-JOURNEY-TYPE", "ONEWAY");
        //            }

        //            if (!string.IsNullOrEmpty(mask))
        //                r.StringsToMaskInLogs = mask.Split('|');

        //            CookieCollection Cookies = null;
        //            string response = r.SEND(url, nTimeout, httpMethod, ref Cookies, xml, logfile);

        //            if (!string.IsNullOrWhiteSpace(response))
        //            {
        //                Console.WriteLine($"🔍 API Response:\n{response}");

        //                // ✅ If Login API, extract session token
        //                if (method == "Login")
        //                {
        //                    string token = AuxAirArabiaONEAPI.GetValueRegex(response, @"""accessToken"":""(.*?)""", 1);
        //                    if (!string.IsNullOrEmpty(token))
        //                    {
        //                        sessionData = new SessionData(configData, token);
        //                        Console.WriteLine($"✅ SessionData updated: {sessionData.SessionID}");
        //                    }
        //                    else
        //                    {
        //                        Console.WriteLine("❌ Login response did not contain a valid token.");
        //                    }
        //                }

        //                return response;
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        LogWriter.AddToLog(configData.CarrierCode + "|Error|" + transactionID, ex.ToString());
        //    }
        //    finally
        //    {
        //        if (configData.CarrierVersion == "AO" && actionState == 0 && sessionData != null && method != "Login")
        //        {
        //            SessionPool.AddSession(configData.CarrierCode, sessionData);
        //        }
        //    }

        //    return null;
        //}

        public static object APICall(
         CarrierConfigData configData, string transactionID, string method, object Request,
         int nTimeout, ref SessionData sessionData, int actionState = 0, string logfile = "",
         string mask = "", string extraPar = "")
        {
            try
            {
                var InBooking = actionState == 1;

                // ✅ Ensure sessionData is available before making API calls
                if ("AO".Contains(configData.CarrierVersion) && sessionData == null && method != "Login")
                {
                    Console.WriteLine("🔑 SessionData is NULL, performing login...");
                    var loginResponse = APICall(configData, transactionID, "Login", "", nTimeout, ref sessionData, 0, logfile);

                    // ✅ Extract and store session token from loginResponse
                    if (!string.IsNullOrEmpty(loginResponse?.ToString()))
                    {
                        string token = AuxAirArabiaONEAPI.GetValueRegex(loginResponse.ToString(), @"""accessToken"":""(.*?)""", 1);
                        if (!string.IsNullOrEmpty(token))
                        {
                            sessionData = new SessionData(configData, token);  // ✅ Store sessionData correctly
                            Console.WriteLine($"✅ SessionData updated successfully: {sessionData.SessionID}");
                        }
                        else
                        {
                            Console.WriteLine("❌ Error: Login response did not contain a valid token.");
                            return null;
                        }
                    }
                }

                if ("AO".Contains(configData.CarrierVersion))
                {
                    string xml = "";
                    string url = configData.Url;
                    var httpMethod = WebRequester1.Send.POST;
                    string content = "application/json";
                    string accept = "*/*";

                    switch (method)
                    {
                        case "Login":
                            xml = $"{{\"login\":\"{configData.AgentID}\",\"password\":\"{configData.Password}\"}}";
                            url = "https://aero-suite-stage4-airarabia.isaaviation.net/api/auth/authenticate";
                            break;

                        case "Flight":
                            if (Request == null)
                            {
                                Console.WriteLine("🚨 Error: Flight request is null.");
                                return null;
                            }

                            // ✅ Use JSON Serialization for Request
                            xml = JsonConvert.SerializeObject(Request, Formatting.Indented)
                                .Replace("{", "{\r\n")
                                .Replace("}", "\r\n}")
                                .Replace("[", "[\r\n")
                                .Replace("]", "\r\n]");

                            url = "https://aero-search-api-service-stage4-airarabia.isaaviation.net/aerosearch.FlightService/findOndWiseFlightCombinations";
                            break;
                    }

                    Console.WriteLine($"🔍 Request URL: {url}");
                    Console.WriteLine($"🔍 Request Body:\n{xml}");

                    // ✅ Ensure sessionData is valid before setting headers
                    if (method != "Login" && (sessionData == null || string.IsNullOrEmpty(sessionData.SessionID)))
                    {
                        Console.WriteLine("🚨 Error: sessionData is NULL even after login. Cannot set Authorization header.");
                        return null;
                    }

                    // ✅ Use WebRequester1 to Send Requests
                    WebRequester1 r = new WebRequester1(configData.CarrierCode, transactionID, InBooking);
                    r.ContentType = content;
                    r.Accept = accept;
                    r.AddToSpecialHeaders("Connection", new[] { "Keep-Alive" });

                    // ✅ Set Authorization Header Correctly
                    if (method != "Login" && sessionData != null && !string.IsNullOrEmpty(sessionData.SessionID))
                    {
                        Console.WriteLine($"🔑 Setting Authorization: Bearer {sessionData.SessionID}");
                        r.AddToSpecialHeaders("Authorization", "Bearer " + sessionData.SessionID);
                    }

                    if (method == "Flight")
                    {
                        r.AddToSpecialHeaders("X-AERO-USERID", configData.AgentID);
                        r.AddToSpecialHeaders("X-AERO-AGENT-CODE", configData.AgentCode);
                        r.AddToSpecialHeaders("X-AERO-SALES-CHANNEL", "OTA");
                        r.AddToSpecialHeaders("X-AERO-JOURNEY-TYPE", "ONEWAY");
                    }

                    if (!string.IsNullOrEmpty(mask))
                        r.StringsToMaskInLogs = mask.Split('|');

                    CookieCollection Cookies = null;
                    string response = r.SEND(url, nTimeout, httpMethod, ref Cookies, xml, logfile);

                    if (string.IsNullOrWhiteSpace(response))
                    {
                        Console.WriteLine("🚨 Error: API returned an empty response.");
                        return null;
                    }

                    // ✅ Debugging: Log raw response before returning
                    Console.WriteLine($"✅ API Response Received: {response}");

                    return response;
                }
            }
            catch (Exception ex)
            {
                LogWriter.AddToLog(configData.CarrierCode + "|Error|" + transactionID, ex.ToString());
            }
            finally
            {
                if (configData.CarrierVersion == "AO" && actionState == 0 && sessionData != null && method != "Login")
                {
                    SessionPool.AddSession(configData.CarrierCode, sessionData);
                }
            }

            return null;
        }


        static Dictionary<string, string> CultureCodes = new Dictionary<string, string>() { { "en", "en-GB" }, { "de", "de-DE" }, { "fr", "fr-FR" }, { "it", "it-IT" }, { "es", "es-ES" }, { "nl", "nl-NL" }, { "pt", "pt-PT" } };

    public class ExtentedStringWriter : StringWriter
    {
      private readonly Encoding stringWriterEncoding;
      public ExtentedStringWriter(StringBuilder builder, Encoding desiredEncoding)
          : base(builder)
      {
        this.stringWriterEncoding = desiredEncoding;
      }

      public override Encoding Encoding
      {
        get
        {
          return this.stringWriterEncoding;
        }
      }
    }

    public static string Serialize(Type type, Object data)
    {
      string ret = "";
      try
      {
        ret = JsonConvert.SerializeObject(Convert.ChangeType(data, type));
        return ret;
      }
      catch (System.Exception e)
      { 
      }
      return "";
    }

    public static object Deserialize(string json, Type type)
    {
      try
      {
        
        object ret = JsonConvert.DeserializeObject(json, type);
        return ret;
      }
      catch (System.Exception ex)
      { }
      return null;
    }

        public static string CallSoapApi(string url, string xmlPayload, int timeout)
        {
            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(timeout);
                var content = new StringContent(xmlPayload, Encoding.UTF8, "text/xml");
                var response = client.PostAsync(url, content).Result;
                return response.Content.ReadAsStringAsync().Result;
            }
        }
    }
}