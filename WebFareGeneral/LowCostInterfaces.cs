using System;
using System.Runtime.InteropServices;
using System.ServiceModel;

namespace WebFareGeneral
{
	/// <summary>
	/// This is the EXTERNAL interface to explain the communication with the low cost engine.
	/// </summary>
	[ServiceContract]
	public interface IWebFares
	{
		/// <summary>
		/// Retrieving the routing for a given carrier, departure or arrival. All parameters are optional and are used to filter the result.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Origin">String containing either nothing or the three-letter code of an airport. If an airport code is set, only routings coming from this airport are returned by the method.</param>
		/// <param name="Destination">String containing either nothing or the three-letter code of an airport. If an airport code is set, only routings going to this airport are returned by the method.</param>
		/// <param name="RoutingResponse">REF: Response parameter, containing an array of possible routings. Each element is a single Routing object.</param>
		/// <param name="CarrierCode">String containing either nothing or the two-letter code of an airline. If an airline code is set, only routings from this carrier are returned by the method.</param>
		/// <param name="Agents">Optional list of Agent sign ins and passwords, to request the routings in a special mode.</param>
		/// <param name="ReturnCarrierOnly">Optional flag to return only the carrier without the complete routing (default=0). This would result in one single routing object per carrier/agent.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of found routings or a negative error code</returns>
		[OperationContract]
		int GetRoutings(string TransactionID, string Origin, string Destination, out Routing[] RoutingResponse, string CarrierCode, Agent[] Agents, int ReturnCarrierOnly, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve the fares, flights and rules of a specific routing.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data of a request in a single FaresRequest object.</param>
		/// <param name="Responses">OUT: Response parameter, containing an array of possible fares. Each element is a single FaresResponse object.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of found fares or a negative error code.</returns>
		[OperationContract]
		int GetAvailableFares(string TransactionID, FaresRequest Request, out ResponseFare[] Responses, out ResponseInfoDetails Details);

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
		[OperationContract]
		int GetFareRules(string TransactionID, string FareIdentifier, out string FareRule, string LanguageCode, Agent AgentID, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to get the terms and conditions from the carrier as free text in the requested language.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="TermsAndConditions">OUT: Free text as returned by the web page of this carrier. If more than one terms and conditions page exist and is set up, all pages are merged together.</param>
		/// <param name="CarrierCode">Two-letter code of the carrier of the terms and conditions.</param>
		/// <param name="LanguageCode">Two-letter code of the language the terms and conditions should be returned (if available, else the rules will be in English).</param>
		/// <param name="TermsAndConditionsUrls">Array of strings containing links to the terms and conditions pages.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of different terms and condition links or a negative error code.</returns>
		[OperationContract]
		int GetTermsAndConditions(string TransactionID, out string TermsAndConditions, string CarrierCode, string LanguageCode, Agent AgentID, out string[] TermsAndConditionsUrls, out ResponseInfoDetails Details);


		/// <summary>
		/// Function to get all allowed payment methods including the surcharges of each.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Responses">OUT: Array of allowed payment methods. Each element of the array contains a single PaymentMethod object.</param>
		/// <param name="Request">Request parameter for the payment methods</param>
		/// <param name="Details">Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of allowed payment methods or a negative error code.</returns>
		[OperationContract]
		int GetPaymentMethods(string TransactionID, out PaymentMethod[] Responses, DetailRequest Request, out ResponseInfoDetails Details);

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
		/// <param name="Response">REF: The response information of the booking</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>1 if successful or a negative error code</returns>
		[OperationContract]
		int BookFlight(string TransactionID, BookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to finally book an available flight.
		/// </summary>
		/// <param name="TransactionID">ID of the request</param>
		/// <param name="FlightToBook">Class containing all neccessary info to book a flight</param>
		/// <param name="Response">OUT: The response information of the booking</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>1 if successful or a negative error code</returns>
		[OperationContract]
		int BookExternalFlight(string TransactionID, ExternalBookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve the "summary" page, after one or two flights are selected
		/// </summary>
		/// <param name="TransactionID">ID of the request</param>
		/// <param name="Request">Complete request, containing all infos neccessary to get the summary page.</param>
		/// <param name="LinkToSummaryPage">Out parameter, containing the response link</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		[OperationContract, Obsolete]
		int GetSummaryLinkPage(string TransactionID, SummaryRequest Request, out string LinkToSummaryPage, out ResponseInfoDetails Details);


		/// <summary>
		/// Function to retrieve an existing booking
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for a booking follow up command.</param>
		/// <param name="ResponsePNR">OUT: Response parameter containing the PNR information.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		[OperationContract]
		int GetPNR(string TransactionID, BookingIdentifier Request, out PNR ResponsePNR, out ResponseInfoDetails Details);


		/// <summary>
		/// Function to retrieve an existing booking
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for a cancellation of segments, passenger or a whole booking.</param>	
		/// <param name="Response">Possible surcharges for the cancellation.</param>	
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		[OperationContract]
		int CancelBooking(string TransactionID, CancelRequest Request, out Surcharge Response, out ResponseInfoDetails Details);


		/// <summary>
		/// Function to retireve borading details for a flight
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for the boarding details.</param>
		/// <param name="Responses">OUT: Array of the BoardingDetails.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 for success or a negative error code</returns>
		[OperationContract]
		int GetBoardingDetails(string TransactionID, DetailRequest Request, out BoardingDetails[] Responses, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to rebook an existing PNR. New in 2.5.0.0
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter to rebook.</param>
		/// <param name="Response">Response parameter to rebook.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of plugins or a negative error code.</returns>
		[OperationContract]
		int ReBookFlight(string TransactionID, ReBookRequest Request, out ReBookResponse Response, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to get available seatmap. New in 3.0.0.0
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Request parameter for the seat maps.</param>
		/// <param name="Responses">OUT: List of all Seat Maps or NULL if no seat maps for the carrier exist.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 if successful or a negative error code</returns>
		[OperationContract]
		int GetSeatMaps(string TransactionID, SeatMapRequest Request, out SeatMap[] Responses, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to confirm a booking on hold. This method only works after a successful booking was made and the booking is still available at the carrier site and not canceled.
		/// </summary>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="FlightToBook">Parameters containing all necessary data to finalize a booking on hold.</param>
		/// <param name="Response">OUT: Response parameter containing the data, returned by a successful booking in a single BookingResponse object.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 or a negative error code</returns>
		[OperationContract]
		int ConfirmBooking(string TransactionID, ConfirmBookingRequest FlightToBook, out BookingResponse Response, out ResponseInfoDetails Details);


		/// <summary>
		/// Function to retrieve all fares available for a specific date range with low detail. Normally one method call should only result in one single request to the corresponding carrier API or web page.
		/// </summary>
		/// <remarks>
		/// GetCalendarFares only returns what the web page is returning with a single request. 
		/// So, if CheckAhead/back is bigger than the value supported by the webpage it returns only as many cells as the webpage supports.
		/// Also if the carrier does not support detailed passenger type prices, routings or taxes on the first page, it is also not returned by this request.
		/// Finally, it is always strictly recommended to call a GetAvailable fares before a flight is booked, to make sure the flight is really available for this price.
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data to finalize a booking on hold.</param>
		/// <param name="Responses">OUT: Response parameter containing the data, returned by a successful booking in a single BookingResponse object.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>Number of found fares or a negative error code.</returns>
		[OperationContract]
		int GetCalendarFares(string TransactionID, FaresRequest Request, out CalendarResponse[] Responses, out ResponseInfoDetails Details);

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
		[OperationContract]
		int GetAdditionalServices(string TransactionID, ServiceRequest Request, out ServiceResponse[] Responses, out ResponseInfoDetails Details);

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
		[OperationContract]
		int GetFareQuote(string TransactionID, BookingRequest Request, out BookingResponse Response, out ResponseInfoDetails Details);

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
		[OperationContract]
		int ModifyBooking(string TransactionID, ModifyBookingRequest Request, out BookingResponse Response, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to change the name of an existing passenger.
		/// </summary>
		/// <remarks>
		/// </remarks>
		/// <param name="TransactionID">ID to find all messages of a complete transaction.</param>
		/// <param name="Request">Parameters containing all necessary data of a request.</param>
		/// <param name="Response">OUT: The response as a booking object.</param>
		/// <param name="Details">OUT: Mandatory standard response structure continaing some useful information for the calling application.</param>
		/// <returns>0 or a negative error code.</returns>
		[OperationContract]
		int NameChange(string TransactionID, NameChangeRequest Request, out BookingResponse Response, out ResponseInfoDetails Details);

		/// <summary>
		/// Function to retrieve the verion numbers of the server and all components
		/// </summary>
		/// <param name="TransactionID">ID of the request</param>
		/// <param name="Response">Response structure containing all the version numbers</param>
		/// <returns>Number of plugins or a negative error code</returns>
		[OperationContract]
		int GetVersions(string TransactionID, out VersionResponse Response);
	}
}
