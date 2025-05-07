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
using System.Web.Helpers;


namespace WebFarePlugin.NavitaireNDC213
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

    public static object APICall(CarrierConfigData configData, string transactionID, string method, object Request, int nTimeout, ref SessionData sessionData, int actionState = 0, string logfile = "", string mask = "")
    {
      try
      {
        var InBooking = actionState == 1;

				if ("VY".Contains(configData.CarrierVersion) && sessionData == null && method != "Login")
				{
					sessionData = actionState != 1 ? SessionPool.GetSession(configData.CarrierCode, configData.AgentID) : null;
					if (sessionData == null)
            APICall(configData, transactionID, "Login", "", nTimeout, ref sessionData, 0, logfile);
				}

				if ("VY".Contains(configData.CarrierVersion))
        {
          string xml = "", url = configData.Url;
          var httpMethod = WebRequester1.Send.POST;
          string content = "text/xml";
          string accept = "text/xml";
          switch (method)
          {
						case "Login":
							xml = $"<?xml version=\"1.0\"?>\r\n<LoginRQ>\r\n  <UserName>{configData.AgentID}</UserName>\r\n  <Password>{configData.Password}</Password>\r\n  <IATA>{configData.CompanyID}</IATA>\r\n</LoginRQ>";
							url += ".Authentication.WebApi/api/v1/login";
							break;
            case "FlightCalendarRoutes":
							url = "https://fc.vueling.com/VY.Connectivity.FlightCalendar.WebAPI/api/v2/FlightCalendarRoutes?" + (string)Request;
							httpMethod = WebRequester1.Send.GET;
              content = null;
              accept = "application/json";
							break;
						case "AirShopping":
						case "Calendar":
							xml = Serialize(typeof(NDC213.IATA_AirShoppingRQ), Request);
              url += ".Availability.WebApi/api/v2021.3/AirShopping";
              break;
            case "OfferPrice":
              xml = Serialize(typeof(NDC213.IATA_OfferPriceRQ), Request);
              url += ".Availability.WebApi/api/v2021.3/OfferPrice";
              break;
            case "ServiceList":
              xml = Serialize(typeof(NDC213.IATA_ServiceListRQ), Request);
              url += ".Ancillaries.WebApi/api/v2021.3/ServiceList";
              break;
            case "SeatAvailability":
              xml = Serialize(typeof(NDC213.IATA_SeatAvailabilityRQ), Request);
              url += ".Ancillaries.WebApi/api/v2021.3/SeatAvailability";
              break;
            case "OrderCreate":
              xml = Serialize(typeof(NDC213.IATA_OrderCreateRQ), Request);
              url += ".Booking.WebApi/api/v2021.3/OrderCreate";
              break;
            case "OrderRetrieve":
              xml = Serialize(typeof(NDC213.IATA_OrderRetrieveRQ), Request);
              url += ".OrderTracking.WebApi/api/v2021.3/OrderRetrieve";
              break;
            case "OrderChange":
              xml = Serialize(typeof(NDC213.IATA_OrderChangeRQ), Request);
              url += ".Booking.WebApi/api/v2021.3/OrderChange";
              break;
          }
          if (method == "FlightCalendarRoutes" || xml != "")
          {
#if DEBUG
            
            if (InBooking && !"Login FlightCalendarRoutes".Contains(method))
            {
              if (method == "AirShopping")
                reqCounter = 0;
              AuxNavitaireNDC213.WriteToFile(@"d:\" + (++reqCounter).ToString("D2") + "_" + method + "RQ.xml", xml);
						}
            
#endif
            string xmlreq = WebFareBaseAux.TranslateSpecialCharacter(xml);
            WebRequester1 r = new WebRequester1(configData.CarrierCode, transactionID, InBooking);
            r.ContentType = content;
            r.Accept = accept;
            if (method != "FlightCalendarRoutes")
						  r.AddToSpecialHeaders("Version", new[] { method == "Login" ? "1" : "2021.3" });
            r.AddToSpecialHeaders("Connection", new[] { "Keep-Alive" });
            if (method != "Login" && sessionData != null)
            {
              r.AddToSpecialHeaders("Authorization", new[] { sessionData.SessionID });
            }
						if (!string.IsNullOrEmpty(mask))
              r.StringsToMaskInLogs = mask.Split('|');
            CookieCollection Cookies = null;

            xml = r.SEND(url, nTimeout, httpMethod, ref Cookies, xmlreq, logfile);
            /*StreamReader s = new StreamReader("d:\\temp\\bebook.xml");
            xml = s.ReadToEnd();
            s.Close();*/

            if (!string.IsNullOrWhiteSpace(xml))
            {
#if DEBUG
              
							if (InBooking && method != "Login")
							{
								AuxNavitaireNDC213.WriteToFile(@"d:\" + (++reqCounter).ToString("D2") + "_" + method + "RS.xml", AuxNavitaireNDC213.FormatXml(xml));
							}
              
#endif
							xml = xml.Replace("&", " ");
              switch (method)
              {
                case "Login":
                  string s = AuxNavitaireNDC213.GetValueRegex(xml, "SessionID>(.*?)<", 1);
                  if (string.IsNullOrEmpty(s))
                    return xml;
                  sessionData = new SessionData(configData, s);
                  break;
								case "FlightCalendarRoutes":
                  return xml;
								case "AirShopping":
                case "Calendar":
                  return Deserialize(xml, typeof(NDC213.IATA_AirShoppingRS));
                case "OfferPrice":
                  return Deserialize(xml, typeof(NDC213.IATA_OfferPriceRS));
                case "ServiceList":
                  return Deserialize(xml, typeof(NDC213.IATA_ServiceListRS));
                case "SeatAvailability":
                  return Deserialize(xml, typeof(NDC213.IATA_SeatAvailabilityRS));
                case "OrderCreate":
                  return Deserialize(xml, typeof(NDC213.IATA_OrderViewRS));
                case "OrderRetrieve":
                  return Deserialize(xml, typeof(NDC213.IATA_OrderViewRS));
                case "OrderChange":
                  return Deserialize(xml, typeof(NDC213.IATA_OrderViewRS));
              }
						}
					}
        }
				else if ("TR".Contains(configData.CarrierVersion))
				{
					if (sessionData == null && method != "Login")
					{
						APICall(configData, transactionID, "Login", "", nTimeout, ref sessionData, 0, logfile);
					}

					string xml = "", url = configData.Url;
					var httpMethod = WebRequester1.Send.POST;
					string content = "text/xml";
					string accept = "text/xml";
					switch (method)
					{
						case "Login":
              content = "application/json";
              accept = "*/*";
							xml = "{\"grant_type\":\"client_credentials\"}";
							url += "/Selling/r3.x/Auth";
							break;
						case "FlightCalendarRoutes":
							url = "https://fc.vueling.com/VY.Connectivity.FlightCalendar.WebAPI/api/v2/FlightCalendarRoutes?" + (string)Request;
							httpMethod = WebRequester1.Send.GET;
							content = null;
							accept = "application/json";
							break;
						case "AirlineProfile":
							xml = Serialize(typeof(NDC213.IATA_AirlineProfileRQ), Request);
							url += "/Shopping/r3.x/v21.3/AirlineProfile";
							break;
						case "AirShopping":
						case "Calendar":
							xml = Serialize(typeof(NDC213.IATA_AirShoppingRQ), Request);
							url += "/Shopping/r3.x/v21.3/AirShopping";
							break;
						case "OfferPrice":
							xml = Serialize(typeof(NDC213.IATA_OfferPriceRQ), Request);
							url += "/Selling/r3.x/v21.3/OfferPrice";
							break;
						case "ServiceList":
							xml = Serialize(typeof(NDC213.IATA_ServiceListRQ), Request);
							url += "/Selling/r3.x/v21.3/ServiceList";
							break;
						case "SeatAvailability":
							xml = Serialize(typeof(NDC213.IATA_SeatAvailabilityRQ), Request);
							url += actionState == 0 ? "/Selling/r3.x/v21.3/SeatAvailability" : "/Servicing/r3.x/v21.3/SeatAvailability";
							break;
						case "OrderCreate":
							xml = Serialize(typeof(NDC213.IATA_OrderCreateRQ), Request);
							url += "/Selling/r3.x/v21.3/OrderCreate";
							break;
						case "OrderRetrieve":
							xml = Serialize(typeof(NDC213.IATA_OrderRetrieveRQ), Request);
							url += "/Servicing/r3.x/v21.3/OrderRetrieve";
							break;
						case "OrderQuote":
							xml = Serialize(typeof(NDC213.IATA_OrderQuoteRQ), Request);
							url += "/Servicing/r3.x/v21.3/OrderQuote";
							break;
						case "OrderReshop":
							xml = Serialize(typeof(NDC213.IATA_OrderChangeRQ), Request);
							url += "/Servicing/r3.x/v21.3/OrderReshop";
							break;
						case "OrderChange":
							xml = Serialize(typeof(NDC213.IATA_OrderChangeRQ), Request);
							url += "/Servicing/r3.x/v21.3/OrderChange";
							break;
					}
					if (method == "FlightCalendarRoutes" || xml != "")
					{
#if DEBUG

						if (InBooking && !"Login".Contains(method))
						{
							if (method == "AirShopping")
								reqCounter = 0;
							AuxNavitaireNDC213.WriteToFile(@"d:\" + (++reqCounter).ToString("D2") + "_" + method + "RQ.xml", xml);
						}

#endif
						string xmlreq = WebFareBaseAux.TranslateSpecialCharacter(xml);
						WebRequester1 r = new WebRequester1(configData.CarrierCode, transactionID, InBooking);
						r.ContentType = content;
						r.Accept = accept;
						r.AddToSpecialHeaders("Ocp-Apim-Subscription-Key", new[] { configData.SubscriptionKey });
						r.AddToSpecialHeaders("Connection", new[] { "Keep-Alive" });
            if (method == "Login")
              r.SetAuthentication(Authentication.Type.BasicAuthentication, (!string.IsNullOrWhiteSpace(configData.Domain) ? configData.Domain + "\\" : "") + configData.AgentID, configData.Password);
						if (method != "Login" && sessionData != null)
						{
							r.AddToSpecialHeaders("Authorization", new[] { "Bearer " + sessionData.SessionID });
						}
						if (!string.IsNullOrEmpty(mask))
							r.StringsToMaskInLogs = mask.Split('|');
						CookieCollection Cookies = null;

						xml = r.SEND(url, nTimeout, httpMethod, ref Cookies, xmlreq, logfile);
						/*StreamReader s = new StreamReader("d:\\temp\\bebook.xml");
            xml = s.ReadToEnd();
            s.Close();*/

						if (xml != "")
						{
#if DEBUG

							if (InBooking && method != "Login")
							{
								AuxNavitaireNDC213.WriteToFile(@"d:\" + (++reqCounter).ToString("D2") + "_" + method + "RS.xml", AuxNavitaireNDC213.FormatXml(xml));
							}

#endif
							xml = xml.Replace("&", " ");
							switch (method)
							{
								case "Login":
									string s = AuxNavitaireNDC213.GetValueRegex(xml, @"access_token"":""(.*?)""", 1);
									if (string.IsNullOrEmpty(s))
										return xml;
									sessionData = new SessionData(configData, s);
									break;
								case "FlightCalendarRoutes":
									return xml;
								case "AirlineProfile":
									return Deserialize(xml, typeof(NDC213.IATA_AirlineProfileRS));
								case "AirShopping":
								case "Calendar":
									return Deserialize(xml, typeof(NDC213.IATA_AirShoppingRS));
								case "OfferPrice":
									return Deserialize(xml, typeof(NDC213.IATA_OfferPriceRS));
								case "ServiceList":
									return Deserialize(xml, typeof(NDC213.IATA_ServiceListRS));
								case "SeatAvailability":
									return Deserialize(xml, typeof(NDC213.IATA_SeatAvailabilityRS));
								case "OrderCreate":
								case "OrderRetrieve":
								case "OrderChange":
									return Deserialize(xml, typeof(NDC213.IATA_OrderViewRS));
								case "OrderReshop":
								case "OrderQuote":
									return Deserialize(xml, typeof(NDC213.IATA_OrderReshopRS));
							}
						}
					}
				}

			}
			catch (Exception ex)
      {
        LogWriter.AddToLog(configData.CarrierCode + "|Error|" + transactionID, ex.ToString());
      }
			finally
			{
				if (configData.CarrierVersion == "VY" && actionState == 0 && sessionData != null && method != "Login")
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
      try
      {
        var serializer = new XmlSerializer(type);
        var stringBuilder = new StringBuilder();
        using (var stringWriter = new ExtentedStringWriter(stringBuilder, Encoding.UTF8))
        {
          serializer.Serialize(stringWriter, data);
        }
        return stringBuilder.ToString();
      }
      catch (Exception e)
      { 
      }
      return "";
    }


    public static object Deserialize(string xml, Type type)
    {
      try
      {
        var serializer = new XmlSerializer(type, "http://www.iata.org/IATA/2015/00/2019.2");
        object data = null;
        using (var stringReader = new StringReader(xml))
        {
          data = serializer.Deserialize(stringReader);
        }
        return data;
      }
      catch (Exception ex)
      { }
      return null;
    }
  }

}