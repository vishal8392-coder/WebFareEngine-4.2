//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.1.0.0    2018-03-22   AK          First release for WFE 4.1                                    
//==============================================================================================================

using System;
using System.Web.UI.WebControls;


namespace WebFareGeneral
{

  [Serializable]
  public class WebFareErrors
  {
    public const int ERR_SUCCESS = 0;
                                                                          // Error descriptions from: http://fapicode.intern
    #region List of standard errors (-1 to -999)
    // General error codes
    public const int ERR_NO_MATCHING_CARRIER_PLUGIN = -1;                 // WebFares: No matching plugin for carrier found.
    public const int ERR_AVAILFARESREQUEST_IS_MISSING = -2;               // WebFares: The request of the GetAvailableFares method is either missing or NULL.
    public const int ERR_UNABLE_TO_GET_RULE = -3;                         // WebFares: Unable to retrieve the rule of the fare.
    public const int ERR_UNABLE_TO_GET_ROUTING = -4;                      // WebFares: Unable to get the routing.
    public const int ERR_UNABLE_TO_GET_FARES = -5;                        // WebFares: Unable to get fare prices.
    public const int ERR_INVALID_FARE_ID = -6;                            // WebFares: The specified recordset is either missing or invalid.
    public const int ERR_UNABLE_TO_GET_TERMS = -7;                        // WebFares: Unable to retrieve the terms and conditions page.
    public const int ERR_TERMS_PAGE_UNDEFINED = -8;                       // WebFares: The link to the terms and conditions page is missing.
    public const int ERR_INVALID_AIRPORT_CODE = -9;                       // WebFares: The specified airport code is invalid (not a three-letter code).
    public const int ERR_UNABLE_TO_GET_PAYMENTS = -10;                    // WebFares: Unable to get the payment methods.
    public const int ERR_NO_BOOKING_DATA = -11;                           // Retrieving a PNR failed.
    public const int ERR_INVALID_PAXES = -12;                             // WebFares: The requested passengers are invalid.
    public const int ERR_INVALID_CONTACT_PERSON = -13;                    // WebFares: The contact person is invalid.
    public const int ERR_INVALID_PAYMENT = -14;                           // WebFares: The requested payment method is either missing or invalid.
    public const int ERR_INVALID_CURRENCY = -15;                          // WebFares: The currency is either missing or is not a three-letter code.
    public const int ERR_INVALID_DEPARTURE_DATE = -16;                    // WebFares: The departure date is either missing or invalid.
    public const int ERR_INVALID_RETURN_DATE = -17;                       // WebFares: The return date is invalid.
    public const int ERR_INVALID_LANGUAGE_CODE = -18;                     // WebFares: The language code is either missing or invalid.
    public const int ERR_INVALID_DEPARTURE_AIRPORT = -19;                 // WebFares: The departure airport is either missing or invalid.
    public const int ERR_INVALID_ARRIVAL_AIRPORT = -20;                   // WebFares: The arrival airport is invalid.
    public const int ERR_INVALID_ROUTING_TYPE_FLAG = -21;                 // WebFares: The routing type flag is invalid.
    public const int ERR_INVALID_CARRIER_CODE = -22;                      // WebFares: The carrier code is either missing or invalid.
    public const int ERR_NO_BOOKING_REQUEST = -23;                        // WebFares: The complete request of the BookFlight method is missing.
    public const int ERR_INVALID_FLIGHT_ID = -24;                         // WebFares: The specified availstring is either missing or invalid.
    public const int ERR_INVALID_CCEXPDATE_OR_BANKCODE = -25;             // WebFares: The credit card expiry date or the bank code is either missing or invalid.
    public const int ERR_INVALID_CC_OR_BANKACC_NUMBER = -26;              // WebFares: The credit card or bank account number is either missing or invalid.
    public const int ERR_MISSING_CC_OR_BANKACC_HOLDER = -27;              // WebFares: The credit card or bank account holder is either missing or invalid.
    public const int ERR_MISSING_CONTACT_PERSON = -28;                    // WebFares: The contact person is missing.
    public const int ERR_MISSING_PASSENGER = -29;                         // WebFares: No passengers are requested.
    public const int ERR_INVALID_CC_HOLDER = -30;                         // WebFares: The credit card holder name is invalid.
    public const int ERR_INVALID_ADDRESS = -31;                           // WebFares: The address is missing or invalid.
    public const int ERR_INVALID_CITY = -32;                              // WebFares: The city is missing or invalid.
    public const int ERR_INVALID_ZIP = -33;                               // WebFares: The zip code is missing or invalid.
    public const int ERR_INVALID_COUNTRY = -34;                           // WebFares: The country code is missing or invalid.
    public const int ERR_INVALID_EMAIL = -35;                             // WebFares: The E-mail is missing or invalid.
    public const int ERR_INVALID_FIRSTNAME = -36;                         // WebFares: The first name is missing or invalid.
    public const int ERR_INVALID_LASTNAME = -37;                          // WebFares: The last name is missing or invalid.
    public const int ERR_INVALID_PHONE = -38;                             // WebFares: The phone is missing or invalid.
    public const int ERR_INVALID_PAX_TYPE = -39;                          // WebFares: The passenger type is missing or invalid.
    public const int ERR_INVALID_DAY_OF_BIRTH = -40;                      // WebFares: The day of birth for a passenger is missing or invalid.
    public const int ERR_INVALID_TRAVELSWITH = -41;                       // WebFares: The “travels with” indicator of an infant is missing or invalid.
    public const int ERR_INVALID_PRICE_FOR_BOOKING = -42;                 // WebFares: The price for a fare has changed and therefore the booking is rejected.
    public const int ERR_FLIGHT_NOT_FOUND_FOR_BOOKING = -43;              // WebFares: A flight has changed or was not found. This may result in rejected bookings.
    public const int ERR_NO_FILEKEY_RECEIVED = -44;                       // WebFares: Unknown error during booking. The booking may or may not have been carried out successfully!
    public const int ERR_NO_SUMMARY_REQUEST = -45;                        // WebFares: The summary request is missing.
    public const int ERR_UNABLE_TO_GET_SUMMARY_PAGE = -46;                // WebFares: Unable to retrieve price details from carrier.
    public const int ERR_MISSING_PASSWORD = -47;                          // WebFares: Missing password.
    public const int ERR_INVALID_PASSWORD = -48;                          // WebFares: Invalid password.
    public const int ERR_UNABLE_TO_GET_CONTACT = -49;                     // WebFares: Unable to get the contact person page.
    public const int ERR_INVALID_AGENT = -50;                             // WebFares: Wrong Agent sign in.
    public const int ERR_INVALID_PAYMENT_SURCHARGE = -51;                 // WebFares: The variable payment surcharge exceeds the allowed value.
    public const int ERR_TOO_MANY_PASSENGER = -52;                        // WebFares: Too many passengers for a booking.
    public const int ERR_INVALID_CONFIG = -53;                            // WebFares: Invalid plugin config file.
    public const int ERR_UNKNOWN_AGENT = -54;                             // WebFares: Unknown Agent code.
    public const int ERR_UNABLE_TO_CONNECT_TO_SERVER = -55;               // WebFares: Unable to reach server.
    public const int ERR_UNABLE_TO_GET_BOOKING = -56;                     // WebFares: Unable to retrieve the booking.
    public const int ERR_CHILD_TOOOLD = -57;                              // WebFares: Child is too old for fare.
    public const int ERR_PAYMENT_REJECTED = -58;                          // WebFares: Payment for booking rejected.
    public const int ERR_UNKNOWN_CURRENCY = -59;                          // WebFares: Unknown currency.
    public const int ERR_UNABLE_TO_GET_BOARDING = -60;                    // WebFares: Unable to receive boarding details.
    public const int ERR_INVALID_BOARDING_DETAIL = -61;                   // WebFares: Invalid setting of boarding type and/or number of baggage.
    public const int ERR_INVALID_TRANSACTIONID = -62;                     // WebFares: The TransactionID is missing or invalid.
    public const int ERR_INVALID_APIS_INFORMATION = -63;                  // WebFares: Invalid APIS information.
    public const int ERR_MISSING_CONTACT_TITLE = -64;                     // WebFares: Contact title is missing.
    public const int ERR_CARRIER_BLOCKING = -65;                          // WebFares: Carrier seems to block the request
    public const int ERR_CARRIER_API_UNSPECIFIED_ERROR = -66;             // WebFares: Carrier API returns an error.
    public const int ERR_TOO_MANY_TIMEOUTS_DURING_BOOKING = -67;          // WebFares: Too many web timeouts during booking.
    public const int ERR_NO_3D_SECURE_PASSWORD = -68;                     // WebFares: Missing password for 3D secure payment.
    public const int ERR_INVALID_RECORDSET_FOR_PLUGIN = -69;              // WebFares: Invalid recordset for plugin.
    public const int ERR_MISSING_DECAPTCHER_ACCOUNT = -70;                // WebFares: Captcha detected and no decpatcher account.
    public const int ERR_DECAPTCHER_API_UNSPECIFIED_ERROR = -71;          // WebFares: Error returned from decpatcher API.
    public const int ERR_DUPLICATE_BOOKING = -72;                         // WebFares: Duplicate booking attempt.
    public const int ERR_CAPTCHASOLVER_SERVER_BUSY_OR_UNREACHABLE = -73;  // WebFares: Error reaching Captcha Solver server.
    public const int ERR_INVALID_CVC_NUMBER = -74;                        // WebFares: The CVC number is not formatted correctly
    public const int ERR_PLUGIN_TIMEOUT_REACHED = -75;                    // Plugin timeout reached during GetFares
    public const int ERR_UNABLE_TO_GET_SEATMAPS = -76;                    // Unable to get SeatMaps.
    public const int ERR_INVALID_SEAT_DETAIL = -77;                       // WebFares: Invalid seat details
    public const int ERR_INVALID_PASSENGER_DOCUMENT = -78;                // WebFares: Invalid passenger document.
    public const int ERR_DURATION_NOT_ALLOWED = -79;                      // WebFares: Duration not allowed
    public const int ERR_INVALID_FREQUENT_FLYER_DETAILS = -80;            // Invalid frequent flyer number
    public const int ERR_INVALID_DATE_TOO_FAR = -81;                      // Date too far in the future
    public const int ERR_UNABLE_TO_CANCEL_FLIGHT = -82;                   // Unable to cancel flight
    public const int ERR_INVALID_LEG_NUMBER = -83;                        // Invalid leg number
    public const int ERR_INVALID_TITLE = -84;                             // WebFares: The title and/or gender is missing or invalid.
    public const int ERR_TOO_MANY_CORPORATE_CODES = -85;                  // WebFares: More Corporate Codes in the request than allowed.
    public const int ERR_AGENTLOGIN_NOT_SUPPORTED = -86;                  // WebFares: Plug-in does not support Agent login.
    public const int ERR_MISSING_OR_INVALID_DISCOUNT_INFORMATION = -87;   // WebFares: Missing or invalid discount information.
    public const int ERR_INVALID_CORPORATE_CODE = -88;                    // WebFares: Invalid corporate code
    public const int ERR_MISSING_OR_INVALID_NATIONALITY = -89;            // WebFares: Missing or invalid nationailty
    public const int ERR_ONHOLD_BOOKING_NOT_FOUND = -90;                  // Booking on hold not found at destination.
    public const int ERR_UNABLE_TO_CREATE_ONHOLD_BOOKING = -91;           // Unable to create On Hold booking.
    public const int ERR_UNABLE_TO_CONFIRM_ONHOLD_BOOKING = -92;          // Unable to confirm On Hold booking.
    public const int ERR_UNABLE_TO_CANCEL_BOOKING = -93;                  // Unable to cancel On Hold booking.
    public const int ERR_INVALID_GST_DATA = -94;                          // WFE: GST details incorrect/incomplete.
    public const int ERR_UNABLE_TO_CONFIRM_ACCOUNT = -95;                 // Unable to confirm account for booking.
    public const int ERR_SELECT_SEAT_FOR_ALL_SEGMENTS = -96;              // Seat selection required for all passenger.
    public const int ERR_INVALID_SERVICE = -97;                           // Invalid service.
    public const int ERR_UNABLE_TO_GET_SERVICES = -98;                    // Unable to get services.
    public const int ERR_UNABLE_TO_ADD_SERVICES = -99;                    // WebFares: Unable to add services.
    public const int ERR_UNABLE_TO_LOGIN = -100;                          // WebFares: Unable to log in.

    // continued plugin error codes
    public const int ERR_POSTBOOKING_UNFINISHED_ACTIONS = -300;           // Unfinished postbooking action.
    public const int ERR_TOO_MANY_REQUESTED_LEG = -301;                   // WebFares: Too many requested legs for the carrier.
    public const int ERR_UNABLE_TO_CANCEL_SERVICE = -302;                 // Unable to cancel service.
    public const int ERR_UNABLE_TO_CANCEL_PASSENGER = -303;               // Unable to cancel passenger.
    public const int ERR_UNABLE_TO_ADD_APIS = -304;                       // Unable to add APIS.
    public const int ERR_UNABLE_TO_REBOOK_FLIGHTS = -305;                 // Unable to rebook flight.
    public const int ERR_INVALID_FILEKEY = -306;                          // Invalid recordlocator.
    public const int ERR_DUPLICATE_PASSENGER_NAME = -307;                 // Duplicate passenger names not allowed.
    public const int ERR_ITEM_DATA_TOO_LONG = -308;                       // WFE: Item data too long
    public const int ERR_INVALID_SEGMENT_INFORMATION = -309;              // Missing or invalid segment information
    public const int ERR_UNABLE_TO_CHANGE_PASSENGER_NAME = -310;          // Unable to change the name of the passenger
    public const int ERR_BOOKING_CLASS_NO_LONGER_AVAILABLE = -311;        // Webfares: Booking class no longer available
    public const int ERR_MEAL_SELECTION_MANDATORY = -312;                 // Meal selection is mandatory during booking.

    public const int ERR_CARRIER_API_INVALID_SEGMENT = -400;              // Carrier returns an invalid segment error.


    // booking warning codes
    public const int ERR_BOOKING_PAYMENT_PENDING = -101;                  // WebFares: Booking finished, but payment or ticketing is pending.
    public const int ERR_BOOKING_ROUTING_CHANGED = -102;                  // WebFares: Booking finished, but flight has changed.
    public const int ERR_BOOKING_PRICE_CHANGED = -103;                    // WebFares: Booking finished, but price has changed.
    public const int ERR_BOOKING_CLIENT_CONNECTION_CLOSED = -104;         // WebFares: Booking finished, but client closed the connection.
    public const int ERR_BOOKING_INVALID_SPANISH_RESIDENT_DOCUMENT = -105;// WebFares: Booking finished, but invalid Spanish residential discount documents.
    public const int ERR_BOOKING_INVALID_APIS_INFO = -106;                // WebFares: Booking finished, but invalid APIS information
    public const int ERR_BOOKING_SUCCESSFUL_NO_FILEKEY_RECEIVED = -107;   // Booking finished, but no filekey received.
    public const int ERR_BOOKING_INVALID_GST_DATA = -108;                 // Booking finished, but invalid GST data.
    public const int ERR_BOOKING_INVALID_FREQUENT_FLYER_DETAILS = -109;   // Booking finished, but invalid frequent flyer data.
    public const int ERR_BOOKING_NOT_ALL_LEGS_BOOKED = -110;              // Booking finished, but only one of two legs were booked.
    public const int ERR_BOOKING_TICKETING_FAILED = -111;                 // WebFares: Booking finished, but ticketing failed. Please check for payment.

    // General error codes
    public const int ERR_SERVICE_FAILED = -202;                           // WebFares: Either the service is not started or not properly installed.
    public const int ERR_INVALID_SERVER_CONFIG = -203;                    // WebFares: Invalid WebFareServer exe.config setting.
    public const int ERR_PLUGIN_VERSION_INCOMPATIBLE = -204;              // WebFares: Invalid server version.
    public const int ERR_CARRIER_TEMPORARY_TURNED_OFF = -205;             // WebFares: Carrier temporary turned off, because it had too many timeouts

    public const int ERR_WEBPAGE_UNREACHABLE = -500;                      // WebFares: Carrier website unreachable.
    public const int ERR_CARRIER_WEBSITE_TIMED_OUT = -501;                // WebFares: Carrier website timed out.
    public const int ERR_UNKOWN_ERROR_RETURNED_BY_CARRIER = -502;         // Unkown error returned by carrier.
    public const int ERR_CARRIER_OFFER_EXPIRED = -503;                    // The Offer of the carrier is expired.
    public const int ERR_BOOKING_UNAVAILABLE_BY_CARRIER_API = -504;       // Booking not accessible by API anymore (e.g. modified outside of the API)
    public const int ERR_BOOKING_TIMEOUT_BY_CARRIER_API = -505;           // Carrier API timeout on carrier side during booking. No filekey received, but booking may exist

    public const int ERR_FUNCTION_NOT_SUPPORTED_BY_CARRIER = -777;        // WebFares: Function not supported by carrier.
    public const int ERR_BOOKING_ONHOLD_NOT_SUPPORTED_BY_CARRIER = -778;  // Booking on Hold type not supported by carrier.

    public const int ERR_FUNCTION_NOT_SUPPORTED = -888;                   // WebFares: Function not supported.

    // Unhandled error codes

    public const int ERR_UNHANDLED_EXCEPTION = -999;                      // WebFares: Unknown fatal error.
    #endregion

    #region List of cache specific errors (-1001 to -2001 )
    // Cache error codes

    public const int CACHE_IS_EXPIRED = -1001;

    public const int CACHE_IS_UPDATING = -1002;
    #endregion
  }
}