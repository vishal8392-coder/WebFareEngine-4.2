//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//   4.2.4.2    2025-04-30   IP          Logging modified (HHOPS-12922)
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
  string m_AgentID;
  string m_FunctionName;
  string m_APIname;
  string m_APIfunction;
  string m_Mask;
  bool InBooking;
  System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();


  public TraceExtension()
  {
    m_CarrierCode = "";
    m_TransactionID = "";
    m_Mask = "";
    m_AgentID = "";
    m_FunctionName = "";
    m_APIname = "";
    m_APIfunction = "";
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
        sw.Start();
        WriteOutput(message);
        break;
      case SoapMessageStage.BeforeDeserialize:
        sw.Stop();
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
          m_AgentID = trace.AgentID;
          m_FunctionName = trace.FunctionName;
          m_APIname = trace.APIname;
          m_APIfunction = trace.APIfunction;
          m_Mask = trace.Mask;
          InBooking = trace.InBooking;

          string loglevel = InBooking ? "Info" : "Trace";
//          WriteMessageHeader(" START REQUEST ", loglevel);
          LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + ": " + "*".PadRight(20, '*') + "START REQUEST" + "*".PadRight(40, '*'));
          LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + " url: " + message.Url);
          LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + " action: " + message.Action);
          //          LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, message.Action);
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
          LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + " req: " + szText);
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

    if (m_CarrierCode != null && m_CarrierCode.Length > 0 && m_TransactionID != null && m_TransactionID.Length > 0)
    {
      string loglevel = InBooking ? "Info" : "Trace";
      LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + ": " + "*".PadRight(20, '*') + "END REQUEST" + "*".PadRight(40, '*'));
      //      WriteMessageHeader(" END REQUEST ", loglevel);
      //      LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, message.Url);
      //      LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, message.Action);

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
            if (szValue.Length > 10)
              szText = szText.Replace(szValue, sz);
            else
              szText = szText.Replace(">" + szValue + "<", ">" + sz + "<");
          }
        }
      }
      LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + " res: " + szText);
      LogWriter.AddToLog(m_CarrierCode, loglevel, m_AgentID, m_TransactionID, m_FunctionName, (!string.IsNullOrWhiteSpace(m_APIname) ? m_APIname + ": " : "") + m_APIfunction + $" Called: {sw.ElapsedMilliseconds}ms");
      if (InBooking)
        WebFarePlugin.WebFareBaseBook.AddtoLastResponse(m_TransactionID, szText);

    }
    newStream.Position = 0;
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
  public string AgentID;
  public string FunctionName;
  public string APIname;
  public string APIfunction;
  public string Mask;
  public bool InBooking;
}


