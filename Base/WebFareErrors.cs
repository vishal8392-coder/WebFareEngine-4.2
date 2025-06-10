//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.1.0.0    2018-03-22   AK          First release for WFE 4.1                                    
//==============================================================================================================

using System;


namespace WebFareGeneral
{

    [Serializable]
    public class WebFareErrors
    {
        public const int ERR_SUCCESS = 0;
        
        #region List of standard errors (-1 to -999)
        // General error codes
        public const int ERR_NO_MATCHING_CARRIER_PLUGIN = -1;
        public const int ERR_AVAILFARESREQUEST_IS_MISSING = -2;
        public const int ERR_UNABLE_TO_GET_RULE = -3;
        public const int ERR_UNABLE_TO_GET_ROUTING = -4;
        public const int ERR_UNABLE_TO_GET_FARES = -5;
        public const int ERR_INVALID_FARE_ID = -6;
        public const int ERR_UNABLE_TO_GET_TERMS = -7;
        public const int ERR_TERMS_PAGE_UNDEFINED = -8;
        public const int ERR_INVALID_AIRPORT_CODE = -9;
        public const int ERR_UNABLE_TO_GET_PAYMENTS = -10;
        public const int ERR_NO_BOOKING_DATA = -11;
        public const int ERR_INVALID_PAXES = -12;
        public const int ERR_INVALID_CONTACT_PERSON = -13;
        public const int ERR_INVALID_PAYMENT = -14;
        public const int ERR_INVALID_CURRENCY = -15;
        public const int ERR_INVALID_DEPARTURE_DATE = -16;
        public const int ERR_INVALID_RETURN_DATE = -17;
        public const int ERR_INVALID_LANGUAGE_CODE = -18;
        public const int ERR_INVALID_DEPARTURE_AIRPORT = -19;
        public const int ERR_INVALID_ARRIVAL_AIRPORT = -20;
        public const int ERR_INVALID_ROUTING_TYPE_FLAG = -21;
        public const int ERR_INVALID_CARRIER_CODE = -22;
        public const int ERR_NO_BOOKING_REQUEST = -23;
        public const int ERR_INVALID_FLIGHT_ID = -24;
        public const int ERR_INVALID_CCEXPDATE_OR_BANKCODE = -25;
        public const int ERR_INVALID_CC_OR_BANKACC_NUMBER = -26;
        public const int ERR_MISSING_CC_OR_BANKACC_HOLDER = -27;
        public const int ERR_MISSING_CONTACT_PERSON = -28;
        public const int ERR_MISSING_PASSENGER = -29;
        public const int ERR_INVALID_CC_HOLDER = -30;
        public const int ERR_INVALID_ADDRESS = -31;
        public const int ERR_INVALID_CITY = -32;
        public const int ERR_INVALID_ZIP = -33;
        public const int ERR_INVALID_COUNTRY = -34;
        public const int ERR_INVALID_EMAIL = -35;
        public const int ERR_INVALID_FIRSTNAME = -36;
        public const int ERR_INVALID_LASTNAME = -37;
        public const int ERR_INVALID_PHONE = -38;
        public const int ERR_INVALID_PAX_TYPE = -39;
        public const int ERR_INVALID_DAY_OF_BIRTH = -40;
        public const int ERR_INVALID_TRAVELSWITH = -41;
        public const int ERR_INVALID_PRICE_FOR_BOOKING = -42;
        public const int ERR_FLIGHT_NOT_FOUND_FOR_BOOKING = -43;
        public const int ERR_NO_FILEKEY_RECEIVED = -44;
        public const int ERR_NO_SUMMARY_REQUEST = -45;
        public const int ERR_UNABLE_TO_GET_SUMMARY_PAGE = -46;
        public const int ERR_MISSING_PASSWORD = -47;
        public const int ERR_INVALID_PASSWORD = -48;
        public const int ERR_UNABLE_TO_GET_CONTACT = -49;
        public const int ERR_INVALID_AGENT = -50;
        public const int ERR_INVALID_PAYMENT_SURCHARGE = -51;
        public const int ERR_TOO_MANY_PASSENGER = -52;
        public const int ERR_INVALID_CONFIG = -53;
        public const int ERR_UNKNOWN_AGENT = -54;
        public const int ERR_UNABLE_TO_CONNECT_TO_SERVER = -55;
        public const int ERR_UNABLE_TO_GET_BOOKING = -56;
        public const int ERR_CHILD_TOOOLD = -57;
        public const int ERR_PAYMENT_REJECTED = -58;
        public const int ERR_UNKNOWN_CURRENCY = -59;
        public const int ERR_UNABLE_TO_GET_BOARDING = -60;
        public const int ERR_INVALID_BOARDING_DETAIL = -61;
        public const int ERR_INVALID_TRANSACTIONID = -62;
        public const int ERR_INVALID_APIS_INFORMATION = -63;
        public const int ERR_MISSING_CONTACT_TITLE = -64;
        public const int ERR_CARRIER_BLOCKING = -65;
        public const int ERR_CARRIER_API_UNSPECIFIED_ERROR = -66;
        public const int ERR_TOO_MANY_TIMEOUTS_DURING_BOOKING = -67;
        public const int ERR_NO_3D_SECURE_PASSWORD = -68;
        public const int ERR_INVALID_RECORDSET_FOR_PLUGIN = -69;
        public const int ERR_MISSING_DECAPTCHER_ACCOUNT = -70;
        public const int ERR_DECAPTCHER_API_UNSPECIFIED_ERROR = -71;
        public const int ERR_DUPLICATE_BOOKING = -72;
        public const int ERR_CAPTCHASOLVER_SERVER_BUSY_OR_UNREACHABLE = -73;
        public const int ERR_INVALID_CVC_NUMBER = -74;
        public const int ERR_PLUGIN_TIMEOUT_REACHED = -75;
        public const int ERR_UNABLE_TO_GET_SEATMAPS = -76;
        public const int ERR_NO_SEATS_AVAILABLE = -1003;
        public const int ERR_INVALID_SEAT_DETAIL = -77;
        public const int ERR_INVALID_PASSENGER_DOCUMENT = -78;
        public const int ERR_DURATION_NOT_ALLOWED = -79;
        public const int ERR_INVALID_FREQUENT_FLYER_DETAILS = -80;
        public const int ERR_INVALID_DATE_TOO_FAR = -81;
        public const int ERR_UNABLE_TO_CANCEL_FLIGHT = -82;
        public const int ERR_INVALID_LEG_NUMBER = -83;
        public const int ERR_INVALID_TITLE = -84;   //or invalid gender
        public const int ERR_TOO_MANY_CORPORATE_CODES = -85;
        public const int ERR_AGENTLOGIN_NOT_SUPPORTED = -86;
        public const int ERR_MISSING_OR_INVALID_DISCOUNT_INFORMATION = -87;
        public const int ERR_INVALID_CORPORATE_CODE = -88;
        public const int ERR_MISSING_OR_INVALID_NATIONALITY = -89;
        public const int ERR_ONHOLD_BOOKING_NOT_FOUND = -90;
        public const int ERR_UNABLE_TO_CREATE_ONHOLD_BOOKING = -91;
        public const int ERR_UNABLE_TO_CONFIRM_ONHOLD_BOOKING = -92;
        public const int ERR_UNABLE_TO_CANCEL_BOOKING = -93;
        public const int ERR_INVALID_GST_DATA = -94;
        public const int ERR_UNABLE_TO_CONFIRM_ACCOUNT = -95;
        public const int ERR_SELECT_SEAT_FOR_ALL_SEGMENTS = -96;
        public const int ERR_INVALID_SERVICE = -97;
        public const int ERR_UNABLE_TO_GET_SERVICES = -98;
        public const int ERR_UNABLE_TO_ADD_SERVICES = -99;
        public const int ERR_UNABLE_TO_LOGIN = -100;

        // continued plugin error codes
        public const int ERR_POSTBOOKING_UNFINISHED_ACTIONS = -300;
        public const int ERR_TOO_MANY_REQUESTED_LEG = -301;
        public const int ERR_UNABLE_TO_CANCEL_SERVICE = -302;
        public const int ERR_UNABLE_TO_CANCEL_PASSENGER = -303;
        public const int ERR_UNABLE_TO_ADD_APIS = -304;
        public const int ERR_UNABLE_TO_REBOOK_FLIGHTS = -305;
        public const int ERR_INVALID_FILEKEY = -306;
        public const int ERR_DUPLICATE_PASSENGER_NAME = -307;
        public const int ERR_ITEM_DATA_TOO_LONG = -308;
        public const int ERR_INVALID_SEGMENT_INFORMATION = -309;
        public const int ERR_UNABLE_TO_CHANGE_PASSENGER_NAME = -310;
        public const int ERR_BOOKING_CLASS_NO_LONGER_AVAILABLE = -311;

        public const int ERR_CARRIER_API_INVALID_SEGMENT = -400;


        // booking warning codes
        public const int ERR_BOOKING_PAYMENT_PENDING = -101;
        public const int ERR_BOOKING_ROUTING_CHANGED = -102;
        public const int ERR_BOOKING_PRICE_CHANGED = -103;
        public const int ERR_BOOKING_CLIENT_CONNECTION_CLOSED = -104;
        public const int ERR_BOOKING_INVALID_SPANISH_RESIDENT_DOCUMENT = -105;
        public const int ERR_BOOKING_INVALID_APIS_INFO = -106;
        public const int ERR_BOOKING_SUCCESSFUL_NO_FILEKEY_RECEIVED = -107;
        public const int ERR_BOOKING_INVALID_GST_DATA = -108;
        public const int ERR_BOOKING_INVALID_FREQUENT_FLYER_DETAILS = -109;
        public const int ERR_BOOKING_NOT_ALL_LEGS_BOOKED = -110;

        // General error codes
        public const int ERR_INVALID_SERVER_CONFIG = -203;
        public const int ERR_PLUGIN_VERSION_INCOMPATIBLE = -204;
        public const int ERR_CARRIER_TEMPORARY_TURNED_OFF = -205;

        public const int ERR_WEBPAGE_UNREACHABLE = -500;
        public const int ERR_CARRIER_WEBSITE_TIMED_OUT = -501;
        public const int ERR_UNKOWN_ERROR_RETURNED_BY_CARRIER = -502;
        public const int ERR_CARRIER_OFFER_EXPIRED = -503;

        public const int ERR_FUNCTION_NOT_SUPPORTED_BY_CARRIER = -777;
        public const int ERR_BOOKING_ONHOLD_NOT_SUPPORTED_BY_CARRIER = -778;

        public const int ERR_FUNCTION_NOT_SUPPORTED = -888;

        // Unhandled error codes

        public const int ERR_UNHANDLED_EXCEPTION = -999;
        #endregion

        #region List of cache specific errors (-1001 to -2001 )
        // Cache error codes

        public const int CACHE_IS_EXPIRED = -1001;

        public const int CACHE_IS_UPDATING = -1002;
        #endregion
    }
}
