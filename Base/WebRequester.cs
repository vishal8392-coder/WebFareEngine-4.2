//==============================================================================================================
//
//   Version    Date         Author      Comment
//   -----------------------------------------------------------------------------------------------------------
//
//   4.2.0.13   2020-09-01   IP          Update User-Agent
//   4.0.0.12   2020-02-20   IP          netnut sticky IPs changed
//   4.0.0.11   2018-11-14   IP          User_Agent changed from static
//                                       User_Agent array removed
//                                       ChangeUserAgent function removed
//   4.0.0.10   2018-09-25   IP          Log proxy in request header
//                                       option of direct overwrite of proxyhandling with m_Proxy (because of sessions and dns resolving in netnut)
//                                       session handling was actualized with netnut sticky IP
//                                       user-agent was set to chrome 69
//   4.0.0.9    2018-01-11   AK          Integrated multiply proxy handling
//   4.0.0.8    2017-09-21   IP          default UserAgent and UserAgent array was updated with newer user agent versions
//                                       m_bAutoDecompression default value is true
//   4.0.0.7    2017-01-24   IP          default UserAgent and UserAgent array was updated with newer user agent versions
//   4.0.0.6    2016-11-23   IP          m_szProxySessionID. Proxy session handling
//   4.0.0.5    2016-11-21   EW          Cookie creation try-catch block added
//   4.0.0.4    2016-11-11   IP          implementing ProxyUser and ProxyPassword, UserAgent rotation
//   4.0.0.3    2016-10-21   MB          in FillWebResults added: if (!ResponseHeader.ContainsKey(webresp.Headers.Keys[h]))
//   4.0.0.2    2016-06-29   IP          remove VERSION define, it is compatible with 3.0 and 4.0
//   4.0.0.1    2016-06-20   EW          m_keepAlive was added
//   4.0.0.0    2016-06-13   AK          First release for WFE 4.0,  security protokoll settings removed                           
//==============================================================================================================


using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.IO;
using LogFileWriter;
using System.Threading;
using System.Text.RegularExpressions;
using System.Reflection;


namespace WebFarePlugin
{

	#region Helper classes for Security

	//to store the last response for failed booking response
	public class LastResponse
	{
		public string szTransactionID;
		public string szResponse;

		public LastResponse()
		{
			szTransactionID = "";
			szResponse = "";
		}
		public LastResponse(string pTransactionID, string pResponse)
		{
			szTransactionID = pTransactionID;
			szResponse = pResponse;
		}
	}
	#endregion

	/// <summary> 
	/// Class to perform a single request in the web
	/// </summary>
	public class WebRequester
	{
		public WebRequester(string szEncoding, string szCarrierCode, string TransactionID, bool bStoreLastResp)
		{
			m_szEncodeFormat = szEncoding;
			m_szCarrierCode = szCarrierCode;
			m_TransactionID = TransactionID;
			StoreResponse = bStoreLastResp;
		}

		public WebRequester(string szEncoding, string szCarrierCode, string TransactionID)
		{
			m_szEncodeFormat = szEncoding;
			m_szCarrierCode = szCarrierCode;
			m_TransactionID = TransactionID;
		}

		public WebRequester(string szCarrierCode, string TransactionID)
		{
			m_szCarrierCode = szCarrierCode;
			m_TransactionID = TransactionID;
		}

		public WebRequester(string szEncoding)
		{
			m_szEncodeFormat = szEncoding;
		}

		public WebRequester()
		{
		}


		#region Public members with default values
		// Encode format of the page
		// public string m_szEncodeFormat	= "iso-8859-1";
		public string m_szEncodeFormat = "windows-1252";
		public string m_szContentType = "";
		public string m_szAccept = "";
		public bool m_keepAlive = false;

		// Number of retries
		public int m_nRetryCount = 1;

		public string m_szCarrierCode = "";
		public string m_TransactionID = "";
		public string m_szProxySessionID = "";
		public ProxyData m_Proxy = null;  //it will overwrite general CarrierProxy if not null

		/// <summary>
		/// The strings in the array were masked in the log of the POST parameters
		/// </summary>
		public string[] m_StringsToMaskInLogs = null;
		public SortedList m_AddToHeader = new SortedList();
		public bool m_bSplitReferer = true;
		public bool m_bAutoDecompression = true;

		public bool StoreResponse = false;
		public Dictionary<string, string> ResponseHeader = new Dictionary<string, string>();
		public HttpStatusCode StatusCode;
		/// <summary>
		/// Response string is empty, if StatusCode is not OK (default behaviour)
		/// </summary>
		public bool m_bEmptyResponseIfFailed = true;

		public string User_Agent { get; set; } = "Mozilla/5.0 (Windows NT 10.0; WOW64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/85.0.4183.83 Safari/537.36";

		public int ProxyIndex = 0;

		#endregion

		/// <summary>
		/// Masks the strings m_StringsToMaskInLogs in szInput with "X" chars. e.g.: CreditCard number.
		/// </summary>
		#region Private functions for synchronous calls

		private string MaskStrings(string szInput)
		{
			if ((m_StringsToMaskInLogs == null) || (szInput == null) || (szInput == ""))
				return szInput;
			else
			{
				string szTempInput = szInput;
				foreach (string szKey in m_StringsToMaskInLogs)
				{
					if ((szKey == null) || (szKey == ""))
						continue;
					string szMask = "";
					szMask = szMask.PadRight(szKey.Length, 'X');
					szTempInput = szTempInput.Replace(szKey, szMask);
				}
				return szTempInput;
			}
		}

		/// <summary>
		/// Getting the cookie list from the response Headers
		/// </summary>
		/// <param name="CookieList">ref to a list of cookies</param>
		/// <param name="RespHeaders">List of headers from a WebResponse</param>
		/// <param name="szUrl">Url of the response</param>
		static private void GetCookieList(ref CookieCollection CookieList, WebHeaderCollection RespHeaders, string szUrl)
		{
			// Getting the cookielist
			if ((RespHeaders != null) && (RespHeaders.Get("Set-Cookie") != null))
			{
				if (CookieList == null)
					CookieList = new CookieCollection();

				// Splitter for each cookie
				char[] cSplitCookie = new char[2] { ';', ',' };
				// Splitter for the 3 parts of a cookie
				char[] cSplitParts = new char[1] { ';' };
				// Splitter for Name and Value of a cookie
				char[] cSplitNameValue = new char[1] { '=' };

				// getting all cookies into a list
				string[] AllCookies = RespHeaders.Get("Set-Cookie").Split(cSplitCookie);
				string[] SingleCookie = null;
				string[] NameValue = null;
				Cookie NewCookie = null;

				foreach (string szCookie in AllCookies)
				{
					// Splitting the single cookie into its parts
					SingleCookie = szCookie.Split(cSplitParts);
					// Splitting the first part into name and value
					// e.g.: Apache=212.19.51.190.343491074706704601; path=/; domain=.germanwings.com
					NameValue = SingleCookie[0].Trim().Split(cSplitNameValue, 2);

					if (NameValue.Length > 1)
					{
						NewCookie = null;

						// Stepping through the old ones
						foreach (Cookie OldCookie in CookieList)
						{
							if (string.Compare(OldCookie.Name, NameValue[0]) == 0)
							{
								// Cookie is just updated if at all, but not a new one
								NewCookie = OldCookie;
								// Update the existing cookie
								NewCookie.Value = NameValue[1];
							}
						}

						if (NewCookie == null)
						{
							try
							{
								// It's a new cookie, so create it
								NewCookie = new Cookie(NameValue[0], NameValue[1]);

								// Setting the cookie path
								if (SingleCookie.Length > 1)
								{
									NameValue = SingleCookie[1].Trim().Split(cSplitNameValue, 2);
									NewCookie.Path = NameValue[1];
								}
								else
									NewCookie.Path = "/";

								// Setting the cookie domain
								if (SingleCookie.Length > 2)
								{
									NameValue = SingleCookie[2].Trim().Split(cSplitNameValue, 2);
									NewCookie.Domain = NameValue[1];
								}
								else
								{
									// getting the domain out of the request url                                
									NewCookie.Domain = szUrl.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries)[1];
									int p = NewCookie.Domain.IndexOf(".");
									if (p >= 0 && p != NewCookie.Domain.LastIndexOf("."))
										NewCookie.Domain = NewCookie.Domain.Substring(p);
								}

								// Add the new cookie to the list
								CookieList.Add(NewCookie);
							}
							catch { };
						}
					}
				}
			}
		}


		/// <summary>
		/// 
		/// </summary>
		/// <param name="szCarrierUrl"></param>
		/// <param name="bSecure"></param>
		/// <param name="szReferer"></param>
		/// <param name="szReqStart"></param>
		/// <param name="RefererSplit"></param>
		/// <returns></returns>
		static private string BuildUrl(string szCarrierUrl, bool bSecure, bool bRefererSplit, ref string szReferer, ref string szReqStart, out string[] RefererSplit)
		{
			RefererSplit = null;

			// The splitter neccessary to split the parameter from the url
			char[] cSplit = new char[1] { '?' };

			// Building the referer out of the http or https and the start of the www
			if (!string.IsNullOrWhiteSpace(szReferer))
			{
				StringBuilder Referer = new StringBuilder("");

				if (!string.IsNullOrWhiteSpace(szReqStart))
				{
					Referer.Append(bSecure ? "https://" : "http://");
					Referer.Append(szReqStart);
					Referer.Append(szReferer.Remove(0, szReferer.IndexOf(".")));
				}
				else
				{
					if (szReferer != null && szReferer.ToLower().IndexOf("http") != 0)
						Referer.Append(bSecure ? "https://" : "http://");
					Referer.Append(szReferer);
				}

				szReferer = Referer.ToString();

				if (bRefererSplit)
					RefererSplit = szReferer.Split(cSplit);
				else
					RefererSplit = new string[] { szReferer };
			}
			else
				RefererSplit = new string[1] { "" };

			// setting the url
			StringBuilder Url = new StringBuilder("");

			// Set if we were rerouted to a different server
			if (!string.IsNullOrWhiteSpace(szReqStart))
			{
				Url.Append(bSecure ? "https://" : "http://");
				Url.Append(szReqStart);
				Url.Append(szCarrierUrl.Remove(0, szCarrierUrl.IndexOf(".")));
			}
			else
			{
				if (szCarrierUrl != null && szCarrierUrl.ToLower().IndexOf("http") != 0)
					Url.Append(bSecure ? "https://" : "http://");
				Url.Append(szCarrierUrl);
			}

			return Url.ToString();
		}

		/// <summary>
		/// if requested, store the last response
		/// </summary>
		/// <param name="szTransactionID"></param>
		/// <param name="szResponse"></param>
		public void AddtoLastResponse(string szTransactionID, string szResponse)
		{
			if (!StoreResponse || string.IsNullOrWhiteSpace(szResponse))
				return;
			WebFareBaseBook.AddtoLastResponse(szTransactionID, MaskStrings(szResponse));
		}

		/// <summary>
		/// Function which creates the web request
		/// </summary>
		/// <param name="szCarrierUrl">url to sent the request</param>
		/// <param name="nTimeout">Timeout of the single request</param>
		/// <param name="bSecure">If the request should be done one ssl or not</param>
		/// <param name="CookieList">A list of cookies</param>
		/// <param name="szReqStart">The start of the request (e.g.: www or www32) for loadbalancing</param>
		/// <param name="szReferer">Referer of the last request</param>
		/// <param name="szLog">If this parameter is not empty a logile will be written with this name</param>
		/// <param name="szMethod">Either GET or POST</param>
		/// <returns>A webrequest object prepared with these parameter</returns>
		private HttpWebRequest CreateWebRequest(string szCarrierUrl, int nTimeout, bool bSecure, CookieCollection CookieList, string szReqStart, string szReferer, string szLog, string szMethod, int nMode, bool bAllowRedirect, string szBody)
		{
			HttpWebRequest webreq = null;
			string[] RefererSplit = null;
			ResponseHeader.Clear();
			StatusCode = HttpStatusCode.OK;

			string szUrl = BuildUrl(szCarrierUrl, bSecure, m_bSplitReferer, ref szReferer, ref szReqStart, out RefererSplit);

			// Creating the web request
			webreq = (HttpWebRequest)WebRequest.Create(szUrl);
			ProxyData proxy = m_Proxy;
			if (string.IsNullOrWhiteSpace(m_Proxy?.ProxyAddress))
				proxy = WebFareProxy.GetProxyData(m_szCarrierCode, ProxyIndex);
			if (!string.IsNullOrWhiteSpace(proxy?.ProxyAddress))
			{
				//prepare for netnut proxy
				string szTempProxySessionID = /*string.IsNullOrWhiteSpace(m_szProxySessionID) ? ((new Random()).Next() % 256).ToString() :*/ string.IsNullOrWhiteSpace(m_szProxySessionID) ? "" : m_szProxySessionID;
				webreq.Proxy = new WebProxy(proxy.ProxyAddress.Replace("#SESSIONID#", szTempProxySessionID));
				if (!string.IsNullOrWhiteSpace(proxy.ProxyUser))
					webreq.Proxy.Credentials = new NetworkCredential(proxy.ProxyUser.Replace("#SESSIONID#", szTempProxySessionID), proxy.ProxyPassword);
			}

			if (m_szContentType != "")
				webreq.ContentType = m_szContentType;
			else if ((szMethod == "POST") && ((nMode == 2) || (nMode == 3)))
				webreq.ContentType = "application/x-www-form-urlencoded";

			#region Setting the cookies
			if (CookieList != null)
			{
				webreq.CookieContainer = new CookieContainer();
				webreq.CookieContainer.PerDomainCapacity = 100;
				foreach (Cookie sentcookie in CookieList)
				{
					if (sentcookie.Name.ToUpper() == "PATH" || sentcookie.Name.ToUpper() == "EXPIRES" || sentcookie.Name.ToUpper() == "HTTPONLY" || sentcookie.Name.ToUpper() == "DOMAIN" || sentcookie.Name.ToUpper() == "MAX-AGE")
						continue;
					webreq.CookieContainer.Add(sentcookie);
				}
				//webreq.CookieContainer.Add( CookieList );

				if (szLog != "")
				{
					foreach (Cookie c in CookieList)
						LogWriter.AddToLog(szLog, "Cookie: " + c.ToString());
				}
			}
			#endregion

			#region Request Headers
			// Setting the header
			webreq.Referer = RefererSplit[0];
			webreq.UserAgent = User_Agent;
			// webreq.Accept = "application/vnd.ms-powerpoint, application/vnd.ms-excel, application/msword, application/x-shockwave-flash, */*";
			webreq.Accept = m_szAccept == "" ? "*/*" : m_szAccept;
			webreq.KeepAlive = true;
			webreq.AllowAutoRedirect = bAllowRedirect;
			webreq.Method = szMethod;
			webreq.Timeout = nTimeout * 1000;  // Setting the timeout in milliseconds
			webreq.ReadWriteTimeout = webreq.Timeout;

			webreq.UnsafeAuthenticatedConnectionSharing = true;
			webreq.Pipelined = true;
			if (m_bAutoDecompression)
				webreq.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
			webreq.Headers.Add("Accept-Language", "en-us,en;q=0.5");
			webreq.ServicePoint.Expect100Continue = false;
			//      System.Net.ServicePointManager.Expect100Continue = false; 


			if (m_keepAlive)
			{
				var sp = webreq.ServicePoint;
				var prop = sp.GetType().GetProperty("HttpBehaviour", BindingFlags.Instance | BindingFlags.NonPublic);
				prop.SetValue(sp, (byte)0, null);
			}

			for (int i = 0; i < m_AddToHeader.Count; i++)
				webreq.Headers.Add((string)m_AddToHeader.GetKey(i), (string)m_AddToHeader.GetByIndex(i));


			if (bSecure)
			{

			}

			if (szLog != "")
			{
				LogWriter.AddToLog(szLog, "Referer: " + MaskStrings(webreq.Referer));
				LogWriter.AddToLog(szLog, "User/Agent: " + webreq.UserAgent);
				LogWriter.AddToLog(szLog, "Accept: " + webreq.Accept);
				LogWriter.AddToLog(szLog, "Timeout: " + webreq.Timeout.ToString() + " ms");
				LogWriter.AddToLog(szLog, "Method: " + webreq.Method);
				LogWriter.AddToLog(szLog, "Proxy: " + (string.IsNullOrWhiteSpace(proxy?.ProxyAddress) ? "" : proxy?.ProxyAddress));
				if (!string.IsNullOrWhiteSpace(proxy?.ProxyUser))
					LogWriter.AddToLog(szLog, "ProxyUser: " + ((NetworkCredential)webreq.Proxy.Credentials).UserName);
			}
			#endregion

			if (szMethod == "POST")
			{
				if ((szBody != null) && (szBody != ""))
				{
					if (szLog != "")
						LogWriter.AddToLog(szLog, "Body: " + MaskStrings(szBody));

					// ASCIIEncoding encoding=new ASCIIEncoding();
					byte[] byte1 = Encoding.UTF8.GetBytes(szBody);
					// Set the content type of the data being posted.
					// Set the content length of the string being posted.
					webreq.ContentLength = byte1.Length;
					Stream newStream = webreq.GetRequestStream();
					newStream.Write(byte1, 0, byte1.Length);
					// Close the Stream object.
					newStream.Close();
				}
				else
					webreq.ContentLength = 0;
			}

			return webreq;
		}


		/// <summary>
		/// The function to retrieve the result from the web
		/// </summary>
		/// <param name="webreq">A webrequest object prepared with the request</param>
		/// <param name="CookieList">REF: A list of cookies</param>
		/// <param name="szReqStart">REF: The start of the request (e.g.: www or www32) for loadbalancing</param>
		/// <param name="szReferer">REF: Referer of the last request</param>
		/// <param name="szLog">If this parameter is not empty a logile will be written with this name</param>
		/// <returns></returns>
		private string FillWebResult(HttpWebRequest webreq, ref CookieCollection CookieList, ref string szReqStart, ref string szReferer, string szLog, ref string szLocation)
		{
			// Receiving the response and storing it into a WebResponse object
			HttpWebResponse webresp = null;
			StreamReader streamread = null;
			string szResult = "";

			try
			{
				string szUrl = webreq.Address.AbsoluteUri;

				// Creating the response stream
				webresp = (HttpWebResponse)webreq.GetResponse();

				// Check if we were rerouted to a different server
				if (szUrl != webreq.Address.AbsoluteUri)
				{
					string szCheck = webreq.Address.AbsoluteUri;
					int nStart = szCheck.IndexOf("://") + 3;
					int nEnd = szCheck.IndexOf(".");

					szReqStart = szCheck.Substring(nStart, nEnd - nStart);
				}

				// getting the referer for the last request
				szReferer = webresp.ResponseUri.AbsoluteUri;
				if (szLog != "")
					LogWriter.AddToLog(szLog, "Response-Referer: " + MaskStrings(szReferer));

				// Getting the cookielist
				GetCookieList(ref CookieList, webresp.Headers, szUrl);

				for (int h = 0; h < webresp.Headers.Count; h++)
				{
					if (!ResponseHeader.ContainsKey(webresp.Headers.Keys[h]))
						ResponseHeader.Add(webresp.Headers.Keys[h], webresp.Headers[h]);

					if (webresp.Headers.Keys[h].ToLower().IndexOf("location") != -1)
					{
						szLocation = webresp.Headers[h];
						szLocation = Regex.Replace(szLocation, "http[s]?://", "");
					}
				}

				if (szLog != "")
				{
					for (int h = 0; h < webresp.Headers.Count; h++)
						LogWriter.AddToLog(szLog, "Response-Header " + webresp.Headers.Keys[h] + ": " + MaskStrings(webresp.Headers[h]));
				}

				#region Converting the response into a string

				// Setting the encoding format
				Encoding encode = System.Text.Encoding.GetEncoding(m_szEncodeFormat);

				// Creating a streamreader and storing the result of the webresponse,
				// encoded by the given format
				streamread = new StreamReader(webresp.GetResponseStream(), encode);
				// Filling the stream into the result string
				szResult = streamread.ReadToEnd();

				//adding the response to a storage, so if booking fails it will be available
				AddtoLastResponse(m_TransactionID, szResult);

				// Closing the stream
				#endregion

				// Closing the response
			}
			finally
			{
				if (streamread != null)
					streamread.Close();
				if (webresp != null)
					webresp.Close();
			}

			return szResult;
		}


		/// <summary>
		/// This is the only one single request without retry
		/// </summary>
		/// <param name="szCarrierUrl">url to sent the request</param>
		/// <param name="nTimeout">Timeout of the single request</param>
		/// <param name="nCount">Retry counter</param>
		/// <param name="bSecure">If the request should be done one ssl or not</param>
		/// <param name="CookieList">A reference to a list of cookies</param>
		/// <param name="szRequestStart">REF: The start of the request (e.g.: www or www32) for loadbalancing</param>
		/// <param name="szReferer">REF: Referer of the last request</param>
		/// <param name="szLog">If this parameter is not empty a logile will be written with this name</param>
		/// <param name="szMethod">Either GET or POST</param>
		/// <returns>The response of the web as string</returns>
		private string StartSingleRequest(string szCarrierUrl, int nTimeout, int nCount, bool bSecure, ref CookieCollection CookieList, ref string szReqStart, ref string szReferer, string szLog, string szMethod, int nMode, bool bAllowRedirect, string szBody, ref string szLocation)
		{
#if DEBUG
			if (szCarrierUrl.Length > 20)
				Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire: WebRequest:  " + szCarrierUrl.Substring(0, 20));
			else
				Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire: WebRequest:  " + szCarrierUrl);
#endif
			string szResult = "";
			string szExRes = "";

			if (szLog != "")
			{
				LogWriter.AddToLog(szLog, "*** START REQUEST ***********************************************");
				LogWriter.AddToLog(szLog, "Requested URL: " + MaskStrings(szCarrierUrl));
			}

			try
			{
				HttpWebRequest webreq = CreateWebRequest(szCarrierUrl, nTimeout, bSecure, CookieList, szReqStart, szReferer, szLog, szMethod, nMode, bAllowRedirect, szBody);

				try
				{
					szResult = FillWebResult(webreq, ref CookieList, ref szReqStart, ref szReferer, szLog, ref szLocation);
				}
				catch (WebException e)
				{
					if (!m_bEmptyResponseIfFailed)
					{
						using (WebResponse response = e.Response)
						{
							HttpWebResponse httpResponse = (HttpWebResponse)response;
							try
							{
								StatusCode = httpResponse.StatusCode;
								using (Stream data = response.GetResponseStream())
								using (var reader = new StreamReader(data))
								{
									szExRes = reader.ReadToEnd();
								}
							}
							catch
							{
							}
						}
					}
					throw;
				}

				#region Errorhandling
				if ((nMode != 1) && (nMode != 3) && (szResult.ToLower().IndexOf("</html>") < 0) && (szResult.ToLower().IndexOf("</body>") < 0))
				{
					szResult = "";

					if (szLog != "")
						LogWriter.AddToLog(szLog, "(Try #" + nCount.ToString() + "-Invalid response end): " + MaskStrings(szCarrierUrl));
#if DEBUG
					if (szCarrierUrl.Length > 20)
						Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire (Try #" + nCount.ToString() + "-Invalid response end): " + MaskStrings(szCarrierUrl.Substring(0, 20)) + "...");
					else
						Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire (Try #" + nCount.ToString() + "-Invalid response end): " + MaskStrings(szCarrierUrl) + "...");
#endif
				}
				#endregion
			}
			catch (ThreadAbortException Ex)
			{
				throw Ex;
			}
			catch (Exception ex)
			{
#if DEBUG
				// Writing the error and the text
				if (szCarrierUrl.Length > 20)
					Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire (Try #" + nCount.ToString() + "): " + MaskStrings(szCarrierUrl.Substring(0, 20)) + "...");
				else
					Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire (Try #" + nCount.ToString() + "): " + MaskStrings(szCarrierUrl) + "...");
				Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire (Try #" + nCount.ToString() + "): " + ex.ToString());
#endif
				if (szLog != "")
					LogWriter.AddToLog(szLog, "(Try #" + nCount.ToString() + "): " + ex.ToString());

				szResult = szExRes;
				if (!string.IsNullOrWhiteSpace(szExRes))
					AddtoLastResponse(m_TransactionID, szExRes);
			}

#if DEBUG
			if (szCarrierUrl.Length > 20)
				Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire: WebResponse:  " + szCarrierUrl.Substring(0, 20));
			else
				Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire: WebResponse:  " + szCarrierUrl);
#endif

			if (szLog != "")
			{
				LogWriter.AddToLog(szLog, "Response:\r\n" + MaskStrings(szResult));
				LogWriter.AddToLog(szLog, "*** END REQUEST ***********************************************");
			}

			return szResult;
		}

		#endregion

		#region Public functions for the requests
		/// <summary>
		/// The function to retrieve the response of the web with all
		/// error handling.
		/// </summary>
		/// <param name="szCarrierUrl">url to sent the request</param>
		/// <param name="nTimeout">Timeout of the single request</param>
		/// <param name="bSecure">If the request should be done one ssl or not</param>
		/// <param name="CookieList">A reference to a list of cookies</param>
		/// <param name="szRequestStart">REF: The start of the request (e.g.: www or www32) for loadbalancing</param>
		/// <param name="szReferer">REF: Referer of the last request</param>
		/// <param name="szLog">If this parameter is not empty a logile will be written with this name</param>
		/// <param name="szMethod">Either GET or POST</param>
		/// <param name="nMode">Mode of the request</param>
		/// <param name="bAllowRedirect">Setting if redirection is allowed or not</param>
		/// <param name="szBody">Body part of a POST request</param>
		/// <returns>The response of the web as string</returns>
		public string GetWebResponse(string szCarrierUrl, int nTimeout, bool bSecure, ref CookieCollection CookieList, ref string szRequestStart, ref string szReferer, string szLog, string szMethod, int nMode, bool bAllowRedirect, string szBody, ref string szLocation)
		{
			string szResult = "";
			int nTry = 1;

			if (string.IsNullOrWhiteSpace(szLog))
			{
				if (string.IsNullOrWhiteSpace(m_TransactionID))
					m_TransactionID = "<>";

				if (LogWriter.IsTraceEnabled(m_szCarrierCode))
					szLog = m_szCarrierCode + "|Trace|" + m_TransactionID;
			}

			while ((szResult == "") && (nTry <= m_nRetryCount))
			{
				// Sending the request
				// Using synchronous requests, because I encountered too many problems
				// with asynchronous requests in the multi-threaded environment
				// AND it is faster !
				// szResult=StartAsyncRequest(szCarrierUrl, nTimeout, nTry, bSecure, ref CookieList, ref szRequestStart, ref szReferer, szLog, szMethod, nConfirm);
				szResult = StartSingleRequest(szCarrierUrl, nTimeout, nTry, bSecure, ref CookieList, ref szRequestStart, ref szReferer, szLog, szMethod, nMode, bAllowRedirect, szBody, ref szLocation);
				nTry++;
			}

			// Write error if result is still empty
			if (szResult == "")
			{
				if (szLog != "")
					LogWriter.AddToLog(szLog, "(No result received): " + MaskStrings(szCarrierUrl));
#if DEBUG
				Console.WriteLine(DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " WebFareNavitaire (No result received): " + MaskStrings(szCarrierUrl));
#endif
			}

			// Returning result
			return szResult;
		}

		public string GetWebResponse(string szCarrierUrl, int nTimeout, bool bSecure, ref CookieCollection CookieList, ref string szRequestStart, ref string szReferer, string szLog, string szMethod, int nMode, bool bAllowRedirect, string szBody)
		{
			string szLocation = "";

			string szResult = GetWebResponse(szCarrierUrl, nTimeout, bSecure, ref CookieList, ref szRequestStart, ref szReferer, szLog, szMethod, nMode, bAllowRedirect, szBody, ref szLocation);
			if (szResult == null || szResult.Length == 0)
				return szLocation;
			return szResult;
		}

		public string GetWebResponse(string szCarrierUrl, int nTimeout, bool bSecure, ref CookieCollection CookieList, ref string szRequestStart, ref string szReferer, string szLog, string szMethod, int nMode)
		{
			return GetWebResponse(szCarrierUrl, nTimeout, bSecure, ref CookieList, ref szRequestStart, ref szReferer, szLog, szMethod, nMode, true);
		}

		public string GetWebResponse(string szCarrierUrl, int nTimeout, bool bSecure, ref CookieCollection CookieList, ref string szRequestStart, ref string szReferer, string szLog, string szMethod)
		{
			return GetWebResponse(szCarrierUrl, nTimeout, bSecure, ref CookieList, ref szRequestStart, ref szReferer, szLog, szMethod, 0, true);
		}


		/// <summary>
		/// Overloaded function, using default values but without cookies.
		/// </summary>
		/// <param name="szCarrierUrl">url to sent the request</param>
		/// <param name="nTimeout">Timeout of the single request</param>
		/// <returns>The response of the web as string</returns>
		public string GetWebResponse(string szCarrierUrl, int nTimeout)
		{
			CookieCollection CookieList = null;
			string RequestStart = "";
			string Referer = "";

			return GetWebResponse(szCarrierUrl, nTimeout, false, ref CookieList, ref RequestStart, ref Referer, "", "GET");
		}

		/// <summary>
		/// Overloaded function without splitted body and request part.
		/// </summary>
		public string GetWebResponse(string szCarrierUrl, int nTimeout, bool bSecure, ref CookieCollection CookieList, ref string szRequestStart, ref string szReferer, string szLog, string szMethod, int nMode, bool bAllowRedirect)
		{
			string szBody = "";

			// Creating the web request
			if (szMethod == "POST")
			{
				// Splitting the URL into parameter to pstream it later
				// and the request
				char[] cSplit = new char[1] { '?' };
				string[] UrlSplit = szCarrierUrl.Split(cSplit);

				if ((nMode != 2) && (nMode != 3))
				{
					szCarrierUrl = UrlSplit[0];

					int nStart = 1;
					while (nStart < UrlSplit.Length - 1)
					{
						szCarrierUrl = UrlSplit[nStart];
						nStart++;
					}

					if (nMode == 4)
						nMode = 2;
				}

				if (UrlSplit.Length > 1)
					szBody = UrlSplit[UrlSplit.Length - 1];
			}

			return GetWebResponse(szCarrierUrl, nTimeout, bSecure, ref CookieList, ref szRequestStart, ref szReferer, szLog, szMethod, nMode, bAllowRedirect, szBody);
		}
		#endregion
	}
}