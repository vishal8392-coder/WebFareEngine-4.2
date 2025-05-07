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
        int GetFlights1(CarrierConfigData configData, ref List<Flight> faOutbound, ref List<Flight> faInbound)
        {
            string logfile = InBooking ? m_szCarrierCode + "|i|" + m_TransactionID : "";

            try
            {
                //FareDates faredates = new FareDates(m_Request);
                //login
                //fare/flight search getAvailability
                //parse the response, create outbound/inboundflights




                LegFareDates[] faredates = LegFareDates.GenerateLegFareDates(m_Request);
                object flightRQ = ComposeFlightRQ(configData, faredates);
                //if (string.IsNullOrWhiteSpace(flightRQ))
                //    return 0;

                int actionState = InBooking ? 1 : (ReturnOfferID ? 2 : 0);
                APIConnection.APICall(configData, m_TransactionID, "JWT", "flight", m_nTimeout, ref SessionData);

                var flightRS = APIConnection.APICall(configData, m_TransactionID, "Flight", flightRQ, m_nTimeout, ref SessionData);

                return 0;
                //APICall(CarrierConfigData configData, string transactionID, string method, object Request, int nTimeout, ref SessionData sessionData, int actionState = 0, string logfile = "", string mask = "", string extraPar = "")
                //           if (string.IsNullOrWhiteSpace(JWTtoken))
                //               return 0;
                //           SessionData = new SessionData(configData, JWTtoken);

                //           for (int i = 0; i < (InBooking ? 3 : 1); i++)
                //           {
                //               string action = IsCalendarFares ? "Calendar" : "Flight";
                //               flightRS = APIConnection.APICall(configData, m_TransactionID, action, flightRQ, m_nTimeout, ref JWTtoken, out rawresp, actionState, logfile) as HVFlightAPI.FlightAvailabilityListEnvelope;
                //               if (InBooking)
                //               {
                //                   if (flightRS?.Data != null)
                //                       break;
                //                   Thread.Sleep(1000);
                //               }
                //               /*
                //ErrorsType errs = (ErrorsType)airShoppingRS.Items.FirstOrDefault(x => x is ErrorsType);
                //if ( errs != null)
                //	ResponseError = errs.Error.Select(x => x.ShortText).Aggregate((a, b) => a + " " + b);
                //*/
                //           }

                //           respCurrency = flightRS?.Data?.FirstOrDefault()?.AvailableFares?.FirstOrDefault()?.Price?.BaseFare?.CurrencyCode;

                //           if (respCurrency == null)
                //               return 0;

                //           if (IsCancelled())
                //               return 0;

                //           ParseFlightRS(flightRS, configData, faredates, ref legs, sessionData, logfile);

            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", m_TransactionID, ex.ToString());
            }
            return faOutbound.Count;
        }


        int GetFlights(CarrierConfigData configData, ref List<ResponseFare> Fares, ref List<Flight> faOutbound, ref List<Flight> faInbound)
        {
            string logfile = InBooking ? $"{m_szCarrierCode}|i|{m_TransactionID}" : "";

            try
            {
                // ✅ Generate flight search dates
                LegFareDates[] faredates = LegFareDates.GenerateLegFareDates(m_Request);

                // ✅ Compose API request
                object flightRQ = ComposeFlightRQ(configData, faredates);
                if (flightRQ == null)
                {
                    Console.WriteLine("🚨 Error: Failed to compose Flight request.");
                    return 0;
                }

                // ✅ Initialize response object
                object flightRS = null;
                int actionState = InBooking ? 1 : (ReturnOfferID ? 2 : 0);

                // ✅ Ensure valid session before calling API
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

                    // ✅ Validate API response
                    if (flightRS == null)
                    {
                        Console.WriteLine("🚨 Error: Invalid response from Flight API.");
                        return 0;
                    }

                    // ✅ Check if operation was cancelled
                    if (IsCancelled())
                    {
                        Console.WriteLine("🚨 Operation cancelled. Exiting...");
                        return 0;
                    }

                    // ✅ Parse response (Assuming `ParseFlightRS` exists)
                    ParseFlightRS(flightRS, configData, faredates,ref Fares, ref faOutbound, ref faInbound);
                }

                // ✅ Handle "VY" CarrierVersion & Optima fares
                if (CarrierVersion == "VY" && !IsCalendarFares &&
                    (string.IsNullOrWhiteSpace(configData.PromoCode) ||
                    configData.PromoCode.ToUpper().Contains("OPTIMA") ||
                    (!configData.PromoCode.ToUpper().Contains("BASIC") && !configData.PromoCode.ToUpper().Contains("OPTIMA"))))
                {
                   

                    // ✅ Make API call for Optima fares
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
                        ParseFlightRS(flightRS, configData, faredates, ref Fares, ref faOutbound, ref faInbound);
                }
            }
            catch (Exception ex)
            {
                LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", m_TransactionID, ex.ToString());
            }

            return Fares.Count;
        }

        //string ComposeFlightRQ(CarrierConfigData configData, LegFareDates[] faredates)
        //{
        //    try
        //    {
        //        // ✅ Validate Inputs
        //        if (m_szODs == null || m_szODs.Length < 2)
        //        {
        //            Console.WriteLine("🚨 Error: Missing origin/destination codes.");
        //            return null;
        //        }

        //        if (faredates == null || faredates.Length == 0)
        //        {
        //            Console.WriteLine("🚨 Error: Fare dates are missing.");
        //            return null;
        //        }

        //        // ✅ Extract Departure & Return Dates
        //        string departureDate = WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[0].m_DepDate, -Math.Min(faredates[0].m_CheckBack, 14))).ToString("yyyy-MM-dd");

        //        string returnDate = (faredates.Length > 1)
        //            ? WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[1].m_DepDate, -Math.Min(faredates[1].m_CheckBack, 14))).ToString("yyyy-MM-dd")
        //            : "";

        //        // ✅ Validate Passenger Counts
        //        int adultCount = GetNbOfAdults(m_Request.Paxes);
        //        int childCount = GetNbOfChildren(m_Request.Paxes);
        //        int infantCount = GetNbOfInfants(m_Request.Paxes);

        //        if (adultCount < 0 || childCount < 0 || infantCount < 0)
        //        {
        //            Console.WriteLine("🚨 Error: Invalid passenger count.");
        //            return null;
        //        }

        //        // ✅ Validate Branded Fare
        //        string brandedFare = IsCalendarFares ? "Basic" :
        //            (string.IsNullOrWhiteSpace(configData.PromoCode) || !"Basic,Plus,Max".Contains(configData.PromoCode) ? "All" : configData.PromoCode);

        //        // ✅ Construct Request
        //        string flightRQ = AuxAirArabiaONEAPI.BuildPostPar(
        //            "departureAirportCode", m_szODs[0],
        //            "arrivalAirportCode", m_szODs[1],
        //            "departureDate", departureDate + (!string.IsNullOrWhiteSpace(returnDate) ? "/" + returnDate : ""),
        //            "adultCount", adultCount.ToString(),
        //            "childCount", childCount.ToString(),
        //            "infantCount", infantCount.ToString(),
        //            "brandedFare", brandedFare
        //        );

        //        // ✅ Debugging Log
        //        if (string.IsNullOrWhiteSpace(flightRQ))
        //        {
        //            Console.WriteLine("🚨 Error: BuildPostPar returned an empty request.");
        //            return null;
        //        }

        //        Console.WriteLine($"✅ Flight Request Created Successfully: {flightRQ}");
        //        return flightRQ;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"❌ Exception in ComposeFlightRQ: {ex.Message}");
        //        return null;
        //    }
        //}

        int ParseFlightRS(object flightRS, CarrierConfigData configData, LegFareDates[] faredates, ref List<ResponseFare> Fares, ref List<Flight> faOutbound, ref List<Flight> faInbound)
        {
            try
            {
                // ✅ Ensure the response is of the correct type
                var flightResponse = flightRS as FlightSearchResponse;
                if (flightResponse == null || flightResponse.ondWiseFlightCombinations == null)
                    return 0;

                // ✅ Passenger count excluding infants
                int paxNb = GetNbOfPaxesWithoutInfants(m_Request.Paxes);

                // ✅ Store fares & tax details
                Dictionary<string, ResponseFare> faresIDs = new Dictionary<string, ResponseFare>();
                TaxBreakDowns = InBooking ? new Dictionary<string, Dictionary<string, List<TaxDetail>>>() : null;

                // ✅ Iterate over all route combinations (OND-wise)
                foreach (var ondEntry in flightResponse.ondWiseFlightCombinations)
                {
                    string ondRoute = ondEntry.Key; // Example: "SHJ/MED"
                    var dateWiseFlights = ondEntry.Value.dateWiseFlightCombinations;

                    if (dateWiseFlights == null) continue;

                    // ✅ Iterate over all available flight dates
                    foreach (var dateEntry in dateWiseFlights)
                    {
                        string flightDate = dateEntry.Key; // Example: "2025-04-03"
                        var flightCombination = dateEntry.Value;

                        if (flightCombination == null || flightCombination.flightOptions == null)
                            continue;

                        DateTime depDateOut = DateTime.Parse(flightDate);

                        
                    }
                }

                // ✅ Convert extracted fare data into a list
                if (faresIDs.Count > 0)
                    Fares = faresIDs.Select(x => x.Value).ToList();

                Console.WriteLine($"✅ Parsed {faOutbound.Count} outbound flights & {faInbound.Count} inbound flights.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Exception in ParseFlightRS: {ex.Message}");
            }

            return 0;
        }


        object ComposeFlightRQ(CarrierConfigData configData, LegFareDates[] faredates)
    {
        try
        {
            // ✅ Validate Inputs
            if (m_szODs == null || m_szODs.Length < 2)
            {
                Console.WriteLine("🚨 Error: Missing origin/destination codes.");
                return null;
            }

            if (faredates == null || faredates.Length == 0)
            {
                Console.WriteLine("🚨 Error: Fare dates are missing.");
                return null;
            }

            // ✅ Extract Departure & Return Dates
            string departureDate = WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[0].m_DepDate, -Math.Min(faredates[0].m_CheckBack, 14))).ToString("yyyy-MM-dd");

            string returnDate = (faredates.Length > 1)
                ? WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[1].m_DepDate, -Math.Min(faredates[1].m_CheckBack, 14))).ToString("yyyy-MM-dd")
                : "";

            // ✅ Validate Passenger Counts
            int adultCount = GetNbOfAdults(m_Request.Paxes);
            int childCount = GetNbOfChildren(m_Request.Paxes);
            int infantCount = GetNbOfInfants(m_Request.Paxes);

            if (adultCount < 0 || childCount < 0 || infantCount < 0)
            {
                Console.WriteLine("🚨 Error: Invalid passenger count.");
                return null;
            }

            // ✅ Validate Branded Fare
            string brandedFare = IsCalendarFares ? "Basic" :
                (string.IsNullOrWhiteSpace(configData.PromoCode) || !"Basic,Plus,Max".Contains(configData.PromoCode) ? "All" : configData.PromoCode);

            // ✅ Construct JSON Request
            var flightRequest = new
            {
                searchOnds = new[]
                {
                new
                {
                    origin = new { code = m_szODs[0], locationType = "AIRPORT" },
                    destination = new { code = m_szODs[1], locationType = "AIRPORT" },
                    searchStartDate = departureDate,
                    searchEndDate = departureDate,
                    preferredDate = departureDate,
                    bookingType = "NORMAL",
                    cabinClass = "Y",
                    ondRef = $"{m_szODs[0]}/{m_szODs[1]}",
                    interlineQuoteDetails = (object)null
                }
            },
                paxCounts = new[]
                {
                new { count = adultCount, paxType = "ADT" },
                new { count = childCount, paxType = "CHD" },
                new { count = infantCount, paxType = "INF" }
            },
                isReturn = false,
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

            // ✅ Serialize JSON with Formatting
            //string jsonFlightRequest = JsonConvert.SerializeObject(flightRequest, Formatting.Indented)
            //    .Replace("{", "{\r\n")
            //    .Replace("}", "\r\n}")
            //    .Replace("[", "[\r\n")
            //    .Replace("]", "\r\n]");

            // ✅ Debugging Log
            Console.WriteLine($"✅ Flight Request Created Successfully:\n{flightRequest}");
            return flightRequest;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Exception in ComposeFlightRQ: {ex.Message}");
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


        public static string BuildFlightID(Segment[] segments)
        {
            var id = "";
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].EquipmentCode == "stop")
                {
                    segments[i].EquipmentCode = segments[i - 1].EquipmentCode;
                    continue;
                }
                var seg = segments[i];
                int j = i + 1;
                for (; j < segments.Length; j++)
                {
                    if (segments[j].EquipmentCode != "stop")
                        break;
                }
                id += $"{seg.CarrierCode},{seg.OperatingCarrier},{seg.FlightNumber},{seg.DepartureCode},{segments[j - 1].ArrivalCode},{seg.DepartureDate},{seg.DepartureTime},{segments[j - 1].ArrivalDate},{segments[j - 1].ArrivalTime},{seg.BookingClass},{seg.Farebase},{seg.BrandName},{seg.Extensions},{seg.Reserved};";
            }
            id += "@@";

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