using System;
using System.Net;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;
using WebFareGeneral;
using WebFarePlugin.NDC213;

namespace WebFarePlugin.NavitaireNDC213
{

	public class GetFaresNavitaireNDC213 : WebFareBaseGetFares
	{
		string[] CorporateCodes = null;
		public Dictionary<string, Dictionary<string, List<TaxDetail>>> TaxBreakDowns = null;
		public bool ReturnOfferID = false;
		public bool Apis = false;
		public SessionData SessionData = null;
		public WebFareGeneral.FaresRequestPassenger[] paxes = null;

		public GetFaresNavitaireNDC213()
		{

		}

		protected override WebFareBaseAux GetAuxObject()
		{
			return new AuxNavitaireNDC213();
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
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
					Apis = AuxNavitaireNDC213.IsApis(m_szODs[0]) || AuxNavitaireNDC213.IsApis(m_szODs[1]);

				// collect flights                                    
				List<ResponseFare> Fares = new List<ResponseFare>();
				List<Flight> faOutbound = new List<Flight>();
				List<Flight> faInbound = new List<Flight>();

				GetFlights(carrierConfigData, ref Fares, ref faOutbound, ref faInbound);
				if (IsCancelled())
					return WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;
				if (Fares.Count > 0)
				{
					if (m_Request.NumberOfFares > 0 && Fares.Count > m_Request.NumberOfFares)
						Fares = Fares.Take(m_Request.NumberOfFares).ToList();
					Responses = Fares.ToArray();
				}
				else
				{
					if (faOutbound.Count == 0 || !Oneway && (faInbound.Count == 0))
						//continue;
						return 0;
					BuildFares41(faOutbound.ToArray(), faInbound.ToArray(), out Responses, m_Request.NumberOfFares);
				}
				if (Responses == null)
					//continue;
					return 0;

				// fill response fares                     
				for (int i = 0; i < Responses.Length; i++)
				{
					if (Oneway || (Responses[i].FlightsOut[0].Segments[0].BrandName == Responses[i].FlightsIn[0].Segments[0].BrandName))   // Filter out different brandnames
					{
						PerformFillFare41(ref Responses[i], "", actagent);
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

			string logfile = InBooking ? m_szCarrierCode + "|i|" + m_TransactionID : "";

			try
			{
				FareDates faredates = new FareDates(m_Request);
				IATA_AirShoppingRQ airShoppingRQ = ComposeAirShoppingRQ(configData, faredates);
				if (airShoppingRQ == null)
					return 0;

				IATA_AirShoppingRS airShoppingRS = null;
				int actionState = InBooking ? 1 : (ReturnOfferID ? 2 : 0);

				if (string.IsNullOrWhiteSpace(configData.PromoCode) || configData.PromoCode.ToUpper().Contains("BASIC") || (!configData.PromoCode.ToUpper().Contains("BASIC") && !configData.PromoCode.ToUpper().Contains("OPTIMA")))
				{
					for (int i = 0; i < (InBooking ? 3 : 1); i++)
					{
						string action = IsCalendarFares ? "Calendar" : "AirShopping";
						airShoppingRS = APIConnection.APICall(configData, m_TransactionID, action, airShoppingRQ, m_nTimeout, ref SessionData, actionState, logfile) as IATA_AirShoppingRS;
						if (InBooking)
						{
							if (airShoppingRS?.Items != null && airShoppingRS.Items.FirstOrDefault(x => x is ErrorType) == null)
								break;
							Thread.Sleep(1000);
						}
						/*
						ErrorsType errs = (ErrorsType)airShoppingRS.Items.FirstOrDefault(x => x is ErrorsType);
						if ( errs != null)
							ResponseError = errs.Error.Select(x => x.ShortText).Aggregate((a, b) => a + " " + b);
						*/
					}
					if (airShoppingRS?.Items?.FirstOrDefault(x => x is AirShoppingResponseType) == null)
						return 0;
					if (IsCancelled())
						return 0;
					ParseAirShoppingRS(airShoppingRS, configData, faredates, ref Fares, ref faOutbound, ref faInbound);
				}

				if (CarrierVersion == "VY" && !IsCalendarFares && (string.IsNullOrWhiteSpace(configData.PromoCode) || configData.PromoCode.ToUpper().Contains("OPTIMA") || (!configData.PromoCode.ToUpper().Contains("BASIC") && !configData.PromoCode.ToUpper().Contains("OPTIMA"))))
				{
					// get Optima fares
					//if ((configData.PromoCode ?? "").ToUpper().Contains("OPTIMA") || InBooking || ReturnOfferID)
					{
						FareCriteriaType fc = airShoppingRQ.Request?.OfferCriteria?.FareCriteria?.FirstOrDefault();
						if (fc != null) 
							fc.FareSubTypeCode[0] = "SPOF";
						airShoppingRS = APIConnection.APICall(configData, m_TransactionID, "AirShopping", airShoppingRQ, m_nTimeout, ref SessionData, actionState, logfile) as IATA_AirShoppingRS;
						if (airShoppingRS != null)
							ParseAirShoppingRS(airShoppingRS, configData, faredates, ref Fares, ref faOutbound, ref faInbound);
					}
				}


			}
			catch (Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", m_TransactionID, ex.ToString());
			}
			return Fares.Count;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		IATA_AirShoppingRQ ComposeAirShoppingRQ(CarrierConfigData configData, FareDates faredates)
		{
			try
			{
				paxes = m_Request.Paxes;
				string disc = GetSpecialDiscountCode(configData.CarrierVersion, m_Request.SpecialDiscounts);
				bool bDirectOnly = m_Request.RequestLegs.Any(x => x.ReturnDirectFlightsOnly > 0);

				IATA_AirShoppingRQ airShoppingRQ = new IATA_AirShoppingRQ()
				{
					DistributionChain = AuxNavitaireNDC213.FillDistributionChain(configData),
					PayloadAttributes = new IATA_PayloadStandardAttributesType() { VersionNumber = (decimal)21.3, VersionNumberSpecified = true },
					Request = new AirShoppingRequestType()
					{
						PaxList = AuxNavitaireNDC213.FillPassenger<PaxType, IndividualType>(m_szCarrierCode, CarrierVersion, m_Request.Paxes)?.ToArray(),
						FlightRelatedCriteria = bDirectOnly ? new FlightRelatedCriteriaType() { ConnectionCriteria = new ConnectionCriteriaType[] { new ConnectionCriteriaType() { ConnectionCriteriaID = "CC_1", MaximumConnectionQty = 0, MaximumConnectionQtySpecified = true } } } : null,
						FlightRequest = new FlightRequestType() { Item = new FlightRequestOriginDestinationsCriteriaType() { OriginDestCriteria = m_Request.RequestLegs.Select((x, i) => new OriginDestCriteriaType()
						{
							OriginDepCriteria = new OriginDepCriteriaType() { IATA_LocationCode = m_szODs[i * 2], Date = WFEDate.GetSystemDate(x.DepartureDate) },
							DestArrivalCriteria = new DestArrivalCriteriaType() { IATA_LocationCode = m_szODs[i * 2 + 1] },
							ConnectionCriteriaRefID = x.ReturnDirectFlightsOnly > 0 ? "CC_1" : null,
							CabinType = "VY".Contains(configData.CarrierVersion) || (configData.CarrierVersion == "TR" && m_Request.RequestLegs[0].CabinClass != 8) ? null : new ShoppingRequestCabinTypeType[] 
							{ 
								new ShoppingRequestCabinTypeType() 
								{
									CabinTypeCode = "4", 
									PrefLevel = new PrefLevelType() { PrefLevelCode = PrefLevelCodeType.Preferred } 
								} 
							}
						}).ToArray() } },
						OfferCriteria = ("TR".Contains(configData.CarrierVersion) && string.IsNullOrWhiteSpace(configData.PromoCode))  ? null : new OfferCriteriaType()
						{ 
							FareCriteria = "TR".Contains(configData.CarrierVersion) ? null : new FareCriteriaType[]
							{
								new FareCriteriaType() { FareTypeCode = new string[] { "70J" }, FareSubTypeCode = new string[] { "SP" }, PrefLevel = new PrefLevelType() { PrefLevelCode = PrefLevelCodeType.Preferred } }
							},
							ProgramCriteria = "TR".Contains(configData.CarrierVersion) || disc == "" ? null : new ProgramCriteriaType[]
							{
								new ProgramCriteriaType() { ProgramOwner = new ProgramOwnerType() { Item = new CarrierType() { AirlineDesigCode = configData.CarrierVersion } }, TypeCode = disc }
							}, 
							PromotionCriteria = !"TR".Contains(configData.CarrierVersion) ? null : new PromotionType[]
							{
								new PromotionType() { PromotionID = configData.PromoCode }
							}
						},
						ResponseParameters = new ResponseParametersRequestType() { CurParameter = new CurParameterType[] { new CurParameterType() { CurCode = AuxNavitaireNDC213.GetCurrencyCode(configData.CarrierVersion, m_Request.CurrencyCode) } } }
					}
				};

				return airShoppingRQ;
			}
			catch { }
			return null;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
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
				offerID = offer.OfferID + "_" + offer.OwnerCode + ";" + string.Join(";", offer.OfferItem.Select(x => x.OfferItemID + ":" + x.Service?.ElementAtOrDefault(0)?.PaxRefID.Aggregate((s1,s2) => s1 + " " + s2))) + ".";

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
						string bc = AuxNavitaireNDC213.GetValueRegex(offer.OfferID, @"\^\w+\~(\w)", 1);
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
							string offerDesc = AuxNavitaireNDC213.BuildJSON(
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


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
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


		/////////////////////////////////////////////////////////////////////////////////////////////////////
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
						opcarrier = AuxNavitaireNDC213.GetValueRegex(datalist.DisclosureList.FirstOrDefault(x => x.DisclosureID == opseg.DisclosureRefID)?.Desc?.FirstOrDefault()?.DescText, @"\((.*?)\)", 1);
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


//		static Dictionary<string, string> ESIslandAirports = new Dictionary<string, string>() { { "ACE;TCI;TFN;TFS;LPA;FUE;SPC;", "RC" }, { "IBZ;PMI;MAH;", "BP" }, { "MLN;", "RM" } };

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

		public static int GetSpecialDiscountCode(string CarrierVersion, string fareID)
		{
			string disc = AuxNavitaireNDC213.GetValueRegex(fareID, @"DISC=(.*?)[@,]", 1);
			if (CarrierVersion == "VY")
			{
				switch(disc)
				{
					case "RESIDENT":
						return 1;
					case "FN1":
						return 2;
					case "RFN1":
						return 3;
					case "FN2":
						return 4;
					case "RFN2":
						return 5;
				};
			}
			return 0;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public override string FillFareIDGeneralField(ResponseFare fare)
		{
			return base.FillFareIDGeneralField(fare) + ",SRC=FS";
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		protected override void FillFareInfo(ref ResponseFare Fare, out string fareTypeOut, out string fareTypeIn, out string fareNameOut, out string fareNameIn)
		{
			fareTypeOut = null;
			fareTypeIn = null;
			fareNameOut = null;
			fareNameIn = null;

			if (m_AuxRequest == null)
				return;

			base.FillFareInfo(ref Fare, out fareTypeOut, out fareTypeIn, out fareNameOut, out fareNameIn);

			Fare.SupportedFunctions = SUPPORTED_FUNCTION_SEAT | SUPPORTED_FUNCTION_GET_BOOKING | SUPPORTED_FUNCTION_FFN;
			Fare.Requirements = REQUIREMENTS_SAME_BAGS | (Apis ? REQUIREMENTS_DOB | REQUIREMENTS_GENDER : 0);
			if (m_Request != null)
			{
				if (m_Request.SpecialDiscounts > 0)
					Fare.Requirements |= REQUIREMENTS_PASSPORT;
				if ((m_Request.SpecialDiscounts & 1) > 0)
					Fare.Requirements |= REQUIREMENTS_MUNICIPALITY;
				if (m_Request.SpecialDiscounts > 1)
					Fare.Requirements |= REQUIREMENTS_COMMUNITY | REQUIREMENTS_FAMILY_CERTIFICATION | REQUIREMENTS_DOCUMENTS_AT_AIRPORT;
			}

			switch (CarrierVersion)
			{
				case "VY":
					{
						bool hold = false;
						var segOut = Fare.FlightsOut[0].Segments[0];
						var segIn = Oneway ? null : Fare.FlightsIn[0].Segments[0];
						if (!ReturnOfferID && !InBooking && m_Request != null)
						{
							if (segOut.DepartureTerminal != null && segOut.DepartureTerminal.Contains("HOLD") && (Oneway || segIn.DepartureTerminal != null && segIn.DepartureTerminal.Contains("HOLD")))
							{
								var fee = double.Parse(Regex.Split(segOut.DepartureTerminal, @"([\d\.]+)", RegexOptions.Multiline)[1], nfi);
								if (!Oneway)
									fee *= 2;
								Fare.BookingOnHold = new BookingOnHoldResponse() { MaxHoldTime = "2400", WillSurchargeBeDeducted = false, BookingOnHoldSurcharge = new Surcharge() { EquivAmount = fee.ToString("f", nfi), SurchargeForEachPassenger = 1 } };
								hold = true;
							}
						}
						Fare.FlightsOut.ToList().ForEach(x => { if (hold) foreach (var s in x.Segments) s.DepartureTerminal = ""; });
						Fare.FreeBaggageOut = fareNameOut.ToLower().Contains("basic") || fareTypeOut.StartsWith("LV") ? "NIL" : (fareNameOut.ToLower().Contains("optima") ? "25K" : "");
						if (Fare.FlightsIn != null)
						{
							Fare.FlightsIn.ToList().ForEach(x => { if (hold) foreach (var s in x.Segments) s.DepartureTerminal = ""; });
							Fare.FreeBaggageIn = fareNameIn.ToLower().Contains("basic") || fareTypeIn.StartsWith("LV") ? "NIL" : (fareNameIn.ToLower().Contains("optima") ? "25K" : "");
						}
					}
					break;

				case "TR":
					{
						bool hold = false;
						var segOut = Fare.FlightsOut[0].Segments[0];
						var segIn = Oneway ? null : Fare.FlightsIn[0].Segments[0];
						if (!ReturnOfferID && !InBooking && m_Request != null)
						{
							if (segOut.DepartureTerminal != null && segOut.DepartureTerminal.Contains("HOLD") && (Oneway || segIn.DepartureTerminal != null && segIn.DepartureTerminal.Contains("HOLD")))
							{
								var fee = double.Parse(Regex.Split(segOut.DepartureTerminal, @"([\d\.]+)", RegexOptions.Multiline)[1], nfi);
								if (!Oneway)
									fee *= 2;
								Fare.BookingOnHold = new BookingOnHoldResponse() { MaxHoldTime = "2400", WillSurchargeBeDeducted = false, BookingOnHoldSurcharge = new Surcharge() { EquivAmount = fee.ToString("f", nfi), SurchargeForEachPassenger = 1 } };
								hold = true;
							}
						}
						Fare.FlightsOut.ToList().ForEach(x => { if (hold) foreach (var s in x.Segments) s.DepartureTerminal = ""; });
						Fare.FreeBaggageOut = fareNameOut.ToLower().Contains("scootplus") ? "30K" : "NIL";
						if (Fare.FlightsIn != null)
						{
							Fare.FlightsIn.ToList().ForEach(x => { if (hold) foreach (var s in x.Segments) s.DepartureTerminal = ""; });
							Fare.FreeBaggageIn = fareNameIn.ToLower().Contains("scootplus") ? "30K" : "NIL";
						}
					}
					break;
			}
		}

		protected override void FillFareRules(ref ResponseFare Fare, string fareTypeOut, string fareTypeIn, string fareNameOut, string fareNameIn)
		{
			if (m_AuxRequest == null)
				return;

			if (!string.IsNullOrWhiteSpace(Fare?.ResponseLegs?.FirstOrDefault()?.Flights?.FirstOrDefault()?.Reserved))
			{
				for (int i = 0; i < Fare.ResponseLegs.Length; i++)
				{
					if (!string.IsNullOrWhiteSpace(Fare.ResponseLegs[i].Flights?.FirstOrDefault()?.Reserved))
					{
						Fare.ResponseLegs[i].Rules = Fare.ResponseLegs[i].Flights?.FirstOrDefault()?.Reserved;
					}
				}
			}
			else
			{
				var rules = AuxNavitaireNDC213.GetRule(m_szCarrierCode, m_Request.LanguageCode, m_szODs[0] + m_szODs[1] + fareNameOut);
				if (!string.IsNullOrEmpty(rules))
					Fare.Rules = $"{fareNameOut}: {rules}";
				if (!Oneway && fareNameOut != fareNameIn)
				{
					rules = AuxNavitaireNDC213.GetRule(m_szCarrierCode, m_Request.LanguageCode, m_szODs[2] + m_szODs[3] + fareNameIn);
					if (!string.IsNullOrEmpty(rules))
						Fare.Rules += $"  ---  {fareNameIn}: {rules}";
				}
			}
		}

		public override string FillFareIDCorpField()
		{
			try
			{
				return string.Join(";", CorporateCodes).Replace("|", "!");
			}
			catch { }
			return "";
		}

#if VERSION41

		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		protected override void FillFareIncludedServices(ref ResponseFare Fare, string fareTypeOut, string fareTypeIn, string fareNameOut, string fareNameIn)
		{
			if (m_AuxRequest == null)
				return;

			List<IncludedService> servicesOut = new List<IncludedService>();
			List<IncludedService> servicesIn = new List<IncludedService>();
			List<FaresResponseLeg> legs = new List<FaresResponseLeg>();
			int[] segIndicesOut = GetLegIndices(Fare, 1);
			int[] segIndicesIn = GetLegIndices(Fare, 2);
			fareNameOut = string.Join(",", fareNameOut.ToLower().Split(',').Distinct());
			if (!Oneway)
				fareNameIn = string.Join(",", fareNameIn.ToLower().Split(',').Distinct());

			switch (CarrierVersion)
			{
				case "VY":
					servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Checkin, ServiceText = "Online or Airport check-in" });
					servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Mileage, ServiceText = "Collect Miles" });
					if (fareNameOut.Contains("optima"))
					{
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "One smaller bag max 40x20x30 cm that must fit under the front seat." });
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Seat, ServiceText = "Free seat selection", SegmentIndices = segIndicesOut });
					}
					else
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "One smaller bag max 40x20x30 cm that must fit under the front seat." });
					if (!Oneway)
					{
						servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Checkin, ServiceText = "Online or Airport check-in" });
						servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Mileage, ServiceText = "Collect Miles" });
						if (fareNameIn.Contains("optima"))
						{
							servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "One smaller bag max 40x20x30 cm that must fit under the front seat." });
							servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Seat, ServiceText = "Free seat selection", SegmentIndices = segIndicesIn });
						}
						else
							servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "One smaller bag max 40x20x30 cm that must fit under the front seat." });
					}
					break;

				case "TR":
					servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Checkin, ServiceText = "Online or Airport check-in" });
					if (fareNameOut.ToLower().Contains("scootplus"))
					{
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "Cabinbag max. 15Kg" });
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Seat, ServiceText = "Free seat selection", SegmentIndices = segIndicesOut });
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Drink, ServiceText = "Welcome drink", SegmentIndices = segIndicesOut });
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Meal, ServiceText = "Hot meal with beverage", SegmentIndices = segIndicesOut });
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_PriorityBoarding, ServiceText = "Priority boarding", SegmentIndices = segIndicesOut });
					}
					else
						servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "Cabinbag max. 10Kg" });
					if (!Oneway)
					{
						servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Checkin, ServiceText = "Online or Airport check-in" });
						if (fareNameIn.ToLower().Contains("scootplus"))
						{
							servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "Cabinbag max. 15Kg" });
							servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Seat, ServiceText = "Free seat selection", SegmentIndices = segIndicesIn });
							servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Drink, ServiceText = "Welcome drink", SegmentIndices = segIndicesIn });
							servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Meal, ServiceText = "Hot meal with beverage", SegmentIndices = segIndicesIn });
							servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_PriorityBoarding, ServiceText = "Priority boarding", SegmentIndices = segIndicesIn });
						}
						else
							servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_CarryOnBaggage, ServiceText = "Cabinbag max. 10Kg" });
					}
					break;
					break;
			}

			if (Fare.FreeBaggageOut != "" && Fare.FreeBaggageOut != "NIL")
				servicesOut.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Baggage, ServiceText = $"Hold baggage {Fare.FreeBaggageOut.Substring(0, Fare.FreeBaggageOut.Length - 1)} {(Fare.FreeBaggageOut.EndsWith("K") ? "kg" : "piece(s)")} included", SegmentIndices = segIndicesOut });
			if (!Oneway && Fare.FreeBaggageIn != "" && Fare.FreeBaggageIn != "NIL" && fareTypeOut != fareTypeIn)
				servicesIn.Add(new IncludedService() { ServiceType = ServiceBase.ServiceTypeEnum.Service_Baggage, ServiceText = $"Hold baggage {Fare.FreeBaggageIn.Substring(0, Fare.FreeBaggageIn.Length - 1)} {(Fare.FreeBaggageIn.EndsWith("K") ? "kg" : "piece(s)")} included", SegmentIndices = segIndicesIn });

			legs.Add(new FaresResponseLeg() { LegID = "1", Flights = Fare.FlightsOut, IncludedServices = servicesOut.ToArray(), Rules = Fare.Rules, FreeBaggage = Fare.FreeBaggageOut });
			/*
			foreach (var f in Fare.FlightsOut)
			{
				f.Extensions = null;
				for (int i = 0; i < f.Segments.Length; i++) f.Segments[i].SegmentID = i + 1;
			}
			*/
			if (!Oneway)
			{
				legs.Add(new FaresResponseLeg() { LegID = "2", Flights = Fare.FlightsIn, IncludedServices = servicesIn.ToArray(), Rules = Fare.Rules, FreeBaggage = Fare.FreeBaggageIn });
				/*
				foreach (var f in Fare.FlightsIn)
				{
					f.Extensions = null;
					for (int i = 0; i < f.Segments.Length; i++) f.Segments[i].SegmentID = i + 1;
				}
				*/
			}
			Fare.ResponseLegs = legs.ToArray();
		}

#endif


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		protected override int GetCalendarFaresPlugin()
		{

			try
			{

				CarrierConfigData carrierConfigData = null;
				Agent actagent = null;
				if ((carrierConfigData = PluginConfigData.GetCarrierConfigData(m_szCarrierCode, m_Request.Agents, out actagent)) == null)
					return WebFareErrors.ERR_UNKNOWN_AGENT;

				// collect flights                
				ResponseFare[] Responses = null;
				List<ResponseFare> Fares = new List<ResponseFare>();
				List<Flight> faOutbound = new List<Flight>();
				List<Flight> faInbound = new List<Flight>();
				GetFlights(carrierConfigData, ref Fares, ref faOutbound, ref faInbound);
				if (IsCancelled())
					return WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;
				if (Fares.Count > 0)
					Responses = Fares.ToArray();
				else
				{
					if (faOutbound.Count == 0 || !Oneway && (faInbound.Count == 0))
						return 0;
					BuildFares41(faOutbound.ToArray(), faInbound.ToArray(), out Responses, 0, 30, "Date");
				}
				if (Responses == null)
					return 0;
				if (!Apis)
					Apis = AuxNavitaireNDC213.IsApis(m_szODs[0]) || AuxNavitaireNDC213.IsApis(m_szODs[1]);

				// fill calendar response                
				for (int i = 0; i < Responses.Length; i++)
				{
					PerformFillFare41(ref Responses[i], "", actagent);
					CalendarResponse calresp = new CalendarResponse() { CellIDOut = int.Parse(Responses[i].FlightsOut[0].Segments[0].EquipmentCode), CellIDIn = !Oneway ? int.Parse(Responses[i].FlightsIn[0].Segments[0].EquipmentCode) : 0, CellFares = new ResponseFare[] { Responses[i] } };
					Responses[i].FlightsOut.ToList().ForEach(x => x.Segments[0].EquipmentCode = "");
					if (!Oneway)
						Responses[i].FlightsIn.ToList().ForEach(x => x.Segments[0].EquipmentCode = "");
					m_Responses.Add(calresp);
				}

			}
			catch { }

			return m_Responses.Count;
		}

	}

	///************************************************************************************************
	/// 
	/// ***********************************************************************************************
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