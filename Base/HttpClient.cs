//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.2.4.18   2025-05-30   IP          Console debuglog includes functionname after SENDING/RECEIVING texts
//   4.2.4.17   2025-04-22   IP          agent and functionName was added to the constructor
//                                       Logging was completly updated to the new form (xml)
//   4.2.1.16   2023-02-16   IP          DefaultRequestHeaders.TryAddWithoutValidation instead of DefaultRequestHeaders.Add
//                                       New function: public void AddToSpecialHeaders(string key, string value)
//   4.2.1.15   2021-09-23   EW          Added Token Authentication
//   4.2.1.14   2021-03-03   IP          Update User-Agent, Accept-Encoding position in header was changed (like IE11), No more default Accept-Charset
//   4.2.0.13   2020-09-01   IP          Update User-Agent, default Accepted-Language: en-US
//   4.0.0.12   2020-02-20   IP          netnut sticky IPs changed
//   4.0.0.11   2018-12-13   IP          Implementing of proxy overriding (m_Proxy)
//   4.0.0.10   2018-12-05   AK          Add ContentType for DELETE method
//   4.0.0.9    2018-11-14   IP          User_Agent changed from static
//                                       User_Agent array removed
//                                       ChangeUserAgent function removed
//   4.0.0.8    2018-09-26   IP          Handling of proxyuser + netnut sticky IPs
//   4.0.0.7    2018-01-11   IP          Log proxy in request header
//   4.0.0.6    2018-01-11   AK          Integrated multiply proxy handling
//   4.0.0.5    2017-04-12   EW          AcceptCharset is removed from ContentType request header
//   4.0.0.4    2017-04-06   IP          new property: ResponseStatusCode contains the statuscode of last response
//   4.0.0.3    2017-01-24   IP          default UserAgent was changed to a newer chrome version                                       
//   4.0.0.2    2016-11-25   EW          UserAgent was removed from class constructor                                       
//   4.0.0.1    2016-11-11   IP          implementing ProxyUser and ProxyPassword, UserAgent rotation                                       
//   4.0.0.0    2016-06-13   AK          First release for WFE 4.0      
//==============================================================================================================
using System;
using LogFileWriter;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections;
using System.Runtime.Remoting.Messaging;

namespace WebFarePlugin
{
	public class Authentication
	{
		public enum Type
		{
			None = 0,
			BasicAuthentication = 1,
			DigestAuthentication = 2,
			Token = 3
		}
		public Type AuthenticationType { get; set; }
		public string Username { get; set; }
		public string Password { get; set; }
		public string TokenName { get; set; }
		public string TokenValue { get; set; }

		public Authentication(Type type, string username, string passwd)
		{
			AuthenticationType = type;
			Username = username;
			Password = passwd;
		}

		public Authentication() : this(Authentication.Type.None, "", "") { }
	}

	public class WebRequester1
	{		
		public string ResponseUri { get; private set; }
		public bool StoreResponse { get; set; }
		public int CookieContainerPerDomainCapacity { get; set; }
		public string Referer { get; set; }
		public bool AllowAutoRedirect { get; set; }
		public DecompressionMethods AutomaticDecompression { get; set; }
		public string ContentType { get; set; }
		public Encoding EncodeFormat { get; set; }
		public string[] StringsToMaskInLogs { get; set; }
		public bool DecodeHtmlResponse { get; set; }
		public IEnumerable<KeyValuePair<string, IEnumerable<string>>> SpecialHeaders { get; set; }
		public string Accept { get; set; }
		public string Accept_Language { get; set; }
		public string User_Agent { get; set; } = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/89.0.4389.72 Safari/537.36";
		public HttpResponseHeaders ResponseHeaders { private set; get; }
		public HttpStatusCode ResponseStatusCode { get; set; }

		public int ProxyIndex = 0;
		public string m_szProxySessionID = "";
		public ProxyData m_Proxy = null;  //it will overwrite general CarrierProxy if not null
		public string m_szAPIname = "";

		private string _CarrierCode = "";
		private string _TransactionID = "";
    private string _logAgent = "";
		private string _logFunctionName = "";
    private Authentication _Authentication = null;


		public WebRequester1(string carriercode, string transactionid, bool storeresponse = false, Encoding encoding = null, string agent = "", string functionName = "")
		{
			_CarrierCode = carriercode;
			_TransactionID = transactionid;
			_logAgent = agent;
      _logFunctionName = functionName;
      StoreResponse = storeresponse;
			Referer = "";
			AllowAutoRedirect = true;
			AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
			ContentType = "";
			EncodeFormat = encoding;
			DecodeHtmlResponse = true;
			_Authentication = null;
			StringsToMaskInLogs = null;
			CookieContainerPerDomainCapacity = 20;
			SpecialHeaders = null;
			Accept_Language = "en-US";
			//User_Agent = "Mozilla/5.0 (compatible; MSIE 10.0; Windows NT 6.1; WOW64; Trident/6.0)";
			Accept = "text/javascript, text/html, application/xml, text/xml, */*";
			ResponseHeaders = null;
		}

		private WebRequester1() : this("", "", false) { }

		public void AddtoLastResponse(string szTransactionID, string szResponse)
		{
			try
			{
				if (!StoreResponse || string.IsNullOrWhiteSpace(szResponse))
					return;
				WebFareBaseBook.AddtoLastResponse(szTransactionID, MaskStrings(szResponse));
			}
			catch { }
		}

		public void SetAuthentication(Authentication.Type type, string username, string password)
		{
			_Authentication = new Authentication(type, username, password);
		}

		public void SetAuthentication(Authentication authentication)
		{
			_Authentication = authentication;
		}

		public string GetWebResponse(string Url, int Timeout)
		{
			CookieCollection cookies = null;
			return SEND(Url, Timeout, Send.GET, ref cookies, null, "", CancellationToken.None);
		}


		public enum Send
		{
			GET = 0,
			POST = 1,
			PUT = 2,
			DELETE = 3
		}

		public string SEND(string Url, int Timeout, Send Sendmode, ref CookieCollection Cookies, object Param = null, string LogFile = "")
		{
			return SEND(Url, Timeout, Sendmode, ref Cookies, Param, LogFile, CancellationToken.None);
		}
		public string SEND(string Url, int Timeout, Send Sendmode, ref CookieCollection Cookies, object Param, string LogFile, CancellationToken Cancellationtoken)
		{
      System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
      sw.Start();
      try
      {
				ResponseHeaders = null;
				LogFile = InitLogFile(LogFile);

#if DEBUG
				Console.WriteLine(DateTime.Now.ToLongTimeString() + " SENDING: " + _logFunctionName + " " + Url);
#endif

				void dwDumpCookies(StringBuilder log, CookieCollection cookiescoll)
				{
					try
					{
						if (cookiescoll != null && cookiescoll.Count > 0)
						{
							log.AppendLine("\t<Cookies desc=\"Name:Value, Domain, Path, Expires, Secure, HttpOnly\">");
							foreach (Cookie c in cookiescoll)
							{
								if (c == null)
									continue;
								log.AppendFormat("\t\t{0}: {1}, {2}, {3}, {4}, {5}, {6}{7}", c.Name ?? "", c.Value ?? "", c.Domain ?? "", c.Path ?? "", c.Expires == null ? "" : c.Expires.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture), c.Secure ? "Secure" : "", c.HttpOnly ? "HttpOnly" : "", Environment.NewLine);
							}
              log.AppendLine("\t</Cookies>");
            }
          }
					catch { }
				}

				var cookiescontainer = new CookieContainer(300, CookieContainerPerDomainCapacity, 4096);
				if (Cookies != null)
					cookiescontainer.Add(Cookies);

				ProxyData proxy = m_Proxy;
				if (string.IsNullOrWhiteSpace(m_Proxy?.ProxyAddress))
					proxy = WebFareProxy.GetProxyData(_CarrierCode, ProxyIndex);
        bool useproxy = !string.IsNullOrWhiteSpace(proxy?.ProxyAddress);
				WebProxy msproxy = null;
				if (useproxy)
				{
					//prepare for netnut proxy
					string szTempProxySessionID = string.IsNullOrWhiteSpace(m_szProxySessionID) ? "" : m_szProxySessionID;
					msproxy = new WebProxy(proxy.ProxyAddress.Replace("#SESSIONID#", szTempProxySessionID));
					if (!string.IsNullOrWhiteSpace(proxy.ProxyUser))
						msproxy.Credentials = new NetworkCredential(proxy.ProxyUser.Replace("#SESSIONID#", szTempProxySessionID), proxy.ProxyPassword);
				}

				using (HttpClientHandler handler = new HttpClientHandler
				{
					UseCookies = true,
					CookieContainer = cookiescontainer,
					AllowAutoRedirect = AllowAutoRedirect,
					AutomaticDecompression = AutomaticDecompression,
					Proxy = msproxy,
					UseProxy = useproxy,
					MaxRequestContentBufferSize = int.MaxValue
					//ClientCertificateOptions
					//Credentials
					//MaxAutomaticRedirections                    
					//PreAuthenticate
					//UseDefaultCredentials
				})

				using (HttpClient client = new HttpClient(handler))
				{
					if (SpecialHeaders != null)
					{
						foreach (var sh in SpecialHeaders)
							if (!sh.Equals(default(KeyValuePair<string, IEnumerable<string>>)) && !string.IsNullOrWhiteSpace(sh.Key) && sh.Value != null)
								client.DefaultRequestHeaders.TryAddWithoutValidation(sh.Key, sh.Value);
					}
          client.DefaultRequestHeaders.ExpectContinue = false;
					client.DefaultRequestHeaders.Accept.Clear();
					if (!string.IsNullOrWhiteSpace(Accept))
					{
						string[] accepts = Accept.Split(new char[] { ',' });
						if (accepts != null && accepts.Length > 0)
							foreach (string a in accepts)
								if (!string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(a.Trim()))
									client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(a.Trim()));
					}

					if (!string.IsNullOrWhiteSpace(Accept_Language))
						client.DefaultRequestHeaders.Add("Accept-Language", new string[] { Accept_Language });

					if (!string.IsNullOrWhiteSpace(User_Agent))
						client.DefaultRequestHeaders.Add("User-Agent", new string[] { User_Agent });

					if (AutomaticDecompression != DecompressionMethods.None)
						client.DefaultRequestHeaders.Add("Accept-Encoding", new string[] { AutomaticDecompression.ToString().ToLower() });

					if (EncodeFormat != null)
						client.DefaultRequestHeaders.AcceptCharset.Add(new StringWithQualityHeaderValue(EncodeFormat.WebName)); //"utf-8"

					if (!string.IsNullOrWhiteSpace(Referer))
						client.DefaultRequestHeaders.Referrer = new Uri(Referer);

					client.Timeout = TimeSpan.FromSeconds(Timeout);

					if (_Authentication != null)
					{
						if (_Authentication.AuthenticationType == Authentication.Type.BasicAuthentication)
							client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
									"Basic",
									Convert.ToBase64String(Encoding.ASCII.GetBytes(string.Format("{0}:{1}", _Authentication.Username, _Authentication.Password))));

						else if (_Authentication.AuthenticationType == Authentication.Type.DigestAuthentication)
						{
							CredentialCache credentialCache = new CredentialCache();
							credentialCache.Add(
								new Uri((new Uri(Url)).GetLeftPart(UriPartial.Authority)),
								"Digest",
								new NetworkCredential(_Authentication.Username, _Authentication.Password));
							handler.Credentials = credentialCache;
						}

						else if (_Authentication.AuthenticationType == Authentication.Type.Token)
						{
							client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(_Authentication.TokenName, _Authentication.TokenValue);
						}
					}
					string Body = ContentType != "MultiPart" ? Param as string : "";
					if (ContentType == "MultiPart")
					{
						foreach (var p in Param as MultipartFormDataContent)
						{
							try
							{
								Task<String> stringContentsTask = p.ReadAsStringAsync();
								string name = p.Headers.First(x => x.Value.First().Contains("name=")).Value.First();
								Body += Regex.Split(name, @"name=.(.+).")[1] + "=" + stringContentsTask.Result + "&";
							}
							catch { }
						}
					}

					if (!string.IsNullOrWhiteSpace(LogFile))
					{
						string decodedUrl = Url.Contains("%") ? " urlDecoded=\"" + MaskStrings(System.Web.HttpUtility.UrlDecode(Url)) + "\"" : "";
						string sproxy = useproxy ? " proxy=\"" + proxy.ProxyAddress + "\"" : "";
						string sproxyuser = !string.IsNullOrWhiteSpace(proxy?.ProxyUser) ? " proxyUser=\"" + ((NetworkCredential)msproxy.Credentials).UserName + "\"" : "";
            string scontent = string.IsNullOrEmpty(ContentType) ? "application/x-www-form-urlencoded" : ContentType;

						StringBuilder log = new StringBuilder($"{m_szAPIname}HttpClient req:{Environment.NewLine}");
						log.AppendLine("<HttpClient_RQ>");
            log.AppendLine($"\t<Host method=\"{Enum.GetName(typeof(Send), Sendmode)}\" url=\"{MaskStrings(Url)}\"{decodedUrl}{sproxy}{sproxyuser} />");
						log.AppendLine("\t<Headers>");
            foreach (var header in client.DefaultRequestHeaders)
              log.AppendLine($"\t\t{header.Key}: {MaskStrings((header.Value == null) ? "" : header.Value.Aggregate((s1, s2) => s1 + "," + s2))}");
            if (!string.IsNullOrEmpty(scontent) || Sendmode != Send.GET)
              log.AppendLine($"\t\tContent-Type: {scontent}");
            log.AppendLine("\t</Headers>");
            dwDumpCookies(log, handler == null || handler.CookieContainer == null ? null : handler.CookieContainer.GetCookies(new Uri(Url)));
						if (Sendmode != Send.GET)
						{
							log.AppendLine("\t<Request>");
							if (!string.IsNullOrEmpty(Body))
								log.AppendLine(MaskStrings(Body));
							log.AppendLine("\t</Request>");
							if (!string.IsNullOrWhiteSpace(Body) && Body.Contains("%"))
							{
								log.AppendLine("\t<DecodedRequest>");
								log.AppendLine(MaskStrings(System.Web.HttpUtility.UrlDecode(Url)));
								log.AppendLine("\t</DecodedRequest>");
							}
						}
            log.AppendLine("</HttpClient_RQ>");
            LogWriter.AddToLog(LogFile, log.ToString());
					}

					using (HttpResponseMessage response = CreateTask(client, Url, Sendmode, Param, Cancellationtoken).Result)
					{
						if (Cookies == null)
							Cookies = new CookieCollection();
						//                        Cookies.Add(cookiescontainer.GetCookies(new Uri(Url)));
						Cookies = GetAllCookies(cookiescontainer);

						try
						{
							ResponseUri = response.RequestMessage.RequestUri.ToString();
						}
						catch { }

						StringBuilder log = new StringBuilder();

            try
						{
							ResponseHeaders = response.Headers;
							ResponseStatusCode = response.StatusCode;

							if (!string.IsNullOrWhiteSpace(LogFile))
							{
                log.AppendLine($"{m_szAPIname}HttpClient res:");
                log.AppendLine("<HttpClient_RS>");
                log.AppendLine($"\t<ResponseStatusCode value=\"{(int)ResponseStatusCode}\" desc=\"{ResponseStatusCode}\" />");
								if (!string.IsNullOrEmpty(ResponseUri) && ResponseUri != Url)
									log.AppendLine($"\t<ResponseUri url=\"{ResponseUri}\" />");
                log.AppendLine("\t<Headers>");
                foreach (var header in response.Headers)
									log.AppendFormat("\t\t{1}: {2}{0}", Environment.NewLine, header.Key ?? "",
											MaskStrings((header.Value == null) ? "" : (header.Value.Count() < 2 ? header.Value.Aggregate((s1, s2) => s1 + "," + s2) : header.Value.Aggregate((s1, s2) => s1 + Environment.NewLine + "\t\t " + s2))));
                log.AppendLine("\t</Headers>");
                dwDumpCookies(log, Cookies);
							}
						}
						catch { }

						using (System.IO.Stream stream = Task.Run(() => response.Content.ReadAsStreamAsync()).Result)
						{
							System.IO.StreamReader reader = new System.IO.StreamReader(stream);
							string szContent = reader.ReadToEnd();
							if (DecodeHtmlResponse) 
								szContent = System.Web.HttpUtility.HtmlDecode(szContent);
							sw.Stop();

							try
							{
								if (!string.IsNullOrWhiteSpace(LogFile))
								{
                  log.AppendLine($"\t<Response EllapsedTime=\"{sw.ElapsedMilliseconds}ms\">");
                  log.AppendLine(string.IsNullOrEmpty(szContent) ? "(NO RESULT RECEIVED): " + MaskStrings(Url) : szContent);
									log.AppendLine($"\t</Response>");
									log.AppendLine($"</HttpClient_RS>");
									LogWriter.AddToLog(LogFile, log.ToString());
								}
							}
							catch { }

							if (StoreResponse)
								AddtoLastResponse(_TransactionID, szContent);
#if DEBUG
							Console.WriteLine(DateTime.Now.ToLongTimeString() + " RECEIVING: " + _logFunctionName + " " + Url);
#endif
							return szContent;
						}
					}
				}
			}
			catch (Exception ex)
			{
#if DEBUG
				Console.WriteLine(DateTime.Now.ToLongTimeString() + " EXCEPION RECEIVING: " + Url);
#endif
				if (!string.IsNullOrWhiteSpace(LogFile))
					LogWriter.AddToLog(LogFile, "EXCEPTION IN WEBREQUESTER SEND: " + ex.Message + (ex.InnerException == null || string.IsNullOrWhiteSpace(ex.InnerException.Message) ? "" : ": " + ex.InnerException) + ", " + MaskStrings(Url) + "\n");
			}
			return "";
		}

		private Task<HttpResponseMessage> CreateTask(HttpClient client, string Url, Send Sendmode, object Param, CancellationToken Cancellationtoken)
		{
			string contentType = string.IsNullOrWhiteSpace(ContentType) ? "application/x-www-form-urlencoded" : ContentType;

            var content = new StringContent(Param == null ? "" : Param as string);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

			switch (Sendmode)
			{
				case Send.POST:
					return Task.Run(() => client.PostAsync(Url,
													contentType == "MultiPart" ? Param as MultipartFormDataContent :
                                content as HttpContent,
													Cancellationtoken));

				case Send.PUT:
					return Task.Run(() => client.PutAsync(Url,
													contentType == "MultiPart" ? Param as MultipartFormDataContent :
                                content as HttpContent,
													Cancellationtoken));

				case Send.DELETE:
                    {
                        HttpRequestMessage requestMessage = new HttpRequestMessage(HttpMethod.Delete, Url) { Content = content };
                        return Task.Run(() => client.SendAsync(requestMessage, Cancellationtoken));
                    }

                default:
					return Task.Run(() => client.GetAsync(Url, Cancellationtoken));
			}
		}

		private string MaskStrings(string szInput)
		{
			if (StringsToMaskInLogs == null || string.IsNullOrWhiteSpace(szInput))
				return szInput;
			else
			{
				string szTempInput = szInput;
				foreach (string szKey in StringsToMaskInLogs)
				{
					if (string.IsNullOrWhiteSpace(szKey))
						continue;
					string szMask = "";
					szMask = szMask.PadRight(szKey.Length, 'X');
					szTempInput = szTempInput.Replace(szKey, szMask);
				}
				return szTempInput;
			}
		}


		public void AddToSpecialHeaders(string key, string value)
		{
			AddToSpecialHeaders(key, new string[] { value });
		}

		public void AddToSpecialHeaders(string key, string[] values)
		{
			if (string.IsNullOrWhiteSpace(key))
				return;

			try
			{
				if (SpecialHeaders == null && values != null)
					SpecialHeaders = new Dictionary<string, IEnumerable<string>>();

				if (values != null)
				{
					if (((Dictionary<string, IEnumerable<string>>)SpecialHeaders).ContainsKey(key))
						((Dictionary<string, IEnumerable<string>>)SpecialHeaders).Remove(key);
					((Dictionary<string, IEnumerable<string>>)SpecialHeaders).Add(key, values);  //Add new value
				}
				else
					((Dictionary<string, IEnumerable<string>>)SpecialHeaders).Remove(key);    //Delete
			}
			catch
			{
			}
		}


		public CookieCollection GetAllCookies(CookieContainer c)
		{
			CookieCollection ccol = new CookieCollection();
			Hashtable k = (Hashtable)c.GetType().GetField("m_domainTable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(c);
			foreach (DictionaryEntry element in k)
			{
				SortedList l = (SortedList)element.Value.GetType().GetField("m_list", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(element.Value);
				foreach (var e in l)
				{
					var cl = (CookieCollection)((DictionaryEntry)e).Value;
					foreach (Cookie fc in cl)
					{
						ccol.Add(fc);
					}
				}
			}
			return ccol;
		}


		public virtual string InitLogFile(string logFile)
		{
			if (string.IsNullOrWhiteSpace(logFile) || logFile.Length < 6)
			{
				if (LogWriter.IsTraceEnabled(_CarrierCode))
					logFile = _CarrierCode + (StoreResponse ? "|Info|" : "|Debug|") + _logAgent + "|" + _TransactionID + "|" + _logFunctionName;
			}
			return logFile;
		}
	}
}