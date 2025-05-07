using System;
using System.Net;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;
using WebFareGeneral;
using static System.Collections.Specialized.BitVector32;
using System.Data;
using System.ComponentModel.DataAnnotations;

namespace WebFarePlugin.TransaviaAPI
{

	public class GetFaresTransaviaAPI : WebFareBaseGetFares
	{
		string[] CorporateCodes = null;
		public List<string> BundleInfo = new List<string>();
		public Dictionary<string, Dictionary<string, List<TaxDetail>>> TaxBreakDowns = null;
		public bool ReturnOfferID = false;
		public bool Apis = false;
		public SessionData SessionData = null;
		public WebFareGeneral.FaresRequestPassenger[] paxes = null;

		public GetFaresTransaviaAPI()
		{

		}

		protected override WebFareBaseAux GetAuxObject()
		{
			return new AuxTransaviaAPI();
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		public static string GetBundleName(string carrierVersion, string bundleCode)
		{
			string resp = "";
			if (carrierVersion == "F3" && !string.IsNullOrWhiteSpace(bundleCode))
			{
				if (",FINT,FCAI,FLY,".Contains("," + bundleCode.ToUpper() + ","))
					return "Fly";
				else if (",PINT,PCAI,FLYP,".Contains("," +bundleCode.ToUpper() + ","))
					return "FlyPlus";
				else if (",MINT,MCAI,FLYM,".Contains("," + bundleCode.ToUpper() + ","))
					return "FlyMax";
			}

			return resp;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		protected override int GetFaresPlugin()
		{
			try
			{
				CarrierConfigData configData = null;
				Agent actagent = null;
				ResponseFare[] Responses = null;
				if ((configData = PluginConfigData.GetCarrierConfigData(m_szCarrierCode, m_Request.Agents, out actagent)) == null)
					return WebFareErrors.ERR_UNKNOWN_AGENT;
				CorporateCodes = (configData.PromoCode ?? "").Split(';');

				List<ResponseFare> respfares = new List<ResponseFare>();

				// Passengers: Eliminate NumberOfPassenger
				List<FaresRequestPassenger> paxes = new List<FaresRequestPassenger>();
				foreach (FaresRequestPassenger pax in m_Request.Paxes)
					for (int p = 0; p < pax.NumberOfPassenger; p++)
						paxes.Add(new FaresRequestPassenger(pax) { NumberOfPassenger = 1 });
				m_Request.Paxes = paxes.ToArray();

				// collect flights                                    
				List<List<Flight>> legs = null;

				int ret = GetFlights(configData, ref SessionData, ref legs, out string respCurrency);
				if (ret < 0)
					return ret;

				if (IsCancelled())
					return WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;

				if (legs == null || legs.Any(l => l == null || l.Count == 0))
					return 0;

				BuildFaresNLeg(legs.Select(fl => fl.ToArray()).ToList(), out Responses, m_Request.NumberOfFares);

				if (Responses == null)
					//continue;
					return 0;

				// Remove mixed brand fares
				if (Responses.First().ResponseLegs.Length > 1)
					Responses = Responses.Where(r => r.ResponseLegs[0].Flights[0].Segments[0].BrandName == r.ResponseLegs[1].Flights[0].Segments[0].BrandName).ToArray();


				for (int i = 0; i < Responses.Length; i++)
				{
					PerformFillFareNLeg(ref Responses[i], respCurrency, actagent);

					Responses[i].SupportedFunctions = SUPPORTED_FUNCTION_SEAT + SUPPORTED_FUNCTION_GET_BOOKING;
					Responses[i].Requirements = REQUIREMENTS_DOB + REQUIREMENTS_GENDER;

					// add freebaggage to responsefares
					for (int l = 0; l < Responses[i].ResponseLegs.Length; l++)
					{
						string fb = AuxTransaviaAPI.GetValueRegex(Responses[i].ResponseLegs[l].Flights.FirstOrDefault().FlightIdentifyer, @"FB=(.*?)[,@]");
						Responses[i].ResponseLegs[l].FreeBaggage = fb;
					}

					// get rules
					if (m_Request.ReturnRules > 0)
					{
//						for (int l = 0; l < Responses[i].ResponseLegs.Length; l++)
//							Responses[i].ResponseLegs[l].Rules = AuxTransaviaAPI.GetRule(configData.CarrierCode, "EN", AuxTransaviaAPI.GetValueRegex(Responses[i].ResponseLegs[l].Flights[0].FlightIdentifyer, @"FAREKEY=(.*?)[,@]", 1));
					}

					respfares.Add(Responses[i]);
				}

				if (InBooking)
					LogOutFoundFares(new System.Collections.ArrayList(respfares), true);

				if (respfares.Count > 0)
					m_Responses.AddRange(respfares);
			}
			catch (System.Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(m_szCarrierCode + "|Error|" + m_TransactionID, ex.ToString());
			}
			finally
			{
				if (!InBooking && SessionData != null)
					APIConnection.AddSession(m_szCarrierCode, SessionData);
			}
			return m_Responses.Count;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		int GetFlights(CarrierConfigData configData, ref SessionData sessionData, ref List<List<Flight>> legs, out string respCurrency)
		{
			respCurrency = "";
			string JWTtoken = "";
			
			string logfile = InBooking ? m_szCarrierCode + "|i|" + m_TransactionID : "";

			try
			{
				LegFareDates[] faredates = LegFareDates.GenerateLegFareDates(m_Request);
				string flightRQ = ComposeFlightRQ(configData, faredates);
				if (string.IsNullOrWhiteSpace(flightRQ))
					return 0;

				HVFlightAPI.FlightAvailabilityListEnvelope flightRS = null;
				int actionState = InBooking ? 1 : (ReturnOfferID ? 2 : 0);

				APIConnection.APICall(configData, m_TransactionID, "JWT", "flight", m_nTimeout, ref JWTtoken, out string rawresp, actionState, logfile);
				if (string.IsNullOrWhiteSpace(JWTtoken))
					return 0;

				SessionData = new SessionData(configData, JWTtoken);

				for (int i = 0; i < (InBooking ? 3 : 1); i++)
				{
					string action = IsCalendarFares ? "Calendar" : "Flight";
					flightRS = APIConnection.APICall(configData, m_TransactionID, action, flightRQ, m_nTimeout, ref JWTtoken, out rawresp, actionState, logfile) as HVFlightAPI.FlightAvailabilityListEnvelope;
					if (InBooking)
					{
						if (flightRS?.Data != null)
							break;
						Thread.Sleep(1000);
					}
					/*
					ErrorsType errs = (ErrorsType)airShoppingRS.Items.FirstOrDefault(x => x is ErrorsType);
					if ( errs != null)
						ResponseError = errs.Error.Select(x => x.ShortText).Aggregate((a, b) => a + " " + b);
					*/
				}

				respCurrency = flightRS?.Data?.FirstOrDefault()?.AvailableFares?.FirstOrDefault()?.Price?.BaseFare?.CurrencyCode;

				if (respCurrency == null)
					return 0;

				if (IsCancelled())
					return 0;

				ParseFlightRS(flightRS, configData, faredates, ref legs, sessionData, logfile);

			}
			catch (System.Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(m_szCarrierCode, "Error", m_TransactionID, ex.ToString());
			}
			return legs == null ? 0 : legs.Count;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		string ComposeFlightRQ(CarrierConfigData configData, LegFareDates[] faredates)
		{
			try
			{
				return AuxTransaviaAPI.BuildPostPar(
					"departureAirportCode", m_szODs[0],
					"arrivalAirportCode", m_szODs[1],
					"departureDate", WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[0].m_DepDate, -Math.Min(faredates[0].m_CheckBack, 14))).ToString("yyyy-MM-dd") + (Math.Min(faredates[0].m_CheckBack, 14) + Math.Min(faredates[0].m_CheckAhead, 14) > 0 ? "/" + WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[0].m_DepDate, Math.Min(faredates[0].m_CheckAhead, 14))).ToString("yyyy-MM-dd") : ""),
					faredates.Length == 1 ? "" : "returnDate", faredates.Length == 1 ? "" : (WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[1].m_DepDate, -Math.Min(faredates[1].m_CheckBack, 14))).ToString("yyyy-MM-dd") + (Math.Min(faredates[1].m_CheckBack, 14) + Math.Min(faredates[1].m_CheckAhead, 14) > 0 ? "/" + WFEDate.GetSystemDate(WFEDate.AddWFEDays(faredates[1].m_DepDate, Math.Min(faredates[1].m_CheckAhead, 14))).ToString("yyyy-MM-dd") : "")),
					"adultCount", GetNbOfAdults(m_Request.Paxes),
					"childCount", GetNbOfChildren(m_Request.Paxes),
					"infantCount", GetNbOfInfants(m_Request.Paxes),
					"brandedFare", IsCalendarFares ? "Basic" : (string.IsNullOrWhiteSpace(configData.PromoCode) || !"Basic,Plus,Max".Contains(configData.PromoCode) ? "All" : configData.PromoCode)
				);
			}
			catch { }
			return null;
		}


		///************************************************************************************************
		/// 
		/// ***********************************************************************************************
		int ParseFlightRS(HVFlightAPI.FlightAvailabilityListEnvelope flightRS, CarrierConfigData configData, LegFareDates[] faredates, ref List<List<Flight>> legs, SessionData sessionData, string logfile)
		{
			try
			{
				legs = new List<List<Flight>>() { new List<Flight>() };   // out/in flights

				int paxNb = GetNbOfPaxesWithoutInfants(m_Request.Paxes);
				string origCurrency = flightRS?.Data?.FirstOrDefault()?.AvailableFares?.FirstOrDefault()?.Price?.BaseFare?.CurrencyCode;
				Dictionary<string, List<FaresResponsePassenger>> farePool = new Dictionary<string, List<FaresResponsePassenger>>();

				foreach (HVFlightAPI.FlightAvailability flightAvailability in flightRS.Data)
				{
					// get legindex
					int legindex = -1;
					for (int i = 0; i < m_szODs.Length; i += 2)
						if (flightAvailability.DepartureAirportCode == m_szODs[i] || flightAvailability.ArrivalAirportCode == m_szODs[i + 1])
						{
							legindex = i / 2;
							if (legs.Count < legindex + 1)
								legs.Add(new List<Flight>());
							break;
						}

					if (legindex < 0)
						continue;

					WebFareGeneral.Segment[] segments = BuildSegments(configData.CarrierVersion, flightAvailability);

					// check date and times
					if (segments?.ElementAtOrDefault(0) == null || !faredates[legindex].CheckLegDates(segments) || !faredates[legindex].CheckLegTimes(segments))
						continue;

					// Check direct flights only
					if (segments.Length > 1 && m_Request.RequestLegs[legindex].ReturnDirectFlightsOnly > 0)
						continue;

					Dictionary<string, double[]> brandfares = new Dictionary<string, double[]>();     //  brandname+farebase+fareclass,  [adtFare+chdFare+infFare+adtTax+chdTax+infTax+availSeat]
					double infPrice = 0, infTax = 0;
					// cycle of fares
					foreach (HVFlightAPI.Fare fare in flightAvailability.AvailableFares)
					{
						if (fare.PassengerType == HVFlightAPI.FarePassengerType.Infant && fare.BrandedFare == "N.A.")
						{
							infPrice = fare.Price.BaseFare.Amount;
							infTax = fare.Price.TaxFeeTotal.Amount;
							continue;
						}
						string brandfarekey = fare.BrandedFare + "," + fare.FareCode + "," + fare.FareClass;
						int paxindex = fare.PassengerType == HVFlightAPI.FarePassengerType.Adult ? 0 : (fare.PassengerType == HVFlightAPI.FarePassengerType.Child ? 1 : 2);
						double[] paxprices = new double[7];
						if (brandfares.ContainsKey(brandfarekey))
							paxprices = brandfares[brandfarekey];
						paxprices[paxindex] = fare.Price.BaseFare.Amount;
						paxprices[paxindex + 3] = fare.Price.TaxFeeTotal.Amount;
						paxprices[6] = (double)fare.AvailabilityCount;
						if (!brandfares.ContainsKey(brandfarekey))
							brandfares.Add(brandfarekey, paxprices);
					}
					if (infPrice > 0)
						foreach (var item in brandfares.Values)
						{
							item[2] = infPrice;
							item[5] = infTax;
						}

					// create flights
					foreach (var item in brandfares)
					{
						string brandname = item.Key.Split(',').ElementAtOrDefault(0);

						// create segments with faredetails
						WebFareGeneral.Segment[] segs = segments.Select(s => new WebFareGeneral.Segment(s)
						{
							AvailSeats = (int)item.Value[6],
							BookingClass = item.Key.Split(',').ElementAtOrDefault(2),
							Farebase = item.Key.Split(',').ElementAtOrDefault(1),
							BrandName = brandname,
							CabinClass = 1,
						}).ToArray();

						string adtPrice = (item.Value[0] + item.Value[3]).ToString("F2", nfi);
						string pp = "[" + string.Join(":", item.Value.Take(6).Select(v => v > 0 ? v.ToString("F2", nfi) : "").ToArray()) + "]";
						string freeBag = brandname.ToUpper() == "BASIC" ? "NIL" : (brandname.ToUpper() == "PLUS" ? "20K" : (brandname.ToUpper() == "MAX" ? "30K" : ""));
						legs[legindex].Add(new Flight()
						{
							Segments = segs,
							FlightIdentifyer = BuildFlightID(segs, $"FLIGHTID={flightAvailability.FlightId},FB={freeBag},PP={pp},") + "|" + origCurrency + adtPrice,
							MajorCarrier = segs[0].CarrierCode,
							//												ClassOfFlight = origCurrency + "|" + adtPrice + "|" + cell + "|" + origCurrency + adtPrice,
							LegPaxFares = m_Request.Paxes.Select(p => new FaresResponsePassenger()
							{
								PassType = p.PassType,
								DOB = p.DOB,
								EquivFare = item.Value[p.PassType == "ADT" ? 0 : (p.PassType == "CHD" ? 1 : 2)].ToString("F2", nfi),
								EquivTax = item.Value[p.PassType == "ADT" ? 3 : (p.PassType == "CHD" ? 4 : 5)].ToString("F2", nfi)
							}).ToArray(),
						});

					}
				}
				/*
								for (int leg = 0; leg < searchRS.Data.Results.Count; leg++)
								{
									List<Flight> flights = new List<Flight>();
									foreach (TripDateMarket tripdate in searchRS.Data.Results.ElementAt(leg).Trips)
									{
										foreach (var journeys in tripdate.JourneysAvailableByMarket)
										{
											foreach (AvailableJourney journey in journeys.Value)
											{
												WebFareGeneral.Segment[] segments = BuildSegments(configData.CarrierVersion, journey.Segments);

												// check date and times
												if (segments?.ElementAtOrDefault(0) == null || !faredates[leg].CheckLegDates(segments) || !faredates[leg].CheckLegTimes(segments))
													continue;

												// Check direct flights only
												if (segments.Length > 1 && m_Request.RequestLegs[leg].ReturnDirectFlightsOnly > 0)
													continue;

												if (journey?.Fares?.ElementAtOrDefault(0) == null)
													continue;

												// cycle of fares
												foreach (AvailableJourneyFare journeyfare in journey.Fares)
												{
													// call BookingQuote
													List<FaresResponsePassenger> quoteFares = null;

													FareReference fareref = searchRS.Data.FaresAvailable[journeyfare.FareAvailabilityKey];
													origCurrency = origCurrency ?? fareref?.Fares?.FirstOrDefault()?.PassengerFares?.FirstOrDefault()?.ServiceCharges?.FirstOrDefault()?.CurrencyCode;
													foreach (FareAvailabilityv2 fare in fareref.Fares)
													{
														// get rules
														if (!InBooking && m_Request.ReturnRules > 0 && !AuxTransaviaAPI.FareRules.ContainsKey(configData.CarrierCode + "EN" + journeyfare.FareAvailabilityKey))
														{
															string rules = "";
															object rulesRS = null; // APIConnection.APICall(configData, m_TransactionID, "Rules", journeyfare.FareAvailabilityKey, m_nTimeout, ref sessionData, 0, logfile);
															if (rulesRS is IJsonResponseOfIListOfFareRule && (rulesRS as IJsonResponseOfIListOfFareRule)?.Data?.ElementAtOrDefault(0) != null)
																rules = string.Join(", ", (rulesRS as IJsonResponseOfIListOfFareRule).Data.Select(r => r.Content).ToArray());
															else if (rulesRS is string)
																rules = rulesRS as string;
															AuxTransaviaAPI.FareRules.TryAdd(configData.CarrierCode + "EN" + journeyfare.FareAvailabilityKey, rules);
														}

														string fkey = fareref.Totals.FareTotal?.ToString("F2", nfi) + "," + journeyfare.FareAvailabilityKey;
														if (farePool.ContainsKey(fkey))
														{
															quoteFares = farePool[fkey];
														}
														else
														{
															if (!IsCalendarFares && "F3,".Contains(configData.CarrierVersion))
															{
																// get prices, taxes from BookingsQuote
																ItineraryQuoteRequest quoteRQ = ComposeQuoteRQ(configData, journey.JourneyKey, journeyfare.FareAvailabilityKey);
																IJsonResponseOfItineraryQuote quoteRS = null; // APIConnection.APICall(configData, m_TransactionID, "Quote", quoteRQ, m_nTimeout, ref sessionData, InBooking ? 1 : 0, logfile) as IJsonResponseOfItineraryQuote;
																if (quoteRS?.Data != null)
																{
																	Dictionary<string, decimal> prices = new Dictionary<string, decimal>();
																	Dictionary<string, decimal> taxes = new Dictionary<string, decimal>();
																	Dictionary<string, int> pxs = AuxTransaviaAPI.GetPaxTypesCounts(m_Request.Paxes);
																	foreach (var px in pxs)
																	{
																		if (px.Key == "INF")
																		{
																			taxes.Add(px.Key, quoteRS.Data?.Breakdown?.PassengerTotals?.Infant?.Taxes == null ? (decimal)0.0 : (decimal)(quoteRS.Data.Breakdown.PassengerTotals.Infant.Taxes / px.Value));
																			prices.Add(px.Key, quoteRS.Data?.Breakdown?.PassengerTotals?.Infant?.Total == null ? (decimal)0.0 : ((decimal)(quoteRS.Data.Breakdown.PassengerTotals.Infant.Total / px.Value)));
																		}
																		else
																		{
																			taxes.Add(px.Key, quoteRS.Data.Journeys.SelectMany(j => j.Segments.SelectMany(s => s.Fares.First().PassengerFares.First(pf => pf.PassengerType == px.Key).ServiceCharges.Where(sc => !string.IsNullOrWhiteSpace(sc.Code)))).Select(a => a.Amount).Aggregate((s1, s2) => s1 + s2));
																			prices.Add(px.Key, quoteRS.Data.Journeys.SelectMany(j => j.Segments.SelectMany(s => s.Fares.First().PassengerFares.First(pf => pf.PassengerType == px.Key).ServiceCharges.Where(sc => string.IsNullOrWhiteSpace(sc.Code)))).Select(a => a.Amount).Aggregate((s1, s2) => s1 + s2) - taxes[px.Key]);
																		}
																	}

																	quoteFares = m_Request.Paxes.Select(p => new FaresResponsePassenger()
																	{
																		PassType = p.PassType,
																		DOB = p.DOB,
																		EquivFare = prices[p.PassType].ToString("F2", nfi),
																		EquivTax = taxes[p.PassType].ToString("F2", nfi)
																	}).ToList();

																	farePool.Add(fkey, quoteFares);
																}
															}
															else
															{
																// get prices, taxes from Availability response
																quoteFares = m_Request.Paxes.Select(p => new FaresResponsePassenger()
																{
																	PassType = p.PassType,
																	DOB = p.DOB,
																	EquivFare = fare.PassengerFares.FirstOrDefault(f => f.PassengerType == p.PassType)?.DiscountedFare.ToString("F2", nfi),
																	EquivTax = fare.PassengerFares.FirstOrDefault(f => f.PassengerType == p.PassType)?.ServiceCharges?.Where(sc => !string.IsNullOrWhiteSpace(sc.Code))?.ElementAtOrDefault(0) == null ? "0.00" :
																		fare.PassengerFares.FirstOrDefault(f => f.PassengerType == p.PassType).ServiceCharges.Where(sc => !string.IsNullOrWhiteSpace(sc.Code)).Select(sc => sc.Amount).Aggregate((s1, s2) => s1 + s2).ToString("F2", nfi)
																}).ToList();
															}
														}

														// cycle of bundles
														foreach (string bundle in bundleTypes)
														{
															string bundleName = GetBundleName(configData.CarrierVersion, bundle);
															if (configData.CarrierVersion == "F3")
															{
																bool CAIroute = segments.First().DepartureCode == "CAI" || segments.Last().ArrivalCode == "CAI";
																if (fare.ProductClass != "JA" && (bundle == "" || bundle == "MCAI"))
																	continue;      // YA, YB productclass requires bundle
																if (fare.ProductClass == "JA" && CAIroute && bundle != "MCAI")
																	continue;      // JA productclass + CAI route allows only MCAI
																if (fare.ProductClass == "JA" && !CAIroute && bundle != "")
																	continue;      // JA productclass + non CAI route allows only empty bundle
															}
															// create segments with faredetails
															WebFareGeneral.Segment[] segs = segments.Select(s => new WebFareGeneral.Segment(s)
															{
																AvailSeats = journeyfare.Details.FirstOrDefault()?.AvailableCount ?? paxNb,
																BookingClass = fare.ClassOfService,
																Farebase = fare.FareBasisCode,
																BrandName = bundle == "" ? fare.ProductClass : bundleName,
																CabinClass = 1,
																Extensions = "PC=" + fare.ProductClass,
															}).ToArray();

															string adtPrice = (decimal.Parse(quoteFares.FirstOrDefault(p => p.PassType == "ADT").EquivFare ?? "0.00") + decimal.Parse(quoteFares.FirstOrDefault(p => p.PassType == "ADT").EquivTax ?? "0.00") + GetBundlePrice(bundle, leg, "ADT")).ToString("F2", nfi);
															flights.Add(new Flight()
															{
																Segments = segs,
																FlightIdentifyer = BuildFlightID(segs, bundle == "" ? "" : ($"BUNDLE={bundle},BP={GetBundlePrice(bundle, leg, "ADT")},JOURNEYKEY={journey.JourneyKey},FAREKEY={journeyfare.FareAvailabilityKey},FB=0")) + "|" + origCurrency + adtPrice,
																MajorCarrier = segs[0].CarrierCode,
				//												ClassOfFlight = origCurrency + "|" + adtPrice + "|" + cell + "|" + origCurrency + adtPrice,
																LegPaxFares = quoteFares.Select(qf => new FaresResponsePassenger(qf) 
																{ 
																	EquivFare = (decimal.Parse(qf.EquivFare ?? "0.00") + GetBundlePrice(bundle, leg, qf.PassType)).ToString("F2", nfi),
																	EquivTax = qf.EquivTax ?? "0.00"
																}).ToArray(),
															});
														}
													}
												}
											}
										}
									}
									legs.Add(flights.ToArray());
								}
				*/
				if (legs.Count != m_Request.RequestLegs.Length)
					return 0;

			}
			catch (System.Exception ex)
			{
			}
			return 0;
		}


		/////////////////////////////////////////////////////////////////////////////////////////////////////
		public static WebFareGeneral.Segment[] BuildSegments(string CarrierVersion, HVFlightAPI.FlightAvailability flight)
		{
			try
			{
				int segID = 0;
				List<WebFareGeneral.Segment> segments = new List<WebFareGeneral.Segment>();
				foreach (HVFlightAPI.Leg availsegment in flight.Legs)
				{
					segments.Add(new WebFareGeneral.Segment()
					{
						DepartureCode = availsegment.DepartureAirportCode,
						DepartureDate = availsegment.ScheduledTimeDeparture.ToString("yyyyMMdd"),
						DepartureTime = availsegment.ScheduledTimeDeparture.ToString("HHmm"),
						ArrivalCode = availsegment.ArrivalAirportCode,
						ArrivalDate = availsegment.ScheduledTimeArrival.ToString("yyyyMMdd"),
						ArrivalTime = availsegment.ScheduledTimeArrival.ToString("HHmm"),
						CarrierCode = flight.CarrierCode,
						FlightNumber = flight.FlightNumber.ToString(),
						OperatingCarrier = flight.CarrierCode,
						EquipmentCode = flight.AircraftType,
						AvailSeats = 0,
						SegmentID = ++segID,
						Extensions = $"FLIGHTID={flight.FlightId}"
					}); ;
					
				}
				return segments.ToArray();
			}
			catch (System.Exception ex)
			{ }
			return null;
		}

		public static string BuildFlightID(WebFareGeneral.Segment[] segments, string pars = "")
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
				id += $"{seg.CarrierCode},{seg.OperatingCarrier},{seg.FlightNumber},{seg.DepartureCode},{segments[j - 1].ArrivalCode},{seg.DepartureDate},{seg.DepartureTime},{segments[j - 1].ArrivalDate},{segments[j - 1].ArrivalTime},{seg.BookingClass},{seg.Farebase},{seg.BrandName},{seg.Extensions};";
			}
			id += "@" + pars + "@";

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
			string disc = AuxTransaviaAPI.GetValueRegex(fareID, @"DISC=(.*?)[@,]", 1);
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
				var rules = AuxTransaviaAPI.GetRule(m_szCarrierCode, m_Request.LanguageCode, m_szODs[0] + m_szODs[1] + fareNameOut);
				if (!string.IsNullOrEmpty(rules))
					Fare.Rules = $"{fareNameOut}: {rules}";
				if (!Oneway && fareNameOut != fareNameIn)
				{
					rules = AuxTransaviaAPI.GetRule(m_szCarrierCode, m_Request.LanguageCode, m_szODs[2] + m_szODs[3] + fareNameIn);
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
			SessionData sessionData = null;
			try
			{
				CarrierConfigData configData = null;
				Agent actagent = null;
				ResponseFare[] Responses = null;
				if ((configData = PluginConfigData.GetCarrierConfigData(m_szCarrierCode, m_Request.Agents, out actagent)) == null)
					return WebFareErrors.ERR_UNKNOWN_AGENT;
				CorporateCodes = (configData.PromoCode ?? "").Split(';');

				List<ResponseFare> respfares = new List<ResponseFare>();

				// Passengers: Eliminate NumberOfPassenger
				List<FaresRequestPassenger> paxes = new List<FaresRequestPassenger>();
				foreach (FaresRequestPassenger pax in m_Request.Paxes)
					for (int p = 0; p < pax.NumberOfPassenger; p++)
						paxes.Add(new FaresRequestPassenger(pax) { NumberOfPassenger = 1 });
				m_Request.Paxes = paxes.ToArray();

				// collect flights                                    
				List<List<Flight>> legs = null;

				int ret = 0; GetFlights(configData, ref sessionData, ref legs, out string respCurrency);
				if (ret < 0)
					return ret;

				if (IsCancelled())
					return WebFareErrors.ERR_PLUGIN_TIMEOUT_REACHED;

				if (legs == null || legs.Any(l => l == null || l.Count == 0))
					return 0;

				BuildFaresNLeg(legs.Select(l => l.ToArray()).ToList(), out Responses, m_Request.NumberOfFares, 30, "DATE");

				if (Responses == null)
					//continue;
					return 0;

				for (int i = 0; i < Responses.Length; i++)
				{
					PerformFillFareNLeg(ref Responses[i], respCurrency, actagent);

					// add bundle included ssrs and freebaggage to responsefares
					if (BundleInfo?.ElementAtOrDefault(0) != null)
					{
						for (int l = 0; l < Responses[i].ResponseLegs.Length; l++)
						{
						}
					}
/*
					// get rules
					if (m_Request.ReturnRules > 0)
					{
						for (int l = 0; l < Responses[i].ResponseLegs.Length; l++)
							Responses[i].ResponseLegs[l].Rules = AuxTransaviaAPI.GetRule(configData.CarrierCode, "EN", AuxTransaviaAPI.GetValueRegex(Responses[i].ResponseLegs[l].Flights[0].FlightIdentifyer, @"FAREKEY=(.*?)[,@]", 1));
					}
*/
//					respfares.Add(Responses[i]);
				}

				// fill calendar response                
				for (int i = 0; i < Responses.Length; i++)
				{
					int cellOut = (WFEDate.GetSystemDate(Responses[i].ResponseLegs[0].Flights[0].Segments[0].DepartureDate) - WFEDate.GetSystemDate(m_Request.RequestLegs[0].DepartureDate)).Days;
					int cellIn = Responses[i].ResponseLegs.Length > 1 ? (WFEDate.GetSystemDate(Responses[i].ResponseLegs[1].Flights[0].Segments[0].DepartureDate) - WFEDate.GetSystemDate(m_Request.RequestLegs[1].DepartureDate)).Days : 0;
					CalendarResponse calresp = new CalendarResponse() { CellIDOut = cellOut, CellIDIn = cellIn, CellFares = new ResponseFare[] { Responses[i] } };
					m_Responses.Add(calresp);
				}

			}
			catch { }

			return m_Responses.Count;
		}

	}


	///************************************************************************************************
	/// 
	/// *********************************************************************************************** <summary>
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


		public bool CheckTimes(WebFareGeneral.Segment[] Segs, bool bOut)
		{

			WebFareGeneral.Segment seg = null;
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