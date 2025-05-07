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
using Newtonsoft.Json;
using System.Web.UI.WebControls;
using System.Threading;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Newtonsoft.Json.Linq;
using System.Globalization;

namespace WebFarePlugin.TransaviaAPI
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

		public static string GetSignedClientAssertionDirectly(
								string issuer, // client ID
								string audience, // ${authority}/oauth2/v2.0/token for AAD or ${authority}/oauth2/token for ADFS
								X509Certificate2 certificate)
		{
			string Base64UrlEncode(byte[] arg)
			{
				char Base64PadCharacter = '=';
				char Base64Character62 = '+';
				char Base64Character63 = '/';
				char Base64UrlCharacter62 = '-';
				char Base64UrlCharacter63 = '_';

				string s = Convert.ToBase64String(arg);
				s = s.Split(Base64PadCharacter)[0]; // RemoveAccount any trailing padding
				s = s.Replace(Base64Character62, Base64UrlCharacter62); // 62nd char of encoding
				s = s.Replace(Base64Character63, Base64UrlCharacter63); // 63rd char of encoding

				return s;
			}

			long ConvertToTimeT(DateTime time)
			{
				var startTime = new DateTime(1970, 1, 1, 0, 0, 0, 0);
				TimeSpan diff = time - startTime;
				return (long)diff.TotalSeconds;
			}

			const uint JwtToAadLifetimeInSeconds = 60 * 10; // Ten minutes
			DateTime validFrom = DateTime.UtcNow;
			var nbf = ConvertToTimeT(validFrom);
			var exp = ConvertToTimeT(validFrom + TimeSpan.FromSeconds(JwtToAadLifetimeInSeconds));

			var payload = new Dictionary<string, string>()
						{
								{ "aud", audience },
								{ "exp", exp.ToString(CultureInfo.InvariantCulture) },
								{ "iss", issuer },
								{ "jti", Guid.NewGuid().ToString() },
								{ "nbf", nbf.ToString(CultureInfo.InvariantCulture) },
								{ "sub", issuer }
						};

			RSACng rsa = certificate.GetRSAPrivateKey() as RSACng;

			//alg represents the desired signing algorithm, which is SHA-256 in this case
			//kid represents the certificate thumbprint
			var header = new Dictionary<string, string>()
						{
							{ "alg", "RS256"},
							{ "kid", Base64UrlEncode(certificate.GetCertHash()) }
						};

			string token = Base64UrlEncode(
					Encoding.UTF8.GetBytes(JObject.FromObject(header).ToString())) +
					"." +
					Base64UrlEncode(Encoding.UTF8.GetBytes(JObject.FromObject(payload).ToString()));

			string signature = Base64UrlEncode(
					rsa.SignData(
							Encoding.UTF8.GetBytes(token),
							HashAlgorithmName.SHA256,
							System.Security.Cryptography.RSASignaturePadding.Pkcs1));
			return string.Concat(token, ".", signature);
		}

		/*
		static string getAWSSignatureKey(string key, string dateStamp, string regionName, string serviceName)
		{
			byte[] HmacSHA256(String data, byte[] keyy)
			{
				String algorithm = "HmacSHA256";
				KeyedHashAlgorithm kha = KeyedHashAlgorithm.Create(algorithm);
				kha.Key = keyy;

				return kha.ComputeHash(Encoding.UTF8.GetBytes(data));
			}

			byte[] kSecret = Encoding.UTF8.GetBytes(("AWS4" + key).ToCharArray());
			byte[] kDate = HmacSHA256(dateStamp, kSecret);
			byte[] kRegion = HmacSHA256(regionName, kDate);
			byte[] kService = HmacSHA256(serviceName, kRegion);
			byte[] kSigning = HmacSHA256("aws4_request", kService);

			return String.Concat(kSigning.Select(b => b.ToString("X2")).ToArray());
		}

		
		public static SessionData Login(CarrierConfigData configData, string transactionID, bool InBooking, string scope = "")
    {
      try
      {
        int nCount = 0;
        SessionData sessionData = null;
        do
        {
          APICall(configData, transactionID, "Login", "", 10, ref sessionData, InBooking ? 1 : 0, InBooking ? configData.CarrierCode + "|INFO|" + transactionID : "", "", scope);
        } while (sessionData == null && nCount++ < 3 );
        return sessionData;
      }
      catch
      { 
      }
      return null;
		}

		public static void Logout(CarrierConfigData configData, SessionData session, string transactionID, bool InBooking)
		{
			try
			{
				APICall(configData, transactionID, "Logout", "", 10, ref session, InBooking ? 1 : 0, InBooking ? configData.CarrierCode + "|INFO|" + transactionID : "");
			}
			catch
			{
			}
		}
		*/

		public static object APICall(CarrierConfigData configData, string transactionID, string method, object Request, int nTimeout, ref string JWTToken, out string rawResponse, int actionState = 0, string logfile = "", string mask = "", string extraPar = "")
    {
			rawResponse = "";

			try
      {
        var InBooking = actionState == 1;
				/*
				if ("HV".Contains(configData.CarrierVersion) && sessionData == null && method != "Login")
				{
					sessionData = actionState != 1 ? SessionPool.GetSession(configData.CarrierCode, configData.AgentID) : null;
					if (sessionData == null)
            APICall(configData, transactionID, "Login", "", nTimeout, ref sessionData, 0, logfile, mask, extraPar);
				}
				*/
				if ("HV".Contains(configData.CarrierVersion))
        {
          string jsonRQ = "", url = configData.Url, url2 = "";
          var httpMethod = WebRequester1.Send.POST;
          string content = "application/json";
          string accept = "application/json";
          switch (method)
          {
						case "JWT":
							string certPath = (configData.CertificationPath != null && configData.CertificationPath.Contains(":\\") ? "" : Path.GetDirectoryName(new Uri(System.Reflection.Assembly.GetExecutingAssembly().CodeBase).LocalPath)) + "\\" + configData.CertificationPath;
							if (!File.Exists(certPath))
								LogWriter.AddToLog(configData.CarrierCode + "|Error|" + transactionID, "Cert file not exists: " + certPath);
							X509Certificate2 cert = new X509Certificate2(certPath, configData.CertificationPW);
							string clientAssertion = GetSignedClientAssertionDirectly(configData.AgentID, "https://login.microsoftonline.com/34fc6d82-5243-4b83-a798-5de6141de037/oauth2/v2.0/token", cert);
							jsonRQ = AuxTransaviaAPI.BuildPostPar(
								"scope", configData.scopes?.ElementAtOrDefault((string)Request == "" || (string)Request == "flight" ? 0 : ((string)Request == "shopping" ? 1 : ((string)Request == "payment" ? 2 : 3))),
								"client_id", configData.AgentID,
								"client_assertion_type", "urn%3Aietf%3Aparams%3Aoauth%3Aclient-assertion-type%3Ajwt-bearer",
								"client_assertion", clientAssertion,
								"grant_type", "client_credentials"
							);
							url = "https://login.microsoftonline.com/34fc6d82-5243-4b83-a798-5de6141de037/oauth2/v2.0/token";
							url2 = "";
							content = "application/x-www-form-urlencoded";
							accept = "*/*";
							break;
						case "Flight":
						case "Calendar":
							httpMethod = WebRequester1.Send.GET;
							jsonRQ = "";
							url2 = "/flight-availability/v1/flights?" + (string)Request;
							break;
						case "Product":
							httpMethod = WebRequester1.Send.GET;
							jsonRQ = "";
							url2 = $"/flight-availability/v1/flights/{extraPar}/products?brandedFare=" + Request;
							break;
						case "CreateSession":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Request as string;
							url2 = "/shopping/v1/sessions";
							break;
						case "DeleteSession":
							httpMethod = WebRequester1.Send.DELETE;
							jsonRQ = "";
							url2 = "/shopping/v1/sessions/" + (string)Request;
							break;
						case "SelectFlight":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Serialize(typeof(HVShoppingAPI.SelectFlightsRequest), Request);
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}/flights";
							break;
						case "GetSeat":
							httpMethod = WebRequester1.Send.GET;
							jsonRQ = "";
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}/flights/{AuxTransaviaAPI.GetValueRegex(extraPar, @"FLIGHTID=(.*?)(,|$)")}/seats?availableSeatsOnly=false";
							break;
						case "UpdatePassengers":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Serialize(typeof(HVShoppingAPI.UpdatePassengersRequest), Request);
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}/passengers";
							break;
						case "UpdateProducts":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Serialize(typeof(HVShoppingAPI.UpdateProductsRequest), Request);
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}/products";
							break;
						case "AddSeats":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Serialize(typeof(HVShoppingAPI.SelectSeatsRequest[]), Request as HVShoppingAPI.SelectSeatsRequest[] );
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}/seats";
							break;
						case "UpdatePrimaryContact":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Serialize(typeof(HVShoppingAPI.ContactUpdate), Request);
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}/primary-contact";
							break;
						case "GetSession":
							httpMethod = WebRequester1.Send.GET;
							jsonRQ = "";
							url2 = $"/shopping/v1/sessions/{AuxTransaviaAPI.GetValueRegex(extraPar, @"SESSIONID=(.*?)(,|$)")}?include=financialSummary,contact,flights,seats,passengers,products,pricebreakdown,holdluggageProducts,handluggageProducts";
							break;
						case "GetPaymentDetails":
							httpMethod = WebRequester1.Send.POST;
							jsonRQ = Serialize(typeof(HVPaymentAPI.PaymentDetailsRequest), Request);
							url2 = $"/payment/v2/{extraPar}/details";
							break;
						case "SendPayment":
							httpMethod = WebRequester1.Send.POST;
							string type = "";
							if (Request is HVPaymentAPI.CommitPayment)
							{
								jsonRQ = Serialize(typeof(HVPaymentAPI.CommitPayment), Request);
								type = "";
							}
							else if (Request is HVPaymentAPI.AddAgencyCreditPayment)
							{
								jsonRQ = Serialize(typeof(HVPaymentAPI.AddAgencyCreditPayment), Request);
								type = "agency-credit";
							}
							else if (Request is HVPaymentAPI.AddSepaDirectDebitPayment)
							{
								jsonRQ = Serialize(typeof(HVPaymentAPI.AddSepaDirectDebitPayment), Request);
								type = "sepa-debit";
							}
							else if (Request is HVPaymentAPI.AddCardMotoPayment)
							{
								jsonRQ = Serialize(typeof(HVPaymentAPI.AddCardMotoPayment), Request);
								type = "cardmoto";
							}
							else if (Request is HVPaymentAPI.AddCardPayment)
							{
								jsonRQ = Serialize(typeof(HVPaymentAPI.AddCardPayment), Request);
								type = "card";
							}
							else if (Request is HVPaymentAPI.AddCard3Ds2Payment)
							{
								jsonRQ = Serialize(typeof(HVPaymentAPI.AddCard3Ds2Payment), Request);
								type = "card3ds2";
							}
							url2 = $"/payment/v2/{type}";
							break;
						case "GetPaymentStatus":
							httpMethod = WebRequester1.Send.GET;
							jsonRQ = "";
							url2 = $"/payment/v2/{extraPar}/status";
							break;
					}
					url += url2;
					string httpMethodString = httpMethod == WebRequester1.Send.POST ? "POST" : (httpMethod == WebRequester1.Send.GET ? "GET" : (httpMethod == WebRequester1.Send.DELETE ? "DELETE" : "PUT"));

#if DEBUG
            
          if (InBooking && method != "Login")
          {
            if (method == "JWT" && (string)Request == "flight")
              reqCounter = 0;
            AuxTransaviaAPI.WriteToFile(@"d:\" + (++reqCounter).ToString("D2") + "_" + httpMethodString + "_" + url.Replace("/", "_").Replace("=", "_").Replace("?", "_").Replace(",", "_").Replace(":", "_") + "_RQ.json", AuxTransaviaAPI.FormatJson(jsonRQ));
					}
            
#endif
          string jsonreq = WebFareBaseAux.TranslateSpecialCharacter(jsonRQ);
          WebRequester1 r = new WebRequester1(configData.CarrierCode, transactionID, InBooking);
          r.ContentType = content;
          r.Accept = accept;
					r.AddToSpecialHeaders("Connection", new[] { "Keep-Alive" });

					if (configData.CarrierVersion == "HV" && !string.IsNullOrWhiteSpace(JWTToken))
					{
						if (method != "JWT" && !string.IsNullOrWhiteSpace(JWTToken))
							r.AddToSpecialHeaders("Authorization", new[] { "Bearer " + JWTToken });
					}

					if (!string.IsNullOrEmpty(mask))
            r.StringsToMaskInLogs = mask.Split('|');
          CookieCollection Cookies = null;

					string jsonRS = rawResponse = r.SEND(url, nTimeout, httpMethod, ref Cookies, jsonreq, logfile);

          if (r.ResponseStatusCode == HttpStatusCode.Unauthorized)
          {
						LogWriter.AddToLog(configData.CarrierCode + "|Error|" + transactionID, $"Authorization failed!  Carrier:{configData.CarrierCode} Agent:{configData.AgentID} url:{url}");
					}
					/*StreamReader s = new StreamReader("d:\\temp\\bebook.json");
          json = s.ReadToEnd();
          s.Close();*/

					if (!string.IsNullOrWhiteSpace(jsonRS))
          {
#if DEBUG
              
						if (InBooking && method != "Login")
						{
							AuxTransaviaAPI.WriteToFile(@"d:\" + (++reqCounter).ToString("D2") + "_" + httpMethodString + "_" + url.Replace("/", "_").Replace("=", "_").Replace("?", "_").Replace(",", "_").Replace(":", "_") + "_RS.json", AuxTransaviaAPI.FormatJson(jsonRS));
						}
              
#endif
            switch (method)
            {
							case "JWT":
								JWTToken = AuxTransaviaAPI.GetValueRegex(jsonRS, @"""access_token"":""(.*?)""", 1);
								break;
							case "Flight":
							case "Calendar":
								return Deserialize(jsonRS, typeof(HVFlightAPI.FlightAvailabilityListEnvelope));
							case "Product":
								return Deserialize(jsonRS, typeof(HVFlightAPI.ProductAvailabilityListEnvelope));
							case "CreateSession":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "DeleteSession":
								return "";
							case "SelectFlight":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "GetSeat":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SeatsEnvelope));
							case "UpdatePassengers":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "UpdateProducts":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "AddSeats":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "UpdatePrimaryContact":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "GetSession":
								return Deserialize(jsonRS, typeof(HVShoppingAPI.SessionEnvelope));
							case "GetPaymentDetails":
								return Deserialize(jsonRS, typeof(HVPaymentAPI.PaymentDetailsEnvelope));
							case "SendPayment":
								return Deserialize(jsonRS, typeof(HVPaymentAPI.PaymentTransactionEnvelope));
							case "GetPaymentStatus":
								return Deserialize(jsonRS, typeof(HVPaymentAPI.PaymentStatusEnvelope));
						}
					}
				}
			}
			catch (System.Exception ex)
      {
        LogWriter.AddToLog(configData.CarrierCode + "|Error|" + transactionID, ex.ToString());
      }
			finally
			{
        /*
				if (configData.CarrierVersion == "VY" && actionState == 0 && sessionData != null && method != "Login")
				{
					SessionPool.AddSession(configData.CarrierCode, sessionData);
				}
        */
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
  }

}