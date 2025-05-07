using System;
using NLog;
using NLog.Config;
using NLog.Targets;

namespace HitchHiker.Logger
{
    public class ApplicationLogger
    {
        //private static LoggingConfiguration m_oConfig;
        protected NLog.Logger m_Logger;
        //private string m_sLoggerName;        

        #region Info log
        public void AddInfoLog(string message, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddInfoLog(sMessage);
        }

        public void AddInfoLog(string message)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsInfoEnabled)
                m_Logger.Info(message);
        }
		public bool IsInfoEnabled
		{
			get
			{
				return m_Logger.IsInfoEnabled;
			}
		}
        #endregion

        #region Warning log
        public void AddWarningLog(string message, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddWarningLog(sMessage);
        }

        public void AddWarningLog(string message)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsWarnEnabled)
                m_Logger.Warn(message);
        }

		public bool IsWarningEnabled
		{
			get
			{
				return m_Logger.IsWarnEnabled;
			}
		}
        #endregion

        #region Profile log
        public void AddProfileLog(string message, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddProfileLog(sMessage);
        }

        public void AddProfileLog(string message)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsInfoEnabled)
                m_Logger.Info(message);
        }

		public bool IsProfileEnabled
		{
			get
			{
				return m_Logger.IsInfoEnabled;
			}
		}
        #endregion

        #region Trace log
        public void AddTraceLog(string message, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddTraceLog(sMessage);
        }

        public void AddTraceLog(string message)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsTraceEnabled)
                m_Logger.Trace(message);
        }

		public bool IsTraceEnabled
		{
			get
			{
				return m_Logger.IsTraceEnabled;
			}
		}
        #endregion

        #region Debug log
        public void AddDebugLog(string message, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddDebugLog(sMessage);
        }

        public void AddDebugLog(string message)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsDebugEnabled)
                m_Logger.Debug(message);
        }

		public bool IsDebugEnabled
		{
			get
			{
				return m_Logger.IsDebugEnabled;
			}
		}

        #endregion

        #region Error log
        public void AddErrorLog(string message)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsErrorEnabled)
                m_Logger.Error(message);
        }

        public void AddErrorLog(string message, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddErrorLog(sMessage);
        }

        public void AddErrorLog(string message, Exception ex, params object[] args)
        {
            string sMessage = "";

            if (args != null && args.Length > 0)
                sMessage = string.Format(message, args);
            else
                sMessage = message;

            this.AddErrorLog(sMessage, ex);
        }

        public void AddErrorLog(string message, Exception ex)
        {
            //m_Logger = LogManager.GetLogger(m_sLoggerName);
            if (m_Logger.IsErrorEnabled)
                m_Logger.Error(message + " " + ex.ToString());
        }

		public bool IsErrorEnabled
		{
			get
			{
				return m_Logger.IsErrorEnabled;
			}
		}
        #endregion

        #region Constructor
        public ApplicationLogger()
        {
            this.CreateDefaultConfiguration("DefaultLogger");
            m_Logger = NLog.LogManager.GetLogger("DefaultLogger");
        }

        public ApplicationLogger(string sLoggerName)
        {            
            m_Logger = NLog.LogManager.GetLogger(sLoggerName);
            if (m_Logger == null)
                throw new Exception(string.Format("No {0} logger configuration found", sLoggerName));
        }

        public ApplicationLogger(string sLoggerConfigFileName, string sLoggerName)
        {
            this.CreateApplicationLogger(sLoggerConfigFileName, sLoggerName);
        }

        public void CreateApplicationLogger(string sLoggerConfigFileName, string sLoggerName)
        {
            if (sLoggerConfigFileName != string.Empty &&
                System.IO.File.Exists(sLoggerConfigFileName))
            {
                try
                {
                    LogManager.Configuration = new XmlLoggingConfiguration(sLoggerConfigFileName);                  
                    m_Logger = NLog.LogManager.GetLogger(sLoggerName);                    
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }
            else
            {
                try
                {
                    CreateDefaultConfiguration(sLoggerName);
                    m_Logger = LogManager.GetLogger(sLoggerName);
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }

            if (m_Logger == null)
                throw new Exception(string.Format("No {0} logger configuration found", sLoggerName));
        }
        #endregion

        #region CreateDefaultConfiguration
        private void CreateDefaultConfiguration(string sLoggerName)
        {
            LoggingConfiguration config = new LoggingConfiguration();
            FileTarget fileTarget = new FileTarget();
            fileTarget.Name = sLoggerName;
            config.AddTarget("file", fileTarget);

            fileTarget.FileName = @"${basedir}/LogFiles/${date:format=yyyyMMdd}-" + sLoggerName + ".txt";

            //fileTarget.Layout = @"${date:format=yyyyMMdd hh.mm.ss.fff} ${message}";

            LoggingRule rule1 = new LoggingRule(sLoggerName, fileTarget);
            rule1.EnableLoggingForLevel(LogLevel.Debug);
            rule1.EnableLoggingForLevel(LogLevel.Error);
            rule1.EnableLoggingForLevel(LogLevel.Info);
            rule1.EnableLoggingForLevel(LogLevel.Trace);
            rule1.EnableLoggingForLevel(LogLevel.Warn);

            config.LoggingRules.Add(rule1);

            // Step 5. Activate the configuration
            LogManager.Configuration = config;
        }
        #endregion
    }    

}


