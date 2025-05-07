using System;
using System.IO;
using System.Text;
using System.Security;
using System.Collections;
using System.Collections.Generic;

namespace LogFileWriter
{

	/// <summary>
	/// Class to write a logfile
	/// </summary>
	class LogWriter
	{
        static LogWriter()
        {
            SetLogLevel("G9T", 4);   // Air Arabia
            SetLogLevel("30T", 4);
            SetLogLevel("E5T", 4);
            SetLogLevel("3LT", 4);
            SetLogLevel("GXT", 4);
        }

        #region NLog support

        struct CarrierLogger
        {
            public string m_szLoggerName;
            public HitchHiker.Logger.ApplicationLogger m_AppLogger;
        }
        private static ArrayList m_CarrierLoggers = null;


        private static Dictionary<string, int> _WriteTrace = new Dictionary<string,int>();

        public static void SetLogLevel(string carrierCode, int logLevel)
        {
            try
            {
                if (_WriteTrace.ContainsKey(carrierCode))
                    _WriteTrace[carrierCode] = logLevel;
                else
                    _WriteTrace.Add(carrierCode, logLevel);
            }
            catch { }
        }
        public static bool IsTraceEnabled(string carrierCode)
        {
            try
            {
                return _WriteTrace[carrierCode] > 3;
            }
            catch { }
            return false;
        }
        public static bool IsResponseTraceEnabled(string carrierCode)
        {
            try
            {
                return _WriteTrace[carrierCode] > 3;
            }
            catch { }
            return false;
        }

        private static HitchHiker.Logger.ApplicationLogger GetLogger(string szLoggerName)
        {
            try
            {
                if (m_CarrierLoggers == null)
                    m_CarrierLoggers = new ArrayList();

                foreach (CarrierLogger logger in m_CarrierLoggers)
                {
                    if (logger.m_szLoggerName == szLoggerName)
                        return logger.m_AppLogger;
                }

                if (m_CarrierLoggers.Count > 50)
                    return null;

                CarrierLogger newlogger = new CarrierLogger();
                newlogger.m_szLoggerName = szLoggerName;
                newlogger.m_AppLogger = new HitchHiker.Logger.ApplicationLogger(szLoggerName);
                m_CarrierLoggers.Add(newlogger);
                return newlogger.m_AppLogger;
            }
            catch { }
            return null;
        }


        static public void AddToLog(string szLoggerName, string szLogLevel, string TransactionID, string szMessage)
        {
            try
            {
                if (szLoggerName == null || szLoggerName == "")
                    return;
                if (szLogLevel == null || szLogLevel == "")
                    szLogLevel = "Trace";

                if (_WriteTrace.ContainsKey(szLoggerName) && _WriteTrace[szLoggerName] > 0)
                {
                    HitchHiker.Logger.ApplicationLogger Logger = GetLogger(szLoggerName);
                    if (Logger == null)
                        return;
                    string szText = FormatTransactionID(TransactionID) + "  " + szMessage;
                    if (szLogLevel.ToLower() == "error" || szLogLevel.ToLower() == "e")
                        Logger.AddErrorLog(szText);
                    if (_WriteTrace[szLoggerName] > 1)
                    {
                        if (szLogLevel.ToLower() == "info" || szLogLevel.ToLower() == "i")
                            Logger.AddInfoLog(szText);
                        else if (_WriteTrace[szLoggerName] > 2)
                        {
                            if (szLogLevel.ToLower() == "trace" || szLogLevel.ToLower() == "t")
                                Logger.AddTraceLog(szText);
                            else if (_WriteTrace[szLoggerName] > 3)
                            {
                                if (szLogLevel.ToLower() == "debug" || szLogLevel.ToLower() == "d")
                                    Logger.AddDebugLog(szText);
                            }
                        }
                    }
                }
            }
            catch { }            
        }


        static public void AddToLog(string szCompleteFilename, string szText)
        {
            if (string.IsNullOrEmpty(szCompleteFilename))
                return;

            try
            {
                string[] szParams = szCompleteFilename.Split('|');
                if (szParams != null && szParams.Length == 3)
                {
                    AddToLog(szParams[0], szParams[1], szParams[2], szText);
                }            
            }
            catch { }            
        }


        private static string FormatTransactionID(string szTransactionID)
        {
            string szID = szTransactionID;
            if (szID == "<>" || string.IsNullOrEmpty(szID))
                szID = "  ";
            int ind = szID.IndexOf("~");
            if (ind != -1)
                szID = szID.Substring(0, ind);

            return szID;
        }

        #endregion




        
	}
}
