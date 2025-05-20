using System;
using System.Net;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;
using WebFareGeneral;
using Newtonsoft.Json.Linq;
using static System.Collections.Specialized.BitVector32;
using System.Threading.Tasks;
using System.Web.Util;
using Newtonsoft.Json;

namespace WebFarePlugin.AirArabiaONEAPI
{
	public class GetFaresAirArabiaONEAPI : WebFareBaseGetFares
	{
        public SessionData SessionData = null;
        public bool ReturnOfferID = false;
        public bool Apis = false;

        string[] CorporateCodes = null;
        public Dictionary<string, Dictionary<string, List<TaxDetail>>> TaxBreakDowns = null;
        public WebFareGeneral.FaresRequestPassenger[] paxes = null;
        public GetFaresAirArabiaONEAPI()
		{
		}

		protected override WebFareBaseAux GetAuxObject()
		{
			return new AuxAirArabiaONEAPI();
		}


        protected override int GetFaresPlugin()
        {

            try
            {
                CarrierConfigData carrierConfigData = null;
                Agent actagent = null;
                ResponseFare[] Responses = null;
                if ((carrierConfigData = PluginConfigData.GetCarrierConfigData(m_szCarrierCode, m_Request.Agents, out actagent)) == null)
                    return WebFareErrors.ERR_UNKNOWN_AGENT;

                CorporateCodes = (carrierConfigData.PromoCode ?? "").Split(';');

                List<ResponseFare> respfares = new List<ResponseFare>();

                // Passengers: Eliminate NumberOfPassenger
                List<FaresRequestPassenger> paxes = new List<FaresRequestPassenger>();
                foreach (FaresRequestPassenger pax in m_Request.Paxes)
                    for (int p = 0; p < pax.NumberOfPassenger; p++)
                        paxes.Add(new FaresRequestPassenger(pax) { NumberOfPassenger = 1 });
                m_Request.Paxes = paxes.ToArray();

                if (GetNbOfPaxesWithoutInfants(m_Request.Paxes) > 9 || GetNbOfAdults(m_Request.Paxes) < GetNbOfInfants(m_Request.Paxes))
                    return WebFareErrors.ERR_TOO_MANY_PASSENGER;

                if (m_Request.Paxes.Any(p => string.IsNullOrWhiteSpace(p.PassType) || !"ADT,CHD,INF".Contains(p.PassType)))
                    return WebFareErrors.ERR_INVALID_PAX_TYPE;

                if (!Apis)
                    Apis = AuxAirArabiaONEAPI.IsApis(m_szODs[0]) || AuxAirArabiaONEAPI.IsApis(m_szODs[1]);

                // collect flights                                    
                List<ResponseFare> Fares = new List<ResponseFare>();
                List<Flight> faOutbound = new List<Flight>();
                List<Flight> faInbound = new List<Flight>();

                
                GetFlights(carrierConfigData, ref Fares, ref faOutbound, ref faInbound);
                if (IsCancelled())
                    return WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;

                    if (faOutbound.Count == 0 || !Oneway && (faInbound.Count == 0))
                        //continue;
                        return 0;
                    BuildFares41(faOutbound.ToArray(), faInbound.ToArray(), out Responses, m_Request.NumberOfFares); // combine the outbound and inbound flights
                if (Responses == null)
                    //continue;
                    return 0;

                // fill response fares                     
                for (int i = 0; i < Responses.Length; i++)
                {
                    if (Oneway || (Responses[i].FlightsOut[0].Segments[0].BrandName == Responses[i].FlightsIn[0].Segments[0].BrandName))   // Filter out different brandnames
                    {
                        PerformFillFare41(ref Responses[i], "", actagent); // coverts the one currency to another and other
                        respfares.Add(Responses[i]);
                    }
                }

                if (InBooking)
                    LogOutFoundFares(new System.Collections.ArrayList(respfares), true);

                if (respfares.Count > 0)
                    m_Responses.AddRange(respfares);
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(m_szCarrierCode + "|Error|" + m_TransactionID, ex.ToString());
            }
            return m_Responses.Count;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        int GetFlights(CarrierConfigData configData, ref List<ResponseFare> Fares, ref List<Flight> faOutbound, ref List<Flight> faInbound)
        {
            string logfile = InBooking ? $"{m_szCarrierCode}|i|{m_TransactionID}" : "";

            try
            {
                LegFareDates[] faredates = LegFareDates.GenerateLegFareDates(m_Request);
                object flightRQ = ComposeFlightRQ(configData, faredates);
                if (flightRQ == null)
                {
                    Console.WriteLine("🚨 Error: Failed to compose Flight request.");
                    return 0;
                }

                object flightRS = null;
                int actionState = InBooking ? 1 : (ReturnOfferID ? 2 : 0);

                if (string.IsNullOrWhiteSpace(configData.PromoCode) ||
                    configData.PromoCode.ToUpper().Contains("BASIC") ||
                    (!configData.PromoCode.ToUpper().Contains("BASIC") && !configData.PromoCode.ToUpper().Contains("OPTIMA")))
                {
                    for (int i = 0; i < (InBooking ? 3 : 1); i++)
                    {
                        string action = IsCalendarFares ? "Calendar" : "Flight";
                        flightRS = APIConnection.APICall(
                            configData,
                            m_TransactionID,
                            action,
                            flightRQ,
                            m_nTimeout,
                            ref SessionData,
                            actionState,
                            logfile
                        );
                        if (InBooking)
                        {
                            if (flightRS != null)
                                break;
                            Console.WriteLine("🔄 Retrying Flight API call...");
                            Thread.Sleep(1000);
                        }
                    }

                    if (flightRS == null)
                    {
                        Console.WriteLine("🚨 Error: Invalid response from Flight API.");
                        return 0;
                    }

                    if (IsCancelled())
                    {
                        Console.WriteLine("🚨 Operation cancelled. Exiting...");
                        return 0;
                    }

                    // ✅ Deserialize JSON string to FlightSearchResponse
                    var flightResponse = JsonConvert.DeserializeObject<FlightSearchResponse>(flightRS.ToString());
                    if (flightResponse != null)
                        ParseFlightRS(flightResponse, configData, faredates, ref Fares, ref faOutbound, ref faInbound);
                }

                if (CarrierVersion == "VY" && !IsCalendarFares &&
                    (string.IsNullOrWhiteSpace(configData.PromoCode) ||
                    configData.PromoCode.ToUpper().Contains("OPTIMA") ||
                    (!configData.PromoCode.ToUpper().Contains("BASIC") && !configData.PromoCode.ToUpper().Contains("OPTIMA"))))
                {
                    flightRS = APIConnection.APICall(
                        configData,
                        m_TransactionID,
                        "Flight",
                        flightRQ,
                        m_nTimeout,
                        ref SessionData,
                        actionState,
                        logfile
                    );

                    if (flightRS != null)
                    {
                        var flightResponse = JsonConvert.DeserializeObject<FlightSearchResponse>(flightRS.ToString());
                        if (flightResponse != null)
                            ParseFlightRS(flightResponse, configData, faredates, ref Fares, ref faOutbound, ref faInbound);
                    }
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", m_TransactionID, ex.ToString());
            }

            return Fares.Count;
        }

        int ParseFlightRS(object flightRS, CarrierConfigData configData, LegFareDates[] faredates, ref List<ResponseFare> Fares, ref List<Flight> faOutbound, ref List<Flight> faInbound)
        {
            try
            {
                var flightResponse = flightRS as FlightSearchResponse;
                if (flightResponse == null || flightResponse.ondWiseFlightCombinations == null)
                    return 0;

                int paxNb = GetNbOfPaxesWithoutInfants(m_Request.Paxes);
                Dictionary<string, ResponseFare> faresIDs = new Dictionary<string, ResponseFare>();
                TaxBreakDowns = InBooking ? new Dictionary<string, Dictionary<string, List<TaxDetail>>>() : null;

                foreach (var ondEntry in flightResponse.ondWiseFlightCombinations)
                {
                    string ondRoute = ondEntry.Key;
                    var dateWiseFlights = ondEntry.Value.dateWiseFlightCombinations;
                    if (dateWiseFlights == null) continue;

                    foreach (var dateEntry in dateWiseFlights)
                    {
                        string flightDate = dateEntry.Key;
                        var flightCombination = dateEntry.Value;
                        if (flightCombination == null || flightCombination.flightOptions == null)
                            continue;

                        foreach (var option in flightCombination.flightOptions)
                        {
                            var firstCabin = option.cabinPrices?.FirstOrDefault();
                            if (firstCabin == null || option.flightSegments == null || !option.flightSegments.Any())
                            {
                                Console.WriteLine($"❌ Skipping: Missing cabin or segment data for {ondRoute} on {flightDate}");
                                continue;
                            }

                            // Extract fare details
                            decimal baseFare = firstCabin.price;
                            decimal tax = 0m; // Optional: add tax parsing here if available
                            string brandName = MapFareFamilyToBrand(firstCabin.fareFamily);
                            string farebase = ""; // Not provided in this model

                            // Convert all flight segments
                            var convertedFlights = option.flightSegments
                                .Select(s => ConvertToFlight(s, baseFare, tax, brandName, farebase))
                                .ToArray();

                            var firstSeg = convertedFlights[0].Segments[0];
                            bool isOutbound = firstSeg.DepartureCode == m_szODs[0] && firstSeg.ArrivalCode == m_szODs[1];
                            bool isInbound = !isOutbound && m_szODs.Length >= 4 && firstSeg.DepartureCode == m_szODs[2] && firstSeg.ArrivalCode == m_szODs[3];

                            if (!isOutbound && !isInbound)
                            {
                                Console.WriteLine($"⚠️ Unknown direction for flight: {firstSeg.DepartureCode} to {firstSeg.ArrivalCode}");
                                continue;
                            }

                            var fare = new ResponseFare
                            {
                                Currency = "AED",
                                FlightsOut = isOutbound ? convertedFlights : new Flight[0],
                                FlightsIn = isInbound ? convertedFlights : new Flight[0]
                            };

                            string fareKey = $"{ondRoute}|{flightDate}|{baseFare}|{(isOutbound ? "OUT" : "IN")}";

                            if (!faresIDs.ContainsKey(fareKey))
                            {
                                faresIDs[fareKey] = fare;

                                if (isOutbound)
                                    faOutbound.AddRange(convertedFlights);
                                else
                                    faInbound.AddRange(convertedFlights);

                                Console.WriteLine($"✅ Added {(isOutbound ? "Outbound" : "Inbound")} fare: {fareKey}, segments: {convertedFlights.Length}");
                            }
                        }
                    }
                }

                if (faresIDs.Count > 0)
                    Fares = faresIDs.Select(x => x.Value).ToList();

                Console.WriteLine($"✅ Parsed {faOutbound.Count} outbound flights & {faInbound.Count} inbound flights.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Exception in ParseFlightRS: {ex.Message}");
            }

            return Fares.Count;
        }

        private string MapFareFamilyToBrand(string fareFamily)
        {
            if (string.IsNullOrWhiteSpace(fareFamily)) return "Basic";
            switch (fareFamily.Trim().ToUpper())
            {
                case "BASIC": case "FAMILYBASIC": return "Basic";
                case "PLUS": case "FAMILYPLUS": case "VALUE": return "Plus";
                case "MAX": case "FAMILYMAX": case "FLEX": return "Max";
                default: return "Basic";
            }
        }


        private Flight ConvertToFlight(
            FlightSegment s,
            decimal baseFare,
            decimal tax,
            string brandName,
            string farebase)
        {
            var segment = new Segment
            {
                SegmentID = int.TryParse(s.flightSegmentId, out var id) ? id : 0,
                CarrierCode = s.flightNumber?.Substring(0, 2),
                DepartureCode = s.origin?.airportCode,
                ArrivalCode = s.destination?.airportCode,
                DepartureDate = s.departureDateTimeLocal?.Split('T')[0],
                DepartureTime = s.departureDateTimeLocal?.Split('T').ElementAtOrDefault(1),
                ArrivalDate = s.arrivalDateTimeLocal?.Split('T')[0],
                ArrivalTime = s.arrivalDateTimeLocal?.Split('T').ElementAtOrDefault(1),
                FlightNumber = s.flightNumber,
                Farebase = farebase,
                AvailSeats = 9,
                ArrivalTerminal = s.destination?.terminal,
                DepartureTerminal = s.origin?.terminal,
                BookingClass = brandName, // Or actual class if known
                CabinClass = 1,
                TravelTime = 0,
                OperatingCarrier = s.modelName,
                BrandName = brandName,
                EquipmentCode = s.aircraftModel,
                SegmentStatus = "Confirmed",
                Extensions = $"FLIGHTID={s.origin?.airportCode}{s.destination?.airportCode}{s.departureDateTimeLocal?.Split('T')[0]}{s.flightNumber}"
            };

            // 🎯 Build price part and baggage info
            string pp = $"[{baseFare:F2}:::{tax:F2}::]";
            string fb = brandName.ToUpper() == "BASIC" ? "NIL"
                       : brandName.ToUpper() == "PLUS" ? "20K"
                       : brandName.ToUpper() == "MAX" ? "30K"
                       : "";

            // 🆔 Final FlightIdentifyer
            string flightID = BuildFlightID(new[] { segment }, $"FB={fb},PP={pp}");

            return new Flight
            {
                Segments = new[] { segment },
                FlightIdentifyer = flightID + "|AED" + (baseFare + tax).ToString("F2"),
                MajorCarrier = segment.CarrierCode,
                LegPaxFares = m_Request.Paxes.Select(p => new FaresResponsePassenger
                {
                    PassType = p.PassType,
                    DOB = p.DOB,
                    Fare = baseFare.ToString("F2"),
                    Tax = tax.ToString("F2"),
                    EquivFare = baseFare.ToString("F2"),
                    EquivTax = tax.ToString("F2")
                }).ToArray()
            };
        }


        object ComposeFlightRQ(CarrierConfigData configData, LegFareDates[] faredates)
        {
            try
            {
                if (m_szODs == null || m_szODs.Length < 2)
                    return null;

                var searchOnds = new List<object>();

                // First leg (always exists)
                string depDate1 = WFEDate.GetSystemDate(faredates[0].m_DepDate).ToString("yyyy-MM-dd");
                searchOnds.Add(new
                {
                    origin = new { code = m_szODs[0], locationType = "AIRPORT" },
                    destination = new { code = m_szODs[1], locationType = "AIRPORT" },
                    searchStartDate = depDate1,
                    searchEndDate = depDate1,
                    preferredDate = depDate1,
                    bookingType = "NORMAL",
                    cabinClass = "Y",
                    ondRef = $"{m_szODs[0]}/{m_szODs[1]}",
                    interlineQuoteDetails = (object)null
                });

                // Return leg (if exists)
                if (faredates.Length > 1 && m_szODs.Length >= 4)
                {
                    string depDate2 = WFEDate.GetSystemDate(faredates[1].m_DepDate).ToString("yyyy-MM-dd");
                    searchOnds.Add(new
                    {
                        origin = new { code = m_szODs[2], locationType = "AIRPORT" },
                        destination = new { code = m_szODs[3], locationType = "AIRPORT" },
                        searchStartDate = depDate2,
                        searchEndDate = depDate2,
                        preferredDate = depDate2,
                        bookingType = "NORMAL",
                        cabinClass = "Y",
                        ondRef = $"{m_szODs[2]}/{m_szODs[3]}",
                        interlineQuoteDetails = (object)null
                    });
                }

                // Pax counts
                int adultCount = GetNbOfAdults(m_Request.Paxes);
                int childCount = GetNbOfChildren(m_Request.Paxes);
                int infantCount = GetNbOfInfants(m_Request.Paxes);

                string brandedFare = IsCalendarFares ? "Basic" :
                    (string.IsNullOrWhiteSpace(configData.PromoCode) || !"Basic,Plus,Max".Contains(configData.PromoCode) ? "All" : configData.PromoCode);

                var flightRequest = new
                {
                    searchOnds = searchOnds.ToArray(),
                    paxCounts = new[]
                    {
                new { count = adultCount, paxType = "ADT" },
                new { count = childCount, paxType = "CHD" },
                new { count = infantCount, paxType = "INF" }
            },
                    isReturn = faredates.Length > 1,
                    currencyCode = "AED",
                    cabinClass = "Y",
                    metaData = new
                    {
                        agentCode = "AABCMN8317",
                        country = "AE",
                        station = m_szODs[0],
                        salesChannel = "OTA",
                        otherMetaData = new[]
                        {
                    new { metaDataKey = "SKIP_OND_MERGE", metaDataValue = "false" }
                }
                    }
                };

                return flightRequest;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ComposeFlightRQ error: " + ex.Message);
                return null;
            }
        }

        public override string FillFareIDGeneralField(ResponseFare fare)
		{
			// *** Add extra info to general field of FareID here
			return base.FillFareIDGeneralField(fare) + ",SRC=FS";
		}

		public override string FillFareIDCorpField()
		{
			// *** Add corporatecodes to corporate field of FareID here
			return base.FillFareIDCorpField();
		}

		protected override int GetCalendarFaresPlugin()
		{
			try
			{
				// *** Implement CalendarFares functionality here

			}
			catch (System.Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(m_szCarrierCode + "|Error|" + m_TransactionID, ex.ToString());
			}
			return m_Responses.Count;
		}

        int ParseAirShoppingRS(IATA_AirShoppingRS airShoppingRS, CarrierConfigData configData, FareDates faredates, ref List<ResponseFare> Fares, ref List<Flight> faOutbound, ref List<Flight> faInbound)
        {
            try
            {
                OffersGroupType offergroup = (airShoppingRS.Items?.FirstOrDefault(x => x is AirShoppingResponseType) as AirShoppingResponseType).OffersGroup;
                if (offergroup?.CarrierOffers == null)
                    return 0;
                DataListsType datalist = (airShoppingRS.Items?.FirstOrDefault(x => x is AirShoppingResponseType) as AirShoppingResponseType).DataLists;
                if (datalist == null)
                    return 0;

                int paxNb = GetNbOfPaxesWithoutInfants(m_Request.Paxes);
                DateTime depDateOut = WFEDate.GetSystemDate(faredates.m_szOutDate);
                DateTime depDateIn = Oneway ? depDateOut : WFEDate.GetSystemDate(faredates.m_szInDate);
                Dictionary<string, ResponseFare> faresIDs = new Dictionary<string, ResponseFare>();
                TaxBreakDowns = InBooking ? new Dictionary<string, Dictionary<string, List<TaxDetail>>>() : null;
                string rules = "";

                foreach (CarrierOffersType carrieroffer in offergroup.CarrierOffers)
                {
                    if (carrieroffer.Offer != null)
                    {
                        foreach (NewOfferType offer in carrieroffer.Offer)
                        {
                            if ("VY TR".Contains(CarrierVersion))
                                ParseFlights(offer, datalist, faredates, depDateOut, depDateIn, paxNb, ref faOutbound, ref faInbound, ref rules);
                        }
                    }
                    //					ParseCalendar(airlineoffer, faredates, depDateOut, depDateIn, ref faresIDs, ref faOutbound, ref faInbound);
                }
                if (faresIDs.Count > 0)
                    Fares = faresIDs.Select(x => x.Value).ToList();
            }
            catch (Exception ex)
            {

            }
            return 0;
        }

        /////////////////////////////////////////////////////////////////////////////////////////////////////
        int ParseFlights(NewOfferType offer, DataListsType datalist, FareDates faredates, DateTime depDateOut, DateTime depDateIn, int paxNb, ref List<Flight> faOutbound, ref List<Flight> faInbound, ref string rules)
        {
            try
            {
                FareDetailType[] flightPrices = null;
                string offerID = "", fareBase = "";


                NewOfferItemType[] prices = offer.OfferItem.Where(o => o.FareDetail?.ElementAtOrDefault(0) != null).ToArray();
                string[] flightIDrefs = (offer.OfferItem.FirstOrDefault(i => i?.Service?.FirstOrDefault(s => s.OfferServiceAssociation.Item is PaxJourneyRefType) != null)?.Service?.FirstOrDefault()?.OfferServiceAssociation?.Item as PaxJourneyRefType)?.PaxJourneyRefID;
                flightPrices = prices.ElementAtOrDefault(0)?.FareDetail;
                offerID = offer.OfferID + "_" + offer.OwnerCode + ";" + string.Join(";", offer.OfferItem.Select(x => x.OfferItemID + ":" + x.Service?.ElementAtOrDefault(0)?.PaxRefID.Aggregate((s1, s2) => s1 + " " + s2))) + ".";

                string farePrice = "", fee = "";
                string currency = m_Request.CurrencyCode;
                var paxPrices = ParsePaxPrices(CarrierVersion, prices, 1, ref currency, ref farePrice, ref fee, InBooking);
                double childDiscount = 0.0, teenDiscount = 0.0;
                var discountcode = GetSpecialDiscountCode(CarrierVersion, m_Request.SpecialDiscounts);

                // rules
                string ruleName = "", handBag = "", holdBag = "", hold = "";

                // segments
                foreach (var flightIDref in flightIDrefs)
                {
                    Segment[] Segs = BuildSegments(CarrierVersion, datalist, flightIDref, flightPrices, paxNb, m_Request.CabinClass, out int legTravelTime);
                    if (Segs?.ElementAtOrDefault(0) == null)
                        continue;
                    if (CarrierVersion == "VY")
                    {
                        // Add BookingClass
                        string bc = AuxAirArabiaONEAPI.GetValueRegex(offer.OfferID, @"\^\w+\~(\w)", 1);
                        foreach (Segment s in Segs)
                            s.BookingClass = bc;
                    }

                    bool outbound = Segs[0].DepartureCode == m_szODs[0] && Segs.Last().ArrivalCode == m_szODs[1];
                    if (Segs?.ElementAtOrDefault(0) != null)
                    {
                        if (faredates.CheckDates(m_Request, Segs[0].DepartureDate, outbound) && faredates.CheckTimes(Segs, outbound))
                        {
                            int cell = 0;
                            if (IsCalendarFares)
                            {
                                DateTime actDate = WFEDate.GetSystemDate(Segs[0].DepartureDate);
                                if (!faredates.GetCalendarCells(m_Request, outbound ? depDateOut : depDateIn, actDate, outbound, out cell))
                                    continue;
                                Segs[0].EquipmentCode = cell.ToString();
                            }
                            holdBag = Segs[0].BrandName.Contains("OPTIMA") ? "25" : "0";
                            string offerDesc = AuxAirArabiaONEAPI.BuildJSON(
                                    "C", "oid", offer.OfferID,
                                    "C", "owner", offer.OwnerCode,
                                    "C", "exp", offer.OfferExpirationTimeLimitDateTimeSpecified ? offer.OfferExpirationTimeLimitDateTime.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fff'Z'") : "",
                                    "C", "ototal", offer.TotalPrice?.TotalAmount?.Value.ToString("F2", nfi),
                                    "A", "oiids", string.Join(",", offer.OfferItem.Select(x => "\"" + x.OfferItemID + ":" + x.Service?.ElementAtOrDefault(0)?.PaxRefID.Aggregate((s1, s2) => s1 + " " + s2) + "\"")),
                                    "EA", "", "",
                                    "C", "flightid", flightIDref,
                                    "A", "segmentids", string.Join(",", Segs.Select(s => "\"" + s.Extensions + "\"").ToArray()),
                                    "EA", "", "",
                                    "A", "paxids", string.Join(",", datalist.PaxList.Select(p => p.PaxID).ToArray()),
                                    "EA", "", ""
                            );
                            string flightID = BuildFlightID(Segs).Replace("@@", "@FB=" + holdBag + (discountcode != "" ? ",DISC=" + discountcode : "") + ",OFFERDESC=" + offerDesc + "@");

                            Flight SingleFlight = new Flight()
                            {
                                FlightIdentifyer = flightID + "|" + currency + farePrice,
                                Segments = Segs,
                                ClassOfFlight = currency + "|" + farePrice + "|" + cell + "|" + currency + farePrice,
                                LegTravelTime = legTravelTime,
                                Reserved = offerDesc
                            };
#if DEBUG
                            SingleFlight.Extensions = SingleFlight.Reserved;
#endif
                            if (InBooking && paxPrices.First().Value.Item4 != null)
                                TaxBreakDowns[SingleFlight.FlightIdentifyer] = paxPrices.ToDictionary(x => x.Key, y => y.Value.Item4);
                            InitFlightFares(m_Request, ref SingleFlight);
                            for (int i = 0; i < SingleFlight.LegPaxFares.Length; i++)
                            {
                                var pax = SingleFlight.LegPaxFares[i];
                                int idx = i + 1;
                                Tuple<double, double, double, List<TaxDetail>> p;
                                p = paxPrices.First(x => x.Key == pax.Extensions).Value;
                                pax.EquivFare = p.Item1.ToString("f", nfi);
                                pax.EquivTax = p.Item2.ToString("f", nfi);
                            }
                            (outbound ? faOutbound : faInbound).Add(SingleFlight);
                        }
                    }
                }
                return faOutbound.Count;
            }
            catch { }
            return 0;
        }

        public static Segment[] BuildSegments(string CarrierVersion, DataListsType datalist, string flightID, FareDetailType[] flightPrices, int paxNb, int cclass, out int legtraveltime)
        {
            legtraveltime = 0;

            try
            {
                List<Segment> segments = new List<Segment>();
                string[] segIDs = null;
                if (string.IsNullOrWhiteSpace(flightID))
                {
                    segIDs = datalist.PaxSegmentList?.Select(s => s.PaxSegmentID)?.ToArray();
                }
                else
                {
                    PaxJourneyType paxjourney = datalist.PaxJourneyList.FirstOrDefault(j => j.PaxJourneyID == flightID);
                    if (!string.IsNullOrWhiteSpace(paxjourney?.Duration))
                    {
                        string[] t = Regex.Split(paxjourney.Duration, @"PT(\d+)H(\d+)M", RegexOptions.IgnoreCase);
                        legtraveltime = t.Length > 1 ? int.Parse(t[1]) * 60 + int.Parse(t[2]) : 0;
                    }
                    segIDs = paxjourney?.PaxSegmentRefID;
                }
                List<PaxSegmentType> segs = segIDs.Select(s => datalist.PaxSegmentList.FirstOrDefault(p => p.PaxSegmentID == s)).ToList();
                int segID = 0;
                foreach (PaxSegmentType seg in segs)
                {
                    // calculate traveltime
                    DatedMarketingSegmentType markseg = datalist.DatedMarketingSegmentList.FirstOrDefault(d => d.DatedMarketingSegmentId == seg.DatedMarketingSegmentRefId);
                    DatedOperatingSegmentType opseg = datalist.DatedOperatingSegmentList.FirstOrDefault(x => x.DatedOperatingSegmentId == markseg.DatedOperatingSegmentRefId);
                    string opcarrier = opseg.CarrierDesigCode;
                    if (!string.IsNullOrWhiteSpace(opseg.DisclosureRefID))
                        opcarrier = AuxAirArabiaONEAPI.GetValueRegex(datalist.DisclosureList.FirstOrDefault(x => x.DisclosureID == opseg.DisclosureRefID)?.Desc?.FirstOrDefault()?.DescText, @"\((.*?)\)", 1);
                    string[] subsegids = opseg.DatedOperatingLegRefID;
                    DatedOperatingLegType[] subsegs = datalist.DatedOperatingLegList.Where(x => subsegids.Contains(x.DatedOperatingLegID)).ToArray();
                    // legs of a segment
                    List<Segment> subSegments = new List<Segment>();
                    foreach (DatedOperatingLegType leg in subsegs)
                    {
                        subSegments.Add(new Segment()
                        {
                            DepartureCode = leg.Dep.IATA_LocationCode,
                            DepartureDate = leg.Dep.AircraftScheduledDateTime.ToString("yyyyMMdd"),
                            DepartureTime = leg.Dep.AircraftScheduledDateTime.ToString("HHmm"),
                            ArrivalCode = leg.Arrival.IATA_LocationCode,
                            ArrivalDate = leg.Arrival.AircraftScheduledDateTime.ToString("yyyyMMdd"),
                            ArrivalTime = leg.Arrival.AircraftScheduledDateTime.ToString("HHmm"),
                            CarrierCode = markseg.CarrierDesigCode,
                            FlightNumber = markseg.MarketingCarrierFlightNumberText,
                            OperatingCarrier = opcarrier,
                            EquipmentCode = leg.IATA_AircraftType?.IATA_AircraftTypeCode ?? leg.CarrierAircraftType?.CarrierAircraftTypeCode,
                            AvailSeats = paxNb,
                            SegmentID = ++segID,
                            Reserved = seg.PaxSegmentID + "_" + leg.DatedOperatingLegID,
                            Extensions = seg.PaxSegmentID
                        });
                    }
                    if (!string.IsNullOrWhiteSpace(opseg.Duration))
                    {
                        string[] t = Regex.Split(opseg.Duration, @"PT(\d+)H(\d+)M", RegexOptions.IgnoreCase);
                        subSegments.First().TravelTime = t.Length > 1 ? int.Parse(t[1]) * 60 + int.Parse(t[2]) : 0;
                    }

                    segments.AddRange(subSegments);
                }

                if (flightPrices != null)
                {
                    var paxFareDetail = flightPrices.FirstOrDefault(f => f.PaxRefID.Contains(datalist.PaxList.First().PaxID));

                    foreach (Segment s in segments)
                    {
                        PriceClassType pc = datalist.PriceClassList?.FirstOrDefault();  // VY
                        int cabin = 1; //VY

                        if (CarrierVersion == "TR")
                        {
                            var paxFareComp = paxFareDetail?.FareComponent?.FirstOrDefault(c => c.PaxSegmentRefID.Contains(s.Reserved.Split('_')[0]));
                            if (paxFareComp == null)
                                paxFareComp = paxFareDetail?.FareComponent?.FirstOrDefault();
                            pc = datalist.PriceClassList.FirstOrDefault(p => p.PriceClassID == paxFareComp.PriceClassRefID);
                            cabin = paxFareComp.CabinType?.CabinTypeCode == "5" ? 1 : 8;  // economy, premium economy
                        }
                        s.BrandName = pc?.Name?.ToUpper(); // (string.IsNullOrWhiteSpace(paxFareComp.CabinType?.CabinTypeName) ? priceClass?.Name : paxFareComp.CabinType?.CabinTypeName).ToUpper();
                        s.CabinClass = cabin;  // paxFareComp.CabinType?.CabinTypeCode == "P" ? 8 : (paxFareComp.CabinType?.CabinTypeCode == "C" ? 2 : 1);
                        s.BookingClass = ""; // string.IsNullOrWhiteSpace(paxFareComp.CabinType?.CabinTypeCode) ? priceClass?.CabinType?.FirstOrDefault()?.CabinTypeCode : paxFareComp.CabinType?.CabinTypeCode;
                        s.Farebase = pc.FareBasisCode ?? pc?.Code;  //string.IsNullOrWhiteSpace(paxFareComp?.FareBasisCode) ? priceClass?.FareBasisCode : paxFareComp?.FareBasisCode;
                    }
                    if (cclass > 0)
                    {
                        if (cclass == 1 && segments.Any(x => x.CabinClass != 1) || cclass % 2 == 0 && !segments.Any(x => (x.CabinClass & cclass) > 0) || (cclass % 2 == 1 && segments.Any(x => (x.CabinClass & cclass) == 0)))
                            return null;
                    }
                }
                return segments.ToArray();
            }
            catch (Exception ex)
            { }
            return null;
        }

        /// ***********************************************************************************************


        public static string BuildFlightID(Segment[] segments, string pars = "")
        {
            var id = "";
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                int j = i + 1;
                for (; j < segments.Length; j++)
                {
                    if (segments[j].EquipmentCode != "stop")
                        break;
                }
                id += $"{seg.CarrierCode},{seg.OperatingCarrier},{seg.FlightNumber},{seg.DepartureCode},{segments[j - 1].ArrivalCode},{seg.DepartureDate},{seg.DepartureTime},{segments[j - 1].ArrivalDate},{segments[j - 1].ArrivalTime},{seg.BookingClass},{seg.Farebase},{seg.BrandName},{seg.Extensions};";
            }
            id += "@@" + pars + "@@";
            return id;
        }

        public static Dictionary<string, Tuple<double, double, double, List<TaxDetail>>> ParsePaxPrices(string CarrierVersion, NewOfferItemType[] paxprices, int legs, ref string CurrencyCode, ref string farePrice, ref string fee, bool tbd = false)
        {
            try
            {
                Dictionary<string, Tuple<double, double, double, List<TaxDetail>>> paxPrices = new Dictionary<string, Tuple<double, double, double, List<TaxDetail>>>();
                foreach (var paxprice in paxprices)
                {
                    foreach (var pp in paxprice.FareDetail)
                    {
                        var dt = pp.Price != null ? pp.Price.Discount : pp?.FarePriceType?.FirstOrDefault()?.Price?.Discount;
                        double disc = dt?.DiscountAmount?.Value == null ? 0.0 : (double)dt.DiscountAmount.Value;
                        double b = (double)(pp.Price != null ? pp.Price.BaseAmount.Value : pp.FarePriceType?.FirstOrDefault()?.Price?.BaseAmount?.Value) + disc;
                        double t = (double)(pp.Price != null ? pp.Price.TotalAmount.Value : pp.FarePriceType?.FirstOrDefault()?.Price?.TotalAmount?.Value) - b;
                        List<TaxDetail> td = null;
                        if (pp.FarePriceType?.FirstOrDefault()?.Price?.TaxSummary?.FirstOrDefault()?.Tax?.ElementAtOrDefault(0) != null)
                            td = pp.FarePriceType?.FirstOrDefault()?.Price?.TaxSummary?.FirstOrDefault()?.Tax.Select(tx => new TaxDetail(tx.TaxCode + " " + tx.DescText + (tx.Country?.CountryCode != null ? (" " + tx.Country?.CountryCode) : ""), "", tx.Amount.Value.ToString("F2", nfi), tx.Amount.CurCode)).ToList();
                        pp.PaxRefID.ToList().ForEach(x => paxPrices.Add(x, Tuple.Create(b / legs, t / legs, 0.0, td)));
                        CurrencyCode = pp.Price != null ? pp.Price.BaseAmount.CurCode : pp.FarePriceType?.FirstOrDefault()?.Price?.BaseAmount?.CurCode;
                    }
                }

                farePrice = (paxPrices.First().Value.Item1 + paxPrices.First().Value.Item2).ToString("f", nfi);
                fee = paxPrices.Sum(x => x.Value.Item3).ToString("f", nfi);
                return paxPrices;
            }
            catch { }
            return null;
        }
        
        public static string GetSpecialDiscountCode(string CarrierVersion, int specDiscount)
        {
            if (CarrierVersion == "VY")
            {
                switch (specDiscount)
                {
                    case 1:
                        return "RESIDENT";
                    case 2:
                        return "FN1";
                    case 3:
                        return "RFN1";
                    case 4:
                        return "FN2";
                    case 5:
                        return "RFN2";
                    default:
                        return "";
                }
            }
            return "";
        }
      
    }

    // This class is required to check departure/arrivel date/times
    public class LegFareDates
	{
		public string m_DepDate;
		public DateTime m_dtDepDate;
		public string m_DepTime;
		public bool m_Dep;
		public int m_TimeWindow;
		public int m_CheckBack;
		public int m_CheckAhead;

		public LegFareDates(FaresRequestLeg RequestLeg)
		{
			m_Dep = true;
			if (!string.IsNullOrEmpty(RequestLeg.DepartureDate))
			{
				m_DepDate = RequestLeg.DepartureDate;
				if (!string.IsNullOrEmpty(RequestLeg.DepartureTime))
					m_DepTime = RequestLeg.DepartureTime;
			}
			else
			{
				if (!string.IsNullOrEmpty(RequestLeg.ArrivalDate))
				{
					m_DepDate = RequestLeg.ArrivalDate;
					if (!string.IsNullOrEmpty(RequestLeg.ArrivalTime))
						m_DepTime = RequestLeg.ArrivalTime;
					m_Dep = false;
				}
			}
			m_dtDepDate = WFEDate.GetSystemDate(m_DepDate);
			m_TimeWindow = RequestLeg.TimeWindow;
			m_CheckBack = RequestLeg.CheckBack;
			m_CheckAhead = RequestLeg.CheckAhead;
		}

		public static LegFareDates[] GenerateLegFareDates(FaresRequest FaresRequest)
		{
			try
			{
				return FaresRequest.RequestLegs.Select(x => new LegFareDates(x)).ToArray();
			}
			catch { }
			return null;
		}

		public bool CheckLegDates(WebFareGeneral.Segment[] Segments)
		{
			try
			{
				if (m_CheckBack + m_CheckAhead > 0)
				{
					DateTime dtFrom = WFEDate.GetSystemDate(m_DepDate).AddDays(-m_CheckBack);
					DateTime dtTo = WFEDate.GetSystemDate(m_DepDate).AddDays(m_CheckAhead);
					DateTime dt = WFEDate.GetSystemDate(m_Dep ? Segments[0].DepartureDate : Segments.Last().ArrivalDate);
					return dtFrom <= dt && dt <= dtTo;
				}
				else
					return m_Dep ? Segments[0].DepartureDate == m_DepDate : Segments.Last().ArrivalDate == m_DepDate;
			}
			catch { }
			return false;
		}

		public bool CheckLegTimes(WebFareGeneral.Segment[] Segs)
		{
			if (m_DepTime == "")
				return true;

			if (m_Dep)
				return CheckLegTime(Segs[0].DepartureDate, Segs[0].DepartureTime);
			else
				return CheckLegTime(Segs.Last().ArrivalDate, Segs.Last().ArrivalTime);
		}

		public bool CheckLegTime(string date, string time)
		{
			try
			{
				DateTime dtorig = WFEDate.GetSystemDateTime(date, m_DepTime);
				DateTime dtact = WFEDate.GetSystemDateTime(date, time);

				if (m_TimeWindow <= 0)
					return m_Dep ? (dtact >= dtorig ? true : false) : (dtact <= dtorig ? true : false);
				else
					return dtorig.AddHours(-m_TimeWindow) <= dtact && dtact <= dtorig.AddHours(m_TimeWindow) ? true : false;
			}
			catch { }
			return false;
		}
	}

    public class FareDates
    {
        public string m_szOutDate;
        public string m_szOutTime;
        public bool m_bDepOut;

        public string m_szInDate;
        public string m_szInTime;
        public bool m_bDepIn;

        public int m_TimeOut;
        public int m_TimeIn;

        public FareDates(FaresRequest Request)
        {
            m_TimeOut = Request.TimeWindowOut;
            m_TimeIn = Request.TimeWindowIn;

            m_szOutDate = "";
            m_szOutTime = "";
            m_bDepOut = true;
            if (!string.IsNullOrEmpty(Request.DepartureDateOut))
            {
                m_szOutDate = Request.DepartureDateOut;
                if (!string.IsNullOrEmpty(Request.DepartureTimeOut))
                    m_szOutTime = Request.DepartureTimeOut;
            }
            else
            {
                if (!string.IsNullOrEmpty(Request.ArrivalDateOut))
                {
                    m_szOutDate = Request.ArrivalDateOut;
                    if (!string.IsNullOrEmpty(Request.ArrivalTimeOut))
                        m_szOutTime = Request.ArrivalTimeOut;
                    m_bDepOut = false;
                }
            }

            m_szInDate = "";
            m_szInTime = "";
            m_bDepIn = true;
            if (!string.IsNullOrEmpty(Request.DepartureDateIn))
            {
                m_szInDate = Request.DepartureDateIn;
                if (!string.IsNullOrEmpty(Request.DepartureTimeIn))
                    m_szInTime = Request.DepartureTimeIn;
            }
            else
            {
                if (!string.IsNullOrEmpty(Request.ArrivalDateIn))
                {
                    m_szInDate = Request.ArrivalDateIn;
                    if (!string.IsNullOrEmpty(Request.ArrivalTimeIn))
                        m_szInTime = Request.ArrivalTimeIn;
                    m_bDepIn = false;
                }
            }

        }


        public bool CheckDates(FaresRequest Request, string depDate, bool bOut)
        {

            if (bOut)
            {
                if (Request.CheckBackOut + Request.CheckAheadOut > 0)
                {
                    DateTime dt = WFEDate.GetSystemDate(depDate);
                    DateTime dtFrom = WFEDate.GetSystemDate(m_szOutDate).AddDays(-Request.CheckBackOut);
                    DateTime dtTo = WFEDate.GetSystemDate(m_szOutDate).AddDays(Request.CheckAheadOut);
                    return dt >= dtFrom && dt <= dtTo;
                }
                else
                    return depDate == m_szOutDate;
            }
            else
            {
                if (Request.CheckBackIn + Request.CheckAheadIn > 0)
                {
                    DateTime dt = WFEDate.GetSystemDate(depDate);
                    DateTime dtFrom = WFEDate.GetSystemDate(m_szInDate).AddDays(-Request.CheckBackIn);
                    DateTime dtTo = WFEDate.GetSystemDate(m_szInDate).AddDays(Request.CheckAheadIn);
                    return dt >= dtFrom && dt <= dtTo;
                }
                else
                    return depDate == m_szInDate;
            }

        }


        public bool CheckTimes(Segment[] Segs, bool bOut)
        {

            Segment seg = null;
            if (bOut)
            {
                if (m_szOutTime == "")
                    return true;
                if (m_bDepOut)
                {
                    seg = Segs[0];
                    return CheckTimes(seg.DepartureDate, m_szOutTime, m_TimeOut, seg.DepartureDate, seg.DepartureTime, true);
                }
                else
                {
                    seg = Segs[Segs.Length - 1];
                    return CheckTimes(seg.ArrivalDate, m_szOutTime, m_TimeOut, seg.ArrivalDate, seg.ArrivalTime, false);
                }
            }
            else
            {
                if (m_szInTime == "")
                    return true;
                if (m_bDepIn)
                {
                    seg = Segs[0];
                    return CheckTimes(seg.DepartureDate, m_szInTime, m_TimeIn, seg.DepartureDate, seg.DepartureTime, true);
                }
                else
                {
                    seg = Segs[Segs.Length - 1];
                    return CheckTimes(seg.ArrivalDate, m_szInTime, m_TimeIn, seg.ArrivalDate, seg.ArrivalTime, false);
                }
            }

        }


        public static bool CheckTimes(string szDate1, string szTime1, int hours, string szDate2, string szTime2, bool bOut)
        {
            try
            {
                DateTime dt1 = WFEDate.GetSystemDateTime(szDate1, szTime1);
                DateTime dt2 = WFEDate.GetSystemDateTime(szDate2, szTime2);
                if (hours <= 0)
                {
                    if (bOut)
                    {
                        if (dt2.CompareTo(dt1) >= 0)
                            return true;
                    }
                    else
                    {
                        if (dt1.CompareTo(dt2) >= 0)
                            return true;
                    }
                }
                else
                {
                    DateTime dts = dt1.AddHours(-hours);
                    DateTime dte = dt1.AddHours(hours);
                    if (dt2.CompareTo(dts) >= 0 && dt2.CompareTo(dte) <= 0)
                        return true;
                }
            }
            catch
            {
            }
            return false;
        }


        ///************************************************************************************************
        /// 
        /// ***********************************************************************************************
        public bool GetCalendarCells(FaresRequest Request, DateTime depDate, DateTime actDate, bool bOut, out int days)
        {
            days = (actDate - depDate).Days;
            if (days < 0 && (bOut ? Request.CheckBackOut : Request.CheckBackIn) + days < 0)
                return false;
            if (days > 0 && (bOut ? Request.CheckAheadOut : Request.CheckAheadIn) - days < 0)
                return false;
            return true;
        }
    }
}