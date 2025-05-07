using System;

namespace LogFileWriter
{
	
	class LogWriter
	{        
        
        private static HitchHiker.Logger.ApplicationLogger m_AppLogger = null;

        private static int m_nWriteTrace = 0;
        public static int WriteTrace
        {
            get
            {
                return m_nWriteTrace;
            }
            set
            {
                m_nWriteTrace = value;
            }
        }

        private static HitchHiker.Logger.ApplicationLogger GetLogger()
        {
            if (m_AppLogger == null)
                m_AppLogger = new HitchHiker.Logger.ApplicationLogger("WebFareServer");

            return m_AppLogger;

        }


        static public void AddToLog(string szLoggerName, string szLogLevel, string TransactionID, string szMessage)
        {
            try
            {                                
                if (szLogLevel == null || szLogLevel.Trim() == "")
                    szLogLevel = "Trace";

                if (WriteTrace > 0)
                {
                    HitchHiker.Logger.ApplicationLogger Logger = GetLogger();
                    if (Logger == null)
                        return;
                    string szText = FormatTransactionID(TransactionID) + "\t" + szMessage;
                    if (szLogLevel.ToLower() == "error" || szLogLevel.ToLower() == "e")
                        Logger.AddErrorLog(szText);
                    if (WriteTrace > 1)
                    {
                        if (szLogLevel.ToLower() == "info" || szLogLevel.ToLower() == "i")
                            Logger.AddInfoLog(szText);
                        else
                        {
                            if (WriteTrace > 2)
                            {
                                if (szLogLevel.ToLower() == "trace" || szLogLevel.ToLower() == "t")
                                    Logger.AddTraceLog(szText);
                                else if (WriteTrace > 3)
                                {
                                    if (szLogLevel.ToLower() == "debug" || szLogLevel.ToLower() == "d")
                                        Logger.AddDebugLog(szText);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                //AddToLog(Application.StartupPath + "/CrashDump.log", "ERROR:" + e.ToString(), true);
            }
        }


        static public void AddToLog(string szCompleteFilename, string szText)
        {
            if ( string.IsNullOrEmpty(szCompleteFilename))
                return;
            
            string[] szParams = szCompleteFilename.Split('|');
            if (szParams != null && szParams.Length == 3)
            {            
                AddToLog(szParams[0], szParams[1], szParams[2], szText);
            }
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

		
	}
}
