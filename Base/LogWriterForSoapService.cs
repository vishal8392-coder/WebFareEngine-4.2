//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//   4.2.4.2    2025-05-05   IP          Updated with the new loggig
//   4.0.0.1    2018-03-08   AK          First base release
//==============================================================================================================

using System.ServiceModel.Dispatcher;
using System.ServiceModel.Description;
using LogFileWriter;
using NLog;
using static System.Net.Mime.MediaTypeNames;
using System.Linq;

/// <summary>
/// /////////////////////////////////////////////////////////////////////////////////////
/// </summary>
public class MessageTraceInspector : IClientMessageInspector
{

  string CarrierCode;
  string TransactionID;
  string AgentID;
  string FunctionName;
  string APIname;
  string APIfunction;
  string Mask;
  bool InBooking;
  string LogLevel;
  string Action = "";
  System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();


  public MessageTraceInspector(string carrierCode, string transactionID, string mask = "", bool inBooking = false, string logLevel = "", string agentid = "", string functionname = "", string apiname = "", string apifunction = "")
  {
    CarrierCode = carrierCode;
    TransactionID = transactionID;
    AgentID = agentid;
    FunctionName = functionname;
    APIname = apiname;
    APIfunction = apifunction;
    Mask = mask;
    InBooking = inBooking;
    LogLevel = string.IsNullOrWhiteSpace(logLevel) ? (inBooking ? "Info" : "Trace") : logLevel;
  }


  public object BeforeSendRequest(ref System.ServiceModel.Channels.Message request, System.ServiceModel.IClientChannel channel)
  {
    APIfunction = request.Headers.Action.Split('/').Last();
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + " " + "*".PadRight(20, '*') + "START REQUEST" + "*".PadRight(40, '*'));
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + " url: " + channel.Via.ToString());
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + " action: " + request.Headers.Action);
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + " req: " + MaskText(request.ToString()));
    sw.Start();
    return null;
  }


  public void AfterReceiveReply(ref System.ServiceModel.Channels.Message reply, object correlationState)
  {
    sw.Stop();
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + " " + "*".PadRight(20, '*') + "END REQUEST" + "*".PadRight(40, '*'));
    string text = MaskText(reply.ToString());
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + " res: " + text);
    LogWriter.AddToLog(CarrierCode, LogLevel, AgentID, TransactionID, FunctionName, (!string.IsNullOrWhiteSpace(APIname) ? APIname + ": " : "") + APIfunction + $" Called: {sw.ElapsedMilliseconds}ms");
    if (InBooking)
      WebFarePlugin.WebFareBaseBook.AddtoLastResponse(TransactionID, text);
  }


  string MaskText(string text)
  {
    text = text.Replace("&lt;", "<");
    text = text.Replace("&gt;", ">");
    if (!string.IsNullOrEmpty(Mask))
    {
      string[] szTemp = Mask.Split('|');
      foreach (string szValue in szTemp)
      {
        if (!string.IsNullOrEmpty(szValue))
        {
          string sz = "X".PadRight(szValue.Length, 'X');
          text = text.Replace(">" + szValue + "<", ">" + sz + "<");
          text = text.Replace("\"" + szValue + "\"", "\"" + sz + "\"");
        }
      }
    }
    return text;
  }

}


public class MessageTraceBehavior : IEndpointBehavior
{

  string CarrierCode;
  string TransactionID;
  string AgentID;
  string FunctionName;
  string APIname;
  string APIfunction;
  string Mask;
  bool InBooking;
  string LogLevel;

  public MessageTraceBehavior(string carrierCode, string transactionID, string mask = "", bool inBooking = false, string logLevel = "", string agentid = "", string functionname = "", string apiname = "", string apifunction = "")
  {
    CarrierCode = carrierCode;
    TransactionID = transactionID;
    AgentID = agentid;
    FunctionName = functionname;
    APIname = apiname;
    APIfunction = apifunction;
    Mask = mask;
    InBooking = inBooking;
    LogLevel = string.IsNullOrWhiteSpace(logLevel) ? (inBooking ? "Info" : "Trace") : logLevel;
  }

  public void AddBindingParameters(ServiceEndpoint endpoint, System.ServiceModel.Channels.BindingParameterCollection bindingParameters)
  {
  }

  public void ApplyClientBehavior(ServiceEndpoint endpoint, System.ServiceModel.Dispatcher.ClientRuntime clientRuntime)
  {
    MessageTraceInspector inspector = new MessageTraceInspector(CarrierCode, TransactionID, Mask, InBooking, LogLevel, AgentID, FunctionName, APIname, APIfunction);
    clientRuntime.MessageInspectors.Add(inspector);
  }

  public void ApplyDispatchBehavior(ServiceEndpoint endpoint, System.ServiceModel.Dispatcher.EndpointDispatcher endpointDispatcher)
  {
  }

  public void Validate(ServiceEndpoint endpoint)
  {
  }

}