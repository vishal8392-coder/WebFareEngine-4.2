//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//   4.0.0.1    2018-03-08   AK          First base release
//==============================================================================================================

using System;
using System.Web.Services.Protocols;
using System.IO;
using LogFileWriter;



public class TraceExtension : SoapExtension
{
    Stream oldStream;
    Stream newStream;
    string m_CarrierCode;
    string m_TransactionID;
    string m_Mask;
    bool InBooking;
   

    public TraceExtension()
    {
        m_CarrierCode = "";
        m_TransactionID = "";
        m_Mask = "";
        InBooking = false;        
    }

    
    public override Stream ChainStream(Stream stream)
    {
        oldStream = stream;
        newStream = new MemoryStream();
        return newStream;
    }
   
    public override object GetInitializer(LogicalMethodInfo methodInfo, SoapExtensionAttribute attribute)
    {
        return "";
    }

    
    public override object GetInitializer(Type WebServiceType)
    {        
        return "";
    }
    
    public override void Initialize(object initializer)
    {
        
    }
    
    public override void ProcessMessage(SoapMessage message)
    {
        switch (message.Stage)
        {
            case SoapMessageStage.BeforeSerialize:
                break;
            case SoapMessageStage.AfterSerialize:                
                WriteOutput(message);            
                break;
            case SoapMessageStage.BeforeDeserialize:                
                WriteInput(message);            
                break;
            case SoapMessageStage.AfterDeserialize:
                break;
        }
    }

    public void WriteOutput(SoapMessage message)
    {
        
        if (message.Headers != null && message.Headers.Count > 0)
        {
            foreach (SoapHeader h in message.Headers)
            {
                Type t = h.GetType();
                if (t.Name == "TraceHeader")
                {
                    TraceHeader trace = (TraceHeader)h;                        
                    m_CarrierCode = trace.CarrierCode;
                    m_TransactionID = trace.TransactionID;
                    m_Mask = trace.Mask;
                    InBooking = trace.InBooking;
                    
                    string loglevel = InBooking ? "Info" : "Trace";
                    WriteMessageHeader(" START REQUEST ", loglevel);                                        
                    LogWriter.AddToLog(m_CarrierCode, loglevel, m_TransactionID, message.Url);
                    LogWriter.AddToLog(m_CarrierCode, loglevel, m_TransactionID, message.Action);
                    newStream.Position = 0;
                    TextReader r = new StreamReader(newStream);
                    string szText = r.ReadToEnd();
                    if (trace.Mask != null && trace.Mask.Length > 0)
                    {
                        string[] szTemp = trace.Mask.Split('|');
                        foreach (string szValue in szTemp)
                        {
                            if (!string.IsNullOrEmpty(szValue))
                            {
                                string sz = "X".PadRight(szValue.Length, 'X');
                                szText = szText.Replace(">" + szValue + "<", ">" + sz + "<");
                            }
                        }
                        szText = szText.Replace(">" + trace.Mask + "<", ">|<");
                    }
                    LogWriter.AddToLog(m_CarrierCode, loglevel, m_TransactionID, szText);                    
                    break;
                }                    
            }
        }        
        newStream.Position = 0;
        Copy(newStream, oldStream);
    }

    public void WriteInput(SoapMessage message)
    {
        Copy(oldStream, newStream);

        if (m_CarrierCode != null && m_CarrierCode.Length > 0 && m_TransactionID != null && m_TransactionID.Length > 0 )
        {
            string loglevel = InBooking ? "Info" : "Trace";
            WriteMessageHeader(" END REQUEST ", loglevel);            
            LogWriter.AddToLog(m_CarrierCode, loglevel, m_TransactionID, message.Url);
            LogWriter.AddToLog(m_CarrierCode, loglevel, m_TransactionID, message.Action);
            
            newStream.Position = 0;
            TextReader r = new StreamReader(newStream);
            string szText = r.ReadToEnd();
            if (m_Mask != null && m_Mask.Length > 0)
            {
                string[] szTemp = m_Mask.Split('|');
                foreach (string szValue in szTemp)
                {
                    if (!string.IsNullOrEmpty(szValue))
                    {
                        string sz = "X".PadRight(szValue.Length, 'X');
                        if (szValue.Length > 10 )
                            szText = szText.Replace(szValue, sz);
                        else
                            szText = szText.Replace(">" + szValue + "<", ">" + sz + "<");
                    }
                }
            }
            LogWriter.AddToLog(m_CarrierCode, loglevel, m_TransactionID, szText);
            if (InBooking)
                WebFarePlugin.WebFareBaseBook.AddtoLastResponse(m_TransactionID, szText);
                    
        }        
        newStream.Position = 0;
    }

    void WriteMessageHeader(string text, string logLevel)
    {
        LogWriter.AddToLog(m_CarrierCode, logLevel, m_TransactionID, "");
        LogWriter.AddToLog(m_CarrierCode, logLevel, m_TransactionID, "*".PadRight(20, '*') + text + "*".PadRight(40, '*'));        
    }


    void Copy(Stream from, Stream to)
    {
        TextReader reader = new StreamReader(from);
        TextWriter writer = new StreamWriter(to);
        writer.WriteLine(reader.ReadToEnd());
        writer.Flush();
    }
}


[AttributeUsage(AttributeTargets.Method)]
public class TraceExtensionAttribute : SoapExtensionAttribute
{
   
    private int priority;

    public override Type ExtensionType
    {
        get { return typeof(TraceExtension); }
    }

    public override int Priority
    {
        get { return priority; }
        set { priority = value; }
    }   
}

public class TraceHeader : SoapHeader
{
    public string CarrierCode;
    public string TransactionID;
    public string Mask;
    public bool InBooking;
}


