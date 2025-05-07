
using System.Collections;
using System.Collections.Generic;


public static class ErrorText
{
    static SortedList<int, string> _errorText = null;

    static ErrorText()
    {
        _errorText = new SortedList<int, string>()
        {
            {-1, "No matching plugin for carrier (code) found"},
            {-2, "The request of the GetAvailableFares method is either missing or NULL"},
            {-3, "Unable to retrieve the rule of the fare"},
            {-4, "Unable to get the routing"},
            {-5, "Unable to get fare prices"},
            {-6, "The specified FareIdentifier is either missing or invalid"},
            {-7, "Unable to retrieve the terms and conditions page"},
            {-8, "The link to the terms and conditions page is missing"},
            {-9, "The specified airport code is invalid (not a three-letter code)"},
            {-10, "Unable to get the payment methods"},
			{-11, "Retrieving a PNR failed."},
            {-12, "The requested passengers are invalid"},
            {-13, "The contact person is invalid"},
            {-14, "The requested payment method is either missing or invalid"},
            {-15, "The currency is either missing or is not a three-letter code"},
            {-16, "The departure date is either missing or invalid"},
            {-17, "The return date is invalid"},
            {-18, "The language code is either missing or invalid"},
            {-19, "The departure airport is either missing or invalid"},
            {-20, "The arrival airport is invalid"},
            {-21, "The routing type flag is invalid"},
            {-22, "The carrier code is either missing or invalid"},
            {-23, "The complete request of the BookFlight method is either missing or NULL"},
            {-24, "The specified FlightIdentifier is either missing or invalid"},
            {-25, "The credit card expiry date or the bank code is either missing or invalid"},
            {-26, "The credit card or bank account number is either missing or invalid"},
            {-27, "The credit card or bank account holder is either missing or invalid"},
            {-28, "The contact person is missing"},
            {-29, "No passengers are requested"},
            {-30, "The credit card holder name is invalid"},
            {-31, "The address is missing or invalid"},
            {-32, "The city is missing or invalid"},
            {-33, "The zip code is missing or invalid"},
            {-34, "The country code is missing or invalid"},
            {-35, "The E-mail is missing or invalid"},
            {-36, "The first name is missing or invalid"},
            {-37, "The last name is missing or invalid"},
            {-38, "The phone is missing or invalid"},
            {-39, "The passenger type is missing or invalid"},
            {-40, "The day of birth for a passenger is missing or invalid"},
            {-41, "The “travels with” indicator of an infant is missing or invalid"},
            {-42, "The price of a fare has changed and therefore the booking is rejected"},
            {-43, "A flight has changed and therefore the booking is rejected"},
            {-44, "No confirmation key was found on the web response"},
            {-45, "The summary request is missing"},
            {-46, "Unable to get the link to a summary page"},
            {-47, "Missing password for booking (currently unused)"},
            {-48, "Invalid password for booking"},
            {-49, "Unable to retrieve a contact page"},
            {-50, "Invalid Agent sign in"},
            {-51, "The variable payment surcharge exceeds the allowed value"},
            {-52, "Too many passengers for a booking"},
            {-53, "Invalid plug-in configuration file"},
            {-54, "Unknown Agent"},
            {-55, "Unable to reach server"},
            {-56, "Unable to retrieve the booking"},
            {-57, "Child is too old for fare"},
            {-58, "Payment for booking is rejected"},
            {-59, "Unknown currency exchange rate"},
            {-60, "Unable to receive boarding details"},
            {-61, "Invalid setting of boarding type and/or number of baggage"},
            {-62, "The TransactionID is missing or invalid"},
            {-63, "Invalid APIS information"},
            {-64, "Contact title is missing"},
            {-65, "Carrier seems to block the request"},
            {-66, "Carrier API returns an error"},
            {-67, "Too many web timeouts during booking"},
            {-68, "Missing password for 3D secure booking"},
            {-69, "Invalid recordset for plugin"},
            {-70, "Captcha detected and no decpatcher account"},
            {-71, "Error from decpatcher API"},
            {-72, "Duplicate booking attempt"},
            {-73, "Error reaching Captcha Solver server"},	            
            {-74, "Invalid CVC number"},
            {-75,"Plugin timeout reached"},
            {-76, "Unable to get seatmaps"},
            {-77, "Invalid seat details"},
            {-78, "Invalid passenger document"},
            {-79, "Duration not allowed"},
            {-80, "Invalid frequent flyer details"},
            {-81, "Date too far in the future"},
            {-82, "Unable to cancel flight"},
            {-83, "Invalid leg number"},
            {-84, "The title and/or gender is missing or invalid"},
            {-85, "More CorporateCodes in the request not allowed"},
            {-86, "Agent login not supported"},
            {-87, "Missing or invalid discount information"},
            {-88, "Invalid corporate code"},
            {-89, "Missing or invalid Nationality"},
            {-90, "Booking on Hold not found at destination"},
            {-91, "Unable to create booking on Hold"},
            {-92, "Unable to confirm booking on Hold"},
            {-93, "Unable to cancel booking"},
            {-94, "Invalid GST data"},
            {-95, "Unable to confirm account"},
            {-96, "Seat selection required for all segments or no seat selection"},
            {-97, "Invalid Service"},
            {-98, "Unable to get services"},
            {-99, "Unable to add services"},
            {-100, "Unable to login"},

            {-101, "Booking finished, but payment is pending"},	
            {-102, "Booking finished, but routing has changed"},	
            {-103, "Booking finished, but price has changed"},	
            {-104, "Booking finished, but client closed the connection"},		
            {-105, "Booking finished, but invalid Spanish residential discount documents"},
            {-106, "Booking finished, but invalid APIS information"},
            {-107, "Booking finished, but no filekey received"},
            {-108, "Booking finished, but Invalid GST data"},
            {-109, "Booking finished, but Invalid frequent flyer details"},
            {-110, "Booking finished, but not all legs were booked"},
            {-111, "Booking finished, but ticketing failed. Please check for payment."},

            {-300, "PostBooking unfinished action"},
            {-301, "Too many requested legs"},
            {-302, "Unable to cancel service"},
            {-303, "Unable to cancel passenger"},
            {-304, "Unable to add APIS"},
            {-305, "Unable to rebook flight"},
            {-306, "Invalid FileKey"},
            {-307, "Duplicated passenger name is not allowed"},
            {-308, "Item data too long"},
            {-309, "Missing/invalid segment information"},
            {-310, "Unable to change the name of the passenger"},

            {-203, "Invalid WebFareServer.exe.config setting"},
            {-204, "Plugin version incompatible"},
            {-205, "Carrier temporary turned off because of too many timeouts"},

            {-500, "Carrier website unreachable"},
            {-501, "Carrier website timed out"},
            {-502, "Unkown error returned by carrier"},
            {-503, "Carrier offer expired"},
			
            {-777, "Function not supported by carrier"},
            {-778, "Booking on Hold not supported by carrier"},
            {-888, "Function not supported"},
            {-999, "Unknown fatal error"},
        };

    }

    public static string GetErrorText(int errorCode)
    {
        try
        {
            return _errorText[errorCode];
        }
        catch
        {                    
        }
        return "";
    }
}