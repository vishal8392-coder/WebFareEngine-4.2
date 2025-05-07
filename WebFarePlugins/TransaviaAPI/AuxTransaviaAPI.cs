using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Net;
using System.IO;
using System.Reflection;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Web.Helpers;
using WebFareCache;
using WebFareGeneral;
using LogFileWriter;
using static System.Collections.Specialized.BitVector32;
using System.Threading;
using Newtonsoft.Json.Linq;
using System.Security.Policy;
using System.Web.UI.WebControls;

namespace WebFarePlugin.TransaviaAPI
{

	public class AuxTransaviaAPI : WebFareBaseAux
	{
		public static List<string> passTypes = new List<string>() { "ADT", "CHD", "INF" };

		public static string GetCurrency(string CarrierVersion, string CurrencyCode, string Country)
		{
			CurrencyCode = CurrencyCode.ToUpper();
			if (CarrierVersion == "PD")
				return !string.IsNullOrWhiteSpace(Country) && Country.ToUpper() == "US" ? "USD" : "CAD";
			else if (CarrierVersion == "F3")
				return "SAR,AED,USD".Contains(CurrencyCode) ? CurrencyCode : "SAR";
			else if (CarrierVersion == "JQ")
				return "AUD NZD GBP EUR CHF CNY".Contains(CurrencyCode) ? CurrencyCode : "AUD";
			else if (CarrierVersion == "0B")
				return "USD GBP EUR RON".Contains(CurrencyCode) ? CurrencyCode : "EUR";
			else if (CarrierVersion == "HV")
				return "EUR";
			else if (CarrierVersion == "EW")
				return "USD GBP EUR CHF HUF CZK NOK PLN DKK".Contains(CurrencyCode) ? CurrencyCode : "EUR";
			else if (CarrierVersion == "V7")
				return "EUR".Contains(CurrencyCode) ? CurrencyCode : "EUR";
			else if (CarrierVersion == "FY")
				return "EUR GBP USD AUD CNY SGD JPY HKD".Contains(CurrencyCode) ? CurrencyCode : "MYR";
			else
				return "USD GBP EUR CHF".Contains(CurrencyCode) ? CurrencyCode : "EUR";
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************              
		public override Segment GetFlightSegment(string flightID)
		{
			try
			{
				if (!string.IsNullOrWhiteSpace(flightID))
				{
					flightID = flightID.Split('|')[0];
					char[] sp = new char[] { ';' };
					string[] Segs = flightID.Split(sp, StringSplitOptions.RemoveEmptyEntries);
					Segs = Segs.Where(x => !x.StartsWith("@")).ToArray();
					string[] segItems = Segs.First().Split(',');
					Segment seg = new Segment();
					seg.DepartureCode = segItems[3];
					seg.DepartureDate = segItems[5];
					seg.DepartureTime = segItems[6];
					seg.CarrierCode = segItems[0];
					seg.OperatingCarrier = segItems[1];
					segItems = Segs.Last().Split(',');
					seg.ArrivalCode = segItems[4];
					seg.ArrivalDate = segItems[7];
					seg.ArrivalTime = segItems[8];
					seg.BookingClass = segItems[9];
					seg.Farebase = segItems[10];
					seg.BrandName = string.Join(",", Segs.Select(x => x.Split(',')[11]));
					seg.Extensions = segItems[12];
					seg.Reserved = segItems.ElementAtOrDefault(13);
					return seg;
				}
			}
			catch
			{ }
			return null;
		}

		public static List<Segment> GetFlightSegments(string flightID)
		{
			try
			{
				if (!string.IsNullOrWhiteSpace(flightID))
				{
					flightID = flightID.Split('|')[0];
					List<Segment> segs = new List<Segment>();
					char[] sp = new char[] { ';' };
					string[] Segs = flightID.Split(sp, StringSplitOptions.RemoveEmptyEntries);
					for (int i = 0; i < Segs.Length - 1; i++)
					{
						string[] segItems = Segs[i].Split(',');
						Segment seg = new Segment();
						seg.SegmentID = i + 1;
						seg.SegmentStatus = flightID;
						seg.DepartureCode = segItems[3];
						seg.DepartureDate = segItems[5];
						seg.DepartureTime = segItems[6];
						seg.ArrivalCode = segItems[4];
						seg.ArrivalDate = segItems[7];
						seg.ArrivalTime = segItems[8];
						seg.CarrierCode = segItems[0];
						seg.OperatingCarrier = segItems[1];
						seg.FlightNumber = segItems[2];
						seg.BookingClass = segItems[9];
						seg.Farebase = segItems[10];
						seg.BrandName = segItems[11];
						seg.Extensions = segItems[12];
						seg.Reserved = segItems.ElementAtOrDefault(13);
						segs.Add(seg);
					}
					return segs;
				}
			}
			catch
			{ }
			return null;
		}


		public static List<Segment[]> GetFlightsSegments(string[] flightIDs, bool removeStopovers = false)
		{
			try
			{
				int i = 0;
				List<Segment[]> segs = new List<Segment[]>();
				foreach (string fid in flightIDs)
					if (!string.IsNullOrWhiteSpace(fid))
					{
						List<Segment> sg = GetFlightSegments(fid);
						sg.ForEach(s => s.SegmentID = ++i);
						if (removeStopovers)
						{
							List<Segment> tempSegs = new List<Segment>() { sg.FirstOrDefault() };
							for (int j = 1; j < sg.Count; j++)
								if (sg.ElementAtOrDefault(j).FlightNumber == tempSegs.Last().FlightNumber)
								{
									tempSegs.Last().ArrivalCode = sg.ElementAtOrDefault(j).ArrivalCode;
									tempSegs.Last().ArrivalDate = sg.ElementAtOrDefault(j).ArrivalDate;
									tempSegs.Last().ArrivalTime = sg.ElementAtOrDefault(j).ArrivalTime;
								}
								else
									tempSegs.Add(sg.ElementAtOrDefault(j));
							sg = tempSegs;
						}
						segs.Add(sg.ToArray());
					}

				return segs;
			}
			catch
			{
			}

			return null;
		}


		public static ConcurrentDictionary<string, string> FareRules = new ConcurrentDictionary<string, string>();

		public static string GetRule(string carrierCode, string languageCode, string ruleKey)
		{
			string ruleText = "";
			FareRules.TryGetValue(carrierCode + languageCode.ToUpper() + ruleKey, out ruleText);
			return ruleText;
		}


		public static void WriteToFile(string szPath, string szText)
		{
			FileStream sb = new FileStream(szPath, FileMode.Create);
			StreamWriter sw = new StreamWriter(sb);
			sw.Write(szText);
			sw.Close();
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public static int[] GetPaxNum(BookingRequest Request)
		{
			int[] res = new int[3] { 0, 0, 0 };

			if ((Request != null) && (Request.Passengers != null) && (Request.Passengers.Length > 0))
				for (int i = 0; i < Request.Passengers.Length; i++)
					if (Request.Passengers[i].PassType == "ADT")
						res[0] += 1;
					else if (Request.Passengers[i].PassType == "CHD")
						res[1] += 1;
					else if (Request.Passengers[i].PassType == "INF")
						res[2] += 1;
			return res;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public static Dictionary<string, int> GetPaxTypesCounts(object passengers)
		{
			Dictionary<string, int> counts = new Dictionary<string, int>();
			try
			{
				if (passengers is FaresRequestPassenger[])
					foreach (var pax in passengers as FaresRequestPassenger[])
					{
						if (counts.ContainsKey(pax.PassType))
							counts[pax.PassType] += pax.NumberOfPassenger;
						else
							counts.Add(pax.PassType, pax.NumberOfPassenger);
					}
				else if (passengers is ServiceRequestPassenger[])
					foreach (var pax in passengers as ServiceRequestPassenger[])
					{
						if (counts.ContainsKey(pax.PassType))
							counts[pax.PassType] += 1;
						else
							counts.Add(pax.PassType, 1);
					}
				else if (passengers is SeatMapPassenger[])
					foreach (var pax in passengers as SeatMapPassenger[])
					{
						if (counts.ContainsKey(pax.PassType))
							counts[pax.PassType] += 1;
						else
							counts.Add(pax.PassType, 1);
					}
				else if (passengers is Passenger[])
					foreach (var pax in passengers as Passenger[])
					{
						if (counts.ContainsKey(pax.PassType))
							counts[pax.PassType] += 1;
						else
							counts.Add(pax.PassType, 1);
					}
			}
			catch 
			{ }
			return counts;
		}


		public static string BuildPostPar(params object[] args)
		{
			string szPost = "", szTemp;
			try
			{
				for (int i = 1; i < args.Length; i += 2)
				{
					if (args[i] == null)
					{
						if ((args[i - 1] != null) && (args[i - 1].ToString() != ""))
							szPost += "&" + args[i - 1].ToString();
					}
					else
					{
						szTemp = args[i - 1].ToString() + "=" + args[i].ToString();
						if (szTemp[0] != '=')
							szPost += "&" + szTemp;
					}
				}
				if (szPost.Length > 0)
					szPost = szPost.Remove(0, 1);  //Remove the leader "&"
			}
			catch
			{
				szPost = "";
			}

			return szPost;
		}


		public static string BuildJSON(params string[] args)
		{
			//0. type (V:value, C:string, S: structure, ES:end of structure, A: array, EA: end of array) 
			//1. name 
			//2. value
			string szResponse = "";
			int i;
			//find startnode
			for (i = 0; i < args.Length; i += 3)
			{
				if (args[i] == "V")  //insert value: "FlightNumberId":0
				{
					if (szResponse != "" && !"{[".Contains(szResponse.Substring(szResponse.Length - 1)))
						szResponse += ",";
					if (!string.IsNullOrWhiteSpace(args[i + 1]))
						szResponse += @"""" + args[i + 1] + @""":";
					szResponse += args[i + 2] == null ? "null" : args[i + 2];
				}
				else if (args[i] == "C")   //insert string: "FamilyCode":"TCLESES"
				{
					if (szResponse != "" && !"{[".Contains(szResponse.Substring(szResponse.Length - 1)))
						szResponse += ",";
					if (!string.IsNullOrWhiteSpace(args[i + 1]))
						szResponse += @"""" + args[i + 1] + @""":";
					szResponse += args[i + 2] == null ? "null" : (@"""" + args[i + 2] + @"""");
				}
				else if (args[i] == "S")
				{
					if (szResponse != "" && !"{[".Contains(szResponse.Substring(szResponse.Length - 1)))
						szResponse += ",";                    //structure element separator
					if (!string.IsNullOrWhiteSpace(args[i + 1]))
						szResponse += @"""" + args[i + 1] + @""":";   //structure name
					if (args[i + 2] == null)
					{
						szResponse += "null";                   //empty structure
					}
					else
					{
						szResponse += "{";                      //begin structure
						if (!string.IsNullOrWhiteSpace(args[i + 2]))
							szResponse += args[i + 2];            //insert a string
					}
				}
				else if (args[i] == "ES")
				{
					if (args[i + 2] != null)
					{
						szResponse += "}";                      //end structure (if its not empty structure)
					}
				}
				else if (args[i] == "A")
				{
					if (szResponse != "" && !"{[".Contains(szResponse.Substring(szResponse.Length - 1)))
						szResponse += ",";                    //Array element separator
					if (!string.IsNullOrWhiteSpace(args[i + 1]))
						szResponse += @"""" + args[i + 1] + @""":";
					szResponse += "[";                      //begin array
					if (!string.IsNullOrWhiteSpace(args[i + 2]))
						szResponse += args[i + 2];            //insert a string

				}
				else if (args[i] == "EA")
				{
					szResponse += "]";                      //end array
				}

			}

			szResponse = "{" + szResponse + "}";

			return szResponse;
		}


		public static string FormatJson(string json)
		{
			if (string.IsNullOrWhiteSpace(json))
				return "";
			try
			{
				JToken jt = JToken.Parse(json); 
				return jt.ToString(Newtonsoft.Json.Formatting.Indented);
			}
			catch
			{
				return json;
			}
		}


		public static double StrToDouble2(string szNum)
		{
			#region Setting numberformat
			NumberFormatInfo nfi2 = new NumberFormatInfo();
			nfi2.NumberDecimalDigits = 2;
			nfi2.NumberGroupSeparator = "";
			nfi2.NumberDecimalSeparator = ".";
			#endregion

			try
			{
				szNum = Regex.Replace(szNum, @"\s", "");
				char[] cAny = new char[2] { ',', '.' };
				int nInd = szNum.LastIndexOfAny(cAny);
				if (nInd > 0)
					szNum = szNum.Remove(nInd).Replace(".", "").Replace(",", "") + "." + szNum.Remove(0, nInd + 1);
				return double.Parse(szNum, nfi2);
			}
			catch
			{
				return 0;
			}
		}


		public static string GetCurrencyCode(string carrierversion, string reqCurrency)
		{
			switch (carrierversion)
			{
				case "VY":
					return "GBP USD CHF DKK SEK NOK".Contains(reqCurrency) ? reqCurrency : "EUR";
			}
			return "EUR";
		}

		///************************************************************************************************
		/// 
		/// ***********************************************************************************************

		public override int GetTermsAndConditions(string TransactionID, ref string[] URLs, string LanguageCode, string szCarrierCode, Agent agent, out string szTermsResponse, int nTimeout, WebFareCacheGlobal Cache, string[] PluginSpecifics)
		{

			szTermsResponse = "";
			LanguageCode = string.IsNullOrWhiteSpace(LanguageCode) ? "en" : LanguageCode.ToLower();
			nTimeout *= 3;

			if (Cache != null)
			{
				int nResult = Cache.GetTerms(szCarrierCode, LanguageCode, ref szTermsResponse);
				if (nResult == -1001)
				{
					nResult = GetTermsAndConditions(TransactionID, ref URLs, LanguageCode, szCarrierCode, agent, out szTermsResponse, nTimeout, null, PluginSpecifics);
					Cache.FillTerms(szCarrierCode, LanguageCode, szTermsResponse);
				}
				return nResult;
			}
			else
			{
				if (CarrierVersion == "F3")
				{
					return 1;
				}
				WebRequester1 r = new WebRequester1(szCarrierCode, TransactionID);
				CookieCollection Cookies = null;
				string page = r.SEND(URLs[0], nTimeout, WebRequester1.Send.GET, ref Cookies);
				szTermsResponse = ParseTermsPage(page);
				return szTermsResponse == "" ? WebFareErrors.ERR_UNABLE_TO_GET_TERMS : 1;
			}
		}



		protected override string ParseTermsPage(string szTermsPage)
		{
			string szResponse = "";
			szTermsPage = GetValueRegex(szTermsPage, @"<div class=""container public\s*"">(.*?)<script>", 1);
			szResponse = ClearString(szTermsPage);
			return szResponse;
		}

		public string ClearString(string szString)
		{
			szString = HttpUtility.HtmlDecode(szString);
			szString = Regex.Replace(szString, "<script.*?</script>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
			szString = Regex.Replace(szString, "<.*?>", "", RegexOptions.IgnoreCase | RegexOptions.Multiline);
			ClearResponseString(ref szString);
			szString = TranslateSpecialCharacter(szString);
			return szString;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		protected override int GetPluginRouting(string CarrierURL, string CarrierCode, string TransactionID, string Origin, string Destination, ref ArrayList Responses, int nTimeout, string[] PluginSpecifics, Agent[] Agents)
		{
			try
			{
				CarrierConfigData configData = PluginConfigData.GetCarrierConfigData(CarrierCode, null);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				WebRequester1 req = new WebRequester1(CarrierCode, TransactionID);
				CookieCollection Cookies = null;
				string szContent = "";

				string szUrl = "https://api.transavia.com/v3/routes";
				req.AddToSpecialHeaders("apikey", new string[] { "PZ5e4lPV0eg9wyKhepSTXbtXoTEllax9" });   // or "64c3668b79c240b4982adbea2a36ec91"
				req.Accept = "application/json";

				int i = 0;
				while (szContent == "" && i < 3)
				{
					if (i > 0)
						Thread.Sleep(5000);
					szContent = req.SEND(szUrl, nTimeout, WebRequester1.Send.GET, ref Cookies);
					i++;
				}
				string[] Origins = Regex.Split(szContent, @"id.\:.([A-Z]{3})-([A-Z]{3}).,", RegexOptions.Singleline | RegexOptions.IgnoreCase);
				for (int j = 1; j < Origins.Length; j += 3)
					Responses.Add(new Routing() { CarrierCode = CarrierCode, OriginCode = Origins[j], DestinationCode = Origins[j + 1] });

				if (Responses.Count > 0)
					return Responses.Count;
			}
			catch (System.Exception ex)
			{
				LogWriter.AddToLog(CarrierCode + "|error|" + TransactionID, ex.ToString());
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_ROUTING;
		}



		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetFareRule(string CarrierURL, string CarrierCode, string TransactionID, string fareID, out string ruleResponse, int nTimeout, string languageCode, string[] PluginSpecifics, Agent AgentID)
		{
			ruleResponse = "";
			SessionData sessionData = null;
			CarrierConfigData configData = null;
			try
			{
				string[] FareID = ParseFareIdentifier(fareID);
				configData = PluginConfigData.GetCarrierConfigData(CarrierCode, AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				string fareKey = GetValueRegex(fareID, @"FAREKEY=(.*?)[,@]", 1);
				// get rule from cache
				ruleResponse = GetRule(CarrierCode, "EN", fareKey);
				// get rule from API
				if (string.IsNullOrWhiteSpace(ruleResponse))
				{
					// Login
					/*
					sessionData = APIConnection.Login(configData, TransactionID, InBooking);
					if (sessionData == null)
						return WebFareErrors.ERR_UNABLE_TO_LOGIN;

					object rulesRS = APIConnection.APICall(configData, TransactionID, "Rules", fareKey, nTimeout, ref sessionData, 1, "");
					if (rulesRS is NDAPI.IJsonResponseOfIListOfFareRule && (rulesRS as NDAPI.IJsonResponseOfIListOfFareRule)?.Data?.ElementAtOrDefault(0) != null)
						ruleResponse = string.Join(", ", (rulesRS as NDAPI.IJsonResponseOfIListOfFareRule).Data.Select(r => r.Content).ToArray());
					else if (rulesRS is string)
						ruleResponse = rulesRS as string;
					*/
				}
			}
			catch (Exception ex)
			{
				LogWriter.AddToLog(CarrierCode + "|error|" + TransactionID, ex.ToString());
			}
			finally
			{
				if (sessionData != null)
				{
					// Logout
//					APIConnection.Logout(configData, sessionData, TransactionID, InBooking);
				}
			}

			return 1;
		}


		///********************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetPaymentMethods(string szCarrierUrl, string szCarrierCode, string TransactionID, DetailRequest Request, out PaymentMethod[] PaymentResponses, int nTimeout, WebFareCacheGlobal Cache, string[] PluginSpecifics, bool bSecure, int nEvaluatedPayment)
		{
			int nResult = WebFareErrors.ERR_UNABLE_TO_GET_PAYMENTS;
			PaymentResponses = null;

			if (string.IsNullOrEmpty(Request.FareIdentifier))
				return WebFareErrors.ERR_INVALID_FARE_ID;
			/*
						if (Cache != null)
						{
							// Create cache location string:
							string szCache = Request.LanguageCode + "@" + Request.CurrencyCode + "@";
							nResult = Cache.GetPaymentMethods(szCarrierCode, szCache, out PaymentResponses);
							if (nResult == WebFareErrors.CACHE_IS_EXPIRED)
							{
								nResult = GetPluginPaymentMethods(szCarrierUrl, szCarrierCode, TransactionID, Request, nTimeout, out PaymentResponses, PluginSpecifics, bSecure, nEvaluatedPayment);
								Cache.FillPaymentMethods(szCarrierCode, szCache, PaymentResponses);
							}
						}
						else
						*/
			nResult = GetPluginPaymentMethods(szCarrierUrl, szCarrierCode, TransactionID, Request, nTimeout, out PaymentResponses, PluginSpecifics, bSecure, nEvaluatedPayment);
			return nResult;
		}


		protected override int GetPluginPaymentMethods(string CarrierUrl, string CarrierCode, string TransactionID, DetailRequest Request, int nTimeout, out PaymentMethod[] PaymentResponses, string[] PluginSpecifics, bool bSecure, int nEvaluatedPayment)
		{
			PaymentResponses = null;
			SessionData sessionData = null;
			CarrierConfigData configData = null;
			try
			{
				configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;
/*
				if (Request.FlightIdentifiers?.ElementAtOrDefault(0) == null || !Request.FareIdentifier.Contains("SRC=FS"))
					Request.FlightIdentifiers = ParseFlightIDsFromFareID(Request.FareIdentifier);

				FaresRequestPassenger[] paxes = Request.FareIdentifier.Split('|')[4].Split(',').Select(p => new FaresRequestPassenger(p, 1, null)).ToArray();

				// Login
				sessionData = APIConnection.Login(configData, TransactionID, InBooking);
				if (sessionData == null)
					return WebFareErrors.ERR_UNABLE_TO_LOGIN;

				// Sell
				string origCurrency = Request.FareIdentifier.Split('|')[8].Substring(0, 3);
				NDAPI.TripSellRequest sellRQ = ComposeTripSellRQ(configData, Request.FlightIdentifiers, AuxTransaviaAPI.GetPaxTypesCounts(paxes).Select(p => new NDAPI.PassengerSearchCriteria() { Type = p.Key, Count = p.Value }).ToList(), origCurrency);
				NDAPI.IJsonResponseOfBooking sellRS = APIConnection.APICall(configData, TransactionID, "Sell", sellRQ, nTimeout, ref sessionData) as NDAPI.IJsonResponseOfBooking;

				AddResponseInfo("Sell", sellRS?.Errors?.ToList(), sellRS?.Messages?.ToList(), ResponseInfo);
				if (sellRS?.Data == null)
					return WebFareErrors.ERR_UNABLE_TO_GET_PAYMENTS;

				// Get available payments
				NDAPI.IJsonResponseOfIDictionaryOfStringAndPaymentMethod paymentRS = APIConnection.APICall(configData, TransactionID, "AvailablePayments", "", nTimeout, ref sessionData) as NDAPI.IJsonResponseOfIDictionaryOfStringAndPaymentMethod;

				AddResponseInfo("AvailablePayments", paymentRS?.Errors?.ToList(), paymentRS?.Messages?.ToList(), ResponseInfo);
				if (paymentRS?.Data?.ElementAtOrDefault(0) == null)
					return WebFareErrors.ERR_UNABLE_TO_GET_PAYMENTS;
*/

				string[] FareID = ParseFareIdentifier(Request.FareIdentifier);
				PaymentResponses = ParsePaymentMethods(FareID[8].Substring(0, 3), Request.CurrencyCode, FareID[7], configData).ToArray();

				return PaymentResponses.Length;
			}
			catch
			{
			}
			finally
			{
				if (sessionData != null)
				{
					// Clear
//					NDAPI.IJsonResponse clearRS = APIConnection.APICall(configData, TransactionID, "Clear", "", nTimeout, ref sessionData) as NDAPI.IJsonResponse;
					// Logout
//					APIConnection.Logout(configData, sessionData, TransactionID, InBooking);
				}
			}

			return WebFareErrors.ERR_UNABLE_TO_GET_PAYMENTS;
		}


		static readonly Dictionary<string, string> cardTypes = new Dictionary<string, string> { { "CASH", "Cash payment" }, { "AG", "Agency payment" }, { "AF", "IFG cash payment" }, { "SE", "SEPA" }, { "AX", "American Express" }, { "AC", "American Express Consumer" }, { "VI", "Visa" }, { "VD", "Visa Debit/Delta" }, { "VE", "Visa Electron" }, { "CV", "Visa Consumer" }, { "VV", "Visa virtual" }, { "CA", "MasterCard" }, { "MD", "MasterCard Debit" }, { "CM", "Mastercard Consumer" }, { "MV", "Mastercard virtual" }, { "DC", "Diners Club" }, { "SW", "Switch/Maestro" }, { "TP", "UATP/Airplus" }, { "CB", "Carte Blanche" }, { "DS", "Discover" }, { "JB", "JCB" } };

		public static readonly Dictionary<string, string[]> carrierCards = new Dictionary<string, string[]>() {
																																															{ 
																																																"HV", new[]{ "AG::0.00", "VI::1.90", "CV::0.00", "VV::2.80", "CA::1.90", "CM::0.00", "MV::2.80", "AX::1.40", "TP::2.30", "SE::0.00" } },
																																															};

		public List<PaymentMethod> ParsePaymentMethods(string origCurrency, string destCurrency, string flightIDOut, CarrierConfigData configData)
		{
			try
			{
				List<PaymentMethod> payments = new List<PaymentMethod>();
				if ("HV".Contains(CarrierVersion))
				{

					Segment seg = GetFlightSegment(flightIDOut);
					foreach (var card in carrierCards[CarrierVersion])
					{
						string card2 = card.Split(':')[0];
						string fee = seg.CarrierCode == "TO" && !"AG,AF,SE".Contains(card2) ? "1.70" : card.Split(':')[2];
						if (card2 != "SE" || DateTime.Today.AddDays(7) < WFEDate.GetSystemDate(seg.DepartureDate))
							if ((card2 != "AF" && card2 != "CASH" && card2 != "AG") || configData.Test || !configData.GroupAccount)
								payments.Add(new PaymentMethod() { PaymentIdentifier = card2, PaymentName = cardTypes[card2], PaymentFee = new Surcharge(origCurrency, "0.00", "0.00", 0, 0, "0.00", "0.00", fee) });
					}
					return payments;
				}
			}
			catch
			{
			}
			return null;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetBoardingDetails(string szCarrierUrl, string szCarrierCode, string szTransactionID, DetailRequest Request, out BoardingDetails[] Responses, int nTimeout, WebFareCacheGlobal Cache, string[] PluginSpecifics, bool bSecure)
		{
			int nResult = WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;
			Responses = null;

			try
			{
				if (Cache != null)
				{
					string[] FareID = ParseFareIdentifier(Request.FareIdentifier);
					Segment seg = GetFlightSegment(FareID[7]);
					List<Segment> segs = GetFlightSegments(FareID[7]);
					string szCache = $"{Request.LanguageCode}@{Request.CurrencyCode}@";

					if ("VY".Contains(CarrierVersion))
					{
						szCache += $"{FareID[8].Substring(0, 3)}@{seg.DepartureCode}{seg.ArrivalCode}@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@{Request.AgentID?.Agent_ID ?? ""}@{AuxTransaviaAPI.GetValueRegex(FareID[7], @"DISC=(.*?)[,@]", 1)}";
						if (FareID[9] != "")
						{
							segs = GetFlightSegments(FareID[9]);
							szCache += $"@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@";
						}
					}
					else
					{
						szCache += $"{seg.DepartureCode}{seg.ArrivalCode}@{seg.BrandName}@{Request.AgentID?.Agent_ID ?? ""}@";
						if (!string.IsNullOrEmpty(FareID[9]))
						{
							seg = GetFlightSegment(FareID[9]);
							szCache += $"{seg.DepartureCode}{seg.ArrivalCode}@{seg.BrandName}@";
						}
					}

					nResult = Cache.GetBoardingDetails(szCarrierCode, szCache, out Responses);
					if (nResult == WebFareErrors.CACHE_IS_EXPIRED)
					{
						nResult = GetPluginBoardingDetails(szCarrierUrl, szCarrierCode, szTransactionID, Request, nTimeout, PluginSpecifics, out Responses);
						Cache.FillBoardingDetails(szCarrierCode, szCache, Responses);
					}
				}
				else
					nResult = GetPluginBoardingDetails(szCarrierUrl, szCarrierCode, szTransactionID, Request, nTimeout, PluginSpecifics, out Responses);
			}
			catch { }
			return nResult;
		}


		protected override int GetPluginBoardingDetails(string CarrierUrl, string CarrierCode, string TransactionID, DetailRequest Request, int nTimeout, string[] PluginSpecifics, out BoardingDetails[] Responses)
		{
			Responses = null;

			try
			{
				CarrierConfigData configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				ServiceRequest svRequest = new ServiceRequest(Request, null, null);
				int ret = GetPluginAdditionalServices(CarrierUrl, CarrierCode, TransactionID, svRequest, nTimeout, PluginSpecifics, out ServiceResponse[] services);

				if (ret == WebFareErrors.ERR_UNABLE_TO_GET_SERVICES)
					return WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;
				else if (ret < 0)
					return ret;

				if (Request.FlightIdentifiers?.ElementAtOrDefault(0) == null || !Request.FareIdentifier.Contains("SRC=FS"))
					Request.FlightIdentifiers = ParseFlightIDsFromFareID(Request.FareIdentifier);

				string origCurrency = Request.FareIdentifier.Split('|')[8].Substring(0, 3);
				List<Segment[]> flightsegs = GetFlightsSegments(Request.FlightIdentifiers);
				List<BoardingDetails> boardings = new List<BoardingDetails>();

				// Parse services for boarding details
				for (int leg = 1; leg <= flightsegs.Count; leg++)
				{
					int[] segIndicies = flightsegs[leg - 1].Select(s => s.SegmentID).ToArray();
					ServiceResponse svcPrio = services.FirstOrDefault(s => s.ServiceID == "PRIO" && s.SegmentIndices.SequenceEqual(segIndicies) && s.ServicePaxFees?.ElementAtOrDefault(0) != null);
					int allowPrio = svcPrio == null ? 0 : 1;

					Surcharge handbagfee = services.FirstOrDefault(s => s.ServiceID == "HBAG" && s.SegmentIndices.SequenceEqual(segIndicies) && s.ServicePaxFees?.ElementAtOrDefault(0) != null)?.ServicePaxFees[0].ServiceFee;

					List<BaggageDetails> bags = new List<BaggageDetails>();
					// 0 bag
					bags.Add(new BaggageDetails(0, allowPrio, svcPrio?.ServiceFee, new Surcharge(origCurrency), 0, 0));
					// included baggage
					int bag = 0;
					/*
					int.TryParse(GetValueRegex(Request.FlightIdentifiers[leg - 1], @"FB=(.*?)[@,]", 1), out int bag);
					if (bag > 0)
						bags.Add(new BaggageDetails(1, allowPrio, svcPrio?.ServiceFee, new Surcharge(origCurrency), bag, bag));
					*/
					// first bag
					double firstPrice = 0;
					/*
					if (svcFirstBag[leg - 1] != null)
					{
						int.TryParse(GetValueRegex(svcFirstBag[leg - 1].ServiceText, @"(\d\d)kg", 1), out bag);
						if (bag > 0)
						{
							bags.Add(new BaggageDetails(1, allowPrio, new Surcharge(svcPrios[leg - 1]?.ServiceFee) { Reserved = svcPrios[leg - 1].Reserved }, new Surcharge(svcFirstBag[leg - 1].ServiceFee) { Reserved = svcFirstBag[leg - 1].Reserved }, bag, bag));
							firstPrice = StrToDouble2(svcFirstBag[leg - 1].ServiceFee.EquivAmount);
						}
					}
					*/
					// extra weights
					ServiceResponse[] svcExtraWeights = services.Where(s => "1P15,1P20,1P25,1P30,1P40,1P50".Contains(s.ServiceID) && s.SegmentIndices.SequenceEqual(segIndicies) && s.ServicePaxFees?.ElementAtOrDefault(0) != null).ToArray();
					foreach (ServiceResponse svcEx in svcExtraWeights)
					{
						int.TryParse(GetValueRegex(svcEx.ServiceID, @"P(\d\d)", 1), out int bag2);
						if (bag2 > 0 /*&& bag2 != bag*/)
							bags.Add(new BaggageDetails(/*bag*/ + bag2 > 32 ? 2 : 1, allowPrio, allowPrio == 0 ? null : new Surcharge(svcPrio?.ServiceFee) { Reserved = svcPrio?.Reserved }, new Surcharge(CreateSurcharge(origCurrency, Request.CurrencyCode, firstPrice + StrToDouble2(svcEx.ServicePaxFees[0].ServiceFee.EquivAmount))) { Reserved = svcEx.Reserved }, Math.Min(32, bag2), bag + bag2, 0));
					}
					boardings.Add(new BoardingDetails() { LegIndex = leg, CheckInType = 1, SameCheckinForAllPassenger = 1, BaggagePieces = bags.OrderBy(b => b.MaxTotalWeight).ToArray(), HandBaggageFee = handbagfee });
					boardings.Add(new BoardingDetails() { LegIndex = leg, CheckInType = 2, SameCheckinForAllPassenger = 1, BaggagePieces = bags.OrderBy(b => b.MaxTotalWeight).ToArray(), HandBaggageFee = handbagfee });
				}

				Responses = boardings.ToArray();
				return Responses.Length;
			}
			catch (Exception ex)
			{
				LogWriter.AddToLog(CarrierCode, "Error", TransactionID, ex.ToString());
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;

		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetSeatMaps(string CarrierUrl, string CarrierCode, string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, int nTimeout, string[] PluginSpecifics)
		{
			Responses = null;
			SessionData sessionData = null;
			CarrierConfigData configData = null;
			string JWTtokenShopping = "";
			string[] flightIDs = null;
			string origCurrency = "";
			string destCurrency = "";
			string sessionreq = "";
			SeatMapPassenger[] paxes = null;
			int[] paxNum = new int[] { 0, 0, 0 };
			int ret = 0;
			string rawresp;
			HVShoppingAPI.SessionEnvelope shoppingSession = null;
			HVShoppingAPI.SessionEnvelope shoppingcart = null;

			try
			{
				configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.BookingID?.AgentID ?? Request.FareID?.AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				if (!string.IsNullOrEmpty(Request.BookingID?.ConfirmationKey))
				{
					ret = BookTransaviaAPI.LoadBookingIntoSession(configData, CarrierCode, TransactionID, nTimeout, Request.BookingID.ConfirmationKey, out JWTtokenShopping, out shoppingSession, out shoppingcart);
					if (ret < 0)
						return ret;

					ret = BookTransaviaAPI.ParsePNR(configData.CarrierVersion, Request.BookingID.CurrencyCode, shoppingcart, out PNR ResponsePNR, out string[] _);
					flightIDs = ResponsePNR.Flights.Select(f => f.FlightIdentifyer).ToArray();
					origCurrency = ResponsePNR.Currency;
					destCurrency = Request.BookingID.CurrencyCode;
					paxes = ResponsePNR.Passengers.Select(p => new SeatMapPassenger() { PassType = p.PassType, DOB = p.DOB }).ToArray();
				}
				else if (!string.IsNullOrEmpty(Request.FareID?.FareIdentifier))
				{
					// pre booking services
					if (Request.FareID.FlightIdentifiers?.ElementAtOrDefault(0) == null || !Request.FareID.FareIdentifier.Contains("SRC=FS"))
						Request.FareID.FlightIdentifiers = ParseFlightIDsFromFareID(Request.FareID.FareIdentifier);

					if (Request.Passengers?.ElementAtOrDefault(0) == null && !string.IsNullOrWhiteSpace(Request.FareID?.FareIdentifier))
						Request.Passengers = Request.FareID.FareIdentifier.Split('|')[4].Split(',').Select(p => new SeatMapPassenger(p, null)).ToArray();

					flightIDs = Request.FareID.FlightIdentifiers;
					origCurrency = Request.FareID?.FareIdentifier.Split('|')?.ElementAtOrDefault(8)?.Substring(0, 3);
					destCurrency = Request.FareID.CurrencyCode ?? origCurrency;
					sessionreq = "{}";  // new session
					Request.Passengers.ToList().ForEach(p => { paxNum[p.PassType == "ADT" ? 0 : (p.PassType == "CHD" ? 1 : 2)]++; });
					paxes = Request.Passengers;

					// get ShoppingAPI JWT
					APIConnection.APICall(configData, TransactionID, "JWT", "shopping", nTimeout, ref JWTtokenShopping, out rawresp, 0);
					if (string.IsNullOrWhiteSpace(JWTtokenShopping))
						return WebFareErrors.ERR_INVALID_AGENT;

					// Create shopping session
					shoppingSession = APIConnection.APICall(configData, TransactionID, "CreateSession", sessionreq, nTimeout, ref JWTtokenShopping, out rawresp, 0) as HVShoppingAPI.SessionEnvelope;
					if (string.IsNullOrWhiteSpace(shoppingSession?.Data?.SessionId))
						return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;

					// Add flights to cart
					HVShoppingAPI.SelectFlightsRequest selectFlightRQ = ComposeSelectFlightRQ(configData, flightIDs, paxNum);
					HVShoppingAPI.SessionEnvelope cart = APIConnection.APICall(configData, TransactionID, "SelectFlight", selectFlightRQ, nTimeout, ref JWTtokenShopping, out rawresp, 0, "", "", $"SESSIONID={shoppingSession.Data.SessionId}") as HVShoppingAPI.SessionEnvelope;
					if (cart?.Data?.Flights == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;
				}


				// get seatmap per segment
				List<Segment[]> segments = GetFlightsSegments(flightIDs, true);
				List<Segment> allSegs = segments.SelectMany(s => s).ToList();
				HVShoppingAPI.SeatsEnvelope[] smaps = new HVShoppingAPI.SeatsEnvelope[allSegs.Count];

				for (int i = 0; i < allSegs.Count; i++)
					smaps[i] = APIConnection.APICall(configData, TransactionID, "GetSeat", "", nTimeout, ref JWTtokenShopping, out rawresp, 0, "", "", allSegs[i].Extensions + $",SESSIONID={shoppingSession.Data.SessionId}") as HVShoppingAPI.SeatsEnvelope;

				// Parse seatmaps
				ret = ParseSeatMaps(configData, origCurrency, destCurrency, flightIDs, smaps, paxes, out List<SeatMap> seatMaps);
				if (ret < 0)
					return ret;

				Responses = seatMaps.ToArray();

				return Responses.Length;
			}
			catch (Exception ex)
			{
				WebFareBasePlugin.AddErrorToResponseInfo(ResponseInfo, ex.ToString());
			}
			finally
			{
				if (!string.IsNullOrWhiteSpace(shoppingSession?.Data?.SessionId))
				{
					// Clear
					APIConnection.APICall(configData, TransactionID, "DeleteSession", shoppingSession.Data.SessionId, nTimeout, ref JWTtokenShopping, out string rresp, 0);
					// Logout
					//					APIConnection.Logout(configData, sessionData, TransactionID, InBooking);
				}
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;
		}


		public static int ParseSeatMaps(CarrierConfigData configData, string origCurrency, string destCurrency, string[] flightIDs, HVShoppingAPI.SeatsEnvelope[] smaps, SeatMapPassenger[] paxes, out List<SeatMap> seatMaps)
		{
			seatMaps = new List<SeatMap>();

			try
			{
				List<Segment> segs = AuxTransaviaAPI.GetFlightsSegments(flightIDs, true).SelectMany(s => s).ToList();
				if (segs == null || segs.Count != smaps.Length)
					return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;

				for (int i = 0; i < smaps.Length; i++)
				{
					if (smaps[i].Data?.Seats?.ElementAtOrDefault(0) == null)
						continue;

					List<SeatMapPrice> prices = new List<SeatMapPrice>();
					List<SeatMapRow> rows = new List<SeatMapRow>();
					int prIdx = 1;
					
					foreach (HVShoppingAPI.Seat seat in smaps[i].Data.Seats)
					{
						string column = Regex.Replace(seat.SeatDesignator, @"\d", "");
						if (string.IsNullOrWhiteSpace(column) || !int.TryParse(Regex.Replace(seat.SeatDesignator, @"\D", ""), out int row))
							continue;

						SeatMapRow smrow = rows.FirstOrDefault(r => r.SeatRow == row);
						if (smrow == null)
						{
							smrow = new SeatMapRow() { SeatRow = row, Seats = new SeatDetail[0] };
							rows.Add(smrow);
						}

						SeatMapPrice smp = null;
						if (seat.Price?.Amount != null)
						{
							string price = seat.Price.Amount.ToString("F2", nfi);
							smp = prices.FirstOrDefault(p => p.Reserved == price);
							if (smp == null)
							{
								prices.Add(smp = new SeatMapPrice() 
								{ 
									PriceIndex = prIdx++,
									Reserved = price,
									SeatReservationPaxFee = paxes.Select(p => new SeatMapSurcharge() 
									{
										Passenger = p, 
										SeatReservationFee = CreateSurcharge(origCurrency, destCurrency, (double)seat.Price.Amount) 
									}).ToArray(),
								});
							}
						}

						SeatDetail sd = new SeatDetail()
						{
							SeatColumn = column,
							PriceIndex = smp?.PriceIndex ?? 0,
							Availability = seat.SeatStatus == HVShoppingAPI.SeatStatus.Open ? 1 : 0,
							Characteristic = (seat.SeatProperties.ChildAllowed ? "Child allowed," : "") + (seat.SeatProperties.IsWingSeat ? SEAT_ROW_OVERWING + "," : "") + (seat.SeatProperties.IsAisleSeat ? SEAT_SEAT_AISLE + "," : "") + (seat.SeatProperties.IsWindowSeat ? SEAT_SEAT_WINDOW + "," : "") +
								(seat.SeatProperties.IsEmergencyExit ? SEAT_SEAT_EXIT + "," : "") + (seat.SeatProperties.HasExtraLegRoom ? SEAT_SEAT_EXTRA_LEG + "," : ""),
							RestrictedSeat = seat.SeatProperties.ChildAllowed ? 0 : 1,
							Reserved = "SEATREF=" + seat.SeatReference + ",",
#if DEBUG
							Extensions = "SEATREF=" + seat.SeatReference + ","
#endif
						};

						smrow.Seats = smrow.Seats.Append(sd).ToArray();

					}

					seatMaps.Add(new SeatMap()
					{
						SegmentIndex = i + 1,
						FlightIdentifier = flightIDs[i],
						SeatSurcharges = prices.ToArray(),
						SeatMapRows = rows.ToArray(),
						Extensions = $"FLIGHTID={smaps[i].Data.FlightId}"
					});
				}
				return seatMaps.Count;
			}
			catch
			{ 
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetAdditionalServices(string CarrierUrl, string CarrierCode, string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, int nTimeout, WebFareCacheGlobal Cache, string[] PluginSpecifics)
		{
			int nResult = WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
			Responses = null;

			if (Cache != null && !string.IsNullOrEmpty(Request.FareID?.FareIdentifier) && string.IsNullOrEmpty(Request.BookingID?.ConfirmationKey))
			{
				string[] FareID = ParseFareIdentifier(Request.FareID.FareIdentifier);
				Segment seg = GetFlightSegment(FareID[7]);
				List<Segment> segs = GetFlightSegments(FareID[7]);
				string szCache = $"{Request.FareID?.LanguageCode}@{Request.FareID.CurrencyCode}@";
				if ("VY".Contains(CarrierVersion))
				{
					szCache += $"{FareID[8].Substring(0, 3)}@{seg.DepartureCode}{seg.ArrivalCode}@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@{Request.FareID.AgentID?.Agent_ID ?? ""}@{AuxTransaviaAPI.GetValueRegex(FareID[7], @"DISC=(.*?)[,@]", 1)}";
					if (FareID[9] != "")
					{
						segs = GetFlightSegments(FareID[9]);
						szCache += $"@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@";
					}
				}
				else
				{
					szCache += $"{seg.DepartureCode}{seg.ArrivalCode}@{seg.BrandName}@{Request.FareID.AgentID?.Agent_ID ?? ""}@";
					if (!string.IsNullOrEmpty(FareID[9]))
					{
						seg = GetFlightSegment(FareID[9]);
						szCache += $"{seg.DepartureCode}{seg.ArrivalCode}@{seg.BrandName}@";
					}
				}
				nResult = Cache.GetAdditionalServices(CarrierCode, szCache, out Responses);
				if (nResult == WebFareErrors.CACHE_IS_EXPIRED)
				{
					nResult = GetPluginAdditionalServices(CarrierUrl, CarrierCode, TransactionID, Request, nTimeout, PluginSpecifics, out Responses);
					Cache.FillAdditionalServices(CarrierCode, szCache, Responses);
				}
			}
			else
				nResult = GetPluginAdditionalServices(CarrierUrl, CarrierCode, TransactionID, Request, nTimeout, PluginSpecifics, out Responses);
			return nResult;
		}



		protected override int GetPluginAdditionalServices(string CarrierUrl, string CarrierCode, string TransactionID, ServiceRequest Request, int nTimeout, string[] PluginSpecifics, out ServiceResponse[] Responses)
		{
			Responses = null;
			CarrierConfigData configData = null;
			SessionData sessionData = null;
			List<ServiceResponse> services = new List<ServiceResponse>();
			int ret = WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
			List<ServiceRequestPassenger> paxes = new List<ServiceRequestPassenger>();
			string[] flightIDs = null;
			string origCurrency = "";
			string destCurrency = "";
			string JWTtoken = "";
			string JWTtokenShopping = "";
			HVShoppingAPI.SessionEnvelope shoppingSession = null;
			HVShoppingAPI.SessionEnvelope shoppingcart = null;

			try
			{
				configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.FareID == null ? Request.BookingID?.AgentID : Request.FareID.AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				if (!string.IsNullOrEmpty(Request.BookingID?.ConfirmationKey))
				{
					ret = BookTransaviaAPI.LoadBookingIntoSession(configData, CarrierCode, TransactionID, nTimeout, Request.BookingID.ConfirmationKey, out JWTtokenShopping, out shoppingSession, out shoppingcart);
					if (ret < 0)
						return ret;

					ret = BookTransaviaAPI.ParsePNR(configData.CarrierVersion, Request.BookingID.CurrencyCode, shoppingcart, out PNR ResponsePNR, out string[] _);
					flightIDs = ResponsePNR.Flights.Select(f => f.FlightIdentifyer).ToArray();
					origCurrency = ResponsePNR.Currency;
					destCurrency = Request.BookingID.CurrencyCode;
					paxes = ResponsePNR.Passengers.Select(p => new ServiceRequestPassenger() { PassType = p.PassType, DOB = p.DOB }).ToList();
				}
				else if (!string.IsNullOrEmpty(Request.FareID?.FareIdentifier))
				{
					// pre booking services
					if (Request.FareID.FlightIdentifiers?.ElementAtOrDefault(0) == null || !Request.FareID.FareIdentifier.Contains("SRC=FS"))
						Request.FareID.FlightIdentifiers = ParseFlightIDsFromFareID(Request.FareID.FareIdentifier);

					if (Request.Passengers?.ElementAtOrDefault(0) == null && !string.IsNullOrWhiteSpace(Request.FareID?.FareIdentifier))
						Request.Passengers = Request.FareID.FareIdentifier.Split('|')[4].Split(',').Select(p => new ServiceRequestPassenger(p, null)).ToArray();

					flightIDs = Request.FareID.FlightIdentifiers;
					origCurrency = Request.FareID?.FareIdentifier.Split('|')?.ElementAtOrDefault(8)?.Substring(0, 3);
					destCurrency = Request.FareID.CurrencyCode ?? origCurrency;
					paxes = Request.Passengers.ToList();
				}

				// get FlightAPI JWT
				APIConnection.APICall(configData, TransactionID, "JWT", "flight", nTimeout, ref JWTtoken, out string rawresp, InBooking ? 1 : 0);
				if (string.IsNullOrWhiteSpace(JWTtoken))
					return WebFareErrors.ERR_INVALID_AGENT;

				// get ProductAvailability per segment
				List<Segment[]> segments = GetFlightsSegments(flightIDs, true);
				List<Segment> allSegs = segments.SelectMany(s => s).ToList();
				HVFlightAPI.ProductAvailabilityListEnvelope[] products = new HVFlightAPI.ProductAvailabilityListEnvelope[allSegs.Count];

				for (int i = 0; i < allSegs.Count; i++)
					 products[i] = APIConnection.APICall(configData, TransactionID, "Product", allSegs[i].BrandName, nTimeout, ref JWTtoken, out rawresp, InBooking ? 1 : 0, "", "", AuxTransaviaAPI.GetValueRegex(allSegs[i].Extensions, @"FLIGHTID=(.*?)$")) as HVFlightAPI.ProductAvailabilityListEnvelope;

				// Parse services
				ret = ParseServices(configData, origCurrency, destCurrency, flightIDs, paxes, products, out services);

				if (services?.ElementAtOrDefault(0) != null)
				{
					//services = services.OrderBy(x => x.ServiceType).ToList();
					Responses = services.ToArray();
				}

				return services.Count;
			}
			catch (Exception ex)
			{
				WebFareBasePlugin.AddErrorToResponseInfo(ResponseInfo, ex.ToString());
			}
			finally
			{
				if (sessionData != null)
				{
					if (!string.IsNullOrWhiteSpace(shoppingSession?.Data?.SessionId))
					{
						// Clear
						APIConnection.APICall(configData, TransactionID, "DeleteSession", shoppingSession.Data.SessionId, nTimeout, ref JWTtoken, out string rresp, InBooking ? 1 : 0);
					}
				}
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
		}

		public static int ParseServices(CarrierConfigData configData, string origCurrency, string destCurrency, string[] flightIDs, List<ServiceRequestPassenger> paxes, HVFlightAPI.ProductAvailabilityListEnvelope[] ssrRS, out List<ServiceResponse> services)
		{
			services = new List<ServiceResponse>();

			try
			{
				List<Segment[]> segs = AuxTransaviaAPI.GetFlightsSegments(flightIDs);
				if (segs == null || segs.Count != ssrRS.Length || ssrRS.Any(s => s?.Data == null))
					return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;

				// Cycle of segments
				for (int i = 0; i < ssrRS.Length; i++)
				{
					foreach (HVFlightAPI.ProductAvailability ssr in ssrRS[i].Data)
					{
						if (ssr.AvailabilityCount > 0)
						{
							services.Add(new ServiceResponse()
							{
								ServiceCode = ssr.Code, 
								ServiceID = GetServiceID(configData.CarrierVersion, ssr.Code),
								ServiceText = string.IsNullOrWhiteSpace(ssr.Description) ? GetServiceText(configData.CarrierVersion, ssr.Code) : ssr.Description,
								SegmentIndices = new int[] { i + 1 },
								ServiceType = GetServiceType(configData.CarrierVersion, ssr.Code),
								ServicePaxFees = paxes?.ElementAtOrDefault(0) == null ? null : paxes.Where(p => p.PassType != "INF").Select(p => new ServicePaxPrice()
								{
									PassType = p.PassType,
									DOB = p.DOB,
									ServiceFee = new Surcharge(origCurrency, CurrencyConverter.TranslateCurrency(ssr.Price.Amount.ToString("F2", nfi), origCurrency, destCurrency), ssr.Price.Amount.ToString("F2", nfi)),
								}).ToArray(),
#if DEBUG
								Extensions = GetValueRegex(flightIDs[i], @"@.*?FLIGHTID=(.*?)[,@]"),
#endif
								Reserved = GetValueRegex(flightIDs[i], @"@.*?FLIGHTID=(.*?)[,@]")
							});
						}
					}
				}
			}
			catch
			{
				return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
			}

			return services.Count;
		}


		public static ServiceBase.ServiceTypeEnum GetServiceType(string carrierVersion, string serviceCode)
		{
			try
			{
				if (carrierVersion == "HV")
				{
					if (serviceCode.StartsWith("5B"))
						return ServiceBase.ServiceTypeEnum.Service_Baggage;
					else if (serviceCode.EndsWith("ML"))
						return ServiceBase.ServiceTypeEnum.Service_Meal;
					else if (",CLUG,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage;
					else if ("FLEX" == serviceCode)
						return ServiceBase.ServiceTypeEnum.Service_Change;
					else if (",SEAT,STSD,STPR,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_Seat;
					else if (",ACHN,CHFY,CHFP,CHFM,WCIN,MCIN,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_Checkin;
					else if (",EXML,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_Meal;
					else if (",ZCHG,CXLD,CHNG,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_Change;
					else if (",WCHC,WCHR,WCHS,WCLB,WCMP,WCBW,WCBD,SMBD,SMBW,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_TravelService;
					else if (",PETC,AVIH,SVAN,".Contains("," + serviceCode + ","))
						return ServiceBase.ServiceTypeEnum.Service_Pet;
				}
			}
			catch { }
			return ServiceBase.ServiceTypeEnum.Service_Other;
		}


		public static string GetServiceID(string carrierVersion, string serviceCode)
		{
			try
			{
				if (carrierVersion == "HV")
				{
					if (",5B15,5B20,5B25,5B30,5B40,5B50,".Contains("," + serviceCode + ","))
						return serviceCode.Replace("5B", "1P");
					else if (serviceCode == "CLUG")
						return "HBAG";
				}
			}
			catch { }
			return serviceCode;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public static string GetServiceText(string carrierVersion, string ssrCode)
		{
			if (carrierVersion == "HV")
			{
				Dictionary<string, string> dic = new Dictionary<string, string>()
				{
					{ "BIKE", "Bike" },
					{ "GOLF", "Golf Equipment" },
					{ "FISH", "Fish Equipment" },
					{ "DELT", "Hang Glider" },
					{ "SURF", "Surfboard and all others" },
					{ "DIVE", "Dive Equipment" },
					{ "SKIS", "Wintersport Equipment" },
					{ "5B15", "Hold Luggage max 15 kg" },
					{ "5B20", "Hold Luggage max 20 kg" },
					{ "5B25", "Hold Luggage max 25 kg" },
					{ "5B30", "Hold Luggage max 30 kg" },
					{ "5B40", "Hold Luggage max 40 kg" },
					{ "5B50", "Hold Luggage max 50 kg" },
					{ "CLUG", "Guaranteed handluggage in cabin" },
					{ "PETC", "Pet in Cabin" },
					{ "AVIH", "Animal in Hold" },
					{ "FLEX", "FLEX product" },
					{ "DPNA", "Passenger with disabilities" },
					{ "AOXY", "Airline Supplied Oxygen" },
					{ "BLND", "Blind Passenger" },
					{ "DEAF", "Deaf Passenger" },
					{ "MEQT", "Medical Equipment" },
					{ "UMNR", "Unaccompanied Minor" },
					{ "SVAN", "Passenger with service animal" },
					{ "PPOC", "Personal Portable Oxygen Concentrator" },
					{ "WCHC", "Wheelchair Cabin" },
					{ "WCHR", "Wheelchair Ramp" },
					{ "WCHS", "Wheelchair Steps" },
					{ "WCLB", "Wheelchair Lithium Battery" },
					{ "WCMP", "Wheelchair Manual Power" },
					{ "WCBW", "Wheelchair Wet Battery" },
					{ "WCBD", "Wheelchair Dry Battery" },
					{ "SMBW", "Scootmobile Wet Battery" },
					{ "SMBD", "Scootmobile Dry Battery" },
				};
				if (dic.ContainsKey(ssrCode))
					return dic[ssrCode];
			}
			return "";
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetSummaryPage(string szCarrierURL, string szCarrierCode, string szTransactionID, SummaryRequest Request, out string LinkToSummaryPage, int nTimeout, string[] PluginSpecifics)
		{

			LinkToSummaryPage = szCarrierURL;
			return 0;
		}


		///************************************************************************************************
		/// 
		/// ********************************************************************************************        
		public static ResponseFare GetRequestedFare(CarrierConfigData configData, string TransactionID, string currencyCode, string corpCode, string flightIDOut, string flightIDIn, string flightFareID, object passengers, int nTimeout, bool InBooking, ref SessionData sessionData, string logFile = "")
		{
			ResponseFare responseFare = null;

			try
			{
				if (passengers == null)
					passengers = new[] { new FaresRequestPassenger() { PassType = "ADT", NumberOfPassenger = 1 } };
				else if (passengers is string)
					passengers = new[] { new FaresRequestPassenger() { PassType = passengers as string, NumberOfPassenger = 1 } };

				List<ResponseFare> responses = new List<ResponseFare>();
				GetFaresTransaviaAPI GetFares = StartNewGetFares(configData, TransactionID, "EN", currencyCode, corpCode, flightIDOut, flightIDIn, flightFareID, passengers, nTimeout, ref responses);
				if (responses.Count == 0)
					return null;

				sessionData = GetFares.SessionData;
				bool Oneway = string.IsNullOrEmpty(flightIDIn);
				Flight[] f = new Flight[2];
				List<Segment> segsOut = GetFlightSegments(flightIDOut);
				List<Segment> segsIn = GetFlightSegments(flightIDIn);

				var fs = (from ResponseFare fare in responses
									from Flight fo in fare.FlightsOut
									where fo.Segments.Length == segsOut.Count && segsOut.Where((x, i) => i < fo.Segments.Length && x.DepartureCode == fo.Segments[i].DepartureCode && x.ArrivalCode == fo.Segments[i].ArrivalCode && x.FlightNumber == fo.Segments[i].FlightNumber && x.BrandName == fo.Segments[i].BrandName && x.OperatingCarrier == fo.Segments[i].OperatingCarrier && x.Farebase == fo.Segments[i].Farebase && (x.BookingClass == fo.Segments[i].BookingClass)).Count() == segsOut.Count
									from Flight fi in (Oneway ? fare.FlightsOut : fare.FlightsIn)
									where Oneway || fi.Segments.Length == segsIn.Count && segsIn.Where((x, i) => i < fi.Segments.Length && x.DepartureCode == fi.Segments[i].DepartureCode && x.ArrivalCode == fi.Segments[i].ArrivalCode && x.FlightNumber == fi.Segments[i].FlightNumber && x.BrandName == fi.Segments[i].BrandName && x.OperatingCarrier == fi.Segments[i].OperatingCarrier && x.Farebase == fi.Segments[i].Farebase && (x.BookingClass == fi.Segments[i].BookingClass)).Count() == segsIn.Count
									select new { f = responseFare = fare, o = f[0] = fo, i = f[1] = fi }).FirstOrDefault();

				if (f[0] == null)
					return null;
				string OfferIDOut = f[0].Reserved;
				string OfferIDIn = Oneway ? "" : f[1].Reserved;
				string discount = GetValueRegex(f[0].FlightIdentifyer, @"DISC=(.*?)[,@]", 1);
				//DISC=... | OfferIDOut_Ownercode;OfferItemIDsOut : paxrefs | flightout;segsOut | OfferIDIn_Ownercode;OfferItemIDsIn : paxrefs | flightin;segsIn
				responseFare.Reserved = BuildJSON(
					discount != "" ? "C" : "", "DISC", discount,
					"S", "out", OfferIDOut.Substring(1, OfferIDOut.Length-2),
					"ES", "", "",
					string.IsNullOrWhiteSpace(OfferIDIn) ? "" : "S", "in", string.IsNullOrWhiteSpace(OfferIDIn) ? "" :OfferIDIn.Substring(1, OfferIDIn.Length - 2),
					"ES", "", ""
				);
			}
			catch
			{ 
			}
			return responseFare;
		}


		public static GetFaresTransaviaAPI StartNewGetFares(CarrierConfigData configData, string TransactionID, string languageCode, string currencyCode, string corpCode, string flightIDOut, string flightIDIn, string flightFareID, object passengers, int nTimeout, ref List<ResponseFare> responses)
		{
			try
			{
				bool Oneway = string.IsNullOrEmpty(flightIDIn);
				var aux = new AuxTransaviaAPI();
				Segment segOut = aux.GetFlightSegment(flightIDOut);
				Segment segIn = aux.GetFlightSegment(flightIDIn);
				string[] szODs = new[] { segOut.DepartureCode, segOut.ArrivalCode, (Oneway ? "" : segIn.DepartureCode), (Oneway ? "" : segIn.ArrivalCode) };
				List<FaresRequestLeg> legs = new List<FaresRequestLeg>() { new FaresRequestLeg() { DepartureDate = segOut.DepartureDate, MultiDepartureCodes = new string[] { szODs[0] }, MultiArrivalCodes = new string[] { szODs[1] } } };
				if (!Oneway)
					legs.Add(new FaresRequestLeg() { DepartureDate = segIn.DepartureDate, MultiDepartureCodes = new string[] { szODs[2] }, MultiArrivalCodes = new string[] { szODs[3] } });

				FaresRequest req = new FaresRequest()
				{
					RequestLegs = legs.ToArray(),
					LanguageCode = languageCode,
					CurrencyCode = currencyCode,
					DepartureDateOut = segOut.DepartureDate,
					DepartureDateIn = Oneway ? null : segIn.DepartureDate,
					Agents = new[] { new Agent() { CarrierCode = configData.CarrierCode, Agent_ID = configData.AgentID, Agent_PWD = configData.Password, Agent_Name = configData.Name, Agent_FirstName = configData.POS, Agent_CompanyID = configData.CompanyID, CorporateCodes = string.IsNullOrEmpty(corpCode) ? null : corpCode.Split(',') } }
				};
				if (passengers is FaresRequestPassenger[])
					req.Paxes = (passengers as FaresRequestPassenger[]).Select(x => x).ToArray();
				else if (passengers is WebFareGeneral.Passenger[])
					req.Paxes = (passengers as WebFareGeneral.Passenger[]).Select(x => new FaresRequestPassenger() { PassType = x.PassType, DOB = x.DOB, NumberOfPassenger = 1 }).ToArray();
				else if (passengers is PassengerResponse[])
					req.Paxes = (passengers as PassengerResponse[]).Select(x => new FaresRequestPassenger() { PassType = x.PassType, DOB = x.DOB, NumberOfPassenger = 1 }).ToArray();
				req.SpecialDiscounts = GetFaresTransaviaAPI.GetSpecialDiscountCode(configData.CarrierVersion, flightIDOut);

				GetFaresTransaviaAPI GetFares = new GetFaresTransaviaAPI();
				GetFares.Init(configData.Url, configData.CarrierCode, req, nTimeout, 0, szODs, null, null, TransactionID);
				GetFares.CarrierVersion = configData.CarrierVersion;
				GetFares.ReturnOfferID = languageCode == "XX" ? false : true;
				GetFares.Execute(false);
				ArrayList FResponses = null;
				GetFares.GetResult(out FResponses);
				if (FResponses != null && FResponses.Count > 0)
				{
					responses.AddRange(FResponses.ToArray(typeof(ResponseFare)) as ResponseFare[]);
					return GetFares;
				}
			}
			catch (Exception ex)
			{
			}
			return null;
		}


		///************************************************************************************************
		/// 
		/// ********************************************************************************************
		public static HVShoppingAPI.SelectFlightsRequest ComposeSelectFlightRQ(CarrierConfigData configData, string[] flightIDs, int[] paxes)
		{
			HVShoppingAPI.SelectFlightsRequest selectFlightRQ = null;
			try
			{
				List<Segment[]> segs = GetFlightsSegments(flightIDs, true);
				selectFlightRQ = new HVShoppingAPI.SelectFlightsRequest()
				{
					Flights = segs.Select(s => new HVShoppingAPI.Flight() { FlightId = AuxTransaviaAPI.GetValueRegex(s.FirstOrDefault().Extensions, "FLIGHTID=(.*?)(,|$)", 1), FareClass = s.FirstOrDefault().BookingClass, FareCode = s.FirstOrDefault().Farebase }).ToArray(),
					AdultCount = paxes[0],
					ChildCount = paxes[1],
					InfantCount = paxes[2]
				};
			}
			catch { }

			return selectFlightRQ;
		}
	}


	public class WebFareGetTaxes : WebFareGetTaxBase
	{
		protected override int GetTaxes(ref ResponseFare Fare, string szCarrierUrl, int nTimeout, string[] PluginSpecifics, CookieCollection Cookies)
		{
			int nGetTaxResult = 1;
			return nGetTaxResult;
		}
	}
}