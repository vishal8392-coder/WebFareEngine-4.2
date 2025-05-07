//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//   4.0.0.1    2018-03-08   AK          First base release
//==============================================================================================================


using System;
using System.Globalization;


public static class WFEDate
{

    ///****************************************************************************************************
    // functions producing DateTime
    ///****************************************************************************************************
    public static DateTime GetSystemDate(string wfeDate)
    {
        DateTime dt = new DateTime();
        try
        {
            dt = DateTime.ParseExact(wfeDate, "yyyyMMdd", CultureInfo.InvariantCulture);
        }
        catch
        {
        }
        return dt;
    }

    public static DateTime GetSystemTime(string wfeTime)
    {
        DateTime dt = new DateTime();
        try
        {
            dt = DateTime.ParseExact(wfeTime, "HHmm", CultureInfo.InvariantCulture);
        }
        catch
        {
        }
        return dt;
    }


    public static DateTime GetSystemDateTime(string wfeDate, string wfeTime)
    {
        DateTime dt = new DateTime();
        try
        {
            if (string.IsNullOrEmpty(wfeTime))
                wfeTime = "0000";
            dt = DateTime.ParseExact(wfeDate + wfeTime, "yyyyMMddHHmm", CultureInfo.InvariantCulture);
        }
        catch
        {
        }
        return dt;
    }

    public static DateTime GetSystemDateTime(string carrierDate)
    {
        DateTime dt = new DateTime();
        try
        {
            bool b = DateTime.TryParse(carrierDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
        }
        catch
        {
        }
        return dt;
    }


    ///****************************************************************************************************
    // functions producing WFE date    
    ///****************************************************************************************************
    public static string GetWFEDate(DateTime systemDate)
    {
        string dt = "";
        try
        {
            dt = systemDate.ToString("yyyyMMdd");
        }
        catch
        {
        }
        return dt;
    }

    public static string GetWFETime(DateTime systemDate)
    {
        string dt = "";
        try
        {
            dt = systemDate.ToString("HHmm");
        }
        catch
        {
        }
        return dt;
    }

    public static string GetWFEDate(string carrierDate, string format)
    {
        string dt = "";
        try
        {
            dt = DateTime.ParseExact(carrierDate, format, CultureInfo.InvariantCulture).ToString("yyyyMMdd");            
        }
        catch
        {
        }
        return dt;
    }

    public static string GetWFETime(string carrierDate, string format)
    {
        string dt = "";
        try
        {
            dt = DateTime.ParseExact(carrierDate, format, CultureInfo.InvariantCulture).ToString("HHmm");
        }
        catch
        {
        }
        return dt;
    }

    public static string GetWFETime(string Hour, string Minute, string Part)
    {
        string t = Hour + ":" + Minute + " " + Part.ToUpper();
        IFormatProvider culture = new CultureInfo("en-US", true);
        try
        {
            DateTime d = DateTime.Parse(t, culture);
            return d.ToString("HHmm");
        }
        catch
        {
        }
        return t;
    }

    public static string AddWFEDays(string wfeDate, int days)
    {
        string dt = "";
        try
        {
            dt = DateTime.ParseExact(wfeDate, "yyyyMMdd", CultureInfo.InvariantCulture).AddDays(days).ToString("yyyyMMdd");
        }
        catch
        {
        }
        return dt;
    }


    public static string AddWFEMinutes(string wfeTime, string minutes)
    {
        string t = "";
        try
        {
            t = GetSystemTime(wfeTime).AddMinutes(int.Parse(minutes)).ToString("HHmm");
        }
        catch
        {
        }
        return t;
    }

    public static int GetWFEAge(string wfeDate, string wfeActualDate = "")
    {
        int result = 0;
        try
        {
            DateTime dt = GetSystemDate(wfeDate);
            DateTime dtAct = string.IsNullOrEmpty(wfeActualDate) ? DateTime.Today : GetSystemDate(wfeActualDate);
            result = dtAct.Year - dt.Year;
            if (dt.AddYears(result) > dtAct)
                result--;
        }
        catch
        {
        }
        return result;
    }


    public static int CompareWFEDates(string wfeDateLeft, string wfeDateRight)
    {
        int result = 0;
        try
        {
            result = wfeDateLeft.CompareTo(wfeDateRight);
        }
        catch
        {
        }
        return result;
    }
   

    public static int CompareWFEDateTimes(string wfeDateLeft, string wfeTimeLeft, string wfeDateRight, string wfeTimeRight)
    {
        int result = 0;
        try
        {
            result = (wfeDateLeft + wfeTimeLeft).CompareTo(wfeDateRight + wfeTimeRight);
        }
        catch
        {
        }
        return result;
    }

    
    public static int GetWFEDurationInMinutes(string wfeDateStart, string wfeTimeStart, string wfeDateEnd, string wfeTimeEnd)
    {
        try
        {
            return (int)GetSystemDateTime(wfeDateEnd, wfeTimeEnd).Subtract(GetSystemDateTime(wfeDateStart, wfeTimeStart)).TotalMinutes;
        }
        catch { }
        return 0;
    }


    ///****************************************************************************************************
    // functions producing carrier date
    ///****************************************************************************************************
    public static string FormatSystemDateTime(DateTime date, string format)
    {
        string dt = "";
        try
        {
            dt = date.ToString(format, CultureInfo.InvariantCulture);
        }
        catch
        {
        }
        return dt;
    }

   
    public static string FormatWFEDate(string wfeDate, string format)
    {        
        try
        {
            if ( !string.IsNullOrEmpty(wfeDate) )            
                return DateTime.ParseExact(wfeDate, "yyyyMMdd", CultureInfo.InvariantCulture).ToString(format, CultureInfo.InvariantCulture);
        }
        catch
        {
        }
        return null;
    }

    public static string FormatWFETime(string wfeTime, string format)
    {        
        try
        {
            if (!string.IsNullOrEmpty(wfeTime))
                return DateTime.ParseExact(wfeTime, "HHmm", CultureInfo.InvariantCulture).ToString(format, CultureInfo.InvariantCulture);
        }
        catch
        {
        }
        return null;
    }    
    

    public static double GetJavaDate(DateTime date)
    {
        try
        {
            DateTime dtJava = new DateTime(1970, 1, 1);
            return (date - dtJava).TotalMilliseconds;
        }
        catch { }
        return 0;

    }

    public static string TruncateTimeZone(string carrierDate)
    {
        try
        {
            int idx = carrierDate.LastIndexOf(".");
            if (idx > 0)
                carrierDate = carrierDate.Substring(0, idx);
        }
        catch { }
        return carrierDate;
    }
}
