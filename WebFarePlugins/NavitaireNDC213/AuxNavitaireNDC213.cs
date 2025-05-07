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
using System.Threading;
using System.Threading.Tasks;
using WebFareCache;
using WebFareGeneral;
using LogFileWriter;
using WebFarePlugin.NDC213;

namespace WebFarePlugin.NavitaireNDC213
{

	public class AuxNavitaireNDC213 : WebFareBaseAux
	{

		static Dictionary<string, string> CondorRoutes = null;

		public static bool IsLongHaul(string dep, string arr)
		{
			return CondorRoutes != null && CondorRoutes.ContainsKey(dep + arr) && CondorRoutes[dep + arr].EndsWith("L");
		}

		static string USA = "EZE JFK PUJ LAX SFO BOS EWR ORD LOS MIA IAH YEG YHZ YLW YMX YQM YQX YUL YVR YXY YYC YYJ YYZ ANC BWI BET ";

		public static bool IsApis(string airportCode)
		{
			return USA.Contains(airportCode);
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


		public static List<Segment> GetFlightSegments(string[] flightIDs)
		{
			try
			{
				List<Segment> segs = new List<Segment>();
				foreach (string fid in flightIDs)
					if (!string.IsNullOrWhiteSpace(fid))
						segs.AddRange(GetFlightSegments(fid));

				int i = 0;
				segs.ForEach(x => x.SegmentID = ++i);
				return segs;
			}
			catch
			{
			}

			return null;
		}

		static ConcurrentDictionary<string, string> FareRules = new ConcurrentDictionary<string, string>();

		public static string GetRule(string carrierCode, string languageCode, string ruleKey)
		{
			string ruleText = "";
			FareRules.TryGetValue(carrierCode + languageCode.ToUpper() + ruleKey, out ruleText);
			return ruleText;
		}


		public static string FormatXml(string xml)
		{
			string resp = "";
			try
			{
				resp = System.Xml.Linq.XElement.Parse(xml).ToString();
			}
			catch
			{
			}
			return resp;
		}

		public static void WriteToFile(string szPath, string szText)
		{
			FileStream sb = new FileStream(szPath, FileMode.Create);
			StreamWriter sw = new StreamWriter(sb);
			sw.Write(szText);
			sw.Close();
		}

		public static string GetValueRegex(string szSource, string szRegexString, int Index)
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
				if (URLs[0].ToLower().EndsWith(".pdf"))
				{
					szTermsResponse = URLs[0];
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
			szTermsPage = GetValueRegex(szTermsPage, @"<h1>(.*?)<!-- Footer", 1);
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
				CarrierConfigData CarrierInfo = PluginConfigData.GetCarrierConfigData(CarrierCode, null);
				if (CarrierInfo == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				if (CarrierInfo.CarrierVersion == "TR")
				{
					SessionData sessionData = null;
					IATA_AirlineProfileRQ airlineProfileRQ = new IATA_AirlineProfileRQ()
					{
						DistributionChain = FillDistributionChain(CarrierInfo),
						Request = new AirlineProfileRequestType()
						{
							AirlineProfileFilterCriteria = new AirlineProfileFilterCriteriaType()
							{
								AirlineProfileCriteria = new FilterAirlineProfileType[] { new FilterAirlineProfileType() { OwnerCode = CarrierInfo.CarrierVersion } }
							}
						}
					};

					IATA_AirlineProfileRS airlineProfileRS = APIConnection.APICall(CarrierInfo, TransactionID, "AirlineProfile", airlineProfileRQ, nTimeout, ref sessionData) as IATA_AirlineProfileRS;

					if ((airlineProfileRS?.Items?.FirstOrDefault(x => x is AirlineProfileResponseType) as AirlineProfileResponseType)?.AirlineProfile?.FirstOrDefault()?.AirlineProfileDataItem?.FirstOrDefault()?.OfferFilterCriteria?.ElementAtOrDefault(0) == null)
						return 0;

					OfferFilterCriteriaType[] items = (airlineProfileRS.Items.FirstOrDefault(x => x is AirlineProfileResponseType) as AirlineProfileResponseType).AirlineProfile.FirstOrDefault().AirlineProfileDataItem.FirstOrDefault().OfferFilterCriteria;

					foreach (OfferFilterCriteriaType item in items)
					{
						Responses.Add(new Routing()
						{
							CarrierCode = CarrierCode,
							OriginCode = (item.OfferFilterCriteriaChoice.Item as OfferFilterCriteriawithOriginandDestType).OfferOriginPoint.IATA_LocationCode,
							DestinationCode = (item.OfferFilterCriteriaChoice.Item as OfferFilterCriteriawithOriginandDestType).OfferDestPoint.IATA_LocationCode
						});
						Responses.Add(new Routing()
						{
							CarrierCode = CarrierCode,
							OriginCode = (item.OfferFilterCriteriaChoice.Item as OfferFilterCriteriawithOriginandDestType).OfferDestPoint.IATA_LocationCode,
							DestinationCode = (item.OfferFilterCriteriaChoice.Item as OfferFilterCriteriawithOriginandDestType).OfferOriginPoint.IATA_LocationCode
						});
					}

					return Responses.Count;
				}
				else if (CarrierInfo.CarrierVersion == "VY")
				{
					/*
					Responses.Add(new Routing()
					{
						CarrierCode = CarrierCode,
						OriginCode = "***",
						DestinationCode = "***",
					});
					return 1;
					*/

					string CacheServiceUrl = GetValueRegex(PluginSpecifics?.ElementAt(1), @"CacheService=(.*?)(?:,|$)", 1);
#if !DEBUG
					if (string.IsNullOrEmpty(CacheServiceUrl))
						CacheServiceUrl = "http://localhost:5013/CRSCache";
#else
					CacheServiceUrl = "";
#endif
					Routing[] tscResponse = default(Routing[]);
					if (!string.IsNullOrEmpty(CacheServiceUrl))
					{
						// Get routing from hitchhiker transaction cache
						Hitchhiker.CacheClient.Cache tsc = null;
						string tscRequest = @"<RoutingRequest   Origin="""" Destination="""" CarrierCode=""VY"" />";
						try
						{
							tsc = new Hitchhiker.CacheClient.Cache(CacheServiceUrl, (int)Hitchhiker.CacheClient.ApplicationType.WebFareEngine41);
							tscResponse = tsc.GetCachedValue<string, Routing[]>(9, "VY Downloader", tscRequest, new TimeSpan(100, 0, 0), new TimeSpan(0, 0, 5));
							foreach (var item in tscResponse)
								Responses.Add(item);
						}
						catch (Exception ex)
						{
							LogWriter.AddToLog(CarrierCode, "Error", TransactionID, "GetRouting from HH cache failed: CacheServiceUrl: " + CacheServiceUrl + ", ErrorMessage: " + ex.ToString());
							Console.WriteLine("Error", "TSC error: " + ex.ToString());
						}
					}
					else
					{
#if XDEBUG
						#region FlightCalendar routing
						/*
						// Get routing serial
						DateTime firstMonday = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day).AddDays(1 - ((int)DateTime.Now.DayOfWeek));
						Dictionary<string, BitArray> routings = new Dictionary<string, BitArray>();  // date string; flightdays

						SessionData sessionData = null;
						string routepool = "";
						DateTime sdate = DateTime.Now;

						string loginresp = APIConnection.APICall(CarrierInfo, TransactionID, "Login", null, nTimeout, ref sessionData) as string;
						const int monthcount = 12;
						string[] FCResponses = new string[monthcount];
						for(int j = 0; j < 12; j++)
						{
							try
							{
								string req = $"startDate={sdate.AddDays(j * 31):yyyyMMdd}&numDays=31";
								int count = 0;
								bool bSuccess;
								do
								{
									count++;
									bSuccess = false;
									FCResponses[j] = APIConnection.APICall(CarrierInfo, TransactionID, "FlightCalendarRoutes", req, nTimeout, ref sessionData) as string;
									if (FCResponses[j] != null && FCResponses[j].Contains("FlightDate"))
										bSuccess = true;
									else
										Thread.Sleep(1000);
								} while (!bSuccess && count < 4);
							}
							catch (Exception ex)
							{
							}
						}
						*/

						// get routing parallel
						DateTime firstMonday = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day).AddDays(1 - ((int)DateTime.Now.DayOfWeek));
						Dictionary<string, BitArray> routings = new Dictionary<string, BitArray>();  // date string; flightdays

						SessionData sessionData = null;
						string routepool = "";
						DateTime sdate = DateTime.Now;

						string loginresp = APIConnection.APICall(CarrierInfo, TransactionID, "Login", null, nTimeout, ref sessionData) as string;
						const int monthcount = 12;
						string[] FCResponses = new string[monthcount];
						System.Threading.Tasks.Parallel.For(0, monthcount, new ParallelOptions { MaxDegreeOfParallelism = 4 }, s =>
						{
							try
							{
								string req = $"startDate={sdate.AddDays(s * 31):yyyyMMdd}&numDays=31";
								int count = 0;
								bool bSuccess;
								do
								{
									count++;
									bSuccess = false;
									FCResponses[s] = APIConnection.APICall(CarrierInfo, TransactionID, "FlightCalendarRoutes", req, 10, ref sessionData) as string;
									if (FCResponses[s] != null && FCResponses[s].Contains("FlightDate"))
										bSuccess = true;
									else
										Thread.Sleep(2000*60);
								} while (!bSuccess && count < 6);
							}
							catch (Exception ex)
							{
							}
						});
						
						
						// Parse FlightCalendar responses
						foreach (string fcresp in FCResponses)
						{
							if (fcresp != null && fcresp.Contains("FlightDate"))
							{
								JSONparser[] jDates = new JSONparser(fcresp).ObjArray("Result");
								foreach (JSONparser jDate in jDates)
								{
									DateTime flightDate = DateTime.ParseExact(jDate.Value("FlightDate"), "yyyyMMdd", CultureInfo.InvariantCulture);
									int dateIndex = (flightDate - firstMonday).Days;
									string[] routesofday = jDate.ValueArray("Items");
									foreach (string routeofday in routesofday)
									{
										if (!routings.ContainsKey(routeofday))
											routings.Add(routeofday, new BitArray(385, false));
										routings[routeofday][dateIndex] = true;
									}
								}
							}
						}

						// Convert Routings and periods
						foreach (var routing in routings)
						{
							if (routing.Key.Length != 9)
								continue;
							Routing route = new Routing() { CarrierCode = CarrierCode, OriginCode = routing.Key.Substring(3, 3), DestinationCode = routing.Key.Substring(6, 3), Extensions = routing.Key.Substring(0, 2) };
							List<RoutingPeriod> periods = new List<RoutingPeriod>();
							int lastweek = 0;
							for (int w = 0; w < routing.Value.Count; w += 7)
							{
								DateTime periodbegin = firstMonday.AddDays(w);
								int actweek = 0;
								// loop of weeks
								for (int d = 6; d >= 0; d--)
									actweek = actweek * 2 + (routing.Value.Get(w + d) ? 1 : 0);

								if (actweek == 0)
								{
									lastweek = 0;
									continue;
								}
								else
								{
									if (actweek == lastweek)
										periods.Last().PeriodEnd = WFEDate.GetWFEDate(WFEDate.GetSystemDate(periods.Last().PeriodEnd).AddDays(7));
									else
									{
										periods.Add(new RoutingPeriod()
										{
											PeriodStart = WFEDate.GetWFEDate(periodbegin),
											PeriodEnd = WFEDate.GetWFEDate(periodbegin.AddDays(6)),
											FlightDays = actweek,
											Extensions = String.Join("", Convert.ToString(actweek, 2).PadLeft(7, '0').Reverse())
										});
										lastweek = actweek;
									}
								}
							}

							route.FlightDates = periods.ToArray();
							Responses.Add(route);
						}
						#endregion

#endif
					}


					if (Responses.Count < 4000)
					{
						// Routing backup
#if !DEBUG
						LogWriter.AddToLog(CarrierCode, "Error", TransactionID, "GetRouting from old RoutingService.");
#endif
						Responses.Clear();
						WebRequester1 r = new WebRequester1(CarrierCode, TransactionID);
						r.ContentType = "text/xml";
						r.User_Agent = "";
						r.AddToSpecialHeaders("SOAPAction", new string[] { "http://tempuri.org/IRoutesService/GetMarkets" });
						CookieCollection Cookies = null;
						string url = "http://public.vueling.com/vueling.Maestros.WCF.WebService/RoutesService.svc";
						string post = @"<s:Envelope xmlns:s=""http://schemas.xmlsoap.org/soap/envelope/""><s:Body><GetMarkets xmlns=""http://tempuri.org/""/></s:Body></s:Envelope>";

						string content = r.SEND(url, nTimeout, WebRequester1.Send.POST, ref Cookies, post);

						string[] routes = Regex.Split(content, @"VuelingMarket>");
						foreach (string rt in routes)
						{
							if (rt.Contains("InActive>false"))
								Responses.Add(new Routing()
								{
									CarrierCode = CarrierCode,
									OriginCode = GetValueRegex(rt, @"FromCode>([A-Z]{3})<", 1),
									DestinationCode = GetValueRegex(rt, @"ToCode>([A-Z]{3})<", 1),
									FlightDates = new RoutingPeriod[] { new RoutingPeriod() { PeriodStart = GetValueRegex(rt, @"DateBegin>(.*?)T", 1).Replace("-", ""), PeriodEnd = GetValueRegex(rt, @"DateEnd>(.*?)T", 1).Replace("-", "") } }
								});
						}

						if (Responses.Count == 0)
							return 0;

						// Level routes
						var assembly = Assembly.GetExecutingAssembly();
						using (Stream stream = assembly.GetManifestResourceStream("WebFareNavitaireNDC213.LV_Routes.txt"))
						using (StreamReader reader = new StreamReader(stream))
						{
							Dictionary<string, int> lvroutes = new Dictionary<string, int>();
							string route = "";
							while (!string.IsNullOrEmpty(route = reader.ReadLine()))
							{
								var code = route.Split(',');
								var key = code[0] + code[1];
								if (!lvroutes.ContainsKey(key))
								{
									Responses.Add(new Routing() { CarrierCode = CarrierCode, OriginCode = code[0], DestinationCode = code[1], Extensions = code.ElementAtOrDefault(2) });
									lvroutes[key] = 1;
								}
							}
						}
					}

					return Responses.Count;
				}
			}
			catch (Exception ex)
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
			
			try
			{
				string[] FareID = ParseFareIdentifier(fareID);
				CarrierConfigData configData = PluginConfigData.GetCarrierConfigData(CarrierCode, AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;
				SessionData sessionData = null;
				string paxtype = FareID[4].Split(',')[0];

				Segment seg = GetFlightSegment(FareID[7]);
				string ruleKey = seg.DepartureCode + seg.ArrivalCode + seg.BrandName;
				if (!string.IsNullOrEmpty(FareID[9]))
				{
					seg = GetFlightSegment(FareID[9]);
					ruleKey += seg.DepartureCode + seg.ArrivalCode + seg.BrandName;

				}
				ruleResponse = GetRule(CarrierCode, languageCode, ruleKey);

			}
			catch (Exception ex)
			{
				LogWriter.AddToLog(CarrierCode + "|error|" + TransactionID, ex.ToString());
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
			try
			{
				CarrierConfigData configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				string[] FareID = ParseFareIdentifier(Request.FareIdentifier);
				PaymentResponses = ParsePaymentMethods(Request.CurrencyCode, "", FareID[7], null, configData).ToArray();

				return PaymentResponses.Length;
			}
			catch
			{
			}

			return WebFareErrors.ERR_UNABLE_TO_GET_PAYMENTS;
		}


		static readonly Dictionary<string, string> cardTypes = new Dictionary<string, string> { { "CASH", "Cash payment" }, { "AF", "IFG cash payment" }, { "SE", "SEPA" }, { "VI", "Visa" }, { "CA", "MasterCard" }, { "AX", "American Express" }, { "DC", "Diners Club" }, { "VD", "Visa Debit/Delta" }, { "MD", "MasterCard Debit" }, { "VE", "Visa Electron" }, { "SW", "Switch/Maestro" }, { "TP", "UATP/Airplus" }, { "CB", "Carte Blanche" }, { "DS", "Discover" }, { "CV", "Visa Consumer" }, { "CM", "Mastercard Consumer" }, { "AC", "American Express Consumer" }, { "JB", "JCB" } };

		public static readonly Dictionary<string, string[]> carrierCards = new Dictionary<string, string[]>() {
																																															{ "VY", new[]{ "CASH:CASH", "AF:AF", "VI:VI", "CV:CV", "VD:VD", "VE:VE", "CA:CA", "CM:CM", "MD:MD", "AX:AX", "AC:AC", "DC:DC", "DS:DS" } },
																																															{ "TR", new[]{ "CASH:CASH", "AX:AA", "VI:VV", "CA:MM", "JB:JB" } },
																																															};

		public List<PaymentMethod> ParsePaymentMethods(string CurrencyCode, string countryCode, string flightIDOut, object flightPriceRS, CarrierConfigData configData)
		{
			try
			{
				List<PaymentMethod> payments = new List<PaymentMethod>();
				if ("VY,TR".Contains(CarrierVersion))
				{
					Segment seg = GetFlightSegment(flightIDOut);
					foreach (var card in carrierCards[CarrierVersion])
					{
						string card2 = card.Split(':')[0];
						if (card2 != "SE" || DateTime.Today.AddDays(20) < WFEDate.GetSystemDate(seg.DepartureDate))
							if ((card2 != "AF" && card2 != "CASH" && card2 != "AG") || configData.Test || !configData.GroupAccount)
								payments.Add(new PaymentMethod() { PaymentIdentifier = card2, PaymentName = cardTypes[card2], PaymentFee = new Surcharge(CurrencyCode) });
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
						szCache += $"{FareID[8].Substring(0, 3)}@{seg.DepartureCode}{seg.ArrivalCode}@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@{Request.AgentID?.Agent_ID ?? ""}@{AuxNavitaireNDC213.GetValueRegex(FareID[7], @"DISC=(.*?)[,@]", 1)}";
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
				SessionData sessionData = null;

				string[] FareID = ParseFareIdentifier(Request.FareIdentifier);
				if (Request.FlightIdentifiers?.ElementAtOrDefault(0) == null)
					Request.FlightIdentifiers = ParseFlightIDsFromFareID(Request.FareIdentifier);
				string FlightIDOut = Request.FlightIdentifiers[0].Split('|')[0];
				string FlightIDIn = Request.FlightIdentifiers.Length > 1 ? Request.FlightIdentifiers[1].Split('|')[0] : "";


				//var passengers = new[] { new FaresRequestPassenger() { PassType = GetFirstPaxType(FareID[4]), NumberOfPassenger = 1, FrequentFlyerCards = Request.FrequentFlyerCard != null ? new[] { Request.FrequentFlyerCard } : null } };
				FaresRequestPassenger[] passengers = FareID[4].Split(',').Select(x => new FaresRequestPassenger() { PassType = x, NumberOfPassenger = 1 }).ToArray();
				if (Request.FrequentFlyerCard != null)
					passengers[0].FrequentFlyerCards = new[] { Request.FrequentFlyerCard };
				string corpCode = FareID[5];

				string OfferIDOut = GetValueRegex(FlightIDOut, "OFFERDESC=(.*?)@", 1);
				string OfferIDIn = GetValueRegex(FlightIDIn, "OFFERDESC=(.*?)@", 1);

				string exp = GetValueRegex(OfferIDOut, "\"exp\":\"(.*?)\"", 1);
				bool bExpired = !string.IsNullOrWhiteSpace(exp) && DateTime.Parse(exp) <= DateTime.Now;
				string offerDesc = "";
#if !DEBUG
					if (bExpired)
						return WebFareErrors.ERR_CARRIER_OFFER_EXPIRED;
#endif
				if (!string.IsNullOrWhiteSpace(OfferIDOut) && !bExpired)
				{
					string discount = GetValueRegex(FlightIDOut, @"DISC=(.*?)[,@]", 1);
					offerDesc = BuildJSON(
						discount != "" ? "C" : "", "DISC", discount,
						"S", "out", OfferIDOut.Substring(1, OfferIDOut.Length - 2),
						"ES", "", "",
						string.IsNullOrWhiteSpace(OfferIDIn) ? "" : "S", "in", string.IsNullOrWhiteSpace(OfferIDIn) ? "" : OfferIDIn.Substring(1, OfferIDIn.Length - 2),
						"ES", "", ""
					);
				}
				else
				{
					ResponseFare fare = GetRequestedFare(configData, TransactionID, FareID[8].Substring(0, 3), corpCode, FareID[7], FareID[9], FareID[8], passengers, nTimeout, InBooking, ref sessionData);
					if (fare == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;

					offerDesc = fare?.Reserved;
				}
				// check Bonus                
//				if (!CheckBonus(flightPriceRS))
//					return WebFareErrors.ERR_INVALID_FREQUENT_FLYER_DETAILS;
				return ParseBoardingDetails(configData, Request.AgentID, TransactionID, nTimeout, offerDesc, FareID[3], Request.CurrencyCode, Request.FareIdentifier, FareID[7], FareID[9], ref sessionData, out Responses);
			}
			catch (Exception ex)
			{
				LogWriter.AddToLog(CarrierCode, "Error", TransactionID, ex.ToString());
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;

		}


		public int ParseBoardingDetails(CarrierConfigData configData, Agent agent, string TransactionID, int nTimeout, string offerDesc, string languageCode, string currencyCode, string fareID, string flightIDOut, string flightIDIn, ref SessionData sessionData, out BoardingDetails[] BoardingResponses, string logFile = "", string pnr = "")
		{
			BoardingResponses = null;
			
			try
			{
				bool Oneway = string.IsNullOrEmpty(flightIDIn);
				List<BoardingDetails> boardings = new List<BoardingDetails>();
				int actionState = InBooking ? 1 : 0;

				switch (CarrierVersion)
				{
					case "VY":
						{
							string srcCurrency = fareID.Split('|')[8].Substring(0, 3);
							List<Segment> segsOut = GetFlightSegments(flightIDOut);
							List<Segment> segsIn = null;
							int nbOfOutSegs = segsOut.Count;
							int[] segIndicesOut = Enumerable.Range(1, nbOfOutSegs).ToArray();
							int[] segIndicesIn = null;
							if (!Oneway)
							{
								segsIn = GetFlightSegments(flightIDIn);
								segIndicesIn = Enumerable.Range(nbOfOutSegs + 1, segsIn.Count).ToArray();
							}
							List<ServiceResponse> svcs = new List<ServiceResponse>();
							ServiceRequestPassenger[] paxes = fareID.Split('|')[4].Split(',').Select(p => new ServiceRequestPassenger(p, null)).ToArray();

							CollectServices(paxes, configData.CarrierCode, TransactionID, nTimeout, agent, ref sessionData, srcCurrency, currencyCode, Oneway, offerDesc, flightIDOut, flightIDIn, ref svcs, 0);

							ServiceResponse[] svcPrios = new ServiceResponse[] { svcs.FirstOrDefault(s => s.ServiceCode == "PRIO" && s.SegmentIndices.Contains(1)), Oneway ? null : svcs.FirstOrDefault(s => s.ServiceCode == "PRIO" && s.SegmentIndices.Contains(segIndicesIn[0])) };
							//							ServiceResponse[] svcFirstBag = new ServiceResponse[] { svcs.FirstOrDefault(s => s.ServiceCode == "NFXB" && s.SegmentIndices.Contains(1)), Oneway ? null : svcs.FirstOrDefault(s => s.ServiceCode == "NFXB" && s.SegmentIndices.Contains(segIndicesIn[0])) };


							for (int leg = 1; leg <= (Oneway ? 1 : 2); leg++)
							{
								int allowPrio = svcPrios[leg - 1] != null ? 1 : 0;
								Surcharge handbagfee = svcs.FirstOrDefault(s => s.ServiceCode == "GCBG" && s.SegmentIndices.Contains(leg == 1 ? segIndicesOut[0] : segIndicesIn[0]))?.ServiceFee;

								List<BaggageDetails> bags = new List<BaggageDetails>();
								// 0 bag
								bags.Add(new BaggageDetails(0, allowPrio, svcPrios[leg - 1]?.ServiceFee, new Surcharge(currencyCode), 0, 0));
								// included baggage
								int.TryParse(GetValueRegex(leg == 1 ? flightIDOut : flightIDIn, @"FB=(.*?)[@,]", 1), out int bag);
								if (bag > 0)
									bags.Add(new BaggageDetails(1, allowPrio, svcPrios[leg - 1]?.ServiceFee, new Surcharge(currencyCode), bag, bag));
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
								ServiceResponse[] svcExtraWeights = svcs.Where(s => "BG15,BG20,BG25,BG30,LBOG".Contains(s.ServiceCode) && s.SegmentIndices.Contains(leg == 1 ? segIndicesOut[0] : segIndicesIn[0])).ToArray();
								foreach (ServiceResponse svcEx in svcExtraWeights)
								{
									int.TryParse(GetValueRegex(svcEx.ServiceID, @"P(\d\d)", 1), out int bag2);
									if (bag2 > 0 && bag2 != bag)
										bags.Add(new BaggageDetails(bag + bag2 > 32 ? 2 : 1, allowPrio, allowPrio == 0 ? null : new Surcharge(svcPrios[leg - 1]?.ServiceFee) { Reserved = svcPrios[leg - 1].Reserved }, new Surcharge(CreateSurcharge(srcCurrency, currencyCode, firstPrice + StrToDouble2(svcEx.ServiceFee.EquivAmount))) { Reserved = svcEx.Reserved }, Math.Max(bag, bag2), bag + bag2, 0));
								}
								boardings.Add(new BoardingDetails() { LegIndex = leg, CheckInType = 1, SameCheckinForAllPassenger = 1, BaggagePieces = bags.OrderBy(b => b.MaxTotalWeight).ToArray(), HandBaggageFee = handbagfee });
								boardings.Add(new BoardingDetails() { LegIndex = leg, CheckInType = 2, SameCheckinForAllPassenger = 1, BaggagePieces = bags.OrderBy(b => b.MaxTotalWeight).ToArray(), HandBaggageFee = handbagfee });
							}

						}
						break;

					case "TR":
						{
							string srcCurrency = fareID.Split('|')[8].Substring(0, 3);
							List<Segment> segsOut = GetFlightSegments(flightIDOut);
							List<Segment> segsIn = null;
							int nbOfOutSegs = segsOut.Count;
							int[] segIndicesOut = Enumerable.Range(1, nbOfOutSegs).ToArray();
							int[] segIndicesIn = null;
							if (!Oneway)
							{
								segsIn = GetFlightSegments(flightIDIn);
								segIndicesIn = Enumerable.Range(nbOfOutSegs + 1, segsIn.Count).ToArray();
							}
							List<ServiceResponse> svcs = new List<ServiceResponse>();
							ServiceRequestPassenger[] paxes = fareID.Split('|')[4].Split(',').Select(p => new ServiceRequestPassenger(p, null)).ToArray();

							CollectServices(paxes, configData.CarrierCode, TransactionID, nTimeout, agent, ref sessionData, srcCurrency, currencyCode, Oneway, offerDesc, flightIDOut, flightIDIn, ref svcs, 0);

							ServiceResponse[] svcPrios = new ServiceResponse[] { svcs.FirstOrDefault(s => s.ServiceCode == "SAB" && s.SegmentIndices.Contains(1)), Oneway ? null : svcs.FirstOrDefault(s => s.ServiceCode == "SAB" && s.SegmentIndices.Contains(segIndicesIn[0])) };
							//							ServiceResponse[] svcFirstBag = new ServiceResponse[] { svcs.FirstOrDefault(s => s.ServiceCode == "NFXB" && s.SegmentIndices.Contains(1)), Oneway ? null : svcs.FirstOrDefault(s => s.ServiceCode == "NFXB" && s.SegmentIndices.Contains(segIndicesIn[0])) };


							for (int leg = 1; leg <= (Oneway ? 1 : 2); leg++)
							{
								int allowPrio = svcPrios[leg - 1] != null ? 1 : 0;
								Surcharge handbagfee = null; // svcs.FirstOrDefault(s => s.ServiceCode == "GCBG" && s.SegmentIndices.Contains(leg == 1 ? segIndicesOut[0] : segIndicesIn[0]))?.ServiceFee;

								List<BaggageDetails> bags = new List<BaggageDetails>();
								// 0 bag
								bags.Add(new BaggageDetails(0, allowPrio, svcPrios[leg - 1]?.ServiceFee, new Surcharge(currencyCode), 0, 0));
								// included baggage
								int.TryParse(GetValueRegex(leg == 1 ? flightIDOut : flightIDIn, @"FB=(.*?)[@,]", 1), out int bag);
								if (bag > 0)
									bags.Add(new BaggageDetails(1, allowPrio, svcPrios[leg - 1]?.ServiceFee, new Surcharge(currencyCode), bag, bag));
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
								ServiceResponse[] svcExtraWeights = svcs.Where(s => "BG20,BG25,BG30,BG35,BG40".Contains(s.ServiceCode) && s.SegmentIndices.Contains(leg == 1 ? segIndicesOut[0] : segIndicesIn[0])).ToArray();
								foreach (ServiceResponse svcEx in svcExtraWeights)
								{
									int.TryParse(GetValueRegex(svcEx.ServiceID, @"P(\d\d)", 1), out int bag2);
									if (bag2 > 0 && bag2 != bag)
										bags.Add(new BaggageDetails(bag + bag2 > 32 ? 2 : 1, allowPrio, allowPrio == 0 ? null : new Surcharge(svcPrios[leg - 1]?.ServiceFee) { Reserved = svcPrios[leg - 1].Reserved }, new Surcharge(CreateSurcharge(srcCurrency, currencyCode, firstPrice + StrToDouble2(svcEx.ServiceFee.EquivAmount))) { Reserved = svcEx.Reserved }, Math.Max(bag, bag2), bag + bag2, 0));
								}
								boardings.Add(new BoardingDetails() { LegIndex = leg, CheckInType = 1, SameCheckinForAllPassenger = 1, BaggagePieces = bags.OrderBy(b => b.MaxTotalWeight).ToArray(), HandBaggageFee = handbagfee });
								boardings.Add(new BoardingDetails() { LegIndex = leg, CheckInType = 2, SameCheckinForAllPassenger = 1, BaggagePieces = bags.OrderBy(b => b.MaxTotalWeight).ToArray(), HandBaggageFee = handbagfee });
							}

						}
						break;

				}

				BoardingResponses = boardings.ToArray();
				return BoardingResponses.Length;
			}
			catch
			{
			}
			
			return WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;
		}



		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetSeatMaps(string CarrierUrl, string CarrierCode, string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, int nTimeout, string[] PluginSpecifics)
		{
			Responses = null;

			try
			{
				CarrierConfigData configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.BookingID?.AgentID ?? Request.FareID?.AgentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;
				return ParseSeatMaps(configData, TransactionID, Request, nTimeout, out Responses, null, null);
			}
			catch (Exception ex)
			{
				ResponseInfo.ExceptionAndErrorTexts = new[] { ex.ToString() };
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;
		}


		public int ParseSeatMaps(CarrierConfigData configData, string TransactionID, SeatMapRequest Request, int nTimeout, out SeatMap[] Responses, object offerDesc, SessionData sessionData, string logfile = "", string filekey = "")
		{

			Responses = null;

			try
			{
				string[] FareID = null;
				string fareID = "";
				string srcCurrency = "", destCurrency = "", language = "", corpCode = "";
				string FlightIDOut = "", FlightIDIn = "";
				List<Segment> segsOut = null;
				List<Segment> segsIn = null;
				List<FaresRequestPassenger> paxes = new List<FaresRequestPassenger>();
				IATA_SeatAvailabilityRQ seatAvailabilityRQ;
				string email = "";
				int actionState = 0;

				if (Request.BookingID != null)
				{
					actionState = 1;
					filekey = Request.BookingID.ConfirmationKey;
					email = Request.BookingID.ContactPerson?.EMail;

					nTimeout *= 3;
					object bookResponse = null;

					if (offerDesc is IATA_OrderViewRS)
						bookResponse = offerDesc;
					else
					{
						IATA_OrderRetrieveRQ reqBooking = BookNavitaireNDC213.ComposeOrderRetrieveRQ(configData, Request.BookingID.ConfirmationKey, Request.BookingID.ContactPerson?.EMail);
						bookResponse = APIConnection.APICall(configData, TransactionID, "OrderRetrieve", reqBooking, nTimeout, ref sessionData);
					}

					IATA_OrderViewRS bookresp = bookResponse as IATA_OrderViewRS;
					ErrorType[] errors = bookresp.Items?.Where(x => x is ErrorType)?.Select(x => x as ErrorType)?.ToArray();
					if (errors?.ElementAtOrDefault(0) != null)
						ResponseInfo.ExceptionAndErrorTexts = errors.Select(x => "ErrorCode: " + x.Code + " " + x.DescText.Replace("\n", "")).ToArray();

					OrderViewResponseType book = bookresp.Items?.FirstOrDefault(x => x is OrderViewResponseType) as OrderViewResponseType;
					OrderedOrderType order = book?.Order?.FirstOrDefault();
					if (order == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_BOOKING;

					PNR pnr = null;
					int ret = BookNavitaireNDC213.ParsePNR(CarrierVersion, Request.BookingID.CurrencyCode, bookresp, out pnr, out string[] errs);
					if (ret < 0)
						return ret;

					segsOut = pnr.FlightOut.Segments.ToList();
					if (pnr.FlightIn != null)
						segsIn = pnr.FlightIn.Segments.ToList();
					foreach (var pax in pnr.Passengers)
					{
						paxes.Add(new FaresRequestPassenger() { PassType = pax.PassType, NumberOfPassenger = 1, DOB = pax.DOB });
					}
					fareID = srcCurrency = pnr.Currency;
					destCurrency = Request.BookingID.CurrencyCode;
					language = Request.BookingID.LanguageCode;
					corpCode = Request.BookingID.AgentID?.CorporateCodes?.ElementAtOrDefault(0);

					offerDesc = BuildJSON(
						"S", "out", pnr.FlightOut.Reserved.Substring(1, pnr.FlightOut.Reserved.Length - 2),
						"ES", "", "",
						string.IsNullOrWhiteSpace(pnr.FlightIn?.Reserved) ? "" : "S", "in", string.IsNullOrWhiteSpace(pnr.FlightIn?.Reserved) ? "" : pnr.FlightIn.Reserved.Substring(1, pnr.FlightIn.Reserved.Length - 2),
						string.IsNullOrWhiteSpace(pnr.FlightIn?.Reserved) ? "" : "ES", "", ""
					);
				}
				else
				{
					actionState = logfile == "" ? 0 : 1;
					language = Request.FareID.LanguageCode;
					FareID = ParseFareIdentifier(Request.FareID.FareIdentifier);
					if (Request.FareID.FlightIdentifiers?.ElementAtOrDefault(0) == null || !Request.FareID.FareIdentifier.Contains("SRC=FS"))
						Request.FareID.FlightIdentifiers = ParseFlightIDsFromFareID(Request.FareID.FareIdentifier);
					FlightIDOut = Request.FareID.FlightIdentifiers[0].Split('|')[0];
					FlightIDIn = Request.FareID.FlightIdentifiers.Length > 1 ? Request.FareID.FlightIdentifiers[1].Split('|')[0] : "";
					bool Oneway = FlightIDIn == "";
					segsOut = GetFlightSegments(FlightIDOut);
					int nbOfOutSegs = segsOut.Count;
					int[] segIndicesOut = Enumerable.Range(1, nbOfOutSegs).ToArray();
					int[] segIndicesIn = null;
					if (!Oneway)
					{
						segsIn = GetFlightSegments(FlightIDIn);
						segIndicesIn = Enumerable.Range(nbOfOutSegs + 1, segsIn.Count).ToArray();
					}
					fareID = FareID[8];
					srcCurrency = fareID.Substring(0, 3);
					destCurrency = Request.FareID.CurrencyCode;
					Agent AgentID = Request.FareID.AgentID;
					corpCode = FareID[5];
					if (Request?.Passengers?.ElementAtOrDefault(0) == null)
						Request.Passengers = new[] { new SeatMapPassenger() { PassType = FareID[4].Split(',')[0], FrequentFlyerCard = Request.FareID.FrequentFlyerCard != null ? Request.FareID.FrequentFlyerCard : null } };
					foreach (var pax in Request.Passengers)
						paxes.Add(new FaresRequestPassenger() { PassType = pax.PassType, NumberOfPassenger = 1, DOB = !string.IsNullOrEmpty(pax.DOB) ? pax.DOB : "", FrequentFlyerCards = pax.FrequentFlyerCard != null ? new[] { pax.FrequentFlyerCard } : null });

					string OfferIDOut = GetValueRegex(FlightIDOut, "OFFERDESC=(.*?)@", 1);
					string OfferIDIn = GetValueRegex(FlightIDIn, "OFFERDESC=(.*?)@", 1);

					string exp = GetValueRegex(OfferIDOut, "\"exp\":\"(.*?)\"", 1);
					bool bExpired = !string.IsNullOrWhiteSpace(exp) && DateTime.Parse(exp) <= DateTime.Now;
#if !DEBUG
					if (bExpired)
						return WebFareErrors.ERR_CARRIER_OFFER_EXPIRED;
#endif
					if (!string.IsNullOrWhiteSpace(OfferIDOut) && !bExpired)
					{
						string discount = GetValueRegex(FlightIDOut, @"DISC=(.*?)[,@]", 1);
						offerDesc = BuildJSON(
							discount != "" ? "C" : "", "DISC", discount,
							"S", "out", OfferIDOut.Substring(1, OfferIDOut.Length - 2),
							"ES", "", "",
							string.IsNullOrWhiteSpace(OfferIDIn) ? "" : "S", "in", string.IsNullOrWhiteSpace(OfferIDIn) ? "" : OfferIDIn.Substring(1, OfferIDIn.Length - 2),
							string.IsNullOrWhiteSpace(OfferIDIn) ? "" : "ES", "", ""
						);
					}
					else
					{
						ResponseFare respfare = GetRequestedFare(configData, TransactionID, srcCurrency, corpCode, FlightIDOut, FlightIDIn, fareID, paxes.ToArray(), nTimeout, InBooking, ref sessionData);
						if (respfare == null)
							return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;

						offerDesc = respfare.Reserved;
					}
				}


				List<SeatMap> seatMaps = new List<SeatMap>();
				if ("VY,TR".Contains(CarrierVersion))
				{
					seatAvailabilityRQ = ComposeSeatAvailabilityRQ(configData, srcCurrency, offerDesc as string, null, filekey, email);
					IATA_SeatAvailabilityRS seatAvailabilityRS = APIConnection.APICall(configData, TransactionID, "SeatAvailability", seatAvailabilityRQ, nTimeout, ref sessionData, actionState, logfile) as IATA_SeatAvailabilityRS;

					if (seatAvailabilityRS == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;

					ErrorType[] errors = System.Array.ConvertAll(seatAvailabilityRS?.Items?.Where(x => x is ErrorType)?.ToArray(), x => x as ErrorType);
					if (errors?.ElementAtOrDefault(0) != null)
					{
						string[] errs = errors.Select(x => "ErrorCode: " + x.Code + " " + x.DescText).ToArray();
						WebFareBasePlugin.AddErrorToResponseInfo(ResponseInfo, errs);
						return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;
					}

					SeatAvailResponseType seatRS = seatAvailabilityRS?.Items?.FirstOrDefault(x => x is SeatAvailResponseType) as SeatAvailResponseType;
					if (seatAvailabilityRS == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;

					DataListsType dataList = seatRS.DataLists;

					Segment[] segments = GetFaresNavitaireNDC213.BuildSegments(configData.CarrierVersion, dataList, "", null, 1, 0, out int _);

					// parse prices
					SeatMapPrice[] seatPrices = seatRS.ALaCarteOffer.OfferItem.Select((x, i) => new SeatMapPrice(Request.Passengers.Where(y => y.PassType != "INF")
						.Select(z => new SeatMapSurcharge(new SeatMapPassenger(z.PassType, z.DOB), CreateSurcharge(srcCurrency, destCurrency, (double)x.UnitPrice.TotalAmount.Value))).ToArray(), i + 1)
							{ Reserved = seatRS.ALaCarteOffer.OfferID + ";" + x.OfferItemID + ";" + dataList.ServiceDefinitionList.FirstOrDefault(s => s.ServiceDefinitionID == x.Service?.ServiceDefinitionRefID)?.OwnerCode, Extensions = x.OfferItemID }).ToArray();

					foreach (SeatMapType sm in seatRS.SeatMap)
					{
						SeatMap seatmap = new SeatMap() 
						{
							SegmentIndex = segments.FirstOrDefault(s => s.Extensions == sm.PaxSegmentRefID).SegmentID, 
							FlightIdentifier = FlightIDIn == "" || segsOut.Any(s => s.Extensions.Contains(sm.PaxSegmentRefID.Substring(0, 10))) ? FlightIDOut : FlightIDIn,
							SeatSurcharges = seatPrices 
						};
						List<SeatMapRow> rows = new List<SeatMapRow>();
						foreach (var cabin in sm.CabinCompartment)
						{
							foreach (var r in cabin.SeatRow)
							{
								string characteristic = r.RowCharacteristicCode?.ElementAtOrDefault(0) == null ? "" : ((r.RowCharacteristicCode.Contains("E") ? "," + SEAT_ROW_EXIT : "") + (r.RowCharacteristicCode.Contains("A") ? ",Extra leg room" : "") + (r.RowCharacteristicCode.Contains("K") ? "," + SEAT_ROW_OVERWING : ""));
								SeatMapRow row = new SeatMapRow() 
								{
									SeatRow = int.Parse(r.RowNumber),
									Characteristic = characteristic.Trim(','), 
								};
								List<SeatDetail> seats = new List<SeatDetail>();
								foreach (var col in r.Seat)
								{
									characteristic = col.SeatCharacteristicCode?.ElementAtOrDefault(0) == null ? "" : ((col.SeatCharacteristicCode.Contains("W") ? "," + SEAT_SEAT_WINDOW : "") + (col.SeatCharacteristicCode.Contains("A") ? "," + SEAT_SEAT_AISLE : "") + (col.SeatCharacteristicCode.Contains("OW") ? "," + SEAT_ROW_OVERWING : "") + (col.SeatCharacteristicCode.Contains("E") ? "," + SEAT_SEAT_EXIT : "") +
										(col.SeatCharacteristicCode.Contains("I") ? "," + "Adult with infant" : "") + (col.SeatCharacteristicCode.Contains("IE") ? "," + "Not allowed for child" : ""));
									SeatMapPrice sp = seatPrices.FirstOrDefault(p => p.Extensions == col.OfferItemRefID.FirstOrDefault());
									if (sp == null)
										continue;
									var seat = new SeatDetail() 
									{
										SeatColumn = col.ColumnID, 
										PriceIndex = sp.PriceIndex, 
										Availability = col.OccupationStatusCode == "F" ? 1 : 0, 
										Characteristic = characteristic.Trim(','), 
										RestrictedSeat = col.SeatCharacteristicCode.Contains("I") && !col.SeatCharacteristicCode.Contains("IE") ? 0 : 1 
									};
//									var profiles = dataList?.SeatProfileList?.Where(p => !string.IsNullOrWhiteSpace(p.SeatProfileID) && col.SeatProfileRefID != null && col.SeatProfileRefID.Contains(p.SeatProfileID));

									if (seat != null)
									{
										if (seat.RestrictedSeat == -1)
										{
											seat.Availability = 0;
											seat.RestrictedSeat = 1;
										}
										seat.Reserved = $";{sp.Reserved};{sm.PaxSegmentRefID}";
										seat.Extensions = $";{sp.Reserved};{sm.PaxSegmentRefID}";
										seats.Add(seat);
									}
								}
								if (seats.Count > 0)
								{
									row.Seats = seats.ToArray();
									rows.Add(row);
								}
							}

						}
						seatmap.SeatMapRows = rows.ToArray();
						seatMaps.Add(seatmap);
					}
				}
				if (seatMaps.Count > 0)
				{
					Responses = seatMaps.ToArray();
					return seatMaps.Count;
				}
			}
			catch (Exception ex)
			{
				LogWriter.AddToLog(configData.CarrierCode, "Error", TransactionID, ex.ToString());
			}

			return 0;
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
					szCache += $"{FareID[8].Substring(0, 3)}@{seg.DepartureCode}{seg.ArrivalCode}@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@{Request.FareID.AgentID?.Agent_ID ?? ""}@{AuxNavitaireNDC213.GetValueRegex(FareID[7], @"DISC=(.*?)[,@]", 1)}";
					if (FareID[9] != "")
					{
						segs = GetFlightSegments(FareID[9]);
						szCache += $"@{string.Join("", segs.Select(x => x.OperatingCarrier + x.Farebase + x.BrandName))}@";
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
			string FlightIDOut = null, FlightIDIn = null, fareID = "";
			List<Segment> segsOut = null;
			List<Segment> segsIn = null;
			bool Oneway = false;
			int[] segIndicesOut = null, segIndicesIn = null;
			string srcCurrency = "", destCurrency = "";
			int postbooking = 0;
			string lang = "";
			Agent AgentID = null;
			CarrierConfigData CarrierInfo = null;
			SessionData sessionData = null;
			object flightPriceRS = null;
			object passengers = null;
			string filekey = "";
			string email = "";
			string logfile = "";
			string corpCode = "";
			List<ServiceResponse> services = new List<ServiceResponse>();
			int ret = WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
			List<ServiceRequestPassenger> paxes = new List<ServiceRequestPassenger>();

			try
			{
				CarrierInfo = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.FareID == null ? Request.BookingID?.AgentID : Request.FareID.AgentID);
				if (CarrierInfo == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				string offerDesc = "";

				if (!string.IsNullOrEmpty(Request.BookingID?.ConfirmationKey))
				{
					// post booking
					postbooking = 1;
					filekey = Request.BookingID?.ConfirmationKey;
					email = Request.BookingID?.ContactPerson?.EMail;
					nTimeout *= 3;
					object bookResponse = null;

					if (flightPriceRS is IATA_OrderViewRS)
						bookResponse = flightPriceRS;
					else
					{
						IATA_OrderRetrieveRQ reqBooking = BookNavitaireNDC213.ComposeOrderRetrieveRQ(CarrierInfo, Request.BookingID.ConfirmationKey, Request.BookingID.ContactPerson?.EMail);
						bookResponse = APIConnection.APICall(CarrierInfo, TransactionID, "OrderRetrieve", reqBooking, nTimeout, ref sessionData);
					}

					IATA_OrderViewRS bookresp = bookResponse as IATA_OrderViewRS;
					ErrorType[] errors = bookresp.Items?.Where(x => x is ErrorType)?.Select(x => x as ErrorType)?.ToArray();
					if (errors?.ElementAtOrDefault(0) != null)
						ResponseInfo.ExceptionAndErrorTexts = errors.Select(x => "ErrorCode: " + x.Code + " " + x.DescText.Replace("\n", "")).ToArray();

					OrderViewResponseType book = bookresp.Items?.FirstOrDefault(x => x is OrderViewResponseType) as OrderViewResponseType;
					OrderedOrderType order = book?.Order?.FirstOrDefault();
					if (order == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_BOOKING;

					PNR pnr = null;
					ret = BookNavitaireNDC213.ParsePNR(CarrierVersion, Request.BookingID.CurrencyCode, bookresp, out pnr, out string[] errs);
					if (ret < 0)
						return ret;

					segsOut = pnr.FlightOut.Segments.ToList();
					if (pnr.FlightIn != null)
						segsIn = pnr.FlightIn.Segments.ToList();
					foreach (var pax in pnr.Passengers)
					{
						paxes.Add(new ServiceRequestPassenger() { PassType = pax.PassType, DOB = pax.DOB, Extensions = pax.Reserved });
					}
					Request.Passengers = paxes.ToArray();

					fareID = srcCurrency = pnr.Currency;
					destCurrency = Request.BookingID.CurrencyCode;
					lang = Request.BookingID.LanguageCode;
					corpCode = Request.BookingID.AgentID?.CorporateCodes?.ElementAtOrDefault(0);
					FlightIDOut = pnr.FlightOut.FlightIdentifyer = GetFaresNavitaireNDC213.BuildFlightID(pnr.FlightOut.Segments);
					segIndicesOut = pnr.FlightOut.Segments.Select(s => s.SegmentID).ToArray();
					if (pnr.FlightIn != null)
					{
						FlightIDIn = pnr.FlightIn.FlightIdentifyer = GetFaresNavitaireNDC213.BuildFlightID(pnr.FlightIn.Segments);
						segIndicesIn = pnr.FlightIn.Segments.Select(s => s.SegmentID).ToArray();
					}

					offerDesc = BuildJSON(
						"S", "out", pnr.FlightOut.Reserved.Substring(1, pnr.FlightOut.Reserved.Length - 2),
						"ES", "", "",
						string.IsNullOrWhiteSpace(pnr.FlightIn?.Reserved) ? "" : "S", "in", string.IsNullOrWhiteSpace(pnr.FlightIn?.Reserved) ? "" : pnr.FlightIn.Reserved.Substring(1, pnr.FlightIn.Reserved.Length - 2),
						string.IsNullOrWhiteSpace(pnr.FlightIn?.Reserved) ? "" : "ES", "", ""
					);

				}
				else if (!string.IsNullOrEmpty(Request.FareID?.FareIdentifier))
				{
					// pre booking services
					lang = Request.FareID.LanguageCode;
					string FareID = Request.FareID.FareIdentifier;
					if (Request.FareID.FlightIdentifiers?.ElementAtOrDefault(0) == null || !Request.FareID.FareIdentifier.Contains("SRC=FS"))
						Request.FareID.FlightIdentifiers = ParseFlightIDsFromFareID(FareID);
					FlightIDOut = Request.FareID.FlightIdentifiers[0].Split('|')[0];
					FlightIDIn = Request.FareID.FlightIdentifiers.Length > 1 ? Request.FareID.FlightIdentifiers[1].Split('|')[0] : "";
					Oneway = FlightIDIn == "";
					segsOut = GetFlightSegments(FlightIDOut);
					int nbOfOutSegs = segsOut.Count;
					segIndicesOut = Enumerable.Range(1, nbOfOutSegs).ToArray();
					if (!Oneway)
					{
						segsIn = GetFlightSegments(FlightIDIn);
						segIndicesIn = Enumerable.Range(nbOfOutSegs + 1, segsIn.Count).ToArray();
					}
					var fareIDs = ParseFareIdentifier(Request.FareID.FareIdentifier);
					fareID = fareIDs[8];
					srcCurrency = fareID.Substring(0, 3);
					destCurrency = Request.FareID.CurrencyCode;
					AgentID = Request.FareID.AgentID;
					corpCode = fareIDs[5];
					passengers = FareID.Split('|')[4].Split(',').Select(x => new FaresRequestPassenger() { PassType = x, NumberOfPassenger = 1, FrequentFlyerCards = Request.FareID?.FrequentFlyerCard != null ? new[] { Request.FareID.FrequentFlyerCard } : null }).ToArray();

					string OfferIDOut = GetValueRegex(FlightIDOut, "OFFERDESC=(.*?)@", 1);
					string OfferIDIn = GetValueRegex(FlightIDIn, "OFFERDESC=(.*?)@", 1);

					string exp = GetValueRegex(OfferIDOut, "\"exp\":\"(.*?)\"", 1);
					bool bExpired = !string.IsNullOrWhiteSpace(exp) && DateTime.Parse(exp) <= DateTime.Now;
#if !DEBUG
					if (bExpired)
						return WebFareErrors.ERR_CARRIER_OFFER_EXPIRED;
#endif
					if (!string.IsNullOrWhiteSpace(OfferIDOut) && !bExpired )
					{
						string discount = GetValueRegex(FlightIDOut, @"DISC=(.*?)[,@]", 1);
						offerDesc = BuildJSON(
							discount != "" ? "C" : "", "DISC", discount,
							"S", "out", OfferIDOut.Substring(1, OfferIDOut.Length - 2),
							"ES", "", "",
							string.IsNullOrWhiteSpace(OfferIDIn) ? "" : "S", "in", string.IsNullOrWhiteSpace(OfferIDIn) ? "" : OfferIDIn.Substring(1, OfferIDIn.Length - 2),
							"ES", "", ""
						);
					}
					else
					{
						ResponseFare respfare = GetRequestedFare(CarrierInfo, TransactionID, srcCurrency, corpCode, FlightIDOut, FlightIDIn, fareID, passengers, nTimeout, InBooking, ref sessionData);
						if (respfare == null)
							return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;

						offerDesc = respfare.Reserved;
					}

					if (Request.Passengers?.ElementAtOrDefault(0) == null && !string.IsNullOrWhiteSpace(Request.FareID?.FareIdentifier))
						Request.Passengers = Request.FareID.FareIdentifier.Split('|')[4].Split(',').Select(p => new ServiceRequestPassenger(p, null)).ToArray();
				}

				ret = CollectServices(Request.Passengers, CarrierCode, TransactionID, nTimeout, AgentID, ref sessionData, srcCurrency, destCurrency, Oneway, offerDesc, FlightIDOut, FlightIDIn, ref services, postbooking, logfile, filekey, email);
				if (ret < 1)
					return ret;

				if (services.Count > 0)
				{
					//services = services.OrderBy(x => x.ServiceType).ToList();
					Responses = services.ToArray();
				}
				return services.Count;

			}
			catch
			{
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
		}

		public int CollectServices(
				ServiceRequestPassenger[] passengers,
				string CarrierCode,
				string TransactionID,
				int nTimeout,
				Agent agentID,
				ref SessionData sessionData,
				string srcCurrency,
				string destCurrency,
				bool Oneway,
				string offerDesc,
				string FlightIDOut,
				string FlightIDIn,
				ref List<ServiceResponse> services,
				int postbooking,
				string logFile = "",
				string pnr = "",
				string email = "")
		{
			try
			{
				var configData = PluginConfigData.GetCarrierConfigData(CarrierCode, agentID);
				if (configData == null)
					return WebFareErrors.ERR_INVALID_CONFIG;

				if ("VY,TR".Contains(CarrierVersion))
				{
					var serviceListRQ = ComposeServiceListRQ(configData, srcCurrency, offerDesc, pnr, email);
					IATA_ServiceListRS serviceListRS = APIConnection.APICall(configData, TransactionID, "ServiceList", serviceListRQ, nTimeout, ref sessionData, InBooking ? 1 : 0, logFile) as IATA_ServiceListRS;

					ErrorType[] errors = System.Array.ConvertAll(serviceListRS?.Items?.Where(x => x is ErrorType)?.ToArray(), x => x as ErrorType);
					if (errors?.ElementAtOrDefault(0) != null)
					{
						string[] errs = errors.Select(x => "ErrorCode: " + x.Code + " " + x.DescText).ToArray();
						WebFareBasePlugin.AddErrorToResponseInfo(ResponseInfo, errs);
						return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
					}

					ServiceListResponseType offer = serviceListRS?.Items?.FirstOrDefault(x => x is ServiceListResponseType) as ServiceListResponseType;

					ALaCarteOfferItemType[] offeritems = offer?.ALaCarteOffer?.OfferItem;
					DataListsType dataList = offer?.DataLists;

					if (dataList == null || offeritems == null)
						return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;

					List<Segment> segsOut = GetFlightSegments(FlightIDOut);
					List<Segment> segsIn = GetFlightSegments(FlightIDIn);
					Segment[] segsAll = GetFaresNavitaireNDC213.BuildSegments(CarrierVersion, dataList, null, null, 1, 0, out int _);
					segsIn?.ForEach(x => x.SegmentID += segsOut.Count());

					var ssrs = dataList?.ServiceDefinitionList?.ToList();
					foreach (ALaCarteOfferItemType offeritem in offeritems)
					{
						var ssr = dataList?.ServiceDefinitionList?.FirstOrDefault(s => s.ServiceDefinitionID == offeritem.Service.ServiceDefinitionRefID);
						if (ssr == null) 
							continue;

						var p = (double)offeritem.UnitPrice.TotalAmount.Value;

						string fid = "";
						string segdesc = "";

						if (offeritem.Eligibility.OfferFlightAssociations.Item is PaxJourneyRefType)
						{ 
							string[] flights = (offeritem.Eligibility.OfferFlightAssociations.Item as PaxJourneyRefType).PaxJourneyRefID;

							foreach (string flight in flights)
							{
								List<int> segIndices = new List<int>();
								string[] segs = dataList.PaxJourneyList.First(f => f.PaxJourneyID == flight).PaxSegmentRefID;

								foreach (string seg in segs)
								{
									Segment[] ss = segsAll.Where(s => s.Reserved.Contains(seg)).ToArray();
									segIndices.AddRange(ss.Select(s=>s.SegmentID));
									fid = ss.FirstOrDefault()?.SegmentStatus;
								}
								segdesc = segdesc = "FLIGHT:" + flight;

								string svcDesc = $"{offer?.ALaCarteOffer?.OfferID};{offer?.ALaCarteOffer?.OwnerCode};{offeritem.OfferItemID};{segdesc}";
								var service = new ServiceResponse()
								{
									ServiceType = GetServiceType(CarrierCode, ssr.ServiceCode),
									ServiceID = ssr.ServiceCode.StartsWith("BG") ? ssr.ServiceCode.Replace("BG", "1P") : (ssr.ServiceCode == "LBOG" ? "1P23" : ssr.ServiceCode),
									ServiceCode = ssr.ServiceCode,
									ServiceText = ssr.Name /*+ ": " + string.Join(", ",  ssr.Desc?.Select(d => d.DescText).ToArray())*/,
									FlightIdentifier = fid,
									SegmentIndices = segIndices.ToArray(),
									ServiceFee = CreateSurcharge(srcCurrency, destCurrency, p),
									MustBeBooked = true,
									Reserved = svcDesc,
#if DEBUG
									Extensions = svcDesc
#else
									Extensions = InBooking || postbooking > 0 ? svcDesc : ""
#endif
								};

								services.Add(service);
							}
						}
						else if (offeritem.Eligibility.OfferFlightAssociations.Item is PaxSegmentRefListType)
						{
							if (CarrierVersion == "VY")
								continue;  // VY uses segment associations only for seats

							string[] segs = (offeritem.Eligibility.OfferFlightAssociations.Item as PaxSegmentRefListType).PaxSegmentRefID;

							foreach (string seg in segs)
							{
								List<int> segIndices = new List<int>();
								Segment[] ss = segsAll.Where(s => s.Reserved.StartsWith(seg)).ToArray();
								segIndices.AddRange(ss.Select(s => s.SegmentID));
								fid = ss.FirstOrDefault()?.SegmentStatus;
								segdesc = "SEGMENT:" + seg;

								string svcDesc = $"{offer?.ALaCarteOffer?.OfferID};{offer?.ALaCarteOffer?.OwnerCode};{offeritem.OfferItemID};{segdesc}";
								var service = new ServiceResponse()
								{
									ServiceType = GetServiceType(CarrierCode, ssr.ServiceCode),
									ServiceID = ssr.ServiceCode.StartsWith("BG") ? ssr.ServiceCode.Replace("BG", "1P") : (ssr.ServiceCode == "LBOG" ? "1P23" : ssr.ServiceCode),
									ServiceCode = ssr.ServiceCode,
									ServiceText = ssr.Name /*+ ": " + string.Join(", ",  ssr.Desc?.Select(d => d.DescText).ToArray())*/,
									FlightIdentifier = fid,
									SegmentIndices = segIndices.ToArray(),
									ServiceFee = CreateSurcharge(srcCurrency, destCurrency, p),
									MustBeBooked = true,
									Reserved = svcDesc,
#if DEBUG
									Extensions = svcDesc
#else
									Extensions = InBooking || postbooking > 0 ? svcDesc : ""
#endif
								};

								services.Add(service);
							}
						}
						else if (offeritem.Eligibility.OfferFlightAssociations.Item is DatedOperatingLegRefType)
						{
							if (CarrierVersion == "VY")
								continue;  // VY uses segment associations only for seats

							string[] segs = (offeritem.Eligibility.OfferFlightAssociations.Item as DatedOperatingLegRefType).DatedOperatingLegRefID;

							foreach (string seg in segs)
							{
								List<int> segIndices = new List<int>();
								Segment[] ss = segsAll.Where(s => s.Reserved.EndsWith(seg)).ToArray();
								segIndices.AddRange(ss.Select(s => s.SegmentID));
								fid = ss.FirstOrDefault()?.SegmentStatus;
								segdesc = "DOSEG:" + seg;

								string svcDesc = $"{offer?.ALaCarteOffer?.OfferID};{offer?.ALaCarteOffer?.OwnerCode};{offeritem.OfferItemID};{segdesc}";
								var service = new ServiceResponse()
								{
									ServiceType = GetServiceType(CarrierCode, ssr.ServiceCode),
									ServiceID = ssr.ServiceCode.StartsWith("BG") ? ssr.ServiceCode.Replace("BG", "1P") : (ssr.ServiceCode == "LBOG" ? "1P23" : ssr.ServiceCode),
									ServiceCode = ssr.ServiceCode,
									ServiceText = ssr.Name /*+ ": " + string.Join(", ",  ssr.Desc?.Select(d => d.DescText).ToArray())*/,
									FlightIdentifier = fid,
									SegmentIndices = segIndices.ToArray(),
									ServiceFee = CreateSurcharge(srcCurrency, destCurrency, p),
									MustBeBooked = true,
									Reserved = svcDesc,
#if DEBUG
									Extensions = svcDesc
#else
									Extensions = InBooking || postbooking > 0 ? svcDesc : ""
#endif
								};

								services.Add(service);
							}
						}
					}
				}
				return services.Count;
			}
			catch
			{
			}
			return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
		}

		public static ServiceBase.ServiceTypeEnum GetServiceType(string CarrierVersion, string serviceID)
		{
			try
			{
				if (serviceID.StartsWith("1P") || serviceID.StartsWith("BG") || serviceID.StartsWith("LBOG"))
					return ServiceBase.ServiceTypeEnum.Service_Baggage;
				else if ("GCBG".Contains(serviceID))  //VY
					return ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage;
				else if (serviceID.EndsWith("ML"))  //VY
					return ServiceBase.ServiceTypeEnum.Service_Meal;
				else if ("LPIB".Contains(serviceID))  //VY-LV
					return ServiceBase.ServiceTypeEnum.Service_TravelService;
				else if ("SAB".Contains(serviceID))  //TR
					return ServiceBase.ServiceTypeEnum.Service_PriorityBoarding;
				else if ("LOUN".Contains(serviceID))  //TR
					return ServiceBase.ServiceTypeEnum.Service_Lounge;
				else if ("CKIT,1BBG".Contains(serviceID))  //TR
					return ServiceBase.ServiceTypeEnum.Service_Upgrade;
				else if (serviceID.StartsWith("MS") || serviceID.StartsWith("MH"))  //TR
					return ServiceBase.ServiceTypeEnum.Service_Meal;
				else if (serviceID.Contains("Rows"))  //VY
					return ServiceBase.ServiceTypeEnum.Service_Seat;
				else if (serviceID.Contains("SEAT"))  //TR
					return ServiceBase.ServiceTypeEnum.Service_Seat;
			}
			catch { }
			return ServiceBase.ServiceTypeEnum.Service_Other;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override int GetSummaryPage(string szCarrierURL, string szCarrierCode, string szTransactionID, SummaryRequest Request, out string LinkToSummaryPage, int nTimeout, string[] PluginSpecifics)
		{

			LinkToSummaryPage = szCarrierURL;
			return 0;
		}


		public static List<T1> FillPassenger<T1,T2>(string CarrierCode, string CarrierVersion, object Passengers, string CountryCode = "", string depDate = "", APIS apis = null)
			where T1: new()
			where T2: new()
		{

			List<T1> paxes = new List<T1>();
			try
			{
				Dictionary<string, int> paxcount = new Dictionary<string, int>() { { "ADT", 0 }, { "CHD", 0 }, { "INF", 0 } };
				if (Passengers is FaresRequestPassenger[])
				{
					var passengers = Passengers as FaresRequestPassenger[];
					foreach (var pax in passengers)
					{
						dynamic px = new T1();
						px.PTC = pax.PassType;
						int pc = 1;
						if (paxcount.ContainsKey(pax.PassType))
						{
							paxcount[pax.PassType]++;
							pc = paxcount[pax.PassType];
						}
						px.PaxID = $"PT_{pax.PassType}_{pc}";
						//							FillBonus(CarrierCode, CarrierVersion, ps[0], pax.FrequentFlyerCards);
						pax.Extensions = px.PaxID;
						paxes.Add(px);
					}
				}
			}
			catch { }
			return paxes;
		}


		public static DistributionChainLinkType[] FillDistributionChain(CarrierConfigData configData)
		{
			return new DistributionChainLinkType[] 
			{ 
				new DistributionChainLinkType() 
				{ 
					Ordinal = "1", 
					OrgRole = DistributionChainRoleCodeType.Seller, 
					ParticipatingOrg = new ParticipatingOrgType() 
					{ 
						Name = configData.Name, 
						OrgID = configData.CompanyID 
					} 
				} 
			};
		}

		public static void FillBonus(string CarrierCode, string CarrierVersion, object passenger, BonusProgram[] FFNs)
		{
			try
			{
				if (FFNs?.ElementAtOrDefault(0) != null)
				{
					if (passenger is PaxType)
					{
						PaxType pax = passenger as PaxType;
						List<LoyaltyProgramAccountType> loyalties = new List<LoyaltyProgramAccountType>();
						foreach (var FFN in FFNs)
						{
							if (!string.IsNullOrEmpty(FFN.BonusProgramNumber))
							{
								FFN.BonusProgramNumber = FFN.BonusProgramNumber.Trim();
								loyalties.Add(new LoyaltyProgramAccountType()
								{
									AccountNumber = FFN.BonusProgramNumber,
									LoyaltyProgram = new LoyaltyProgramType()
									{
										ProgramCode = FFN.BonusProgramType
									}
								});
								 
								if (pax.Individual == null && !string.IsNullOrEmpty(FFN.BonusHolderLastName))
									pax.Individual = new IndividualType() { GivenName = new[] { FFN.BonusHolderFirstName }, Surname = FFN.BonusHolderLastName };
							}
						}
						if (loyalties.Count > 0)
							pax.LoyaltyProgramAccount = loyalties.ToArray();
					}
				}
			}
			catch
			{ }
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
				GetFaresNavitaireNDC213 GetFares = StartNewGetFares(configData, TransactionID, "EN", currencyCode, corpCode, flightIDOut, flightIDIn, flightFareID, passengers, nTimeout, ref responses);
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


		public static GetFaresNavitaireNDC213 StartNewGetFares(CarrierConfigData configData, string TransactionID, string languageCode, string currencyCode, string corpCode, string flightIDOut, string flightIDIn, string flightFareID, object passengers, int nTimeout, ref List<ResponseFare> responses)
		{
			try
			{
				bool Oneway = string.IsNullOrEmpty(flightIDIn);
				var aux = new AuxNavitaireNDC213();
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
				req.SpecialDiscounts = GetFaresNavitaireNDC213.GetSpecialDiscountCode(configData.CarrierVersion, flightIDOut);

				GetFaresNavitaireNDC213 GetFares = new GetFaresNavitaireNDC213();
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
		public static IATA_ServiceListRQ ComposeServiceListRQ(CarrierConfigData configData, string currencyCode, string offerDesc, string pnr = "", string email = "")
		{
			try
			{
				// OfferIDOut_Ownercode;OfferItemIDsOut : paxrefs | flightout;segsOut | OfferIDIn_Ownercode;OfferItemIDsIn : paxrefs | flightin;segsIn
				// prebook example:
				// |VY~1003~ ~~MAD~06/13/2023 09:30~BCN~06/13/2023 10:50~~^1~T~~VY~TOWVYLB~PB01~~0~26~~#VY~3910~ ~~BCN~06/13/2023 14:30~PMI~06/13/2023 15:30~~^2~Z~~VY~ZOWVYLB~PB01~~0~67~~X_VY;OI_ADT_MADPMI_2:PT_ADT_1;OI_CHD_MADPMI_2:PT_CHD_1|FL_MADPMI_2;SEG_MADBCN_1;SEG_BCNPMI_2|VY~3921~ ~~PMI~06/27/2023 23:00~BCN~06/27/2023 23:55~~^2~P~~VY~POWVYLB~PB01~~0~68~~X#VY~1002~ ~~BCN~06/28/2023 07:35~MAD~06/28/2023 09:00~~^1~P~~VY~POWVYLB~PB01~~0~25~~_VY;OI_ADT_PMIMAD_8:PT_ADT_1;OI_CHD_PMIMAD_8:PT_CHD_1|FL_PMIMAD_8;SEG_PMIBCN_8;SEG_BCNMAD_2

				// Postbooking
				if (!string.IsNullOrWhiteSpace(pnr))
				{
					string owner = GetValueRegex(offerDesc, @"owner"":""(.*?)""", 1);
					IATA_ServiceListRQ postserviceListRQ = new IATA_ServiceListRQ()
					{
						DistributionChain = AuxNavitaireNDC213.FillDistributionChain(configData),
						PayloadAttributes = new IATA_PayloadStandardAttributesType() { VersionNumber = (decimal)21.3, VersionNumberSpecified = true },
						Request = new ServiceListRequestType()
						{
							ContactInfoList = new[] 
							{
								new ContactInfoType() 
								{
									ContactInfoID = "CI_1", 
									EmailAddress = new EmailAddressType[] { new EmailAddressType() { EmailAddressText = email } },
								}
							},
							ResponseParameters = new ResponseParametersRequestType() { CurParameter = new CurParameterType[] { new CurParameterType() { CurCode = GetCurrencyCode(configData.CarrierVersion, currencyCode) } } },
							ServiceListCoreRequest = new ServiceListCoreRequestType()
							{
								Item = new ServiceListOrderRequestType() { Order = new ServiceRequestOrderType() { OrderID = pnr, OwnerCode = owner } }
							},
						}
					};
					return postserviceListRQ;
				}

				// Prebooking
				JSONparser offer = new JSONparser(offerDesc);
				string discount = offer.Value("DISC");

				List<ServiceListOfferType> offers = new List<ServiceListOfferType>() { new ServiceListOfferType() { OfferID = offer.Obj("out").Value("oid"), OwnerCode = offer.Obj("out").Value("owner") } };
				if (offer.Obj("in").ToString().Length > 0)
					offers.Add(new ServiceListOfferType() { OfferID = offer.Obj("in").Value("oid"), OwnerCode = offer.Obj("in").Value("owner") });

				IATA_ServiceListRQ serviceListRQ = new IATA_ServiceListRQ()
				{
					DistributionChain = AuxNavitaireNDC213.FillDistributionChain(configData),
					Request = new ServiceListRequestType() 
					{
						ResponseParameters = new ResponseParametersRequestType() { CurParameter = new CurParameterType[] { new CurParameterType() { CurCode = GetCurrencyCode(configData.CarrierVersion, currencyCode) } } }, 
						ServiceListCoreRequest = new ServiceListCoreRequestType() 
						{ 
							Item = new ServiceListOfferRequestType() { Offer = offers.ToArray() }
						},
						OfferCriteria = discount == "" ? null : new OfferCriteriaType()
						{
							ProgramCriteria = new ProgramCriteriaType[]
							{
								new ProgramCriteriaType() { ProgramOwner = new ProgramOwnerType() { Item = new CarrierType() { AirlineDesigCode = configData.CarrierVersion } }, TypeCode = discount }
							}
						},
					}
				};

				return serviceListRQ;
			}
			catch
			{
			}
			return null;
		}


		///************************************************************************************************
		/// 
		/// ********************************************************************************************
		public static IATA_SeatAvailabilityRQ ComposeSeatAvailabilityRQ(CarrierConfigData configData, string currencyCode, string orderDesc, object[] passengers, string pnr = "", string email = "")
		{
			try
			{
				IATA_SeatAvailabilityRQ seatAvailabilityRQ = null;

				if (configData.CarrierVersion == "TR" && !string.IsNullOrWhiteSpace(pnr)) 
				{
					// TR Postbook
					JSONparser jorder = new JSONparser(orderDesc);

					seatAvailabilityRQ = new IATA_SeatAvailabilityRQ()
					{
						DistributionChain = AuxNavitaireNDC213.FillDistributionChain(configData),
						PayloadAttributes = new IATA_PayloadStandardAttributesType() { VersionNumber = (decimal)21.3, VersionNumberSpecified = true },
						Request = new SeatAvailRequestType()
						{
							SeatAvailCoreRequest = new SeatAvailCoreRequestType()
							{
								Item = new SeatAvailOrderRequestType() { Order = new SeatAvailRequestOrderType() { OrderID = pnr, OwnerCode = jorder.Obj("out").Value("owner") } }
							},
						}
					};
					return seatAvailabilityRQ;
				}

				// {"out":{"oid":"0548247058_id-3540fbcf-1a55-42f5-a4f7-49605dcf8286-o-1","owner":"TR","exp":"2023-11-22T14:30:38.038Z","oiids":["0548247058_id-3540fbcf-1a55-42f5-a4f7-49605dcf8286-o-1-1:PT_ADT_1"],"flightid":"fl01044943569","segmentids":["seg01044943569"]},"in":{"oid":"0548247058_id-3540fbcf-1a55-42f5-a4f7-49605dcf8286-o-4","owner":"TR","exp":"2023-11-22T14:30:38.038Z","oiids":["0548247058_id-3540fbcf-1a55-42f5-a4f7-49605dcf8286-o-4-1:PT_ADT_1"],"flightid":"fl1344446060","segmentids":["seg1344446060"]}}
				JSONparser joffer = new JSONparser(orderDesc);
				string discount = joffer.Value("DISC");

				List<SeatAvailOfferType> offers = new List<SeatAvailOfferType>() { new SeatAvailOfferType() { OfferID = joffer.Obj("out").Value("oid"), OwnerCode = joffer.Obj("out").Value("owner") } };
				if (joffer.Obj("in").ToString().Length > 0)
					offers.Add(new SeatAvailOfferType() { OfferID = joffer.Obj("in").Value("oid"), OwnerCode = joffer.Obj("in").Value("owner") });

				seatAvailabilityRQ = new IATA_SeatAvailabilityRQ()
				{
					DistributionChain = AuxNavitaireNDC213.FillDistributionChain(configData),
					Request = new SeatAvailRequestType()
					{
						ResponseParameters = new ResponseParametersRequestType() { CurParameter = new CurParameterType[] { new CurParameterType() { CurCode = GetCurrencyCode(configData.CarrierVersion, currencyCode) } } },
						SeatAvailCoreRequest = new SeatAvailCoreRequestType()
						{
							Item = new SeatAvailOfferRequestType() { Offer = offers.ToArray() }
						},
						OfferCriteria = discount == "" ? null : new OfferCriteriaType()
						{
							ProgramCriteria = new ProgramCriteriaType[]
							{
								new ProgramCriteriaType() { ProgramOwner = new ProgramOwnerType() { Item = new CarrierType() { AirlineDesigCode = configData.CarrierVersion } }, TypeCode = discount }
							}
						},
					}
				};
				return seatAvailabilityRQ;
			}
			catch { }
			return null;
		}


		public static int[] GetSegmentIndicies(string CarrierVersion, DataListsType datalist, object ids)
		{
			List<int> indicies = new List<int>();
			try 
			{
				Segment[] segsAll = GetFaresNavitaireNDC213.BuildSegments(CarrierVersion, datalist, null, null, 1, 0, out int _);
				if (ids is OfferFlightAssociationsType)
				{
					OfferFlightAssociationsType ids2 = (OfferFlightAssociationsType) ids;
					if (ids2.Item is PaxJourneyRefType)
					{
						string[] flights = (ids2.Item as PaxJourneyRefType).PaxJourneyRefID;
						foreach (string flight in flights)
						{
							string[] segs = datalist.PaxJourneyList.First(f => f.PaxJourneyID == flight).PaxSegmentRefID;

							foreach (string seg in segs)
							{
								Segment[] ss = segsAll.Where(s => s.Reserved.Contains(seg)).ToArray();
								indicies.AddRange(ss.Select(s => s.SegmentID));
							}
						}
					}
					else if (ids2.Item is PaxSegmentRefListType)
					{
						string[] segs = (ids2.Item as PaxSegmentRefListType).PaxSegmentRefID;
						foreach (string seg in segs)
						{
							Segment[] ss = segsAll.Where(s => s.Reserved.StartsWith(seg)).ToArray();
							indicies.AddRange(ss.Select(s => s.SegmentID));
						}
					}
					else if (ids2.Item is DatedOperatingLegRefType)
					{
						string[] dsegs = (ids2.Item as DatedOperatingLegRefType).DatedOperatingLegRefID;
						foreach (string dseg in dsegs)
						{
							Segment[] ss = segsAll.Where(s => s.Reserved.EndsWith(dseg)).ToArray();
							indicies.AddRange(ss.Select(s => s.SegmentID));
						}
					}
				}
				else if (ids is SeatAssignmentAssociationsType)
				{
					SeatAssignmentAssociationsType ids2 = (SeatAssignmentAssociationsType)ids;
					if (ids2.Item is PaxSegmentRefType)
					{
						string seg = (ids2.Item as PaxSegmentRefType).PaxSegmentRefID;
						Segment[] ss = segsAll.Where(s => s.Reserved.StartsWith(seg)).ToArray();
						indicies.AddRange(ss.Select(s => s.SegmentID));
					}
				}
			}
			catch { }

			return indicies.ToArray();
		}

		public static List<SelectedOfferType> GenerateOfferItemsFromAPIIDs(CarrierConfigData configData, string orderDesc)
		{

			List<SelectedOfferType> offers = new List<SelectedOfferType>();
			JSONparser offer = new JSONparser(orderDesc).Obj("out");
			string[] oiids = offer.ValueArray("oiids");

			List<SelectedOfferItemType> offerItemList = new List<SelectedOfferItemType>();
			
			for (int i = 0; i < oiids.Length; i++)
				offerItemList.Add(new SelectedOfferItemType() 
				{ 
					OfferItemRefID = Regex.Replace(oiids[i], @"\:.+", ""), 
					PaxRefID = Regex.Replace(oiids[i], @".+\:", "").Split(' '),
					/*
					SelectedALaCarteOfferItem = new SelectedALaCarteOfferItemType() 
					{ 
						OfferFlightAssociations = new OfferFlightAssociationsType() 
						{ 
							Item = new PaxJourneyRefType() 
							{ 
								PaxJourneyRefID = new string[] { flightid } 
							}  
						}, 
						Qty = 1
					}
					*/
				});
			offers.Add(new SelectedOfferType() 
			{ 
				OfferRefID = offer.Value("oid"), 
				OwnerCode = offer.Value("owner"),
				SelectedOfferItem = offerItemList.ToArray(),
			});

			offer = new JSONparser(orderDesc).Obj("in");
			oiids = offer.ValueArray("oiids");
			if (offer.ToString().Length > 0)
			{
				offerItemList = new List<SelectedOfferItemType>();
				for (int i = 0; i < oiids.Length; i++)
					offerItemList.Add(new SelectedOfferItemType() 
					{
						OfferItemRefID = Regex.Replace(oiids[i], @"\:.+", ""),
						PaxRefID = Regex.Replace(oiids[i], @".+\:", "").Split(' '),
						/*
						SelectedALaCarteOfferItem = new SelectedALaCarteOfferItemType()
						{
							OfferFlightAssociations = new OfferFlightAssociationsType()
							{
								Item = new PaxJourneyRefType()
								{
									PaxJourneyRefID = new string[] { flightid }
								}
							},
							Qty = 1
						}
						*/
					});
				offers.Add(new SelectedOfferType() 
				{
					OfferRefID = offer.Value("oid"),
					OwnerCode = offer.Value("owner"),
					SelectedOfferItem = offerItemList.ToArray(),
				});
			}
			
			return offers;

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