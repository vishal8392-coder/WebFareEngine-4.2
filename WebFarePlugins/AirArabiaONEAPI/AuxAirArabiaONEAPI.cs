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
using WebFareCache;
using WebFareGeneral;
using LogFileWriter;
using System.Threading;
using System.Net.Http;
using Newtonsoft.Json.Linq;
using System.Xml.Linq;
using System.Text.Json;
using WebFarePlugin.AirArabiaONEAPI;
using System.Web.UI.WebControls;
using System.Text;
using WebFareAirArabiaONEAPI;
using Newtonsoft.Json;
using WebFareAirArabiaONEAPI.com.isaaviations.g914;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;


namespace WebFarePlugin.AirArabiaONEAPI
{

	public class AuxAirArabiaONEAPI : WebFareBaseAux
	{

        static string USA = "EZE JFK PUJ LAX SFO BOS EWR ORD LOS MIA IAH YEG YHZ YLW YMX YQM YQX YUL YVR YXY YYC YYJ YYZ ANC BWI BET ";
        public static bool IsApis(string airportCode)
        {
            return USA.Contains(airportCode);
        }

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
            Match match = Regex.Match(szTermsPage, @"<article.*?>.*?</article>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            szResponse = ClearString(match.Value);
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

        protected override int GetPluginRouting(string CarrierURL, string CarrierCode, string TransactionID, string Origin, string Destination, ref ArrayList Responses, int nTimeout, string[] PluginSpecifics, Agent[] Agents)
        {
            // Enable full logging
            LogWriter.SetLogLevel(CarrierCode, 4);
            var logger = new HitchHiker.Logger.ApplicationLogger();
            logger.AddInfoLog("✅ Logger initialized for " + CarrierCode);

            try
            {
                CarrierConfigData configData = PluginConfigData.GetCarrierConfigData(CarrierCode, null);
                if (configData == null)
                    return WebFareErrors.ERR_INVALID_CONFIG;

                WebRequester1 req = new WebRequester1(CarrierCode, TransactionID);
                CookieCollection Cookies = null;
                string szContent = "";

                string szUrl = "https://reservationsad.airarabia.com/ondjs/ond.js";
                int i = 0;
                while (string.IsNullOrEmpty(szContent) && i < 3)
                {
                    if (i > 0)
                        Thread.Sleep(5000);
                    szContent = req.SEND(szUrl, nTimeout, WebRequester1.Send.GET, ref Cookies);
                    i++;
                }

                LogWriter.AddToLog(CarrierCode, "Info", TransactionID, $"szContent length: {szContent.Length}");

                // Step 1: Parse airports[]
                Dictionary<int, string> airportMap = new Dictionary<int, string>();
                var airportPattern = @"airports\[(\d+)\]\s*=\s*\{\s*code\s*:\s*'([A-Z0-9]{3})'";
                foreach (Match match in Regex.Matches(szContent, airportPattern))
                {
                    int index = int.Parse(match.Groups[1].Value);
                    string code = match.Groups[2].Value;
                    airportMap[index] = code;
                    LogWriter.AddToLog(CarrierCode, "Debug", TransactionID, $"Airport mapped: {index} → {code}");
                }

                // Step 2: Normalize CarrierCode (custom fix for known T-suffixes)
                string normalizedCarrier = CarrierCode;
                if (normalizedCarrier.EndsWith("T"))
                    normalizedCarrier = normalizedCarrier.Substring(0, normalizedCarrier.Length - 1);

                LogWriter.AddToLog(CarrierCode, "Debug", TransactionID, $"Normalized Carrier: {normalizedCarrier}");

                // Step 3: Parse origins[n]
                var allOriginsPattern = @"origins\[(\d+)\]\s*=\s*(\[\[.*?\]\]);";
                MatchCollection originMatches = Regex.Matches(szContent, allOriginsPattern, RegexOptions.Singleline);

                foreach (Match originMatch in originMatches)
                {
                    int originIndex = int.Parse(originMatch.Groups[1].Value);
                    string originArrayRaw = originMatch.Groups[2].Value;

                    if (!airportMap.TryGetValue(originIndex, out string originCode))
                    {
                        LogWriter.AddToLog(CarrierCode, "Trace", TransactionID, $"❌ Origin index {originIndex} not found.");
                        continue;
                    }

                    var originItemPattern = @"\[\s*(\d+)\s*,\s*'([^']+)'\s*,\s*\d+\s*,\s*'([^']+)'\s*,\s*\d+\s*,\s*\[\[(.*?)\]\]";
                    foreach (Match match in Regex.Matches(originArrayRaw, originItemPattern))
                    {
                        int destIndex = int.Parse(match.Groups[1].Value);
                        string carrierCode = match.Groups[2].Value;
                        string carrierList = match.Groups[3].Value;
                        string destinationCheckRaw = match.Groups[4].Value;

                        var carriers = carrierList.Split(',').Select(c => c.Trim());
                        if (!carriers.Contains(normalizedCarrier))
                        {
                            LogWriter.AddToLog(CarrierCode, "Trace", TransactionID, $"🔁 Skipped carrier: {carrierList}");
                            continue;
                        }

                        if (!airportMap.TryGetValue(destIndex, out string destinationCode))
                        {
                            LogWriter.AddToLog(CarrierCode, "Trace", TransactionID, $"❌ Destination index {destIndex} not found.");
                            continue;
                        }

                        // One origin can map to multiple destinations
                        Responses.Add(new Routing
                        {
                            CarrierCode = CarrierCode,
                            OriginCode = originCode,
                            DestinationCode = destinationCode
                        });

                        LogWriter.AddToLog(CarrierCode, "Info", TransactionID, $"✅ Route Added: {originCode} → {destinationCode}");
                    }
                }

                LogWriter.AddToLog(CarrierCode, "Info", TransactionID, $"✅ Final response count: {Responses.Count}");
                return Responses.Count > 0 ? Responses.Count : WebFareErrors.ERR_UNABLE_TO_GET_ROUTING;
            }
            catch (Exception ex)
            {
                LogWriter.AddToLog(CarrierCode, "Error", TransactionID, ex.ToString());
                return WebFareErrors.ERR_UNABLE_TO_GET_ROUTING;
            }
        }

        public override int GetFareRule(string CarrierURL, string CarrierCode, string TransactionID, string fareID, out string ruleResponse, int nTimeout, string languageCode, string[] PluginSpecifics, Agent AgentID)
		{
			ruleResponse = "";
			// *** Implement getting of rules and parsing of rules

			return string.IsNullOrWhiteSpace(ruleResponse) ? WebFareErrors.ERR_UNABLE_TO_GET_RULE : 1;
		}

		protected override int GetPluginPaymentMethods(string CarrierUrl, string CarrierCode, string TransactionID, DetailRequest Request, int nTimeout, out PaymentMethod[] PaymentResponses, string[] PluginSpecifics, bool bSecure, int nEvaluatedPayment)
		{
			PaymentResponses = null;
			// *** Implement getting of payment methods here

			return PaymentResponses != null && PaymentResponses.Length > 0 ? PaymentResponses.Length : WebFareErrors.ERR_UNABLE_TO_GET_PAYMENTS;
		}

		protected override int GetPluginBoardingDetails(string CarrierUrl, string CarrierCode, string TransactionID, DetailRequest Request, int nTimeout, string[] PluginSpecifics, out BoardingDetails[] Responses)
		{
			Responses = null;
			// *** Implement getting of boarding details here

			return Responses != null && Responses.Length != 0 ? Responses.Length : WebFareErrors.ERR_UNABLE_TO_GET_BOARDING;
		}

        public override int GetSeatMaps(string CarrierUrl, string CarrierCode, string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, int nTimeout, string[] PluginSpecifics)
        {
            Responses = null;
            CarrierConfigData configData = null;
            string[] flightIDs = null;
            SeatMapPassenger[] paxes = null;
            string origCurrency = "";
            string destCurrency = "";
            
            try
            {
                configData = PluginConfigData.GetCarrierConfigData(CarrierCode, Request.BookingID?.AgentID ?? Request.FareID?.AgentID);
                if (configData == null)
                    return WebFareErrors.ERR_INVALID_CONFIG;

                flightIDs = Request.FareID?.FlightIdentifiers ?? ParseFlightIDsFromFareID(Request.FareID?.FareIdentifier);

                paxes = Request.Passengers?.Length > 0
                    ? Request.Passengers
                    : Request.FareID?.FareIdentifier?.Split('|')[4].Split(',').Select(p => new SeatMapPassenger(p, null)).ToArray();

                origCurrency = Request.FareID?.FareIdentifier?.Split('|')?.ElementAtOrDefault(8)?.Substring(0, 3);
                destCurrency = Request.FareID?.CurrencyCode ?? origCurrency;

                string soapRequest = BuildSeatMapRequest(Request, configData);
                string soapResponse = APIConnection.CallSoapApi(CarrierUrl, soapRequest, nTimeout);
                if (string.IsNullOrWhiteSpace(soapResponse))
                    return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;

                List<SeatMap> seatMaps = ParseSeatMap(soapResponse, origCurrency, destCurrency, flightIDs, paxes, this.ResponseInfo);
                if (seatMaps == null || seatMaps.Count == 0)
                    return WebFareErrors.ERR_NO_SEATS_AVAILABLE;

                Responses = seatMaps.ToArray();
                return 0;
            }
            catch (Exception ex)
            {
                WebFareBasePlugin.AddErrorToResponseInfo(this.ResponseInfo, ex.ToString());
            }

            return WebFareErrors.ERR_UNABLE_TO_GET_SEATMAPS;
        }

        public static string BuildSeatMapRequest(SeatMapRequest request, CarrierConfigData configData)
        {
            StringBuilder sb = new StringBuilder();
            string username = configData.AgentID;
            string password = configData.Password;

            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
            sb.Append("xmlns:ns=\"http://www.opentravel.org/OTA/2003/05\" ");
            sb.Append("xmlns:wsse=\"http://schemas.xmlsoap.org/ws/2002/12/secext\" ");
            sb.Append("xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" ");
            sb.Append("xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">");

            sb.Append("<soapenv:Header>");
            sb.Append("<wsse:Security soapenv:mustUnderstand=\"1\">");
            sb.Append($"<wsse:UsernameToken><wsse:Username>{username}</wsse:Username><wsse:Password>{password}</wsse:Password></wsse:UsernameToken>");
            sb.Append("</wsse:Security>");
            sb.Append("</soapenv:Header>");

            sb.Append("<soapenv:Body>");
            sb.Append("<ns:OTA_AirSeatMapRQ Version=\"1.0\" PrimaryLangID=\"EN\">");
            sb.Append("<ns:SeatMapRequests>");

            foreach (var flightId in request.FareID.FlightIdentifiers)
            {
                var parts = flightId.Split('|');
                if (parts.Length < 8) continue;

                string flightNumber = parts[3];
                string departureDate = parts[2];
                string origin = parts[0];
                string destination = parts[1];
                string airlineCode = parts[5];

                // optional departure time logic
                string departureTime = "00:00"; // fallback if not available
                if (parts.Length >= 9)
                    departureTime = parts[8];

                sb.Append("<ns:SeatMapRequest>");
                sb.Append("<ns:FlightSegmentInfo ");
                sb.Append($"DepartureDateTime=\"{departureDate}T{departureTime}:00\" FlightNumber=\"{flightNumber}\">");
                sb.Append($"<ns:DepartureAirport LocationCode=\"{origin}\" />");
                sb.Append($"<ns:ArrivalAirport LocationCode=\"{destination}\" />");
                sb.Append($"<ns:OperatingAirline Code=\"{airlineCode}\" />");
                sb.Append("</ns:FlightSegmentInfo>");
                sb.Append("</ns:SeatMapRequest>");
            }

            sb.Append("</ns:SeatMapRequests>");
            sb.Append("</ns:OTA_AirSeatMapRQ>");
            sb.Append("</soapenv:Body>");
            sb.Append("</soapenv:Envelope>");

            return sb.ToString();
        }

        public static List<SeatMap> ParseSeatMap(string xmlResponse, string origCurrency, string destCurrency, string[] flightIDs, SeatMapPassenger[] paxes, ResponseInfoDetails responseInfo)
        {
            List<SeatMap> seatMaps = new List<SeatMap>();

            try
            {
                string xmlns = "http://www.opentravel.org/OTA/2003/05";
                XDocument doc = XDocument.Parse(xmlResponse);
                var responses = doc.Descendants(XName.Get("SeatMapResponse", xmlns)).ToList();
                int segmentIndex = 0;

                foreach (var smResponse in responses)
                {
                    string flightID = flightIDs.Length > segmentIndex ? flightIDs[segmentIndex] : "UNKNOWN";
                    segmentIndex++;

                    var airRows = smResponse.Descendants(XName.Get("AirRow", xmlns));
                    List<SeatMapRow> seatRows = new List<SeatMapRow>();
                    List<SeatMapPrice> priceList = new List<SeatMapPrice>();
                    int priceIndex = 1;

                    foreach (var row in airRows)
                    {
                        int rowNumber = int.Parse(row.Attribute("RowNumber")?.Value ?? "0");
                        List<SeatDetail> seatDetails = new List<SeatDetail>();

                        foreach (var seat in row.Descendants(XName.Get("AirSeat", xmlns)))
                        {
                            string seatNumber = seat.Attribute("SeatNumber")?.Value;
                            string column = Regex.Replace(seatNumber, "\\d", "");
                            string priceStr = seat.Attribute("SeatCharacteristics")?.Value;
                            string[] characteristics = priceStr?.Split(',');
                            double price = 0;

                            foreach (var val in characteristics)
                            {
                                if (double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out double p))
                                {
                                    price = p;
                                    break;
                                }
                            }

                            string allTags = string.Join(",", characteristics.Where(c => !double.TryParse(c, out _)));

                            SeatMapPrice smp = null;
                            if (price > 0)
                            {
                                string reserved = price.ToString("F2");
                                smp = priceList.FirstOrDefault(p => p.Reserved == reserved);
                                if (smp == null)
                                {
                                    smp = new SeatMapPrice
                                    {
                                        PriceIndex = priceIndex++,
                                        Reserved = reserved,
                                        SeatReservationPaxFee = paxes.Select(px => new SeatMapSurcharge
                                        {
                                            Passenger = px,
                                            SeatReservationFee = CreateSurcharge(origCurrency, destCurrency, price)
                                        }).ToArray()
                                    };
                                    priceList.Add(smp);
                                }
                            }

                            seatDetails.Add(new SeatDetail
                            {
                                SeatColumn = column,
                                PriceIndex = smp?.PriceIndex ?? 0,
                                Availability = seat.Attribute("SeatAvailability")?.Value == "VAC" ? 1 : 0,
                                Reserved = $"SEAT={seatNumber},",
                                Characteristic = allTags,
                                RestrictedSeat = allTags.Contains("Child allowed") ? 0 : 1
                            });
                        }

                        seatRows.Add(new SeatMapRow
                        {
                            SeatRow = rowNumber,
                            Seats = seatDetails.ToArray()
                        });
                    }

                    seatMaps.Add(new SeatMap
                    {
                        SegmentIndex = segmentIndex,
                        FlightIdentifier = flightID,
                        SeatMapRows = seatRows.ToArray(),
                        SeatSurcharges = priceList.ToArray(),
                        Extensions = ""
                    });
                }
            }
            catch (Exception ex)
            {
                WebFareBasePlugin.AddErrorToResponseInfo(responseInfo, ex.ToString());
            }

            return seatMaps;
        }

        //      protected override int GetPluginAdditionalServices(string CarrierUrl, string CarrierCode, string TransactionID, ServiceRequest Request, int nTimeout, string[] PluginSpecifics, out ServiceResponse[] Responses)
        //{
        //	Responses = null;
        //	// *** Implement getting of services here

        //	return Responses != null && Responses.Length != 0 ? Responses.Length : WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
        //}

        protected override int GetPluginAdditionalServices(
          string CarrierUrl,
          string CarrierCode,
          string TransactionID,
          ServiceRequest Request,
          int nTimeout,
          string[] PluginSpecifics,
          out ServiceResponse[] Responses)
        {
            Responses = null;
            try
            {
                var client = new AAResWebServices();

                var flightStr = Request?.FareID?.FlightIdentifiers?.FirstOrDefault();
                if (string.IsNullOrWhiteSpace(flightStr))
                    return WebFareErrors.ERR_INVALID_SERVICE;
                var parts = flightStr.Split(',');
                if (parts.Length < 13)
                    return WebFareErrors.ERR_INVALID_SERVICE;
                string carrierCode = parts[0];
                string flightNumber = parts[2];
                string origin = parts[3];
                string destination = parts[4];
                string depDate = parts[5];
                string depTime = parts[6].Replace(".", "").PadLeft(4, '0');
                if (!DateTime.TryParseExact(depDate + depTime, "yyyyMMddHHmm", null, DateTimeStyles.None, out DateTime departureDateTime))
                    return WebFareErrors.ERR_INVALID_SERVICE;
                if (Request.Passengers == null || Request.Passengers.Length == 0)
                {
                    var paxStr = Request?.FareID?.FareIdentifier?.Split('|')?.ElementAtOrDefault(4);
                    if (!string.IsNullOrWhiteSpace(paxStr))
                    {
                        Request.Passengers = paxStr.Split(',').Select(p => new ServiceRequestPassenger(p, null)).ToArray();
                    }
                }
                if (Request.Passengers == null || Request.Passengers.Length == 0)
                {
                    LogWriter.AddToLog(CarrierCode, "Error", TransactionID, "No passengers found.");
                    return WebFareErrors.ERR_INVALID_SERVICE;
                }
                var travelerRefIDs = new List<string>();
                var paxCount = new Dictionary<string, int>();
                foreach (var pax in Request.Passengers)
                {
                    string type = pax.PassType?.ToUpper() ?? "ADT";
                    if (!paxCount.ContainsKey(type))
                        paxCount[type] = 1;
                    else
                        paxCount[type]++;

                    travelerRefIDs.Add($"PT_{type}_{paxCount[type]}");
                }
                if (!travelerRefIDs.Any())
                {
                    LogWriter.AddToLog(CarrierCode, "Error", TransactionID, "TravelerRefIDs is empty.");
                    return WebFareErrors.ERR_INVALID_SERVICE;
                }

                var baggageRequest = new AA_OTA_AirBaggageDetailsRQ
                {
                    Target = OTA_AirSeatMapRQTarget.Production, 
                    Version = 0,                                
                    BaggageDetailsRequests = new[]
    {
        new AA_OTA_AirBaggageDetailsRQBaggageDetailsRequest
        {
            FlightSegmentInfo = new FlightSegmentType
            {
                DepartureAirport = new FlightSegmentBaseTypeDepartureAirport { LocationCode = origin },
                ArrivalAirport = new FlightSegmentBaseTypeArrivalAirport { LocationCode = destination },
                FlightNumber = flightNumber,
                OperatingAirline = new OperatingAirlineType { Code = carrierCode },
                DepartureDateTime = departureDateTime
            },
            TravelerRefNumberRPHs = travelerRefIDs.ToArray(),
            BaggageDetails = null
        }
    }
                };
                // XML Debug Log
                try
                {
                    var serializer = new XmlSerializer(typeof(AA_OTA_AirBaggageDetailsRQ));
                    using (var sw = new StringWriter())
                    {
                        serializer.Serialize(sw, baggageRequest);
                        string xml = sw.ToString();
                        LogWriter.AddToLog(CarrierCode, "Debug-XML", TransactionID, xml);
                        File.WriteAllText(@"C:\Temp\baggageRequest.xml", xml);
                    }
                }
                catch (Exception exXml)
                {
                    LogWriter.AddToLog(CarrierCode, "Debug", TransactionID, "XML serialization failed: " + exXml.Message);
                }
                var result = client.getBaggageDetails(baggageRequest);
                var baggageResponses = result?.Items?
                    .OfType<AA_OTA_AirBaggageDetailsRSBaggageDetailsResponses>()
                    .SelectMany(r => r.BaggageDetailsResponse ?? Array.Empty<AA_OTA_AirBaggageDetailsRSBaggageDetailsResponsesBaggageDetailsResponse>())
                    .ToList();
                var allBaggage = baggageResponses?
                    .SelectMany(r => r.Baggage ?? Array.Empty<Baggage>())
                    .ToList();
                var services = allBaggage?
                    .Select(b => new ServiceResponse
                    {
                        ServiceID = b.baggageCode,
                        ServiceCode = b.baggageCode,
                        ServiceText = b.baggageDescription,
                        MustBeBooked = false,
                        FlightIdentifier = b.baggageCode,
                        ServiceFee = new Surcharge
                        {
                            Amount = b.baggageCharge.ToString(CultureInfo.InvariantCulture) ?? "0",
                            CurrencyCode = string.IsNullOrWhiteSpace(b.currencyCode) ? "AED" : b.currencyCode
                        }
                    })
                    .ToList();
                if (services != null && services.Count > 0)
                {
                    Responses = services.ToArray();
                    return Responses.Length;
                }
                return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
            }
            catch (Exception ex)
            {
                LogWriter.AddToLog(CarrierCode, "Error", TransactionID, ex.ToString());
                return WebFareErrors.ERR_UNABLE_TO_GET_SERVICES;
            }
        }


        public override int GetSummaryPage(string szCarrierURL, string szCarrierCode, string szTransactionID, SummaryRequest Request, out string LinkToSummaryPage, int nTimeout, string[] PluginSpecifics)
		{
			LinkToSummaryPage = szCarrierURL;
			// *** Nothing to do here, it is an obsolete function

			return 0;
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

        public static void WriteToFile(string szPath, string szText)
        {
            FileStream sb = new FileStream(szPath, FileMode.Create);
            StreamWriter sw = new StreamWriter(sb);
            sw.Write(szText);
            sw.Close();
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

        public static string GetCurrencyCode(string carrierversion, string reqCurrency)
        {
            switch (carrierversion)
            {
                case "VY":
                    return "GBP USD CHF DKK SEK NOK".Contains(reqCurrency) ? reqCurrency : "EUR";
            }
            return "EUR";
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

        public static List<T1> FillPassenger<T1, T2>(string CarrierCode, string CarrierVersion, object Passengers, string CountryCode = "", string depDate = "", APIS apis = null)
            where T1 : new()
            where T2 : new()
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