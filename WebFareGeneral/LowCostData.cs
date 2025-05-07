using System;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Xml.Serialization;


namespace WebFareGeneral
{
	public enum BookingStatusEnum
	{
		BookingStatus_UNKNOWN,
		BookingStatus_FAILED,
		BookingStatus_CANCELLED,
		BookingStatus_BOOKED,
		BookingStatus_TICKETED,
		BookingStatus_TESTONLY,
		BookingStatus_PENDING
	}

	/// <summary>
	/// New 1.1:
	/// This is the class, which contains all
	/// the data for a Agent sign in.
	/// </summary>
	[Serializable]
	[DataContract]
	public class Agent
	{
		public Agent()
		{
		}

		public Agent(Agent a)
		{
			if (a == null)
				return;
			CarrierCode = a.CarrierCode;
			OptionalPlugin = a.OptionalPlugin;
			Agent_ID = a.Agent_ID;
			Agent_PWD = a.Agent_PWD;
			Agent_FirstName = a.Agent_FirstName;
			Agent_Name = a.Agent_Name;
			Request_WithoutLogin = a.Request_WithoutLogin;
			Agent_CompanyID = a.Agent_CompanyID;
			Agent_CompanyName = a.Agent_CompanyName;
			if (a.CorporateCodes != null)
				CorporateCodes = (string[])a.CorporateCodes.Clone();
			API_User = a.API_User;
			API_PWD = a.API_PWD;
			OfficeID = a.OfficeID;
			IATANumber = a.IATANumber;
			if (a.OptionalSettings != null && a.OptionalSettings.Length > 0)
			{
				OptionalSettings = new KeyValuePair[a.OptionalSettings.Length];
				for (int i = 0; i < a.OptionalSettings.Length; i++)
					OptionalSettings[i] = new KeyValuePair(a.OptionalSettings[i]);
			}
			Extensions = a.Extensions;
			Reserved = a.Reserved;
		}

		/// <summary>
		/// Optional tree-letter carrier code this agent id belongs to. If this parameter is left blank the id belongs to ALL carrier codes.
		/// This parameter is only necessary for GetAvailableFares requests, where one request is for multiple carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// If this optional parameter is set the WebFares Engine will try to use an optional plug-in of this carrier, 
		/// this is usually the API version and the “standard” is the screen scraping version, but this can differ. 
		/// Possible values are: 
		/// 0 = use the default plug-in (usually screen scraping) for this carrier.
		/// 1 = use the Optional (usually API) for agent fares for this carrier.
		/// 2 = use the Optional for standard fares for this carrier.
		/// 3 = use the Optional for both, agent and standard fares for this carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int OptionalPlugin;

		/// <summary>
		/// Carrier specific ID of the Agent sign in.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Agent_ID;

		/// <summary>
		/// Carrier and agent specific password belonging to the Agent_ID.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Agent_PWD;

		/// <summary>
		/// Optional first name of the agent for who the request should be made.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Agent_FirstName;

		/// <summary>
		/// Optional last name of the agent for who the request should be made.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Agent_Name;

		/// <summary>
		/// If this optional parameter is set the Engine makes the same request with and without the agent sign in. 
		/// Possible values will be:
		/// 0 = Only agent fares for this carrier
		/// 1 = Both, agent and standard fares for this carrier
		/// 2 = Only standard fares for this carrier
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int Request_WithoutLogin;

		/// <summary>
		/// Optional ID of the company the agent ID belongs.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Agent_CompanyID;

		/// <summary>
		/// Optional name of the company the agent ID belongs.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Agent_CompanyName;

		/// <summary>
		/// Optional list of possible corporate code.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "CorporateCode")]
		public string[] CorporateCodes;

		/// <summary>
		/// Optional ID or username top login to the API of the carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string API_User;

		/// <summary>
		/// Optional password belonging to the API_User.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string API_PWD;

		/// <summary>
		/// Optional password belonging to the API_User.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string OfficeID;

		/// <summary>
		/// Optional password belonging to the API_User.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string IATANumber;

		/// <summary>
		/// Optional list of other settings in form of a key and value pair list.
		/// </summary>
		[DataMember]
		public KeyValuePair[] OptionalSettings;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// This is a container class for a Key and Value
	/// </summary>
	[Serializable]
	[DataContract]
	public class KeyValuePair
	{
		public KeyValuePair()
		{
		}

		public KeyValuePair(KeyValuePair k)
		{
			if (k == null)
				return;
			Key = k.Key;
			Value = k.Value;
			Reserved = k.Reserved;
		}

		public KeyValuePair(string key, string value, string reserved = "")
		{
			Key = key;
			Value = value;
			Reserved = reserved;
		}

		/// <summary>
		/// Optional password belonging to the API_User.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Key;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Value;


		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// This class contains the passenger related request data
	/// </summary>
	[Serializable]
	[DataContract]
	public class FaresRequestPassenger
	{
		public FaresRequestPassenger()
		{
		}

		public FaresRequestPassenger(FaresRequestPassenger p)
		{
			if (p == null)
				return;
			PassType = p.PassType;
			NumberOfPassenger = p.NumberOfPassenger;
			DOB = p.DOB;
			if (p.FrequentFlyerCards != null && p.FrequentFlyerCards.Length > 0)
			{
				FrequentFlyerCards = new BonusProgram[p.FrequentFlyerCards.Length];
				for (int i = 0; i < p.FrequentFlyerCards.Length; i++)
					FrequentFlyerCards[i] = new BonusProgram(p.FrequentFlyerCards[i]);
			}
			Extensions = p.Extensions;
			Reserved = p.Reserved;
		}

		public FaresRequestPassenger(string passtype, int number, string dateofbirth, BonusProgram[] bonuses = null, string extensions = "", string reserved = "")
		{
			PassType = passtype;
			NumberOfPassenger = number;
			DOB = dateofbirth;
			FrequentFlyerCards = bonuses;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Type of this passenger. Possible values are currently only ADT, CHD or INF.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Number of passengers from the selected type.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int NumberOfPassenger;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Optional list of bonus programs of this passenger 
		/// </summary>
		[DataMember]
		public BonusProgram[] FrequentFlyerCards;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// This class defines a FF card or othes bonus option
	/// </summary>
	[Serializable]
	[DataContract]
	public class BonusProgram
	{
		public BonusProgram()
		{
		}

		public BonusProgram(BonusProgram b)
		{
			if (b == null)
				return;

			if (b.BonusProgramCarriers != null)
				BonusProgramCarriers = (string[])b.BonusProgramCarriers.Clone();

			BonusProgramNumber = b.BonusProgramNumber;
			BonusProgramType = b.BonusProgramType;
			BonusHolderFirstName = b.BonusHolderFirstName;
			BonusHolderLastName = b.BonusHolderLastName;
			BonusHolderTitle = b.BonusHolderTitle;
			Extensions = b.Extensions;
			Reserved = b.Reserved;
		}

		/// <summary>
		/// List of carriers this bonus program should be used.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "BonusProgramCarrier")]
		public string[] BonusProgramCarriers;

		/// <summary>
		/// Number of the bonus program.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BonusProgramNumber;

		/// <summary>
		/// Optional type of the bonus program.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BonusProgramType;

		/// <summary>
		/// Optional firstname of the card holder.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BonusHolderFirstName;

		/// <summary>
		/// Optional surname of the card holder.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BonusHolderLastName;

		/// <summary>
		/// Optional title of the card holder.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BonusHolderTitle;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// New 2.0.4:
	/// This class contains the passenger related reponse data
	/// like prices and taxes
	[Serializable]
	[DataContract]
	public class FaresResponsePassenger
	{
		public FaresResponsePassenger()
		{
		}

		public FaresResponsePassenger(FaresResponsePassenger f)
		{
			PassengerID = f.PassengerID;
			PassType = f.PassType;
			DOB = f.DOB;
			Fare = f.Fare;
			Tax = f.Tax;
			EquivFare = f.EquivFare;
			EquivTax = f.EquivTax;
			FrequentFlyerCard = new BonusProgram(f.FrequentFlyerCard);
			Extensions = f.Extensions;
			Reserved = f.Reserved;
		}

		/// <summary>
		/// Unique ID of the passenger
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassengerID;

		/// <summary>
		/// Type of this passenger. Possible values are currently only ADT, CHD or INF.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Fare for one passenger of this type without taxes in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: 
		/// “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Fare;

		/// <summary>
		/// Total tax for one adult passenger of this type in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: 
		/// “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Tax;

		/// <summary>
		/// Fare for one passenger of this type without taxes in the original currency. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivFare;

		/// <summary>
		/// Tax for one passenger of this type in the original currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivTax;

		/// <summary>
		/// Optional single BonusProgram used for this fare and passenger.
		/// </summary>
		[DataMember]
		public BonusProgram FrequentFlyerCard;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// This is the class, which contains all
	/// the data for a GETAVAILABLEFARES request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class FaresRequest
	{
		public FaresRequest()
		{
		}

		/// <summary>
		/// Copy constructor
		/// </summary>
		/// <param name="r"></param>
		public FaresRequest(FaresRequest r)
		{
			if (r == null)
				return;
			RoutingTypeFlag = r.RoutingTypeFlag;
			CurrencyCode = r.CurrencyCode;
			if (r.CarrierCodes != null)
				CarrierCodes = (string[])r.CarrierCodes.Clone();
			LanguageCode = r.LanguageCode;
			if (r.RequestLegs != null && r.RequestLegs.Length > 0)
			{
				RequestLegs = new FaresRequestLeg[r.RequestLegs.Length];
				for (int i = 0; i < r.RequestLegs.Length; i++)
					RequestLegs[i] = new FaresRequestLeg(r.RequestLegs[i]);
			}
			CabinClass = r.CabinClass;
			if (r.MultiDepartureCodesOut != null)
				MultiDepartureCodesOut = (string[])r.MultiDepartureCodesOut.Clone();
			if (r.MultiArrivalCodesOut != null)
				MultiArrivalCodesOut = (string[])r.MultiArrivalCodesOut.Clone();
			DepartureDateOut = r.DepartureDateOut;
			DepartureTimeOut = r.DepartureTimeOut;
			CheckAheadOut = r.CheckAheadOut;
			CheckBackOut = r.CheckBackOut;
			if (r.MultiDepartureCodesIn != null)
				MultiDepartureCodesIn = (string[])r.MultiDepartureCodesIn.Clone();
			if (r.MultiArrivalCodesIn != null)
				MultiArrivalCodesIn = (string[])r.MultiArrivalCodesIn.Clone();
			DepartureDateIn = r.DepartureDateIn;
			DepartureTimeIn = r.DepartureTimeIn;
			CheckAheadIn = r.CheckAheadIn;
			CheckBackIn = r.CheckBackIn;
			TimeWindowOut = r.TimeWindowOut;
			ArrivalDateOut = r.ArrivalDateOut;
			ArrivalTimeOut = r.ArrivalTimeOut;
			TimeWindowIn = r.TimeWindowIn;
			ArrivalDateIn = r.ArrivalDateIn;
			ArrivalTimeIn = r.ArrivalTimeIn;
			StopoverOut = r.StopoverOut;
			StopoverIn = r.StopoverIn;
			NumberOfFares = r.NumberOfFares;
			if (r.Paxes != null && r.Paxes.Length > 0)
			{
				Paxes = new FaresRequestPassenger[r.Paxes.Length];
				for (int i = 0; i < r.Paxes.Length; i++)
					Paxes[i] = new FaresRequestPassenger(r.Paxes[i]);
			}
			FareIdentifier = r.FareIdentifier;
			if (r.Agents != null && r.Agents.Length > 0)
			{
				Agents = new Agent[r.Agents.Length];
				for (int i = 0; i < r.Agents.Length; i++)
					Agents[i] = new Agent(r.Agents[i]);
			}
			if (r.ExcludeCarrierCodes != null)
				ExcludeCarrierCodes = (string[])r.ExcludeCarrierCodes.Clone();
			DepartureRadius = r.DepartureRadius;
			ArrivalRadius = r.ArrivalRadius;
			AirlineFlexibility = r.AirlineFlexibility;
			TimeOut = r.TimeOut;
			ReturnRules = r.ReturnRules;
			SpecialDiscounts = r.SpecialDiscounts;
			if (r.Cache != null)
				Cache = new CacheRequest(r.Cache);
			ReturnDirectFlightsOnly = r.ReturnDirectFlightsOnly;
			PointOfSale = r.PointOfSale;
			if (r.PromotionalCodes != null && r.PromotionalCodes.Length > 0)
			{
				PromotionalCodes = new PromotionalCode[r.PromotionalCodes.Length];
				for (int i = 0; i < r.PromotionalCodes.Length; i++)
					PromotionalCodes[i] = new PromotionalCode(r.PromotionalCodes[i]);
			}
			Extensions = r.Extensions;
			Reserved = r.Reserved;
		}

		/// <summary>
		/// This parameter defines how the routing should be interpreted:
		/// 0: 	No open jaw.
		/// 1:	Open jaw
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int RoutingTypeFlag;

		/// <summary>
		/// Three-letter code of the currency the fares should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CurrencyCode;

		/// <summary>
		/// Optional array, containing the two-letter codes of the airlines on which fares should be requested. 
		/// If this parameter is NULL or empty the request will be sent to ALL airlines specified in the engine.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "CarrierCode")]
		public string[] CarrierCodes;  // Optional Array of Carrier

		/// <summary>
		/// Two-letter code of the language the rules should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LanguageCode;

		/// <summary>
		/// List of legs of the requested flights. Normally one leg is an oneway and two legs are a roundtrip. 
		/// </summary>
		[DataMember]
		public FaresRequestLeg[] RequestLegs;

		/// <summary>
		/// Somehow the different classes have to been matched with
		/// each other. 
		/// Currently I just use an Integer value - maybe we need something different.
		/// 0 will be a neutral value meaning ALL.
		/// 1 = Economy
		/// 2 = Business
		/// 4 = First
		/// 8 = PremiumEconomy
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public int CabinClass;

		// Outbound
		// Multiple departures and arrival possible in array
		[DataMember, Obsolete]
		[XmlElementAttribute(ElementName = "DepartureCodeOut")]
		public string[] MultiDepartureCodesOut;  // Array of Departure codes outbound

		[DataMember, Obsolete]
		[XmlElementAttribute(ElementName = "ArrivalCodeOut")]
		public string[] MultiArrivalCodesOut;

		// Departure date in the format YYYYMMDD
		[DataMember, Obsolete]
		[XmlAttribute]
		public string DepartureDateOut;

		// Departure time in the format HHmm
		[DataMember, Obsolete]
		[XmlAttribute]
		public string DepartureTimeOut;

		// Number of days to check ahead and/or back
		[DataMember, Obsolete]
		[XmlAttribute]
		public int CheckAheadOut;

		[DataMember, Obsolete]
		[XmlAttribute]
		public int CheckBackOut;

		// Everything again for Inbound
		// Multiple departures and arrival possible in array
		[DataMember, Obsolete]
		[XmlElementAttribute(ElementName = "DepartureCodeIn")]
		public string[] MultiDepartureCodesIn;

		[DataMember, Obsolete]
		[XmlElementAttribute(ElementName = "ArrivalCodeIn")]
		public string[] MultiArrivalCodesIn;

		// Departure date in the format YYYYMMDD
		[DataMember, Obsolete]
		[XmlAttribute]
		public string DepartureDateIn;

		// Departure time in the format HHmm
		[DataMember, Obsolete]
		[XmlAttribute]
		public string DepartureTimeIn;

		// Number of days to check ahead and/or back
		[DataMember, Obsolete]
		[XmlAttribute]
		public int CheckAheadIn;

		[DataMember, Obsolete]
		[XmlAttribute]
		public int CheckBackIn;

		[DataMember, Obsolete]
		[XmlAttribute]
		public int TimeWindowOut;	// Changed: WR 1.5.0.4

		[DataMember, Obsolete]
		[XmlAttribute]
		public string ArrivalDateOut;

		[DataMember, Obsolete]
		[XmlAttribute]
		public string ArrivalTimeOut;

		[DataMember, Obsolete]
		[XmlAttribute]
		public int TimeWindowIn;	// New: WR 1.5.0.4

		[DataMember, Obsolete]
		[XmlAttribute]
		public string ArrivalDateIn;

		[DataMember, Obsolete]
		[XmlAttribute]
		public string ArrivalTimeIn;

		// Array of stopover points as segments
		// Currently NOT supported
		[DataMember, Obsolete]
		[XmlElementAttribute(ElementName = "StopoverOut")]
		public Segment[] StopoverOut;

		[DataMember, Obsolete]
		[XmlElementAttribute(ElementName = "StopoverIn")]
		public Segment[] StopoverIn;

		/// <summary>
		/// Optional parameter to restrict the number of returned fares. 
		/// If this parameter is 0 or not set all fares will be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int NumberOfFares;

		// Array with the passenger flying...
		// Only the fields PasType and DOB are required for the FareRequest
		// New 2.0.4
		[DataMember]
		[XmlElementAttribute(ElementName = "FaresRequestPassenger")]
		public FaresRequestPassenger[] Paxes;

		/// <summary>
		/// Optional and currently unused.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// Optional list of Agent sign ins and passwords, to request the fares in a special mode.
		/// </summary>
		[DataMember]
		public Agent[] Agents;

		/// <summary>
		/// Optional array, containing the two-letter codes of the airlines on which NO fares should be requested.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "ExcludeCarrierCode")]
		public string[] ExcludeCarrierCodes;

		/// <summary>
		/// With this optional parameter a radius in Km can be specified to start a radius search around the departure airport(s) and starting a web fare request for each airport in the given radius. 
		/// To turn off the search specify 0 as radius in the request.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public int DepartureRadius;

		/// <summary>
		/// With this optional parameter a radius in Km can be specified to start a radius search around the arrival airport(s) and starting a web fare request for each airport in the given radius. 
		/// To turn off the search specify 0 as radius in the request.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public int ArrivalRadius;

		/// <summary>
		/// If this parameter is set to 1 the system still returns NumberOfFares but it counts different airlines first, trying to increase the variety of airlines. 
		/// If this parameter is 0 (=default) it returns only the cheapest fares, regardless of the airline.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int AirlineFlexibility;

		/// <summary>
		/// Optional parameter to define a timeout in seconds, when the request should be returned with all flights currently checked. If the timeout is not reached all results will be returned before the timeout occurs.
		/// This parameter can be used to overwrite the registry setting, if it is set to 0 (default) it will still use the value from the registry.
		/// ATTENTION: Though we assume 1 second for internal delays, it could be possible that the request takes a few seconds longer to return if the WFE or the connection is very busy.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int TimeOut;

		/// <summary>
		/// Optional parameter (default=0) to specify if the WFE should return rules for each fare or not.
		/// ATTENTION: These rules are not supported by all carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int ReturnRules;

		/// <summary>
		/// Optional parameter (default=0) to allow special discounted fares to be returned during the request by any carrier applicable. Possible values are:
		/// 0 = No discounted fares
		/// 1 = Spain islands residential discount
		/// 2 = Spain general large family discount
		/// 4 = Spain special large family discount
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SpecialDiscounts;

		/// <summary>
		/// New optional parameter to overwrite the standard cache settings for this request.
		/// </summary>
		[DataMember]
		public CacheRequest Cache;

		/// <summary>
		/// Optional parameter (default=0) to specify if only direct flights should be returned. 
		/// If this parameter is set to 1, the WFE checks that only flights are returned without a transfer. 
		/// However this is not always possible to see for all carriers and if it is not visible on the carrier page there could be flights returned with a stop.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public int ReturnDirectFlightsOnly;

		/// <summary>
		/// Optional parameter to define where the booking was made. This value should be a 2-letter ISO country code.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PointOfSale;

		/// <summary>
		/// List of promotional codes for airlines.
		/// </summary>
		[DataMember]
		public PromotionalCode[] PromotionalCodes;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

	}


	/// <summary>
	/// This is the class, which contains a leg of a FaresRequest
	/// </summary>
	[Serializable]
	[DataContract]
	public class FaresRequestLeg
	{
		public FaresRequestLeg()
		{
		}

		public FaresRequestLeg(FaresRequestLeg l)
		{
			if (l == null)
				return;
			CabinClass = l.CabinClass;
			if (l.MultiDepartureCodes != null)
				MultiDepartureCodes = (string[])l.MultiDepartureCodes.Clone();

			if (l.MultiArrivalCodes != null)
				MultiArrivalCodes = (string[])l.MultiArrivalCodes.Clone();

			DepartureDate = l.DepartureDate;
			DepartureTime = l.DepartureTime;
			CheckAhead = l.CheckAhead;
			CheckBack = l.CheckBack;
			TimeWindow = l.TimeWindow;
			ArrivalDate = l.ArrivalDate;
			ArrivalTime = l.ArrivalTime;
			ReturnDirectFlightsOnly = l.ReturnDirectFlightsOnly;
			DepartureRadius = l.DepartureRadius;
			ArrivalRadius = l.ArrivalRadius;
			Extensions = l.Extensions;
			Reserved = l.Reserved;
		}

		/// <summary>
		/// Cabin class, which should be returned.
		/// Current values could be: 
		/// 0: Everything will be returned.
		/// 1: Economy
		/// 2: Business
		/// 4: First
		/// 8: PremiumEconomy
		/// Note: This parameter will be ignored for most plugins/carrier, because the carrier are not supporting classes.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CabinClass;

		/// <summary>
		/// Array of three-letter codes of the requested origin airports.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "DepartureCode")]
		public string[] MultiDepartureCodes;

		/// <summary>
		/// Array of three-letter codes of the requested destination airports.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "ArrivalCode")]
		public string[] MultiArrivalCodes;

		/// <summary>
		/// Departure date of the flight in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureDate;

		// Departure time in the format HHmm
		/// <summary>
		/// Optional parameter for the first possible time, when the flight should start in the format HHMM.
		/// Note: This parameter will be ignored for most plugins/carrier, because the carrier are not supporting requested travel times.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureTime;

		/// <summary>
		/// Value in days, which can be added to the departure date as a tolerance.
		/// Note: The ResponseFares could contain flights that have different departure dates yet one identical price.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CheckAhead;

		/// <summary>
		/// Value in days, which can be subtracted from the departure date as a tolerance.
		/// Note: The ResponseFares could contain flights that have different departure dates yet one identical price.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CheckBack;

		/// <summary>
		/// Optional time window in hours, which is used around the outbound departure and arrival time values.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int TimeWindow;

		/// <summary>
		/// Optional arrival date in the format YYYYMMDD.
		/// Note: This parameter is used instead of the DepartureDate and will be ignored if both dates are set.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalDate;

		/// <summary>
		/// Optional parameter for the time, when the flight should arrive in the format HHMM.
		/// Note: This parameter is only used together with ArrivalDate.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalTime;

		/// <summary>
		/// Optional parameter (default=0) to specify if only direct flights should be returned in this leg. 
		/// If this parameter is set to 1, the WFE checks that only flights that are returned without a transfer. 
		/// However this is not always possible to see for all carriers and if it is not visible on the carrier page there could be flights returned with a stop.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int ReturnDirectFlightsOnly;

		/// <summary>
		/// With this optional parameter a radius in Km can be specified to start a radius search around the departure airport(s) and starting a web fare request for each airport in the given radius. 
		/// To turn off the search specify 0 as radius in the request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int DepartureRadius;

		/// <summary>
		/// With this optional parameter a radius in Km can be specified to start a radius search around the arrival airport(s) and starting a web fare request for each airport in the given radius. 
		/// To turn off the search specify 0 as radius in the request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int ArrivalRadius;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

	}


	/// <summary>
	/// Class for carrier promotional code
	/// </summary>
	[Serializable]
	[DataContract]
	public class PromotionalCode
	{
		public PromotionalCode()
		{
		}

		public PromotionalCode(PromotionalCode p)
		{
			if (p == null)
				return;
			CarrierCode = p.CarrierCode;
			PromotionCode = p.PromotionCode;
			Extensions = p.Extensions;
			Reserved = p.Reserved;
		}

		public PromotionalCode(string carriercode, string promotioncode)
		{
			CarrierCode = carriercode;
			PromotionCode = promotioncode;
		}

		/// <summary>
		/// Two-letter carrier code for the promotional code.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// Promotional code, which could be used for the carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PromotionCode;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

	}


	/// <summary>
	/// Class to overwrite default cache settings // New: IP 3.0.2.18
	/// </summary>
	[Serializable]
	[DataContract]
	public class CacheRequest
	{
		public CacheRequest()
		{
		}

		public CacheRequest(CacheRequest c)
		{
			if (c == null)
				return;
			CacheFailRequestMode = c.CacheFailRequestMode;
			MaxCacheAge = c.MaxCacheAge;
			ReturnEstimatedResults = c.ReturnEstimatedResults;
			StoreValidResultsOnly = c.StoreValidResultsOnly;
			Extensions = c.Extensions;
			Reserved = c.Reserved;
		}

		public CacheRequest(bool bCacheFailRequestMode, int nMaxCacheAge = 0, bool bReturnEstimatedResults = false, bool bStoreValidResultsOnly = false)
		{
			CacheFailRequestMode = bCacheFailRequestMode;
			MaxCacheAge = nMaxCacheAge;
			ReturnEstimatedResults = bReturnEstimatedResults;
			StoreValidResultsOnly = bStoreValidResultsOnly;
		}

		// This parameter describes if a fallback to the live system should be done if no cached record is available, or not. 
		// TRUE – Request live data if no cached results are available.
		// FALSE – Return cached results only.
		[DataMember]
		[XmlAttribute]
		public bool CacheFailRequestMode;

		// The setting can contain a numeric value of 0 or higher. 
		// This value is interpreted as the maximum age in minutes that a cached record may be old in order to be used as response to the request.
		// If this parameter is set to 0 the cache is turned off.
		[DataMember]
		[XmlAttribute]
		public int MaxCacheAge;

		// Can be set to either TRUE (also return flights/fares that were stored in the cache as a oneway created by splitting a return fare in two halves), 
		// or FALSE (=default; only return oneways that were sent by the airline as oneway fares, no “half returns” permitted).
		[DataMember]
		[XmlAttribute]
		public bool ReturnEstimatedResults;

		// If this flag is set to TRUE no splitting for oneways will be done. Default is false which means splitting the fares.
		[DataMember]
		[XmlAttribute]
		public bool StoreValidResultsOnly;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

	}


	/// <summary>
	/// Subclass to describe details how the data was cached // New: IP 3.0.2.18
	/// </summary>
	[Serializable]
	[DataContract]
	public class CacheResponse
	{
		public CacheResponse()
		{
		}

		public CacheResponse(string szCachedDate, SourceEnum eSourceType)
		{
			CachedDate = szCachedDate;
			SourceType = eSourceType;
		}

		public enum SourceEnum
		{
			CACHED,			// for data which is returned from a cache record which was originally created by a WFE request.
			ESTIMATED		// for data returned based on unreliable data.
		}

		// Date and time in the format YYYYMMDDHHmmSS when the data was initially cached.
		[DataMember]
		[XmlAttribute]
		public string CachedDate;

		// Enumeration to describe the type of the source. 
		[DataMember]
		[XmlAttribute]
		public SourceEnum SourceType;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// breakdown of the existing taxes
	/// </summary>
	[Serializable]
	[DataContract]
	public class TaxDetail
	{
		public TaxDetail()
		{
		}

		public TaxDetail(string typename, string tax, string equivtax, string originalcurrency, string extensions = "", string reserved = "")
		{
			TypeName = typename;
			Tax = tax;
			EquivTax = equivtax;
			OriginalCurrency = originalcurrency;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Name of the tax or fee. This could be either a code (like “YQ”) or a free text (like “Deutsche Flughafensteuer”).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TypeName;

		/// <summary>
		/// Tax for this type in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Tax;

		/// <summary>
		/// Tax for this type in the original currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivTax;

		/// <summary>
		/// Three letter code of the original currency of the tax.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string OriginalCurrency;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class to explain exactly one segment in the response
	/// </summary>
	[Serializable]
	[DataContract]
	public class Segment
	{
		public Segment()
		{
		}

		//Copy constructor
		public Segment(Segment s)
		{
			if (s == null)
				return;

			SegmentID = s.SegmentID;
			CarrierCode = s.CarrierCode;
			DepartureCode = s.DepartureCode;
			ArrivalCode = s.ArrivalCode;
			DepartureDate = s.DepartureDate;
			DepartureTime = s.DepartureTime;
			ArrivalDate = s.ArrivalDate;
			ArrivalTime = s.ArrivalTime;
			FlightNumber = s.FlightNumber;
			Farebase = s.Farebase;
			AvailSeats = s.AvailSeats;
			ArrivalTerminal = s.ArrivalTerminal;
			DepartureTerminal = s.DepartureTerminal;
			BookingClass = s.BookingClass;
			CabinClass = s.CabinClass;
			TravelTime = s.TravelTime;
			OperatingCarrier = s.OperatingCarrier;
			BrandName = s.BrandName;
			EquipmentCode = s.EquipmentCode;
			SegmentStatus = s.SegmentStatus;
			Extensions = s.Extensions;
			Reserved = s.Reserved;
		}

		/// <summary>
		/// ID to define the SegmentIndex.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SegmentID;

		/// <summary>
		/// Two-letter code of the carrier flying this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// Three-letter code of the origin airport of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureCode;

		/// <summary>
		/// Three-letter code of the destination airport of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalCode;

		/// <summary>
		/// Departure date in the format YYYYMMDD of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureDate;

		/// <summary>
		/// Departure time in the format HHMM of this segment. This value is optional for the second or later segments of a fare.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureTime;

		/// <summary>
		/// Arrival date in the format YYYYMMDD of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalDate;

		/// <summary>
		/// Arrival time in the format HHMM of this segment. This value is optional for all but the last segment of a fare.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalTime;

		/// <summary>
		/// Flight number of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightNumber;

		/// <summary>
		/// Farebase belonging to this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Farebase;

		/// <summary>
		/// Number of available seats of this segment. 
		/// If this parameter is not returned by the web page the engine returns the number of requested adults plus children (but without infants).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int AvailSeats;

		/// <summary>
		/// Arrival terminal Information. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalTerminal;

		/// <summary>
		/// Departure terminal information.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureTerminal;

		/// <summary>
		/// A single character to describe the booking class of the segment, or empty if this information is not supported by the carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BookingClass;

		/// <summary>
		/// Cabin class connected to the booking class. 
		/// Current values could be:
		/// 0:	Unknown, 1:	Economy, 2:	Business, 4: First, 8: PremiumEconomy
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CabinClass;

		/// <summary>
		/// Flight time in minutes for this single segment. 
		/// NOTE: If the value is 0, no information is received by the carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int TravelTime;

		/// <summary>
		/// This is the optional two (or three) letter code of the carrier who is really flying the segment. 
		/// This is also called the codeshare carrier. 
		/// If this field is empty the flying carrier is identical to the main carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string OperatingCarrier;

		/// <summary>
		/// An indicator or name of the fare or empty if nothing matching is found on the web page. This can be either an indicator or a real brand name of the segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BrandName;

		/// <summary>
		/// Optional code of the equipment used to fly
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquipmentCode;

		/// <summary>
		/// Optional status of the segment. This is only returned after a booking is finished and only if the source provides it as an information.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string SegmentStatus;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain exactly one flight in the response
	/// </summary>
	[Serializable]
	[DataContract]
	public class Flight
	{
		public Flight()
		{
		}

		// Copy constructor ! 
		// Neccessary for internal stuff in the plugin
		public Flight(Flight f)
		{
			FlightIdentifyer = f.FlightIdentifyer;
			if ((f.Segments != null) && (f.Segments.Length > 0))
			{
				Segments = new Segment[f.Segments.Length];
				for (int i = 0; i < f.Segments.Length; i++)
					Segments[i] = new Segment(f.Segments[i]);
			}
			if ((f.LegPaxFares != null) && (f.LegPaxFares.Length > 0))
			{
				LegPaxFares = new FaresResponsePassenger[f.LegPaxFares.Length];
				for (int i = 0; i < f.LegPaxFares.Length; i++)
					LegPaxFares[i] = new FaresResponsePassenger(f.LegPaxFares[i]);
			}
			LegTravelTime = f.LegTravelTime;
			ClassOfFlight = f.ClassOfFlight;
			MajorCarrier = f.MajorCarrier;
			Extensions = f.Extensions;
			Reserved = f.Reserved;
		}

		/// <summary>
		/// Unique identifier of this flight alternative.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightIdentifyer;

		/// <summary>
		/// Array of flight segments of this flight alternative. Each element of the array contains a single Segment object.
		/// </summary>
		[DataMember]
		public Segment[] Segments;

		/// <summary>
		/// Bookingclass, cabinclass or whatever (free text) !
		/// Obsolete: Use Segment|BrandName instead
		/// </summary>
		public string ClassOfFlight;

		/// <summary>
		/// Array of passenger types with the corresponding fares and taxes for a single leg. 
		/// If no leg fare is given by the airline these fields contain the full fare divided by the number of legs.
		/// </summary>
		[DataMember]
		public FaresResponsePassenger[] LegPaxFares;

		/// <summary>
		/// Number of minutes of the whole flight, including all segments and a possible ground time. 
		/// NOTE: If the value is 0, no information is received by the carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int LegTravelTime;

		/// <summary>
		/// Two letter code of the carrier, this flight belongs to.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string MajorCarrier;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// This is the class, which contains all
	/// the data for a GETAVAILABLEFARES response.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ResponseFare
	{
		public ResponseFare()
		{
		}

		// Currency of the webpage
		/// <summary>
		/// Three-letter code of the original currency of the fare and taxes. All equiv fields will be returned in this currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Currency;

		/// <summary>
		/// Array of passenger types with the corresponding fares and taxes.
		/// </summary>
		[DataMember]
		public FaresResponsePassenger[] PaxFares;

		/// <summary>
		/// Two-letter code of the carrier on which webpage the request was made.
		/// Note: It is possible that this carrier code is different from the code of the segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// Unique identifier of the fare and rule.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// List of legs of the returned flights. The number of legs has to be identical with the number of RequestLegs. 
		/// </summary>
		[DataMember]
		public FaresResponseLeg[] ResponseLegs;

		// Available outbound flights for this fare
		[DataMember, Obsolete]
		public Flight[] FlightsOut;

		// Available inbound flights for this fare
		[DataMember, Obsolete]
		public Flight[] FlightsIn;

		// Rules of this fare
		[DataMember, Obsolete]
		[XmlAttribute]
		public string Rules;

		/// <summary>
		/// Bitmask to define the booking requirements of this fare. Possible values are currently:
		/// 1:	Password for booking required.
		/// 2:	Passport number required.
		/// 4:	Credit card needed for Check in.
		/// 8:	Day of birth required.
		/// 16:	APIS Information during booking.
		/// 32:	APIS Information after booking.
		/// 64:	Nationality of each passenger.
		/// 128:	Same number of bags for both ways.
		/// 256:	Gender required.
		/// 512:	Municipality for passport required.
		/// 1024:	APIS passport information
		/// 2048:	Seat Reservation required
		/// 4096:	VAT number required.
		/// 8192:	Community for passport required.
		/// 16384:	Family certification number required.
		/// 32768: 	Discount documents needed for Check in
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int Requirements;

		/// <summary>
		/// List of optional functions supported by the plugin:
		/// 1:	Cancel segments
		/// 2:	Cancel entire booking
		/// 4:	GetPNR function
		/// 8:	Rebooking functionality
		/// 16:	No Email confirmation
		/// 32:	Cancel passenger
		/// 64: 	Frequent flyer program
		/// 128:	Seat selection
		/// 256:	Booking on Hold
		/// 512: 	Booking on Hold with auto confirm
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SupportedFunctions;

		/// <summary>
		/// Optional information, which is shown on the site.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string AdditionalInformation;

		/// <summary>
		/// Agent sign of this fare.
		/// </summary>
		[DataMember]
		public Agent AgentID;

		/// <summary>
		/// Free Baggage allowance of the outbound leg. Possible values are:
		/// NIL		No free baggage
		/// xxP		Free baggage pieces
		/// xxK		Free total baggage weight in Kg
		/// empty 	No information available
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string FreeBaggageOut;

		/// <summary>
		/// Free Baggage allowance of the inbound leg. Possible values are:
		/// NIL		No free baggage
		/// xxP		Free baggage pieces
		/// xxK		Free total baggage weight in Kg
		/// empty 	No information available
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string FreeBaggageIn;

		/// <summary>
		/// Subclass to describe details how the data was cached. 
		/// If the data was coming directly from the servers this variable is <null>. 
		/// </summary>
		[DataMember]
		public CacheResponse CacheDetails;

		/// <summary>
		/// Name of the plugin.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PluginName;

		/// <summary>
		/// Versionnumber of the plugin.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PluginVersion;

		/// <summary>
		/// Optional booking on Hold information.
		/// </summary>
		[DataMember]
		public BookingOnHoldResponse BookingOnHold;

		/// <summary>
		/// Optional promotional code(s) used in the request.
		/// </summary>
		[DataMember]
		public PromotionalCode[] PromotionalCodes;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class for Leg description
	/// </summary>
	[Serializable]
	[DataContract]
	public class FaresResponseLeg
	{
		public FaresResponseLeg()
		{
		}

		/// <summary>
		/// ID of the leg, normally this is an increasing number.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LegID;

		/// <summary>
		/// Array of possible flight alternatives for this leg. Each element contains a single Flight object.
		/// </summary>
		[DataMember]
		public Flight[] Flights;

		/// <summary>
		/// Free text rules as returned by the web page for this fare and leg. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Rules;

		/// <summary>
		/// Free Baggage allowance of the leg. Possible values are:
		/// NIL No free baggage
		/// <xx>P Free baggage pieces
		/// <xx>K Free total baggage weight in Kg
		/// <empty> No information available
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FreeBaggage;

		/// <summary>
		/// List of included services of the leg if the information is available.
		/// </summary>
		[DataMember]
		public IncludedService[] IncludedServices;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

	}


	/// <summary>
	/// Class of included service of the fare 
	/// </summary>
	[Serializable]
	[DataContract]
	public class ServiceBase
	{
		public enum ServiceTypeEnum
		{
			Service_Other,
			Service_PriorityBoarding,
			Service_SMS,
			Service_Checkin,
			Service_Baggage,
			Service_CarryOnBaggage,
			Service_SpecialBaggage,
			Service_Seat,
			Service_Insurance,
			Service_Mileage,
			Service_Change,
			Service_Upgrade,
			Service_Pet,
			Service_GroundTransport,
			Service_OnBoardService,
			Service_WIFI,
			Service_Lounge,
			Service_Meal,
			Service_Drink,
			Service_TravelService
		}

		public ServiceBase()
		{
		}

		public ServiceBase(ServiceTypeEnum servicetype, string extensions = "", string reserved = "")
		{
			ServiceType = servicetype;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Type of the service if known, else it should be OTHER.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public ServiceTypeEnum ServiceType;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class of OtherSurcharges in BookingResponse 
	/// </summary>
	[Serializable]
	[DataContract]
	public class ServiceSurcharge : ServiceBase
	{
		public ServiceSurcharge()
		{
		}

		public ServiceSurcharge(ServiceTypeEnum servicetype, Surcharge servicefee = null, string extensions = "", string reserved = "") : base(servicetype, extensions, reserved)
		{
			ServiceFee = servicefee;
		}

		/// <summary>
		/// Indicator if this service is required to be booked during the initial booking process. 
		/// If the parameter is false, the service is either automatically included without further actions, or it is possible to add the service later after the booking.
		/// </summary>
		[DataMember]
		public Surcharge ServiceFee;
	}


	/// <summary>
	/// Class of a service request in BookingRequest 
	/// </summary>
	[Serializable]
	[DataContract]
	public class RequestService : ServiceBase
	{
		public RequestService()
		{
		}

		public RequestService(ServiceTypeEnum servicetype, string serviceid, string servicecode, string servicetext = "", int[] segmentindicies = null, string extensions = "", string reserved = "") : base(servicetype, extensions, reserved)
		{
			ServiceID = serviceid;
			ServiceCode = servicecode;
			ServiceText = servicetext;
			SegmentIndices = segmentindicies;
		}

		/// <summary>
		/// Unique ID of the service, which is required to book it later.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceID;

		/// <summary>
		/// Unique code of the service if available.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceCode;

		/// <summary>
		/// Free text description of the service.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceText;

		/// <summary>
		/// Identifies a list of indices of the segments (starting with 1), where this service should be booked. 
		/// If the array is <null> the service is not related to segments. 
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "SegmentIndex")]
		public int[] SegmentIndices;
	}


	/// <summary>
	/// Class of included service of the fare 
	/// </summary>
	[Serializable]
	[DataContract]
	public class IncludedService : RequestService
	{
		public IncludedService()
		{
		}

		public IncludedService(ServiceTypeEnum servicetype, string serviceid, string servicecode, string servicetext = "", int[] segmentindicies = null, int[] passengerindices = null, bool mustbebooked = false, string extensions = "", string reserved = "") : 
			base(servicetype, serviceid, servicecode, servicetext, segmentindicies, extensions, reserved)
		{
			MustBeBooked = mustbebooked;
			PassengerIndices = passengerindices;
		}

		/// <summary>
		/// Indicator if this service is required to be booked during the initial booking process. 
		/// If the parameter is false, the service is either automatically included without further actions, or it is possible to add the service later after the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public bool MustBeBooked;

		/// <summary>
		/// Identifies a list of indices of the segments (starting with 1), where this service should be booked. 
		/// If the array is <null> the service is not related to segments. 
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "PassengerIndex")]
		public int[] PassengerIndices;

	}


	/// <summary>
	/// Class of included service of the fare 
	/// </summary>
	[Serializable]
	[DataContract]
	public class BookedService : RequestService
	{
		public BookedService()
		{
		}

		public BookedService(RequestService rs, Surcharge servicefee = null, string[] documentnumbers = null, string servicestatus = "") :
			base(rs.ServiceType, rs.ServiceID, rs.ServiceCode, rs.ServiceText, rs.SegmentIndices, rs.Extensions, rs.Reserved)
		{
			ServiceFee = servicefee;
			DocumentNumbers = documentnumbers;
			ServiceStatus = servicestatus;
		}
		
		public BookedService(ServiceTypeEnum servicetype, string serviceid, string servicecode, string servicetext, int[] segmentindicies, Surcharge servicefee = null, string[] documentnumbers = null, string servicestatus = "", string extensions = "", string reserved = "") :
			base(servicetype, serviceid, servicecode, servicetext, segmentindicies, extensions, reserved)
		{
			ServiceFee = servicefee;
			DocumentNumbers = documentnumbers;
			ServiceStatus = servicestatus;
		}

		/// <summary>
		/// Indicator if this service is required to be booked during the initial booking process. 
		/// If the parameter is false, the service is either automatically included without further actions, or it is possible to add the service later after the booking.
		/// </summary>
		[DataMember]
		public Surcharge ServiceFee;

		/// <summary> 
		/// Optional list of numbers of documents (EMDs) of the passenger and service.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "DocumentNumber")]
		public string[] DocumentNumbers;

		/// <summary>
		/// Optional status of the service. This is only returned if the source provides it as an information.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceStatus;

	}


	/// <summary>
	/// Class contains information about Booking on hold
	/// </summary>
	[Serializable]
	[DataContract]
	public class BookingOnHoldResponse
	{
		public BookingOnHoldResponse()
		{
		}
		public BookingOnHoldResponse(string maxholdtime, Surcharge bookingonholdsurcharge, bool willsurchargebededucted)
		{
			MaxHoldTime = maxholdtime;
			BookingOnHoldSurcharge = bookingonholdsurcharge;
			WillSurchargeBeDeducted = willsurchargebededucted;
		}

		/// <summary>
		/// Maximum time the booking will be held by the airline in the format “HHmm”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string MaxHoldTime;

		/// <summary>
		/// Surcharge for a possible booking on hold.
		/// </summary>
		[DataMember]
		public Surcharge BookingOnHoldSurcharge;

		/// <summary>
		/// If the fee will be deducted from the booking price for a successful booking or is the fee on top regardless if the booking will finally be done or not.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public bool WillSurchargeBeDeducted;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class contains all responsefare of a Calendarsearch
	/// </summary>
	[Serializable]
	[DataContract]
	public class CalendarResponse
	{
		public CalendarResponse()
		{
		}

		/// <summary>
		/// Increasing number or identifier for the inbound date. Always begins with the negative CheckDaysBack value of the inbound leg. If CheckDaysBack of the outbound leg is set to 2 CellIDIn starts with -2 and increases with each vertical cell by 1.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CellIDIn;

		/// <summary>
		/// Increasing number or identifier for the outbound date. Always begins with the negative CheckDaysBack value of the outbound leg. If CheckDaysBack of the outbound leg is set to 2 CellIDOut starts with -2 and increases with each horizontal cell by 1.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CellIDOut;

		/// <summary>
		/// A collection of fare items of this single day. This collection is sorted by price starting with the cheapest one.
		/// </summary>
		[DataMember]
		public ResponseFare[] CellFares;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Information about plugin, server, API and response
	/// </summary>
	[Serializable]
	[DataContract]
	public class ResponseInfoDetails
	{
		public ResponseInfoDetails()
		{
		}

		/// <summary>
		/// The API version
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string InterfaceVersion;

		/// <summary>
		/// OPTIONAL: Name of the plugin, only feasible for single carrier commands, not for commands going to multiple plugins
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PluginName;

		/// <summary>
		/// OPTIONAL: Version of the plugin, only feasible for single carrier commands, not for commands going to multiple plugins
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PluginVersion;

		/// <summary>
		/// The Server version
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServerVersion;

		/// <summary>
		/// The listen port where the request send to
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ListenPort;

		/// <summary>
		/// The DNS Name of the responding machine
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string MachineName;

		/// <summary>
		/// The date time of the response
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public DateTime ResponseDateTime;

		/// <summary>
		/// The unique TransactionID from the request
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TransactionID;

		/// <summary> 
		/// If exceptions or other errors occurred during the request, this contains the complete Exception message.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "ExceptionAndErrorText")]
		public string[] ExceptionAndErrorTexts;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain the possible forms of payments
	/// </summary>
	[Serializable]
	[DataContract]
	public class DetailRequest
	{
		public DetailRequest()
		{
		}

		/// <summary>
		/// Two-letter code of the fare carrier (not necessarily the segment carrier).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// Two-letter code of the language the details should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LanguageCode;

		/// <summary>
		/// Three-letter code of the currency in which the surcharges should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CurrencyCode;

		/// <summary>
		/// Unique identifier of the fare, flights and rule.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// Optional two letter country code where the booking should be done. 
		/// Note: This parameter could be mandatory to retrieve specific payment methods.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CountryCode;

		/// <summary>
		/// Optional Agent sign in and password, to request the details in a special mode.
		/// </summary>
		[DataMember]
		public Agent AgentID;

		/// <summary>
		/// Optional collection of unique identifier for the flights. 
		/// Normally a oneway should have on ID and a roundtrip two. More IDs could be useful in the future for Multi-Stop flights.
		/// Note: This parameter is mandatory for GetSeatMap requests.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "FlightIdentifier")]
		public string[] FlightIdentifiers;

		/// <summary>
		/// An optional bonus program available.
		/// </summary>
		[DataMember]
		public BonusProgram FrequentFlyerCard;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain the possible forms of payments. New in 2.5.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class Surcharge
	{
		public Surcharge()
		{
		}

		public Surcharge(string currencycode, string amount = "0.00", string equivamount = "0.00", int surchargeforeachsegment = 0, int surchargeforeachpassenger = 0, string minimumsurcharge = "0.00",
				string equivminimumsurcharge = "0.00", string percentagesurcharge = "0.00", string percentagesurchargeminimum = "0.00", int percentagesurchargecontains = 0, string extensions = "", string reserved = "")
		{
			CurrencyCode = currencycode;
			Amount = amount;
			EquivAmount = equivamount;
			SurchargeForEachSegment = surchargeforeachsegment;
			SurchargeForEachPassenger = surchargeforeachpassenger;
			MinimumSurcharge = minimumsurcharge;
			EquivMinimumSurcharge = equivminimumsurcharge;
			PercentageSurcharge = percentagesurcharge;
			PercentageSurchargeMinimum = percentagesurchargeminimum;
			PercentageSurchargeContains = percentagesurchargecontains;
			Extensions = extensions;
			Reserved = reserved;
		}

		//copy constructor
		public Surcharge(Surcharge s)
		{
			CurrencyCode = s.CurrencyCode;
			Amount = s.Amount;
			EquivAmount = s.EquivAmount;
			SurchargeForEachSegment = s.SurchargeForEachSegment;
			SurchargeForEachPassenger = s.SurchargeForEachPassenger;
			MinimumSurcharge = s.MinimumSurcharge;
			EquivMinimumSurcharge = s.EquivMinimumSurcharge;
			PercentageSurcharge = s.PercentageSurcharge;
			PercentageSurchargeMinimum = s.PercentageSurchargeMinimum;
			PercentageSurchargeContains = s.PercentageSurchargeContains;
			Extensions = s.Extensions;
			Reserved = s.Reserved;
		}

		// TLC of the original currency of the surcharge. The EquivSurcharge field will be returned in this currency
		[DataMember]
		[XmlAttribute]
		public string CurrencyCode;
		// Surcharge int the requested currency
		[DataMember]
		[XmlAttribute]
		public string Amount;
		// Surcharge in the original currency
		[DataMember]
		[XmlAttribute]
		public string EquivAmount;
		// Parameter to specify if the surcharge has to be calculated for each
		// Passenger/segment or for the whole booking
		[DataMember]
		[XmlAttribute]
		public int SurchargeForEachSegment;
		[DataMember]
		[XmlAttribute]
		public int SurchargeForEachPassenger;
		// optional. Surcharge minimum in the requested currency
		[DataMember]
		[XmlAttribute]
		public string MinimumSurcharge;
		// optional. Surcharge minimum in the original currency
		[DataMember]
		[XmlAttribute]
		public string EquivMinimumSurcharge;
		// Optional parameter to define a percentage value as Surcharge
		[DataMember]
		[XmlAttribute]
		public string PercentageSurcharge;
		// Optional minimum value for the percentage surcharge in the requested currency
		[DataMember]
		[XmlAttribute]
		public string PercentageSurchargeMinimum;
		// Parameter to specify, which values have to be used to calculate the percentage surcharge
		// 1: Fare
		// 2: Tax
		// 4: For all legs
		// 8: For all passenger
		// 16: Including baggage surcharges
		// 32: Including checkin surcharges
		// 64: Include booking surcharges
		// 128: Include payment surcharges
		// 256: Include priority boarding fees
		// 512: Include seat surcharges
		// 1024: SMS Notification fee 
		// 2048: Including hand-baggage fee
		[DataMember]
		[XmlAttribute]
		public int PercentageSurchargeContains;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain the possible forms of payments
	/// </summary>
	[Serializable]
	[DataContract]
	public class PaymentMethod
	{
		public PaymentMethod()
		{
		}

		public PaymentMethod(string paymentidentifier, string paymentname, Surcharge paymentfee, Surcharge bookingfee, int passwordsupported = 0, string extensions = "", string reserved = "")
		{
			PaymentIdentifier = paymentidentifier;
			PaymentName = paymentname;
			PaymentFee = paymentfee;
			BookingFee = bookingfee;
			PasswordSupported = passwordsupported;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Unique string to identify this payment method (normally this is a two-letter code). 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PaymentIdentifier;

		/// <summary>
		/// Free text name of the payment as described from the carrier in the requested language (if available, else English)
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PaymentName;

		/// <summary>
		/// Container for all possible options of payment fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge PaymentFee;

		/// <summary>
		/// Container for all possible options of booking fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge BookingFee;

		/// <summary>
		/// Optional: If this parameter is 1, this payment type (usually credit card) supports a password protection (also know as verified by Visa  or Mastercard’s secure code).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PasswordSupported;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Possible routings of a carrier
	/// </summary>
	[Serializable]
	[DataContract]
	public class Routing
	{
		public Routing()
		{
		}

		public Routing(string carriercode, string origincode, string destinationcode)
		{
			CarrierCode = carriercode;
			OriginCode = origincode;
			DestinationCode = destinationcode;
		}

		/// <summary>
		/// String containing the two-letter code of the airline flying this routing
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// Optional: String containing the three-letter code of the departure airport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string OriginCode;

		/// <summary>
		/// Optional: String containing the three-letter code of the arrival airport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DestinationCode;

		/// <summary>
		/// Optional agent used for the request.
		/// </summary>
		[DataMember]
		public Agent AgentID;

		/// <summary>
		/// List of possible date ranges for this routing
		/// </summary>
		[DataMember]
		public RoutingPeriod[] FlightDates;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Date ranges of a routing
	/// </summary>
	[Serializable]
	[DataContract]
	public class RoutingPeriod
	{
		public RoutingPeriod()
		{
		}

		public RoutingPeriod(string periodstart, string periodend, int flightdays)
		{
			PeriodStart = periodstart;
			PeriodEnd = periodend;
			FlightDays = flightdays;
		}

		/// <summary>
		/// Optional start date of the period in the format YYYYMMDD
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PeriodStart;

		/// <summary>
		/// Optional end date of the period in the format YYYYMMDD
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PeriodEnd;

		/// <summary>
		/// Bitmask to describe the allowed flight days of the period. Possible values are any combination of the next values:
		/// 0=No information on flight days, 1=Monday, 2=Tuesday, 4=Wednesday, 8=Thursday, 16=Friday, 32=Saturday, 64=Sunday
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int FlightDays;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain a passenger for a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class Passenger
	{
		public Passenger()
		{
		}

		/// <summary>
		/// Title of the passenger, however most carrier only support MR and MRS.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Title;

		/// <summary>
		/// Last name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// First name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Passenger type of this passenger. Possible values are currently only ADT, CHD or INF.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Index, which has to be linked to an adult Passenger element if the requested type is an infant. This indicates that the infant is sitting on
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int TravelsWith;

		/// <summary>
		/// Optional list of bonus programs of this passenger 
		/// </summary>
		[DataMember]
		public BonusProgram[] FrequentFlyerCards;

		/// <summary>
		/// Optional number of a possible card of the carrier where the flight is booked.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string FrequentFlyerNumber;

		/// <summary>
		/// Optional type of the FrequentFlyer program.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string FrequentFlyerType;

		/// <summary>
		/// Optional type of the ID-Card number.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string IDCardType;

		/// <summary>
		/// Optional ID-Card number (only necessary for some specific carrier)
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string IDCardNumber;

		/// <summary>
		/// Optional gender of the passenger. Possible values are “M” for male or “F” for female.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Gender;

		/// <summary>
		/// Array to choose the check-in, baggage and priority boarding.
		/// </summary>
		[DataMember]
		public PassengerBoarding[] BoardingDetails;

		/// <summary>
		/// APIS Details for this passenger. This contains also the information required by TSA.
		/// You can identify these parameters as they are not marked as optional.
		/// </summary>
		[DataMember]
		public APIS APISDetails;

		/// <summary>
		/// optional 2 letter ISO code of the country of the passenger
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Nationality;

		/// <summary>
		/// Optional array to choose the seat for each leg/segment. New in 3.0.0.0
		/// </summary>
		[DataMember]
		public SeatReservation[] SeatReservations;

		/// <summary>
		/// Optional free text with the name of the municipality where the passenger is currently living. This is required for Spanish discounts. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Municipality;

		/// <summary>
		/// Optional VAT number of the passenger
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string VATNumber;

		/// <summary>
		/// Optional free text with the name of the community where the passenger is currently living. This is required for spanish large family discounts. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Community;

		/// <summary>
		/// Optional free text with the family certification of the passenger, to show that he is a member of a large family. This is required for spanish large family discounts. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FamilyCertification;

		/// <summary>
		/// List of services, which should be booked for this passenger. 
		/// </summary>
		[DataMember]
		public RequestService[] Services;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

	}

	/// <summary>
	/// Class to explain a passenger for a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class NameChangePassenger
	{
		public NameChangePassenger()
		{
		}

		/// <summary>
		/// Last name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// First name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Passenger type of this passenger. Possible values are currently only ADT, CHD or INF.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// New Last name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NewLastName;

		/// <summary>
		/// New First name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NewFirstName;

		/// <summary>
		/// Optional new Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NewDOB;

		/// <summary>
		/// Flag to indicate if APIS should be modified, too. (1= Include APIS, 0 = No APIS)
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int ChangeAPIS;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		[IgnoreDataMember]
		public string Reserved;

	}

	/// <summary>
	/// Class to explain a passenger for a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class NameChangeRequest
	{
		public NameChangeRequest()
		{
		}

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// Array of passengers for who the flight should be booked. Each element of the array contains a single Passenger object.
		/// </summary>
		[DataMember]
		public NameChangePassenger[] Passengers;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		[IgnoreDataMember]
		public string Reserved;

	}

	/// <summary>
	/// This class explains the check-in, baggage and priority boarding of a passenger. New in 2.5.0.0. 
	/// </summary>
	[Serializable]
	[DataContract]
	public class PassengerBoarding
	{
		public PassengerBoarding()
		{
		}

		/// <summary>
		/// Identifies the index of the segments, where these boarding details are valid.
		/// Possible values are(currently):
		/// 0 = All legs(used if all legs should be identical)
		/// 1 = Outbound(leg 1 only)
		/// 2 = Inbound(leg 2 only)
		/// Other values could be possible for multi-city requests in the future.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int LegIndex;

		/// <summary>
		/// This Parameter to define the boarding types, which should be booked for the passenger. They can be obtained using GetBoardingDetails
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int CheckInType;

		/// <summary>
		/// Number of baggage pieces, which should be booked for the passenger and leg.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int BaggagePieces;

		/// <summary>
		/// Total maximum weight of the baggage, which should be booked for the passenger and leg.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int BaggageWeight;

		/// <summary>
		/// Number of full sized hand baggage pieces. Possible values are currently only 0 or 1.
		/// Attention: This parameter is not checked if no hand baggage fee is included; 
		/// it also does not book multiple baggage, but give the client the possibility to not book any hand-baggage if it is not for free.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int FullSizeHandBaggage;

		/// <summary>
		/// If this parameter is set to 1 priority boarding is added for this passenger and leg.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PriorityBoarding;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}
	/// <summary>
	/// This class explains any person. 
	/// It can be a contact person or the payer
	/// </summary>
	[Serializable]
	[DataContract]
	public class Person
	{
		public Person()
		{
		}

		/// <summary>
		/// First name of the person.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Last name of the person.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// First address field of this person (normally the street and number).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Address1;

		/// <summary>
		/// Optional second address field of this person.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Address2;

		/// <summary>
		/// Optional third address field of this person.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Address3;
		[DataMember]
		[XmlAttribute]

		/// <summary>
		/// Optional region code of the person (e.g.: US state)
		/// </summary>
		public string Region;

		/// <summary>
		/// ZIP code of the City.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ZIP;

		/// <summary>
		/// City where the person lives.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string City;

		/// <summary>
		/// Two letter code of country where the person lives.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Country;

		/// <summary>
		/// List of possible phone numbers. At least one number is mandatory.
		/// </summary>
		[DataMember]
		public Phone[] Phones;

		/// <summary>
		/// E-Mail address of the person.
		/// ATTENTION: Please do not use this parameter as a generic value, as this could result in a violation of privacy protection laws.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EMail;

		/// <summary>
		/// Optional ID-Card number (only necessary for some specific carrier).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string IDCardNumber;

		/// <summary>
		/// Optional, password of the person.
		/// ATTENTION: Please do not use this parameter as a generic value, as this could result in a violation of privacy protection laws.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Password;

		/// <summary>
		/// Optional type of the ID-Card number.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string IDCardType;

		/// <summary>
		/// Optional user ID of the person.
		/// ATTENTION: Please do not use this parameter as a generic value, as this could result in a violation of privacy protection laws.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string UserID;

		/// <summary>
		/// Title of the person.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Title;

		/// <summary>
		/// Optional gender of the person. Possible values are “M” for male or “F” for female.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Gender;

		/// <summary>
		/// Optional name of the company.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CompanyName;

		/// <summary>
		/// Optional tax number of the company.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CompanyTaxNumber;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

		/// <summary>
		/// Search Phone of required type in Phones array
		/// </summary>
		/// <param name="phonetype">required PhoneType</param>
		/// <param name="givebackdefault">if it is true and required type of Phone not found, return with mobilenumber. If no mobilenumber than the first number from Phones array</param>
		/// <returns>return with the required type of phone</returns>
		public Phone GetPhone(int phonetype, bool givebackdefault = false)
		{
			Phone retPhone = null;
			if (Phones == null || Phones.Length == 0)
				return retPhone;

			foreach ( Phone phone in Phones )
				if (phone != null && phone.PhoneType == phonetype && !string.IsNullOrWhiteSpace(phone.GetFullPhoneNumber()))
					return phone;

			if (givebackdefault)
			{
				if (phonetype != (int)Phone.phone_type.Phone_Mobile)
					return GetPhone(4, givebackdefault);
				else
					foreach(Phone p in Phones)
						if (p != null && !string.IsNullOrWhiteSpace(p.GetFullPhoneNumber()))
							return p;
			}

			return retPhone;
		}


		public string GetPhoneNumber(int phonetype, bool givebackdefault = false)
		{
			Phone ret = GetPhone(phonetype, givebackdefault);

			return ret == null ? "" : ret.GetFullPhoneNumber();
		}

		/// <summary>
		/// Search Phone of required type in Phones array
		/// </summary>
		/// <param name="phonetype">required PhoneType</param>
		/// <param name="givebackdefault">if it is true and required type of Phone not found, return with mobilenumber. If no mobilenumber than the first number from Phones array</param>
		/// <returns>return with the required type of phone</returns>
		public Phone GetPhone(Phone.phone_type phonetype, bool givebackdefault = false)
		{
			return GetPhone((int)phonetype, givebackdefault);
		}


		public string GetPhoneNumber(Phone.phone_type phonetype, bool givebackdefault = false)
		{
			Phone ret = GetPhone((int)phonetype, givebackdefault);

			return ret == null ? "" : ret.GetFullPhoneNumber();
		}

	}

	/// <summary>
	/// APIS information of the passenger
	/// </summary>
	[Serializable]
	[DataContract]
	public class APIS
	{
		public APIS()
		{
		}

		/// <summary>
		/// First name of the passenger as written in the passport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Last name of the passenger as written in the passport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// Middle name of the passenger as written in the passport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string MiddleName;

		/// <summary>
		/// Gender of the passenger. Possible values are “M” for male or “F” for female and “MI” or “FI” for infants.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Gender;

		/// <summary>
		/// Date of birth of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DateOfBirth;

		/// <summary>
		/// Optional: Place of birth of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PlaceOfBirth;

		/// <summary>
		/// Optional: Nationality of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Nationality;

		/// <summary>
		/// Optional: If true the passenger has his own passport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public bool PassportHolder;

		/// <summary>
		/// Optional: Type of the address.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string AddressType;

		/// <summary>
		/// Optional: Two letter code of country where the passenger lives.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Country;

		/// <summary>
		/// Optional: City where the passenger lives.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string City;

		/// <summary>
		/// Optional: ZIP code of the city.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ZIP;

		/// <summary>
		/// Optional: State where the passenger lives.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string State;

		/// <summary>
		/// Optional: Details of the address where the passenger lives.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Details;

		/// <summary>
		/// Optional: Type of the passport of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassportType;

		/// <summary>
		/// Optional: Number of the passport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassportNumber;

		/// <summary>
		/// Optional: Expiry date of the passport in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassportExpiryDate;

		/// <summary>
		/// Optional: Code of the issuing country of the passport.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassportCountry;

		/// <summary>
		/// Optional: Issue date of the passport in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassportIssueDate;

		/// <summary>
		/// Optional: Type of visa information of the passenger. This parameter has to be set to “R” for the so called Redressnumber.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string VisaType;

		/// <summary>
		/// Optional: Number of the visa or redressnumber.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string VisaNumber;

		/// <summary>
		/// Optional: Place where the visa was issued.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string VisaPlaceOfIssue;

		/// <summary>
		/// Optional: date when the visa was issued in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string VisaDateOfIssue;

		/// <summary>
		/// Optional: Code of the country where the visa belongs to.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string VisaAppliedCountry;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Description of a seat reservation
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatReservation
	{
		public SeatReservation()
		{
		}

		public SeatReservation(int segmentindex, int seatrow, string seatcolumn, string extensions = "", string reserved = "")
		{
			SegmentIndex = segmentindex;
			SeatRow = seatrow;
			SeatColumn = seatcolumn;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Identifies the index of the segment (starting with 1), where this seat reservation should be done.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SegmentIndex;

		/// <summary>
		/// Index of the seat row as returned by GetSeatMaps.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SeatRow;

		/// <summary>
		/// Alphanumeric index of the column/seat number as returned by GetSeatMaps.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string SeatColumn;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Description of a phonenumber
	/// </summary>
	[Serializable]
	[DataContract]
	public class Phone
	{
		public Phone()
		{
		}

		public enum phone_type {
			Phone_Special,
			Phone_Home,
			Phone_Work,
			Phone_Agent,
			Phone_Mobile,
			Phone_Fax
		}

		public Phone(int phonetype, string phonenumber)
		{
			PhoneType = phonetype;
			AreaCode = "";
			CountryCode = "";
			PhoneNumber = phonenumber;
		}

		public Phone(phone_type phonetype, string phonenumber):this((int)phonetype, phonenumber)
		{
		}

		public Phone(int phonetype, string countrycode, string areacode, string phonenumber)
		{
			PhoneType = phonetype;
			AreaCode = areacode;
			CountryCode = countrycode;
			PhoneNumber = phonenumber;
		}


		public Phone(phone_type phonetype, string countrycode, string areacode, string phonenumber):this((int)phonetype, countrycode, areacode, phonenumber)
		{
		}

		/// <summary>
		/// Type of the phone numbers. Possible values are:
		/// 0 = Special/Unknown
		/// 1 = Home
		/// 2 = Work
		/// 3 = Agent
		/// 4 = Mobile
		/// 5 = Fax
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PhoneType;

		/// <summary>
		/// Optional area code of the phone number
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string AreaCode;

		/// <summary>
		/// Optional country code of the phone number
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CountryCode;

		/// <summary>
		/// Phone number either with or without area and country code
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PhoneNumber;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

		/// <summary>
		/// return with the complete phonenumber (CountyCode+AreaCode+PhoneNumber)
		/// </summary>
		/// <returns></returns>
		public string GetFullPhoneNumber()
		{
			return (string.IsNullOrWhiteSpace(CountryCode) ? "" : CountryCode) + (string.IsNullOrWhiteSpace(AreaCode) ? "" : AreaCode) + PhoneNumber;
		}
	}


	/// <summary>
	/// This is a complete request class to get a summary link
	/// </summary>
	[Serializable, Obsolete]
	[DataContract]
	public class SummaryRequest
	{
		public SummaryRequest()
		{
		}

		/// <summary>
		/// Unique FareIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// Unique FlightIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightIdentifierOut;

		/// <summary>
		/// Optional, only for roundtrip requests. Unique FlightIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightIdentifierIn;

		/// <summary>
		/// Integer value, containing the number of adults for who the fares should be available.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int NumberOfAdults;

		/// <summary>
		/// Integer value, containing the number of children for who the fares should be available.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int NumberOfChildren;

		/// <summary>
		/// Integer value, containing the number of infants for who the fares should be available.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int NumberOfInfants;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// This is a complete request class to make a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class BookingRequest
	{
		public BookingRequest()
		{
		}

		/// <summary>
		/// Unique FareIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// Unique FlightIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string FlightIdentifierOut;

		/// <summary>
		/// Optional, only for roundtrip requests. Unique FlightIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string FlightIdentifierIn;

		/// <summary>
		/// List of unique FlightIdentifier as returned by a previous GetAvailableFares request.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "FlightIdentifier")]
		public string[] FlightIdentifiers;

		/// <summary>
		/// Array of passengers for who the flight should be booked. Each element of the array contains a single Passenger object.
		/// </summary>
		[DataMember]
		public Passenger[] Passengers;

		/// <summary>
		/// Person who should be called if any trouble occur and to who the ticket should be send (at least two phone numbers have to be set for this address).
		/// </summary>
		[DataMember]
		public Person ContactAddress;

		/// <summary>
		/// If this flag is set to 1 (default=0) a SMS notification will be sent to the contact mobile number.
		/// ATTENTION: This only works if a mobile number is specified.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SendSMSNotficationToContact;

		/// <summary>
		/// Optional person to who the invoice should be send. If this parameter is set to NULL the ContactAddress will be used instead to receive the invoice.
		/// </summary>
		[DataMember]
		public Person InvoiceAddress;

		/// <summary>
		/// Two-letter code of the language, the booking should be made.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LanguageCode;

		/// <summary>
		/// Structure defining all payment information.
		/// </summary>
		[DataMember]
		public BookingPayment Payment;

		/// <summary>
		/// Identifier of the payment method, as returned by a previous GetPaymentMethods request.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string PaymentIdentifier;

		/// <summary>
		/// First name of the bank account or credit card holder.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankAccountHolderFirstName;

		/// <summary>
		/// Last name of the bank account or credit card holder.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankAccountHolderLastName;

		/// <summary>
		/// Bank account or credit card number.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankAccountNumber;

		/// <summary>
		/// Credit card expiration date in the format MMYY or YYYYMM.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCExpiryDate;

		/// <summary>
		/// Switch issue number or CVC to evaluate a credit card.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCSwitchIssueNumberOrCVC;

		/// <summary>
		/// Optional: User name for credit cards which are either verified by Visa or use the Mastercard’s secure code.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCUserName;

		/// <summary>
		/// Optional: Password for credit cards which are either verified by Visa or use the Mastercard’s secure code.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCPassword;

		/// <summary>
		/// Code number of the bank
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string BankCodeNumber;

		/// <summary>
		/// Two letter code of the country where the bank is located or the credit card issued.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankCountryCode;

		/// <summary>
		/// Name of the bank.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string BankName;

		/// <summary>
		/// Three-letter code of the currency in which the fares should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Currency;

		/// <summary>
		/// Optional Agent sign in and password, to perform the booking on a special account.
		/// </summary>
		[DataMember]
		public Agent AgentID;

		/// <summary>
		/// Optional code to send to the carrier page.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TransactionCode;

		/// <summary>
		/// If this parameter is set to 1 (default=0, which means real booking) 
		/// the booking will be performed as usual except that the confirmation step is not done and instead the WFE is returning a fake confirmation key (“TESTKEY”). 
		/// All other values like prices are checked versus the system of the carrier and also the prices are from the response.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int TestBookingMode;

		/// <summary>
		/// If this optional parameter is higher than 0 than all bookings will be accepted, which are more expensive as the requested flight. 
		/// The maximum price increase is defined by this tolerance.
		/// If both parameter PercentageTolerance and MaximumTolerance is set to a value higher than 0, BOTH values have to be valid that the booking will be accepted.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PercentageTolerance;

		/// <summary>
		/// Here it is possible to define a fix maximum value for the tolerance in the same currency as the Currency parameter. 
		/// If both parameter PercentageTolerance and MaximumTolerance is set to a value higher than 0, BOTH values have to be valid that the booking will be accepted.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public float MaximumTolerance;

		/// <summary>
		/// Optional parameter to specify the expected total price, including all possible surcharges, of the booking. 
		/// This parameter will then be modified by the tolerance values.
		/// If this parameter is set, the price in the FareIdentifier is ignored.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public float ExpectedTotalPrice;

		/// <summary>
		/// Name or ID of the User requesting the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string UserName;

		/// <summary>
		/// Optional collection of Email addresses where a possible warning has to be sent to.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "AlarmEMailAddress")]
		public string[] AlarmEMailAddresses;

		// Optional timeout in seconds, when the calling application times out.  //new: IP 3.0.2.18
		/// <summary>
		/// Optional timeout in seconds, when the calling application times out. 
		/// If the booking ends after this timeout the WFE is sending an Email to the AlarmEMailAddresses. (Default = 0 = No Alarm)
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int AlarmTimeout;

		/// <summary>
		///Optional parameter, if set to 1 or 2 (default=0) the booking won’t be finished, but set to an “on-hold” status at the carrier. It is returned as a SupportedFunction in GetFares if a carrier support BookingOnHold. If it is set and the carrier does not support it, an error has to be returned. The following values are possible:
		/// 0 : Standard booking
		/// 1: Booking on hold, which require confirmation.Else it will be automatically canceled after the time limit.
		/// 2: Booking on Hold with automatic confirmation after time limit.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int BookingOnHold;

		/// <summary>
		/// List of global services, which should be booked and are not connected to a specific passenger. 
		/// </summary>
		[DataMember]
		public RequestService[] Services;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// This is a complete request class to make a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class ExternalBookingRequest
	{
		public ExternalBookingRequest()
		{
		}

		// Passenger to fly.
		[DataMember]
		public Passenger[] Passengers;

		// Contact person for the booking
		[DataMember]
		public Person ContactAddress;

		// Person for the invoice
		[DataMember]
		public Person InvoiceAddress;

		// Two letter code of the language
		[DataMember]
		[XmlAttribute]
		public string LanguageCode;

		/// <summary>
		/// Structure defining all payment information
		/// </summary>
		[DataMember]
		public BookingPayment Payment;

		// Payment ID
		[DataMember, Obsolete]
		[XmlAttribute]
		public string PaymentIdentifier;

		// Holder of the bank account or credit card
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankAccountHolderFirstName;

		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankAccountHolderLastName;

		// Credit card or bank account number
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankAccountNumber;

		// Expiry date of the credit card in the format MMYY or YYYYMM
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCExpiryDate;

		// Switch Issue Number or CVC to identify a credit card
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCSwitchIssueNumberOrCVC;

		// Bank code number
		[DataMember, Obsolete]
		[XmlAttribute]
		public string BankCodeNumber;

		// WFE 2.0
		// Optional: User name for credit cards which are either verified by Visa or use the Mastercard’s secure code.
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCUserName;

		// Optional: Password for credit cards which are either verified by Visa or use the Mastercard’s secure code.
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCPassword;


		// Requested currency for the fares 
		[DataMember]
		[XmlAttribute]
		public string Currency;

		// New 1.1.: Bank name
		[DataMember, Obsolete]
		[XmlAttribute]
		public string BankName;

		// New 1.1: Optional agent ID
		[DataMember]
		public Agent AgentID;

		// !!!!! A.K !!!!!
		[DataMember]
		[XmlAttribute]
		public string TransactionCode;
		// !!!!! A.K !!!!!

		// Two letter country code where the credit card was issued or the bank is located
		[DataMember, Obsolete]
		[XmlAttribute]
		public string CCOrBankCountryCode;

		// 0: default. Realbooking
		// 1: Testbooking. Perform booking as usual except last Confirmation step. It will return a Testfilekey
		[DataMember]
		[XmlAttribute]
		public int TestBookingMode;

		// If its higher than 0 than all booking will be accepted, which are more expensive as the requested flight. Maximum price is calculated by this tolerance.
		[DataMember]
		[XmlAttribute]
		public int PercentageTolerance;

		// It is possible to define a fix maximum value for the tolerance in the sam currency as the Currency parameter.
		[DataMember]
		[XmlAttribute]
		public float MaximumTolerance;

		// Currency code of Totalfare and Totaltax
		[DataMember]
		[XmlAttribute]
		public string CurrencyCode;

		// Total fare of all passengers
		[DataMember]
		[XmlAttribute]
		public float TotalFare;

		// Total tax of all passengers
		[DataMember]
		[XmlAttribute]
		public float TotalTax;

		// Collection of legs. First one is outbound flight, seconf one is inbound flight
		[DataMember]
		public Leg[] LegCollection;

		/// <summary>
		/// Name or ID of the User requesting the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string UserName;

		/// <summary>
		/// Optional parameter, if set to 1 (default=0) the booking won’t be finished, but set to an “on-hold” status at the carrier. 
		/// It is returned as a SupportedFunction in GetFares if a carrier support BookingOnHold. If it is set and the carrier does not support it, an error has to be returned. 
		/// ATTENTION: A booking on hold will automatically be canceled if the ConfirmBooking method will not be sent within a specific amount of time.</summary>
		[DataMember]
		[XmlAttribute]
		public int BookingOnHold;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain segments of one direction
	/// </summary>
	[Serializable]
	[DataContract]
	public class Leg
	{
		public Leg()
		{
		}

		/// <summary>
		/// Array of segments of a direction.
		/// </summary>
		[DataMember]
		public Segment[] Segments;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to explain a passenger for a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class PassengerResponse
	{
		public PassengerResponse()
		{
		}

		public PassengerResponse(string lastname, string firstname, string passtype, string dob, string fare, string tax, string currency, string equivfare, string equivtax, int apiserrorcode, string title = "", string gender = "", string[] documentnumbers = null, BonusProgram[] frequentflyercards = null)
		{
			LastName = lastname;
			FirstName = firstname;
			PassType = passtype;
			DOB = dob;
			Fare = fare;
			Tax = tax;
			Currency = currency;
			EquivFare = equivfare;
			EquivTax = equivtax;
			APISErrorCode = apiserrorcode;
			SeatReservations = null;
			TaxBreakDown = null;
			Title = title;
			Gender = gender;
			DocumentNumbers = documentnumbers;
			FrequentFlyerCards = frequentflyercards;
		}

		/// <summary>
		/// Last name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// First name of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Passenger type of this passenger. Possible values are currently only ADT, CHD or INF
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Fare for this passenger without taxes in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Fare;

		/// <summary>
		/// Total tax for this passenger in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Tax;

		/// <summary>
		/// Original currency of the fare. The equiv fare and tax is returned in this currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Currency;

		/// <summary>
		/// Fare for this passenger without taxes in the original currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivFare;

		/// <summary>
		/// Total tax for this passenger in the original currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivTax;

		/// <summary>
		/// This parameter contains either 0 or a negative error code if the storing of the APIS information failed. It can then be repeated by calling the SetAPISInformation method.
		/// ATTENTION:  If the carrier does not support APIS it returns -777 as a warning that the information is not stored.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int APISErrorCode;

		/// <summary>
		/// A collection of tax details, which is a breakdown of the existing passenger taxes.
		/// </summary>
		[DataMember]
		public TaxDetail[] TaxBreakDown;

		/// <summary>
		/// Optional array for the booked seats for each leg/segment.
		/// </summary>
		[DataMember]
		public SeatReservation[] SeatReservations;

		/// <summary>
		/// Optional date of birth of the passenger in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Optional gender of the passenger. Possible values are “M” for male or “F” for female.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Gender;

		/// <summary>
		/// Title of the passenger, however most carrier only support MR and MRS.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Title;

		/// <summary>
		/// Optional list of numbers of documents (Tickets) of the passenger.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "DocumentNumber")]
		public string[] DocumentNumbers;

		/// <summary>
		/// A list of potential bonus programs used for this passenger.
		/// </summary>
		[DataMember]
		public BonusProgram[] FrequentFlyerCards;

		/// <summary>
		/// List of optional services of this passenger including prices.
		/// </summary>
		[DataMember]
		public BookedService[] Services;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// This is the complete response class of a booking
	/// </summary>
	[Serializable]
	[DataContract]
	public class BookingResponse
	{
		public BookingResponse()
		{
		}

		/// <summary>
		/// Unique key (filekey) of the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ConfirmationKey;

		/// <summary>
		/// An optional string returning a possible error code which was generated after the booking was already finished and if it was not possible to cancel the booking. 
		/// A textual description can be found in the old AdditionalInformation field.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string WarningCode;

		/// <summary>
		/// Original confirmation web page as HTML or information fields for API plugins.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NotesAndInformation;

		/// <summary>
		/// Total price of all passenger including taxes and all surcharges in the requested currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TotalPrice;

		/// <summary>
		/// Total price of all passenger including taxes and all surcharges in the original currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivTotalPrice;

		/// <summary>
		/// Three-letter code of the original currency of the booking. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Currency;

		/// <summary>
		/// Surcharge for the payment method of the whole booking in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PaymentSurcharge;

		/// <summary>
		/// Surcharge for this payment method of the whole booking in the original currency. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivPaymentSurcharge;

		/// <summary>
		/// Booking surcharge of the whole booking in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BookingSurcharge;

		/// <summary>
		/// Booking surcharge of the whole booking in the original currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivBookingSurcharge;

		/// <summary>
		/// Array of prices and information of the passenger. Each element of the array contains a single PassengerResponse object.
		/// </summary>
		[DataMember]
		public PassengerResponse[] Passenger;

		/// <summary>
		/// Segment Information.
		/// </summary>
		[DataMember]
		public Segment[] Segments;

		/// <summary>
		/// Optional information, which are shown on the site.
		/// This also contains a textual description of a possible error after the booking was finished.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string AdditionInformation;

		/// <summary>
		/// Link for online check-in, if selected.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string OnlineCheckInLink;

		/// <summary>
		/// A collection of tax details, which is a breakdown of the existing total taxes.
		/// </summary>
		[DataMember]
		public TaxDetail[] TotalTaxBreakDown;

		/// <summary>
		/// Optional value, which is either 0, if the booking is finally made and not on hold or
		/// a number higher than 0 to show the number of minutes the booking will be held by the carrier, before it will be automatically cancelled.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int IsBookingOnHold;

		/// <summary>
		/// Surcharge of the booking on hold in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BookingOnHoldSurcharge;

		/// <summary>
		/// Surcharge of the booking on hold in the requested currency. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivBookingOnHoldSurcharge;

		/// <summary>
		/// If this value is set to 1 the BookingOnHoldSurcharge is NOT part of the total price, but will be deducted with the booking fare. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int WillBookingOnHoldSurchargeDeducted;

		/// <summary>
		/// Optional Agent sign in, to show if a special account was used for the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PaymentIdentifier;

		/// <summary>
		/// The last 4 numbers of the credit card or bank account used during booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PaymentNumber;

		/// <summary>
		/// Contact as defined in the request.
		/// </summary>
		[DataMember]
		public Person ContactAddress;

		/// <summary>
		/// Optional Agent sign in, to show if a special account was used for the booking.
		/// </summary>
		[DataMember]
		public Agent AgentID;

		/// <summary>
		/// List of booked services, which are not passenger related, but global for the whole booking.
		/// </summary>
		[DataMember]
		public BookedService[] GlobalServices;

		/// <summary>
		/// List of the total for all other surcharges including surcharges of passenger related services and global services.
		/// </summary>
		[DataMember]
		public ServiceSurcharge[] OtherSurcharges;

		/// <summary>
		/// List of error texts as returned by the carrier web page or the API.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "CarrierErrorText")]
		public string[] CarrierErrorTexts;

		/// <summary>
		/// FareIdentifier used for the booking or a modified one if the request was a test booking or GetFareQuote.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// This field shows the current status of the booking. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public BookingStatusEnum BookingStatus;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain information for CancelBooking. New in 2.5.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class CancelRequest
	{
		public CancelRequest()
		{
		}

		public enum CancelModeType { ALL, SEGMENTS, PASSENGER, SERVICE };

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// This parameter defines what should be canceled: ALL = Complete booking(default), SEGMENTS = A list of segments, PASSENGER = A list of passenger
		/// </summary>
		[DataMember]
		public CancelModeType CancelMode;

		/// <summary>
		/// Optional list of passenger, which have to be cancelled.
		/// </summary>
		[DataMember]
		public CancelPassenger[] Passengers;

		/// <summary>
		/// Optional list of segments, which have to be cancelled.
		/// </summary>
		[DataMember]
		public CancelSegment[] Segments;

		/// <summary>
		/// Optional list of services, which have to be cancelled.
		/// </summary>
		[DataMember]
		public CancelService[] Services;

		/// <summary>
		/// If this parameter is set to true the booking won’t be canceled, but only a price will be calculated and returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public bool QuerySurchargeOnly;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain information for Passenger cancelling.
	/// </summary>
	[Serializable]
	[DataContract]
	public class CancelPassenger
	{
		public CancelPassenger()
		{
		}

		/// <summary>
		/// Last name of the passenger to cancel.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// First name of the passenger to cancel.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Optional date of birth of the passenger in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain information for Passenger cancelling. New in 2.5.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class CancelSegment
	{
		public CancelSegment()
		{
		}

		/// <summary>
		/// Two-letter code of the carrier flying this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// Three-letter code of the origin airport of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureCode;

		/// <summary>
		/// Three-letter code of the destination airport of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalCode;

		/// <summary>
		/// Departure date in the format YYYYMMDD of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureDate;

		/// <summary>
		/// Departure time in the format HHMM of this segment. This value is optional for the second or later segments of a fare.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureTime;

		/// <summary>
		/// Arrival date in the format YYYYMMDD of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalDate;

		/// <summary>
		/// Arrival time in the format HHMM of this segment. This value is optional for all but the last segment of a fare.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ArrivalTime;

		/// <summary>
		/// Flight number of this segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightNumber;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class to contain information for Service cancelling.
	/// </summary>
	[Serializable]
	[DataContract]
	public class CancelService
	{
		public CancelService()
		{
		}

		/// <summary>
		/// Unique ID of the service
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceID;

		/// <summary>
		/// Unique code of the service if available.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceCode;

		/// <summary>
		/// Optional free text description of the service.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServiceText;

		/// <summary>
		/// Identifies a list of indices of the passenger (starting with 1), for who this service is booked. 
		/// If the array is <null> the service is not related to a passenger. 
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "PassengerIndex")]
		public int[] PassengerIndices;

		/// <summary>
		/// Identifies a list of indices of the segments (starting with 1), where this service should be booked. 
		/// If the array is <null> the service is not related to segments. 
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "SegmentIndex")]
		public int[] SegmentIndices;


		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class to contain PNR information
	/// </summary>
	[Serializable]
	[DataContract]
	public class PNR
	{
		public PNR()
		{
		}

		/// <summary>
		/// Unique key (filekey) of the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ConfirmationKey;

		/// <summary>
		/// Carrier PNR web page as HTML.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NotesAndInformation;

		/// <summary>
		/// Date the booking was made in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BookingDate;

		/// <summary>
		/// Three-letter code of the requested currency.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Currency;

		/// <summary>
		/// Array of passengers for who the flight is booked. Each element of the array contains a single Passenger object.
		/// </summary>
		[DataMember]
		public PassengerResponse[] Passengers;

		/// <summary>
		/// Outbound flight of this booking.
		/// </summary>
		[DataMember, Obsolete]
		public Flight FlightOut;

		/// <summary>
		/// Optional inbound flight of this booking.
		/// </summary>
		[DataMember, Obsolete]
		public Flight FlightIn;

		/// <summary>
		/// Flights of the booking
		/// </summary>
		[DataMember]
		public Flight[] Flights;

		/// <summary>
		/// Person who will be called if any trouble occur and to who received the ticket.
		/// </summary>
		[DataMember]
		public Person ContactAddress;

		/// <summary>
		/// List of booked services, which are not passenger related, but global for the whole booking.
		/// </summary>
		[DataMember]
		public BookedService[] GlobalServices;

		/// <summary>
		/// Total price for all passengers including all surcharges. 
		/// If no exchange rate for the two currencies exist, the following error will be filled in the field: “Invalid: Unknown exchange rate: <Currency> to <Currency>”.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TotalPrice;

		/// <summary>
		/// Total price for all passengers including all surcharges in the original currency. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string EquivTotalPrice;

		/// <summary>
		/// This field shows the current status of the booking. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public BookingStatusEnum BookingStatus;

		/// <summary>
		/// Optional value, which is either 0, if the booking is finally made and not on hold or 
		/// a number higher than 0 to show the number of minutes the booking will be held by the carrier, 
		/// before it will be automatically cancelled or confirmed.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int IsBookingOnHold;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain PNR information
	/// </summary>
	[Serializable]
	[DataContract]
	public class BookingIdentifier
	{
		public BookingIdentifier()
		{
		}

		/// <summary>
		/// Two-letter code of the carrier of the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CarrierCode;

		/// <summary>
		/// The departure date of the booking in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureDate;

		/// <summary>
		/// Unique key (filekey) of the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ConfirmationKey;

		/// <summary>
		/// Optional Agent sign in and password, to get the booking on a special account.
		/// </summary>
		[DataMember]
		public Agent AgentID;

		/// <summary>
		/// Three-letter code of the currency any fares and surcharges should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CurrencyCode;

		/// <summary>
		/// Person who is responsible for the booking.
		/// </summary>
		[DataMember]
		public Person ContactPerson;

		/// <summary>
		/// Optional Firstname of the first passenger in the booking if required to identify the reservation.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstNameOfPassenger;

		/// <summary>
		/// Optional Lastname of the first passenger in the booking if required to identify the reservation.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastNameOfPassenger;

		/// <summary>
		/// The departure time of the first segment of the booking in the format HHMM.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureTime;

		/// <summary>
		/// 3-Letter code of the departure airport of the first segment.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DepartureAirport;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

		/// <summary>
		/// Optional Two-Letter language code of the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LanguageCode;

		/// <summary>
		/// Optional date of birth of the first passenger in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOBOfPassenger;
	}

	/// <summary>
	/// Class to contain boarding details
	/// </summary>
	[Serializable]
	[DataContract]
	public class BoardingDetails
	{
		/// <summary>
		/// List of different baggage details for each passenger.
		/// </summary>
		[DataMember]
		public BaggageDetails[] BaggagePieces;

		/// <summary>
		/// Container for all possible options of check-in fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge CheckInFee;

		/// <summary>
		/// Identifier for this type of check-in. Possible values are:
		/// 1 = Online Checkin, 2 = Airport Checkin
		/// </summary>
		[DataMember]
		public int CheckInType;

		/// <summary>
		/// New parameter to describe chargeable hand-baggage. 
		/// This does not include possible smaller baggage like a jacket or handbag. 
		/// If this parameter is empty or null there is no charge for the baggage, but the hand baggage is still allowed.
		/// </summary>
		[DataMember]
		public Surcharge HandBaggageFee;

		/// <summary>
		/// Identifies the index of the segments, where these boarding details are valid. 
		/// Possible values are(currently) :
		/// 0 = All legs(used for global values, which have to be identical for all legs)
		/// 1 = Outbound(Leg 1 only)
		/// 2 = Inbound(Leg 2 only)
		/// Other values could be possible for multi-city requests in the future.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int LegIndex;

		/// <summary>
		/// If this parameter is 1, all passenger booked have to use the same checkin type.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SameCheckinForAllPassenger;

		/// <summary>
		/// If this parameter is set to 1 it is possible to retrieve a SMS notification for this fare.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int AllowSMSNotification;

		/// <summary>
		/// Container for all possible options of SMS Notification fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge SMSNotificationFee;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain checkin details.
	/// </summary>
	[Serializable]
	[DataContract]
	public class BaggageDetails
	{
		public BaggageDetails()
		{
		}

		public BaggageDetails(int numberofpieces, int allowpriorityboarding, Surcharge priorityboardingfee, Surcharge baggagefee, int maxweightperpiece, int maxtotalweight, int paysurchargesatairport = 0, string extensions = "", string reserved = "")
		{
			NumberOfPieces = numberofpieces;
			AllowPriorityBoarding = allowpriorityboarding;
			PriorityBoardingFee = priorityboardingfee;
			BaggageFee = baggagefee;
			MaxWeightPerPiece = maxweightperpiece;
			MaxTotalWeight = maxtotalweight;
			PaySurchargesAtAirport = paysurchargesatairport;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Number of allowed baggage pieces. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int NumberOfPieces;

		/// <summary>
		/// If this parameter is set to 1 priority boarding is allowed for this amount of baggage and check-in option.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int AllowPriorityBoarding;

		/// <summary>
		/// Container for all possible options of priority boarding fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge PriorityBoardingFee;

		/// <summary>
		/// Container for all possible options of baggage fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge BaggageFee;

		/// <summary>
		/// Defines the maximum weight for all baggage pieces together in kilogram.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int MaxWeightPerPiece;

		/// <summary>
		/// Defines the maximum weight for each piece in kilogram.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int MaxTotalWeight;

		/// <summary>
		/// If this parameter is set to 1 the baggage surcharge has to be paid at the airport and
		/// won’t be charged directly from the payment method specified during booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PaySurchargesAtAirport;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// input class for SetAPISInformation request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class APISRequest
	{
		public APISRequest()
		{
		}

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// List of APIS details for the passengers. The plugin tries to find the corresponding passengers by comparing the names of the passengers with the names set in the APIS details.
		/// </summary>
		[DataMember]
		public APIS[] APISDetails;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// output class for SetAPISInformation request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class APISResponse
	{
		public APISResponse()
		{
		}

		/// <summary>
		/// Firstname of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Lastname of the passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// This parameter contains either 0 or a negative error code if the storing of the APIS information failed.
		/// ATTENTION:  If the carrier does not support APIS it returns -777 as a warning that this function is not supported by the carrier.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int ErrorCode;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// input class for ReBookFlight request. New in 2.5.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class ReBookRequest
	{
		public enum RebookingModeEnum { QUERY, CONFIRM }

		public ReBookRequest()
		{
		}

		/// <summary>
		/// What shall be done, either a rebooking can be queried (QUERY) to get the surcharge, without confirming, or the rebooking can be confirmed (CONFIRM). Possible values are::
		/// -	QUERY
		/// -	CONFIRM
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public RebookingModeEnum RebookingMode;

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// Three-letter code of the currency the surcharges and fares should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CurrencyCode;

		/// <summary>
		/// Specify which leg has to be modified. 
		/// ATTENTION: It is not possible to rebook all legs of a booking, as this would be a complete cancellation.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int LegToModify;

		/// <summary>
		/// Query only: Departure date of the flight to be rebooked in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NewDepartureDate;

		/// <summary>
		/// Query only: Optional parameter for the first possible time, when the flight should start in the format HHMM.
		/// Note: This parameter will be ignored for most plugins/carrier, because the pages are not supporting requested travel times.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string NewDepartureTime;

		/// <summary>
		/// Confirm only: Request parameter to finally rebook a leg.
		/// </summary>
		[DataMember]
		public ReBookConfirmRequest ConfirmRequest;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// input class for ReBookFlight request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ReBookConfirmRequest
	{

		public ReBookConfirmRequest()
		{
		}

		/// <summary>
		/// Unique FareIdentifier as returned by a previous ReBookRequest request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FareIdentifier;

		/// <summary>
		/// Unique FlightIdentifier as returned by a previous ReBookRequest request.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightIdentifier;

		/// <summary>
		/// If this flag is set to 1 (default=0) a SMS notification will be sent to the contact mobile number.
		/// ATTENTION: This only works if a mobile number is specified.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SendSMSNotficationToContact;

		/// <summary>
		/// Optional person to who the invoice should be send. If this parameter is set to NULL the ContactAddress will be used instead to receive the invoice.
		/// </summary>
		[DataMember]
		public Person InvoiceAddress;

		/// <summary>
		/// Optional class to specify a payment. If this parameter is not set the payment had to be done during the initial booking request. 
		/// </summary>
		[DataMember]
		public BookingPayment Payment;

		/// <summary>
		/// Optional code to send to the carrier page.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TransactionCode;

		/// <summary>
		/// If this optional parameter is higher than 0 than all bookings will be accepted, which are more expensive as the requested flight. 
		/// The maximum price increase is defined by this tolerance.
		/// If both parameter PercentageTolerance and MaximumTolerance is set to a value higher than 0, BOTH values have to be valid that the booking will be accepted.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PercentageTolerance;

		/// <summary>
		/// Here it is possible to define a fix maximum value for the tolerance in the same currency as the Currency parameter. 
		/// If both parameter PercentageTolerance and MaximumTolerance is set to a value higher than 0, BOTH values have to be valid that the booking will be accepted.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public float MaximumTolerance;

		/// <summary>
		/// Name or ID of the User requesting the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string UserName;

		/// <summary>
		/// Optional collection of Email addresses where a possible warning has to be sent to.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "AlarmEMailAddress")]
		public string[] AlarmEMailAddresses;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// output class for ReBookFlight request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ReBookResponse
	{
		public ReBookResponse()
		{
		}

		/// <summary>
		/// What was requested. Possible values are::
		/// -	QUERY
		/// -	CONFIRM
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public ReBookRequest.RebookingModeEnum RebookingMode;

		/// <summary>
		/// Surcharge for the rebooking without the price of the new itinerary.
		/// </summary>
		[DataMember]
		public Surcharge RebookingSurcharge;

		/// <summary>
		/// Query only: All possible fares as it would have been returned by GetAvailableFares. However either the FlightIn or the FlightsOut collection is filled, never both.
		/// </summary>
		[DataMember]
		public ResponseFare[] QueryResponse;

		/// <summary>
		/// Confirm only: Full booking response as returned by a normal BookFlight request. 
		/// The main difference is that the prices only contain the new prices, which have to be paid and the RebookingSurcharge has to be added to the TotalFare.
		/// </summary>
		[DataMember]
		public BookingResponse ConfirmResponse;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// input class for GetSeatMap request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatMapRequest
	{
		public SeatMapRequest()
		{
		}

		/// <summary>
		/// Optional list of passenger types, which should be requested. 
		/// If this parameter is not set, the plugin should return the seat map for all passengers in the booking or only for one ADT if no booking exists.
		/// </summary>
		[DataMember]
		public SeatMapPassenger[] Passengers;

		/// <summary>
		/// Two-letter code of the language the details should be returned.
		/// </summary>
		[DataMember, Obsolete]
		[XmlAttribute]
		public string LanguageCode;

		/// <summary>
		/// Request parameter if the seatmap should be requested after a GetAvailableFares request
		/// </summary>
		[DataMember]
		public DetailRequest FareID;

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}
	

	/// <summary>
	/// input class for Passengers in SeatMapRequest. New in 4.0.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatMapPassenger
	{
		public SeatMapPassenger()
		{
		}

		public SeatMapPassenger(string passtype, string dob, BonusProgram frequentflyercard = null, string extensions = "", string reserved = "")
		{
			PassType = passtype;
			DOB = dob;
			FrequentFlyerCard = frequentflyercard;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Type of this passenger. Possible values are currently only ADT, CHD or INF.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Optional BonusProgram required for these seat conditions.
		/// </summary>
		[DataMember]
		public BonusProgram FrequentFlyerCard;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// input class for surcharge information.  New in 4.0.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatMapSurcharge
	{
		public SeatMapSurcharge()
		{
		}

		public SeatMapSurcharge(SeatMapSurcharge s)
		{
			Passenger = new SeatMapPassenger(s.Passenger.PassType, s.Passenger.DOB, s.Passenger.FrequentFlyerCard, s.Passenger.Extensions, s.Reserved);
			SeatReservationFee = new Surcharge(s.SeatReservationFee);
			Extensions = s.Extensions;
		}

		public SeatMapSurcharge(SeatMapPassenger passenger, Surcharge fee, string extensions = "", string reserved = "")
		{
			Passenger = passenger;
			SeatReservationFee = fee;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Passenger for this specific surcharge.
		/// </summary>
		[DataMember]
		public SeatMapPassenger Passenger;

		/// <summary>
		/// Container for all possible options of seat fees and surcharges for this row.
		/// </summary>
		[DataMember]
		public Surcharge SeatReservationFee;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// output class for GetSeatMap request. New in 3.0.0.0
	/// Each SeatMap has to be unique in the combination of FlightIdentifier and SegmentIndex.
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatMap
	{
		public SeatMap()
		{
		}

		//Copy constructor
		public SeatMap(SeatMap s)
		{
			FlightIdentifier = s.FlightIdentifier;
			SegmentIndex = s.SegmentIndex;
			if (s.SeatMapRows != null)
			{
				SeatMapRows = new SeatMapRow[s.SeatMapRows.Length];
				for (int i = 0; i < s.SeatMapRows.Length; i++)
					SeatMapRows[i] = new SeatMapRow(s.SeatMapRows[i]);
			}

			if (s.SeatSurcharges != null)
			{
				SeatSurcharges = new SeatMapPrice[s.SeatSurcharges.Length];
				for (int i = 0; i < s.SeatSurcharges.Length; i++)
					SeatSurcharges[i] = new SeatMapPrice(s.SeatSurcharges[i]);
			}

			Extensions = s.Extensions;
		}

		/// <summary>
		/// FlightIdentifier from the request to identify to which flight the seatmap belongs.
		/// ATTENTION: This parameter is not used if the SeatMap is requested on a booking rather than on a routing.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightIdentifier;

		/// <summary>
		/// This parameter defines the 1 based index of the segment, always starting with the first leg and continuing for further legs.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SegmentIndex;

		/// <summary>
		/// Collection of all rows of a plane.
		/// </summary>
		[DataMember]
		public SeatMapRow[] SeatMapRows;

		/// <summary>
		/// Collection of possible surcharges
		/// </summary>
		[DataMember]
		public SeatMapPrice[] SeatSurcharges;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

		/// <summary>
		/// Get the SeatDetail, array style
		/// </summary>
		/// <param name="RowNumber">The Row number of the seat</param>
		/// <param name="SeatColumn">The Column index for the seat</param>
		/// <returns>The actual seat, null if not found</returns>
		public SeatDetail this[int RowNumber, string SeatColumn]
		{
			get
			{
				try
				{
					foreach (SeatMapRow seatrow in this.SeatMapRows)
					{
						if (seatrow == null)
							continue;
						if (seatrow.SeatRow == RowNumber)
						{
							if (seatrow.Seats == null)
								break;
							foreach (SeatDetail seatdata in seatrow.Seats)
							{
								if (seatdata == null)
									continue;
								if (seatdata.SeatColumn == SeatColumn)
									return seatdata;
							}
							break;
						}
					}
				}
				catch { }
				return null;
			}
			set
			{
				foreach (SeatMapRow seatrow in this.SeatMapRows)
				{
					if (seatrow == null)
						continue;
					if (seatrow.SeatRow == RowNumber)
					{
						if (seatrow.Seats == null)
							break;
						foreach (SeatDetail seatdata in seatrow.Seats)
						{
							if (seatdata == null)
								continue;
							if (seatdata.SeatColumn == SeatColumn)
							{
								SeatDetail setData = seatdata;
								setData = (SeatDetail)value;
								break;
							}
						}
						break;
					}
				}
			}
		}

		/// <summary>
		/// Gets the Surcharge for the given seat.
		/// </summary>
		/// <param name="RowNumber">The Row number of the seat</param>
		/// <param name="SeatColumn">The Column index for the seat</param>
		/// <returns>The Surcharge for the seat, null if it is not found</returns>
		public Surcharge GetActSeatSurcharge(int RowNumber, string SeatColumn, string PassType = "ADT", string DOB = "")
		{
			SeatDetail seat = this[RowNumber, SeatColumn];
			if (seat == null)
				return null;
			foreach (SeatMapPrice smp in this.SeatSurcharges)
			{
				if (smp.PriceIndex == seat.PriceIndex)
				{
					if (smp.SeatReservationPaxFee == null || smp.SeatReservationPaxFee.Length == 0)
						return null;
					foreach(SeatMapSurcharge sch in smp.SeatReservationPaxFee)
					{
						if (sch.Passenger.PassType == PassType && (string.IsNullOrWhiteSpace(DOB) || string.IsNullOrWhiteSpace(sch.Passenger.DOB) || sch.Passenger.DOB == DOB))
							return sch.SeatReservationFee;
					}
					return null;
				}
			}
			return null;
		}


		/// <summary>
		/// Gets the Surcharge for the given seat.
		/// </summary>
		/// <param name="RowNumber">The Row number of the seat</param>
		/// <param name="SeatColumn">The Column index for the seat</param>
		/// <param name="Pax">Required passenger</param>
		/// <returns>The Surcharge for the seat, null if it is not found</returns>
		public Surcharge GetActSeatSurcharge(int RowNumber, string SeatColumn, Passenger Pax)
		{
			SeatDetail seat = this[RowNumber, SeatColumn];
			if (seat == null)
				return null;
			foreach (SeatMapPrice smp in this.SeatSurcharges)
			{
				if (smp.PriceIndex == seat.PriceIndex)
				{
					if (smp.SeatReservationPaxFee == null || smp.SeatReservationPaxFee.Length == 0)
						return null;
					foreach (SeatMapSurcharge sch in smp.SeatReservationPaxFee)
					{
						if (sch.Passenger.PassType == Pax.PassType && (string.IsNullOrWhiteSpace(Pax.DOB) || string.IsNullOrWhiteSpace(sch.Passenger.DOB) || sch.Passenger.DOB == Pax.DOB))
							return sch.SeatReservationFee;
					}
					return null;
				}
			}
			return null;
		}

	}


	/// <summary>
	/// One SeatMap Surcharge with index. New in 3.0.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatMapPrice
	{
		public SeatMapPrice()
		{
		}

		public SeatMapPrice(SeatMapPrice s)
		{
			PriceIndex = s.PriceIndex;
			if (s.SeatReservationPaxFee != null)
			{
				SeatReservationPaxFee = new SeatMapSurcharge[s.SeatReservationPaxFee.Length];
				for (int i = 0; i < s.SeatReservationPaxFee.Length; i++)
					SeatReservationPaxFee[i] = new SeatMapSurcharge(s.SeatReservationPaxFee[i]);
			}

			Extensions = s.Extensions;
			Reserved = s.Reserved;
		}

		public SeatMapPrice(SeatMapSurcharge[] seatreservationfees, int index)
		{
			PriceIndex = index;
			SeatReservationPaxFee = seatreservationfees;
		}

		/// <summary>
		/// One based index of different prices.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PriceIndex;

		/*
		/// <summary>
		/// One of the seat reservation fees
		/// Obsolete: Use SeatReservationPaxFees instead..
		/// </summary>
		public Surcharge SeatReservationFee;
		*/

		/// <summary>
		/// List of all possible options of seat fees and surcharges for this row for all passenger types..
		/// </summary>
		[DataMember]
		public SeatMapSurcharge[] SeatReservationPaxFee;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

		/// <summary>
		/// search for surcharge of required passengertype
		/// </summary>
		/// <param name="PassType">required passengertype</param>
		/// <returns>return with the surcharge of required passengertype</returns>
		public Surcharge GetSeatReservationFeeOfPax(string passtype, string dob = "")
		{
			Surcharge retFee = null;

			foreach (SeatMapSurcharge fee in SeatReservationPaxFee)
				if (fee.Passenger.PassType == passtype && (dob == "" || fee.Passenger.DOB == dob))
				{
					retFee = fee.SeatReservationFee;
					break;
				}

			return retFee;
		}
	}


	/// <summary>
	/// Description of a row in SeatMap. New in 3.0.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatMapRow
	{
		public SeatMapRow()
		{
		}

		public SeatMapRow(int seatrow, string characteristic, SeatDetail[] seats, string extensions = "", string reserved = "")
		{
			SeatRow = seatrow;
			Characteristic = characteristic;
			Seats = seats;
			Extensions = extensions;
			Reserved = reserved;
		}

		//Copy constructor
		public SeatMapRow(SeatMapRow s)
		{
			SeatRow = s.SeatRow;
			Characteristic = s.Characteristic;
			if (s.Seats != null)
			{
				Seats = new SeatDetail[s.Seats.Length];
				for (int i = 0; i < s.Seats.Length; i++)
					Seats[i] = new SeatDetail(s.Seats[i]);
			}
			Extensions = s.Extensions;
			Reserved = s.Reserved;
		}

		/// <summary>
		/// Number of the current row. 
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int SeatRow;

		/// <summary>
		/// Text to describe the current Row.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Characteristic;

		/// <summary>
		/// Collection of possible seats within the row.
		/// </summary>
		[DataMember]
		public SeatDetail[] Seats;


		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;

		/// <summary>
		/// Returns the seat by SeatColumindex
		/// </summary>
		/// <param name="SeatColumn">The Column index for the seat</param>
		/// <returns>The actual seat, null if not found</returns>
		public SeatDetail this[string SeatColumn]
		{
			get
			{
				try
				{

					if (this.Seats == null)
						return null;
					foreach (SeatDetail seatdata in this.Seats)
					{
						if (seatdata == null)
							continue;
						if (seatdata.SeatColumn == SeatColumn)
							return seatdata;
					}
				}
				catch { }
				return null;
			}
			set
			{
				if (this.Seats == null)
					return;
				foreach (SeatDetail seatdata in this.Seats)
				{
					if (seatdata == null)
						continue;
					if (seatdata.SeatColumn == SeatColumn)
					{
						SeatDetail setData = seatdata;
						setData = (SeatDetail)value;
						break;
					}
				}
			}
		}

	}

	/// <summary>
	/// Description of a Seat in SeatMapRow. New in 3.0.0.0
	/// </summary>
	[Serializable]
	[DataContract]
	public class SeatDetail
	{
		public SeatDetail()
		{
		}

		public SeatDetail(string seatcolumn, string characteristic, int restrictedseat, int availability, int priceindex, string extensions = "", string reserved = "")
		{
			SeatColumn = seatcolumn;
			Characteristic = characteristic;
			RestrictedSeat = restrictedseat;
			Availability = availability;
			PriceIndex = priceindex;
			Extensions = extensions;
			Reserved = reserved;
		}

		//Copy constructor
		public SeatDetail(SeatDetail s)
		{
			SeatColumn = s.SeatColumn;
			Characteristic = s.Characteristic;
			RestrictedSeat = s.RestrictedSeat;
			Availability = s.Availability;
			PriceIndex = s.PriceIndex;
			Extensions = s.Extensions;
			Reserved = s.Reserved;
		}

		/// <summary>
		/// Name or number of the column.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string SeatColumn;

		/// <summary>
		/// Text to describe the current seat.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Characteristic;

		/// <summary>
		/// If this seat is restricted for specific passenger types. Possible values are:
		/// 0 = No restriction
		/// 1 = Restricted seats can only be occupied by adults over the age of 16 without an infant and who have no disabilities
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int RestrictedSeat;

		/// <summary>
		/// If this parameter is 0 the seat is not available, else the seat can be booked.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int Availability;

		/// <summary>
		/// Link to a PriceIndex of the SeatMapPrice structure.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PriceIndex;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class to contain payment data
	/// </summary>
	[Serializable]
	[DataContract]
	public class BookingPayment
	{
		public BookingPayment()
		{
		}

		/// <summary>
		/// Identifier of the payment method, as returned by a previous GetPaymentMethods request
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PaymentIdentifier;

		/// <summary>
		/// First name of the bank account or credit card holder.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCOrBankAccountHolderFirstName;

		/// <summary>
		/// Last name of the bank account or credit card holder
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCOrBankAccountHolderLastName;

		/// <summary>
		/// Bank account or credit card number
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCOrBankAccountNumber;

		/// <summary>
		/// Credit card expiration date in the format MMYY or YYYYMM.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCExpiryDate;

		/// <summary>
		/// Switch issue number or CVC to evaluate a credit card.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCSwitchIssueNumberOrCVC;

		/// <summary>
		/// Optional: User name for credit cards which are either verified by Visa or use the Mastercard’s secure code
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCUserName;

		/// <summary>
		/// Optional: Password for credit cards which are either verified by Visa or use the Mastercard’s secure code
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCPassword;

		/// <summary>
		/// Code number of the bank
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BankCodeNumber;

		/// <summary>
		/// Name of the bank
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string BankName;

		/// <summary>
		/// Two letter code of the country where the bank is located or the credit card issued.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CCOrBankCountryCode;

		/// <summary>
		/// Optional 3D Secure payment data.
		/// </summary>
		[DataMember]
		public ThreeDSecure TDS;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain 3DSecure info
	/// </summary>
	[Serializable]
	[DataContract]
	public class ThreeDSecure
	{
		public ThreeDSecure()
		{
		}

		/// <summary>
		/// Version of the 3DS process. This could be an exact version number like 1.0.1 or simply 2 for 3DS 2.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Version;

		/// <summary>
		/// Optional: Version of the Algorithm used, will be identical to Version in most cases.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string AlgorithmVersion;

		/// <summary>
		/// CardHolder Authentication Verification Value (e.g.: QURZRU4gM0RTMiBURVNUIENBVlY).
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string CAVV;

		/// <summary>
		/// Status of the enrollment or query. Examples could be Y,N,U, A , C or R. Some values have to be translated like Y = CardEnrolled, N = CardNotEnrolled or U = Unknown.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Status;

		/// <summary>
		/// The Electronic Commerce Indicator is a value returned by Directory Servers (namely Visa, MasterCard, JCB and American Express) indicating the outcome of authentication attempted. (e.g.: 00,01,02,05,07)
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ECI;

		/// <summary>
		/// TransactionID of the directory server.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DSID;

		/// <summary>
		/// Name of the secure payment program.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ProgramName;

		/// <summary>
		/// Defines if the card belongs to the seller 1 or to the customer 0.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int IsSellerCard;

		/// <summary>
		/// Name of the merchant.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string MerchantName;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain payment data
	/// </summary>
	[Serializable]
	[DataContract]
	public class ConfirmBookingRequest
	{
		public ConfirmBookingRequest()
		{
		}

		/// <summary>
		/// Unique information to identify the booking.
		/// </summary>
		[DataMember]
		public BookingIdentifier ConfirmationID;

		/// <summary>
		/// Optional class to specify a payment. 
		/// If this parameter is not set the payment had to be done during the initial booking request.
		/// </summary>
		[DataMember]
		public BookingPayment Payment;

		/// <summary>
		/// Optional code to send to the carrier page
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string TransactionCode;

		/// <summary>
		/// If this optional parameter is higher than 0 than all bookings will be accepted, which are more expensive as the requested flight. 
		/// The maximum price increase is defined by this tolerance.
		/// If both parameter PercentageTolerance and MaximumTolerance is set to a value higher than 0, BOTH values have to be valid that the booking will be accepted.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int PercentageTolerance;

		/// <summary>
		/// Here it is possible to define a fix maximum value for the tolerance in the same currency as the Currency parameter. 
		/// If both parameter PercentageTolerance and MaximumTolerance is set to a value higher than 0, BOTH values have to be valid that the booking will be accepted.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public float MaximumTolerance;

		/// <summary>
		/// Total fare of all passengers.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public float TotalFare;

		/// <summary>
		/// Total tax of all passengers
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public float TotalTax;

		/// <summary>
		/// Name or ID of the User requesting the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string UserName;

		/// <summary>
		/// Optional collection of Email addresses where a possible warning has to be sent to.
		/// </summary>
		[DataMember]
		[XmlElementAttribute(ElementName = "AlarmEMailAddress")]
		public string[] AlarmEMailAddresses;

		/// <summary>
		/// Optional timeout in seconds, when the calling application times out. 
		/// If the booking ends after this timeout the WFE is sending an Email to the AlarmEMailAddresses. (Default = 0 = No Alarm)
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int AlarmTimeout;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// Class to contain version details
	/// </summary>
	[Serializable]
	[DataContract]
	public class VersionResponse
	{
		public VersionResponse()
		{
		}

		/// <summary>
		/// Fileversion of the WebFareServer.exe.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string ServerVersion;

		/// <summary>
		/// Fileversion of the WebFareGeneral.dll.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string WebFareGeneralVersion;

		/// <summary>
		/// Fileversion of the WebFarePluginSDK.dll.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string WebFarePluginSDKVersion;

		/// <summary>
		/// Fileversion of the WebFareCurrency.dll.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string WebFareCurrencyVersion;

		/// <summary>
		/// A list of all webfare plugins with the corresponding version numbers.
		/// </summary>
		[DataMember]
		public PluginVersion[] Plugins;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}

	/// <summary>
	/// Class to contain plugin version details
	/// </summary>
	[Serializable]
	[DataContract]
	public class PluginVersion
	{
		public PluginVersion()
		{
		}

		/// <summary>
		/// Name of the current plugin.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PluginName;

		/// <summary>
		/// Fileversion of the plugin.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Version;

		/// <summary>
		/// If this parameter is 1 the plugin uses an API, if it is 0 it is a screen scraping plugin.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int API;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// input class for AdditionalService request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ServiceRequest
	{
		public ServiceRequest()
		{
		}

		public ServiceRequest(DetailRequest fareid, BookingIdentifier bookingid, ServiceRequestPassenger[] paxes, string extensions = "", string reserved = "")
		{
			FareID = fareid;
			BookingID = bookingid;
			Passengers = paxes;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Request parameter if the additional services should be requested after a GetAvailableFares request.
		/// </summary>
		[DataMember]
		public DetailRequest FareID;

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public ServiceRequestPassenger[] Passengers;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// input class for AdditionalService request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ServiceRequestPassenger
	{
		public ServiceRequestPassenger()
		{
		}

		public ServiceRequestPassenger(ServiceRequestPassenger p)
		{
			if (p == null)
				return;
			PassType = p.PassType;
			DOB = p.DOB;
			if (p.FrequentFlyerCard != null)
				FrequentFlyerCard = new BonusProgram(p.FrequentFlyerCard);
			Extensions = p.Extensions;
			Reserved = p.Reserved;
		}

		public ServiceRequestPassenger(string passtype, string dateofbirth, BonusProgram bonus = null, string extensions = "", string reserved = "")
		{
			PassType = passtype;
			DOB = dateofbirth;
			FrequentFlyerCard = bonus;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Type of this passenger.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Optional BonusProgram required for these services. 
		/// </summary>
		[DataMember]
		public BonusProgram FrequentFlyerCard;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// output class for AdditionalService response.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ServiceResponse : RequestService
	{
		public ServiceResponse()
		{
		}

		/// <summary>
		/// Indicator if this service is required to be booked during the initial booking process. 
		/// If the parameter is false, it is possible to add the service later after the booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public bool MustBeBooked;

		/// <summary>
		/// Two-letter code of the language the details should be returned.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FlightIdentifier;

		/// <summary>
		/// Optional list of passenger related prices for this service or null if the service is global or free.
		/// </summary>
		[DataMember]
		public ServicePaxPrice[] ServicePaxFees;

		/// <summary>
		/// Optional list of passenger related prices for this service or null if the service is global or free.
		/// </summary>
		[DataMember]
		public Surcharge ServiceFee;
	}


	/// <summary>
	/// class for passengertype services.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ServicePaxPrice
	{
		public ServicePaxPrice()
		{
		}

		public ServicePaxPrice(Surcharge fee, string passtype = "ADT", string dob = "", string firstname = "", string lastname = "", BonusProgram frequentflyer = null, string extensions = "", string reserved = "")
		{
			ServiceFee = fee;
			PassType = passtype;
			DOB = dob;
			FirstName = firstname;
			LastName = lastname;
			FrequentFlyer = frequentflyer;
			Extensions = extensions;
			Reserved = reserved;
		}

		/// <summary>
		/// Container for all possible options of fees and surcharges.
		/// </summary>
		[DataMember]
		public Surcharge ServiceFee;

		/// <summary>
		/// Type of this passenger. Possible values are currently only ADT, CHD or INF.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string PassType;

		/// <summary>
		/// Day of birth for a child or infant passenger (optional for adult) in the format YYYYMMDD.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string DOB;

		/// <summary>
		/// Optional parameter for the passenger last name if the request is used on a booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string LastName;

		/// <summary>
		/// Optional parameter for the passenger first name if the request is used on a booking.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string FirstName;

		/// <summary>
		/// Optional BonusProgram used for this price.
		/// </summary>
		[DataMember]
		public BonusProgram FrequentFlyer;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}


	/// <summary>
	/// input class for AdditionalService request.
	/// </summary>
	[Serializable]
	[DataContract]
	public class ModifyBookingRequest
	{
		public enum ModifyTypeEnum
		{
			APIS = 1,
			SEATRESERVATION = 2,
			SERVICE = 4,
			CONFIRMCHANGES = 8
		}

		public ModifyBookingRequest()
		{
		}

		/// <summary>
		/// Request parameter for a booking follow up command.
		/// </summary>
		[DataMember]
		public BookingIdentifier BookingID;

		/// <summary>
		/// Array of passengers for who new services should be added.
		/// ATTENTION: It is not possible to add/modify passeneger data, but this is only to find the passenger in the booking and add services, seats and baggage for it.
		/// </summary>
		[DataMember]
		public Passenger[] Passengers;

		/// <summary>
		/// Optional class to specify a payment. If this parameter is not set the payment had to be done during the initial booking request. 
		/// </summary>
		[DataMember]
		public BookingPayment Payment;

		/// <summary>
		/// List of global services, which should be booked and are not connected to a specific passenger.
		/// </summary>
		[DataMember]
		public RequestService[] Services;

		/// <summary>
		/// If this parameter is set to 1 (default = 0) all changes made by the carrier for this booking will be automatically confirmed.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public int ConfirmChanges;

		/// <summary>
		/// Enumeration describing the actions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public ModifyTypeEnum ModificationActions;

		/// <summary>
		/// Optional free text field for possible extensions.
		/// </summary>
		[DataMember]
		[XmlAttribute]
		public string Extensions;

		/// <summary>
		/// Reserved field for internal use.
		/// </summary>
		public string Reserved;
	}
}
