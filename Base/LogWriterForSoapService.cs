//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//   4.0.0.1    2018-03-08   AK          First base release
//==============================================================================================================

using System.ServiceModel.Dispatcher;
using System.ServiceModel.Description;
using LogFileWriter;


/// <summary>
/// /////////////////////////////////////////////////////////////////////////////////////
/// </summary>
public class MessageTraceInspector : IClientMessageInspector
{

    string CarrierCode;
    string TransactionID;
    string Mask;    
    bool   InBooking;
    string LogLevel;
    string Action = "";


    public MessageTraceInspector(string carrierCode, string transactionID, string mask = "", bool inBooking = false, string logLevel = "")         
    {
        CarrierCode = carrierCode;
        TransactionID = transactionID;
        Mask = mask;        
        InBooking = inBooking;
        LogLevel = string.IsNullOrWhiteSpace(logLevel) ? (inBooking ? "Info" : "Trace") : logLevel;               
    }


    public object BeforeSendRequest(ref System.ServiceModel.Channels.Message request, System.ServiceModel.IClientChannel channel)
    {
        Action = request.Headers.Action.Substring(Action.LastIndexOf("/") + 1);
        WriteMessageHeader(" START REQUEST ");                        
        LogWriter.AddToLog(CarrierCode, LogLevel, TransactionID, channel.Via.ToString());            
        LogWriter.AddToLog(CarrierCode, LogLevel, TransactionID, MaskText(request.ToString()));
        return null;
    }


    public void AfterReceiveReply(ref System.ServiceModel.Channels.Message reply, object correlationState)
    {
        WriteMessageHeader(" END REQUEST ");                
        string text = MaskText(reply.ToString());      
        LogWriter.AddToLog(CarrierCode, LogLevel, TransactionID, text);
        if (InBooking)
            WebFarePlugin.WebFareBaseBook.AddtoLastResponse(TransactionID, text);             
    }

    void WriteMessageHeader(string text)
    {
        LogWriter.AddToLog(CarrierCode, LogLevel, TransactionID, "");
        LogWriter.AddToLog(CarrierCode, LogLevel, TransactionID, "*".PadRight(20, '*') + text + "*".PadRight(40, '*'));
        LogWriter.AddToLog(CarrierCode, LogLevel, TransactionID, Action);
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
    string Mask;
    bool InBooking;
    string LogLevel;

    public MessageTraceBehavior(string carrierCode, string transactionID, string mask = "", bool inBooking = false, string logLevel = "")
    {
        CarrierCode = carrierCode;
        TransactionID = transactionID;
        Mask = mask;
        InBooking = inBooking;
        LogLevel = string.IsNullOrWhiteSpace(logLevel) ? (inBooking ? "Info" : "Trace") : logLevel;        
    }

    public void AddBindingParameters(ServiceEndpoint endpoint,System.ServiceModel.Channels.BindingParameterCollection bindingParameters)
    {
    }

    public void ApplyClientBehavior(ServiceEndpoint endpoint, System.ServiceModel.Dispatcher.ClientRuntime clientRuntime)
    {
        MessageTraceInspector inspector = new MessageTraceInspector(CarrierCode, TransactionID, Mask, InBooking, LogLevel);
        clientRuntime.MessageInspectors.Add(inspector);
    }

    public void ApplyDispatchBehavior(ServiceEndpoint endpoint, System.ServiceModel.Dispatcher.EndpointDispatcher endpointDispatcher)
    {    
    }

    public void Validate(ServiceEndpoint endpoint)
    {
    }

    
}
