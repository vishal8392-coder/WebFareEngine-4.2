using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace WebFareAirArabiaONEAPI
{
    public class SoapClientWithWsSecurity
    {
        private static readonly string serviceUrl = "https://g914.isaaviations.com/webservices/services/AAResWebServices";
        private static readonly string username = "your-username";
        private static readonly string password = "your-password";

        public async Task<string> CallSomeServiceMethodAsync(string param1, string param2)
        {
            string soapEnvelope = $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soapenv:Envelope xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:ser=""http://service.reservation.aas.isa.com/"">
  <soapenv:Header>
    <wsse:Security soapenv:mustUnderstand=""1"" xmlns:wsse=""http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd"">
      <wsse:UsernameToken>
        <wsse:Username>{username}</wsse:Username>
        <wsse:Password>{password}</wsse:Password>
      </wsse:UsernameToken>
    </wsse:Security>
  </soapenv:Header>
  <soapenv:Body>
    <ser:SomeServiceMethod>
      <request>
        <param1>{param1}</param1>
        <param2>{param2}</param2>
      </request>
    </ser:SomeServiceMethod>
  </soapenv:Body>
</soapenv:Envelope>";

            var httpClient = new HttpClient();
            var content = new StringContent(soapEnvelope, Encoding.UTF8, "text/xml");
            content.Headers.Add("SOAPAction", ""); // Add SOAPAction if needed

            var response = await httpClient.PostAsync(serviceUrl, content);
            var result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"SOAP call failed: {response.StatusCode}\n{result}");
            }

            return result;
        }
    }
}
