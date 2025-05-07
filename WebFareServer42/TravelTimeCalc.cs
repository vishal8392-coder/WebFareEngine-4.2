using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;
using System.Text.RegularExpressions;
using System.IO;


namespace WebFareServer
{
    
    public class TimeZoneData
    {
        public bool southern;
        public double? utcoffset;
        public double? dstoffset;        
        public string utc;
    }


	public static class TravelTimeCalc
	{

        static Dictionary<string, string> NETZones = new Dictionary<string, string>()
        {
            { "SST", "Samoa Standard Time" },
            { "HAS", "Hawaiian Standard Time" },
            { "AKS", "Alaskan Standard Time" },
            { "PST", "Pacific Standard Time" },
            { "MST", "Mountain Standard Time" },
            { "CST", "Central Standard Time" },
            { "EST", "Eastern Standard Time" },
            { "COT", "S.A. Pacific Standard Time" },
            { "AST", "Atlantic Standard Time" },
            { "GYT", "S.A. Western Standard Time" },
            { "PYT", "Pacific S.A. Standard Time" },
            { "NST", "Newfoundland Standard Time" },
            { "BRT", "E. South America Standard Time" },
            { "ART", "S.A. Eastern Standard Time" },
            { "WGT", "Greenland Standard Time" },
            { "FNT", "Mid-Atlantic Standard Time" },
            { "AZO", "Azores Standard Time" },
            { "CVT", "Cape Verde Standard Time" },
            { "GMT", "GMT Standard Time" },
            { "WET", "Morocco Standard Time" },
            { "CET", "Central Europe Standard Time" },
            { "WAT", "W. Central Africa Standard Time" },
            { "EET", "E. Europe Standard Time" },
            { "EES", "Egypt Standard Time" },
            { "IST", "Israel Standard Time" },
            { "SAS", "South Africa Standard Time" },
            { "EAT", "E. Africa Standard Time" },
            { "GST", "Arabic Standard Time" },
            { "IRD", "Iran Standard Time" },
            { "AZT", "Caucasus Standard Time" },
            { "AFT", "Afghanistan Standard Time" },
            { "UZT", "Ekaterinburg Standard Time" },
            { "PKT", "West Asia Standard Time" },
            { "NPT", "Nepal Standard Time" },
            { "BDT", "Central Asia Standard Time" },
            { "ALM", "N. Central Asia Standard Time" },
            { "MMT", "Myanmar Standard Time" },
            { "WIB", "S.E. Asia Standard Time" },
            { "HKT", "China Standard Time" },
            { "SGT", "Singapore Standard Time" },
            { "AWS", "W. Australia Standard Time" },
            { "ULA", "North Asia East Standard Time" },
            { "KST", "Korea Standard Time" },
            { "JST", "Tokyo Standard Time" },
            { "ACS", "A.U.S. Central Standard Time" },
            { "AES", "Tasmania Standard Time" },
            { "CHS", "West Pacific Standard Time" },
            { "SBT", "Central Pacific Standard Time" },
            { "FJS", "Fiji Islands Standard Time" },
            { "NZS", "New Zealand Standard Time" },
            { "WSS", "Tonga Standard Time" }
        };

        static Dictionary<string, TimeZoneData> _AirportTimeZones = null;
        static NumberFormatInfo nfi = new NumberFormatInfo() { NumberGroupSeparator = "", NumberDecimalSeparator = "." };
		
		static void ReadFileToString(string szPath)
		{
			try
			{
                _AirportTimeZones = new Dictionary<string, TimeZoneData>();				
				if (File.Exists(szPath))
				{                    
					using (StreamReader sr = File.OpenText(szPath))
					{
						string s = "";
						while ((s = sr.ReadLine()) != null)
						{
                            try
                            {
                                string[] items = s.Split(';');
                                if (items.Length == 8)
                                    _AirportTimeZones.Add(items[0], new TimeZoneData()
                                    {
                                        southern = items[4].StartsWith("-"),
                                        utcoffset = !string.IsNullOrWhiteSpace(items[5]) ? (double?)double.Parse(items[5], nfi) : null,
                                        dstoffset = !string.IsNullOrWhiteSpace(items[6]) ? (double?)double.Parse(items[6], nfi) : null,
                                        utc = items[7] });
                            }
                            catch { }
						}
					}                    
				}
			}
			catch
			{
			}
		}


		public static int CalcDiff(string origin, DateTime depdatetime, string destination, DateTime arrdatetime)
		{

            if (string.IsNullOrWhiteSpace(origin) || origin.Length != 3 || string.IsNullOrWhiteSpace(destination) || destination.Length != 3)
                return 0;

            if (_AirportTimeZones == null)
			{                
				string szPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + Path.DirectorySeparatorChar + "WebFareAirports.txt";
				ReadFileToString(szPath);				
			}
            if (_AirportTimeZones == null || _AirportTimeZones.Count == 0)
                return 0;

            TimeZoneData tzdOrig = _AirportTimeZones[origin];
            TimeZoneData tzdDest = _AirportTimeZones[destination];

            if (tzdOrig.utc.Length == 3 && tzdOrig.utc == tzdDest.utc)
			{
				//Same Timezone
				return (int)(arrdatetime - depdatetime).TotalMinutes;								
			}
            else if (tzdOrig.utcoffset != null && tzdDest.utcoffset != null)
			{
				try
				{                                                               
                    double offsetDep = (double)tzdOrig.utcoffset;                    
                    if (tzdOrig.dstoffset != null)
                    {
                        // check dst
                        if (NETZones.ContainsKey(tzdOrig.utc))
                        {
                            TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(NETZones[tzdOrig.utc]);
                            if ( tz.IsDaylightSavingTime(depdatetime) )
                                offsetDep = (double)tzdOrig.dstoffset;
                        }
                        else
                        {
                            if ( depdatetime.IsDaylightSavingTime() && !tzdOrig.southern || !depdatetime.IsDaylightSavingTime() && tzdOrig.southern )
                                offsetDep = (double)tzdOrig.dstoffset;
                        }
                    }                        
                    double offsetArr = (double)tzdDest.utcoffset;                    
                    if (tzdDest.dstoffset != null)
                    {
                        // check dst
                        if (NETZones.ContainsKey(tzdDest.utc))
                        {
                            TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(NETZones[tzdDest.utc]);
                            if (tz.IsDaylightSavingTime(arrdatetime))
                                offsetArr = (double)tzdDest.dstoffset;
                        }
                        else
                        {
                            if (arrdatetime.IsDaylightSavingTime() && !tzdDest.southern || !arrdatetime.IsDaylightSavingTime() && tzdDest.southern)
                                offsetArr = (double)tzdDest.dstoffset;
                        }
                    }
                    
                    return Math.Max(0, (int)(arrdatetime.AddHours(-offsetArr) - depdatetime.AddHours(-offsetDep)).TotalMinutes);
				}
				catch
				{ }
			}            
			return 0;
		}

		public static int CalcDiff(string origin, string depdate, string deptime, string destination, string arrdate, string arrtime)
		{

            if (string.IsNullOrWhiteSpace(origin) || origin.Length != 3 || string.IsNullOrWhiteSpace(destination) || destination.Length != 3 || string.IsNullOrEmpty(depdate) || string.IsNullOrEmpty(deptime) || string.IsNullOrEmpty(arrdate) || string.IsNullOrEmpty(arrtime))
                return 0;

            if (_AirportTimeZones == null)
            {                
                string szPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + Path.DirectorySeparatorChar + "WebFareAirports.txt";
                ReadFileToString(szPath);
            }
            if (_AirportTimeZones == null || _AirportTimeZones.Count == 0)
                return 0;

			DateTime dDepDateTime, dArrDateTime;			
			try
			{
				dDepDateTime = DateTime.ParseExact(depdate+deptime, "yyyyMMddHHmm", CultureInfo.InvariantCulture);			
				dArrDateTime = DateTime.ParseExact(arrdate + arrtime, "yyyyMMddHHmm", CultureInfo.InvariantCulture);
			}
			catch
			{
				return 0;
			}						
			return CalcDiff(origin, dDepDateTime, destination, dArrDateTime);
		}

	}
}
