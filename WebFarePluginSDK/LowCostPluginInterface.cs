using System;
using WebFareGeneral;
using System.Collections;


namespace WebFarePluginSDK
{
	/// <summary>
	/// The interface IWebFarePlugins is the general interface, which has to be implemented
	/// by all plugins for the internal communication with the server.
	/// The data structures are defined in WebFareGeneral.dll.
	/// </summary>
	public interface IWebFarePlugins
	{

		// TransactionID for GetAvailableFares and GetRouting
		string TransactionID
		{
			get;
			set;
		}

		#region GetRouting
		/// <summary>
		/// Function to return all possible O&D's for an (or all) carrier.
		/// The function is threadable and has to be filled with the external parameter.
		/// The response is in the general Response property.
		/// </summary>
		void InternalGetRoutings();

		// Optional filter airport for the origins of GetRoutings
		string Origin
		{
			get;
			set;
		}


		// Optional filter airport for the destinations of GetRoutings
		string Destination
		{
			get;
			set;
		}

		// List of agents for GetRouting
		Agent[] Agents
		{
			get;
			set;
		}

		#endregion

		#region GetAvailableFares
		/// <summary>
		/// Request the flights and corresponding fares in a way possible for 
		/// multi threading. The request will be stored prior to the request
		/// and the response can be retrieved later.
		/// </summary>
		void InternalGetAvailableFares();

		// Request object for GetAvailableFares
		FaresRequest AvailFaresRequest
		{
			get;
			set;
		}
		#endregion

		/// <summary>
		/// Function to get all allowed payment methods including the surcharges of each.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for the payment methods</param>
		/// <param name="Responses">OUT: Array of allowed payment methods. Each element of the array contains a single PaymentMethod object.</param>
		/// <param name="Details">Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of allowed payment methods or a negative error code.</returns>
		int InternalGetPaymentMethods(string TransactionID, DetailRequest Request, out PaymentMethod[] Responses, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve boarding details for a flight
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for the boarding details.</param>
		/// <param name="Responses">OUT: Array of the BoardingDetails.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		int InternalGetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to get the free text rules of a fare in the requested language.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="FareIdentifier">Unique FareIdentifier as returned by a previous GetAvailableFares request.</param>
		/// <param name="FareRule">OUT: Free text rules as returned by the web page for this fare. If the outbound and inbound part of the rule differs, both are returned.</param>
		/// <param name="LanguageCode">Two-letter code of the language the rules should be returned (if available, else the rules will be in English).</param>
		/// <param name="AgentID">Optional Agent, for which the rules should be requested.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of different rules (1 or 2) or a negative error code.</returns>
		int InternalGetFareRules(string TransactionID, string FareIdentifier, out string FareRule, string LanguageCode, Agent AgentID, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to get the terms and conditions from the carrier as free text in the requested language.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="TermsResponse">OUT: Free text as returned by the web page of this carrier. If more than one terms and conditions page exist and is set up, all pages are merged together.</param>
		/// <param name="LanguageCode">Two-letter code of the language the terms and conditions should be returned (if available, else the rules will be in English).</param>
		/// <param name="TermsAndConditionsUrls">OUT: Array of strings containing links to the terms and conditions pages.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of different terms and condition links or a negative error code.</returns>
		int InternalGetTermsAndConditions(string TransactionID, out string TermsResponse, string LanguageCode, Agent AgentID, out string[] TermsAndConditionsURLs, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve the "summary" page, after one or two flights are selected
		/// </summary>
		/// <param name="TransactionID">ID of the request</param>
		/// <param name="Request">Complete request, containing all infos neccessary to get the summary page.</param>
		/// <param name="LinkToSummaryPage">OOU: Containing the response link</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		int InternalGetSummaryLinkPage(string TransactionID, SummaryRequest Request, out string LinkToSummaryPage, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to finally book an available flight.
		/// </summary>
		/// <remarks>
		/// Please note that a cancellation is normally not possible for web fares and the full fare has to be paid even after a test booking.
		/// We strongly advise not to use any generic or serial email accounts, user IDs or passwords in any booking request as this may lead to a violation 
		/// of data privacy protection laws for which Hitchhiker will not be held liable.We recommend to always apply the email address, 
		/// user ID and password of the actual person making the booking to the Delivery Details, Invoice Details and Contact Details.
		/// Some carriers allow log in to their website with an email address and booking ID/filekey which then allows a user to view all bookings made 
		/// on the carrier’s website with the specific email address.
		/// This is possible regardless of whether you booked over the carrier’s API or if the booking was made through screen-scraping on the system concerned.
		/// </remarks>
		/// <param name="TransactionID">ID of the request</param>
		/// <param name="FlightToBook">Class containing all neccessary info to book a flight</param>
		/// <param name="BookResponse">OUT: The response information of the booking</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>1 if successful or a negative error code</returns>
		int InternalBookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to finally book an available flight.
		/// </summary>
		/// <param name="TransactionID">ID of the request</param>
		/// <param name="FlightToBook">Class containing all neccessary info to book a flight</param>
		/// <param name="BookResponse">OUT: The response information of the booking</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>1 if successful or a negative error code</returns>
		int InternalBookExternalFlight(string TransactionID, ExternalBookingRequest FlightToBook, out BookingResponse BookResponse, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve an existing booking
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for a cancellation of segments, passenger or a whole booking.</param>	
		/// <param name="CancelFee">Possible surcharges for the cancellation.</param>	
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		int InternalCancelBooking(string TransactionID, CancelRequest Request, out Surcharge CancelFee, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve an existing booking
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for a booking follow up command.</param>
		/// <param name="ResponsePNR">OUT: Response parameter containing the PNR information.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		int InternalGetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to rebook an existing PNR. New in 2.5.0.0
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter to rebook.</param>
		/// <param name="Response">Response parameter to rebook.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of plugins or a negative error code.</returns>
		int InternalReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to get available seatmap. New in 3.0.0.0
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for the seat maps.</param>
		/// <param name="Responses">OUT: List of all Seat Maps or NULL if no seat maps for the carrier exist.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 if successful or a negative error code</returns>
		int InternalGetSeatMaps(string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to confirm a booking on hold.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction</param>
		/// <param name="FlightToBook">Parameters containing all necessary data to finalize a booking on hold.</param>
		/// <param name="Response">OUT: Response parameter containing the data, returned by a successful booking in a single BookingResponse object.</param>
		/// <param name="ResponseInfo">OUT: Mandatory standard response structure containing some useful information for the calling application.</param>
		/// <returns>1 if successful or a negative error code</returns>
		int InternalConfirmBooking(string TransactionID, ConfirmBookingRequest FlightToBook, out BookingResponse Response, ref ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve all fares available for a specific date range with low detail. Normally one method call should only result in one single request to the corresponding carrier API or web page.
		/// </summary>
		/// <remarks>
		/// GetCalendarFares only returns what the web page is returning with a single request. 
		/// So, if CheckAhead/back is bigger than the value supported by the webpage it returns only as many cells as the webpage supports.
		/// Also if the carrier does not support detailed passenger type prices, routings or taxes on the first page, it is also not returned by this request.
		/// Finally, it is always strictly recommended to call a GetAvailable fares before a flight is booked, to make sure the flight is really available for this price.
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction</param>
		/// <param name="Request">Parameters containing all necessary data of a request in a single FaresRequest object. However for GetCalendarFares either CheckAhead or Checkback (or both) is mandatory.</param>
		/// <param name="Responses">OUT: Response parameter, containing an array of possible fares for each requested day. Each element is a single</param>
		/// <param name="ResponseInfo">OUT: Mandatory standard response structure containing some useful information for the calling application.</param>
		/// <returns>Number of found fares or a negative error code.</returns>
		int InternalGetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] Responses);


		/// <summary>
		/// Function to retrieve all ancillary services for a specific routing or for a booking. Including all surcharges.
		/// </summary>
		/// <remarks>
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data to check and request the services.</param>
		/// <param name="Responses">OUT: Response parameter containing a list of the  requested data.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 or a negative error code.</returns>
		int InternalGetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, ref ResponseInfoDetails Details);


		/// <summary>
		/// Function to retrieve the fare with all surcharges available for a specific flight, fare and passenger. Including baggage, ancillary services and seats.
		/// </summary>
		/// <remarks>
		/// This new function should be more or less the same as the CreateBooking with Testbooking=1. 
		/// However the last steps are not required and other functionality should be skipped to be able to work without a credit card and other additional requirements.
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data of a request. ATTENTION: The parameter TestbookingMode and all Alarm related request parameters are not used in GetFareQuote.In addition all passenger and payment related parameters are optional and will be substituted with dummy values.</param>
		/// <param name="Response">OUT: The response as a booking object. ATTENTION: The filekey is always empty.Only surcharges, where the corresponding items are set in the request can be returned.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 or a negative error code.</returns>
		int InternalGetFareQuote(string TransactionID, BookingRequest Request, out BookingResponse Response, ref ResponseInfoDetails Details);


		/// <summary>
		/// Function to update an existing booking with APIS, Seats, Baggage or other Services.
		/// </summary>
		/// <remarks>
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data of a request.</param>
		/// <param name="Response">OUT: The response as a booking object.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 or a negative error code.</returns>
		int InternalModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse Response, ref ResponseInfoDetails Details);


		/// <summary>
		/// Function to update an existing booking with APIS, Seats, Baggage or other Services.
		/// </summary>
		/// <remarks>
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data of a request.</param>
		/// <param name="Response">OUT: The response as a booking object.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 or a negative error code.</returns>
		int InternalNameChange(string TransactionID, NameChangeRequest Request, out BookingResponse Response, ref ResponseInfoDetails Details);

		/// <summary>
		/// Helper function to initialize the cache
		/// </summary>
		/// <param name="nRoutingCacheTimeout">Routing cache timeout in minutes</param>
		/// <param name="nTermsCacheTimeout">Terms cache timeout in minutes</param>
		/// <param name="nPaymentCacheTimeout">Payment cache timeout in minutes</param>
		/// <param name="szCacheURI">URI of cache</param>
		/// <param name="szCacheIP">IP address of cache</param>
		/// <param name="nCachePort">Port on which the cache is listenting to requests</param>
		void InitCache(int nRoutingCacheTimeout, int nTermsCacheTimeout, int nPaymentCacheTimeout, int nBoardingCacheTimeout, string szCacheURI, string szCacheIP, int nCachePort);

		/// <summary>
		/// Function to set all the configuration parameter as read from the configuration file
		/// </summary>
		/// <param name="szCarrierCode">Two letter code of the carrier</param>
		/// <param name="szCarrierURL">Starting URL of the carrier</param>
		/// <param name="nHTTPTimeout">Timeout in seconds for HTTP requests</param>
		/// <param name="nFaresIncludeTaxes">Do the fares of the response include taxes by default</param>
		/// <param name="TermsAndConditionsURLs">List of terms and conditions pages of the carrier</param>
		/// <param name="nSecureBooking">Wether the booking should be done using a secure connection</param>
		/// <param name="nConfirmBooking">If and what kind of confirm page(s) exist before the booking can be performed</param>
		/// <param name="nMustRegister">If the client must register on the page</param>
		/// <param name="PluginSpecifics">Array of plugin specific strings</param>
		void SetConfiguration( string szCarrierCode, string szCarrierURL, int nHTTPTimeout, 
						int nFaresIncludeTaxes, string[] TermsAndConditionsURLs, string szLogFilePath, 
						int nSecureBooking, int nConfirmBooking, int nMustRegister, string[] PluginSpecifics,
						int nEvaluatedPayment, int nWriteTrace, int nStrictCurrencyCheck);
		
		#region Readonly properties

		// Hardcoded, return the type of the plugin (e.g. Navitaire).
		string TypeName 
		{
			get;
		}


		// This property contains either the result of
		// a thread compatible function or the error code
		int ErrorCode
		{
			get;
		}


		// An Arraylist containing all the response objects
		// for multithreaded requests (without parameter).
		ArrayList PluginResponses
		{
			get;
		}


		// TLC of the carrier
		string CarrierCode
		{
			get;
		}

		#endregion

		string GetVersion(out bool IsAPIPlugin);
	}
}
