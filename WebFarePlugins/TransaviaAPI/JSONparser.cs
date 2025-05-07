using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace WebFarePlugin
{
	public class JSONparser
	{
		string szText = "";

		public JSONparser(string source)
		{
			szText = source.Trim();
		}

		public override string ToString()
		{
			return szText;
		}

		public JSONparser[] ObjArray()
		{
			JSONparser[] aRet = new JSONparser[0];
			if (string.IsNullOrWhiteSpace(szText) || szText == "[]" || szText == "null")
				return aRet;

			ArrayList items = new ArrayList();
			char[] aCurly = new char[2] { '{', '}' };
			char[] aBracket = new char[2] { '[', ']' };
			bool inText = false;
			//Remove leader/closer brackets
			szText = szText.Trim();
			if ((szText[0] == aCurly[0] && szText[szText.Length - 1] == aCurly[1]) || (szText[0] == aBracket[0] && szText[szText.Length - 1] == aBracket[1]))
			{
				szText = szText.Remove(0, 1);
				szText = szText.Remove(szText.Length - 1, 1);
			}
			int nStart = 0;
			int nCurlyLevel = 0;
			int nBracketLevel = 0;
			for (int i = 0; i < szText.Length; i++)
			{
				if (szText[i] == '\"')
					inText = !inText;
				if (szText[i] == aBracket[0] && !inText)
					nBracketLevel++;
				else if (szText[i] == aBracket[1] && !inText)
					nBracketLevel--;
				else if (szText[i] == aCurly[0] && !inText)
					nCurlyLevel++;
				else if (szText[i] == aCurly[1] && !inText)
					nCurlyLevel--;
				else if (!inText && szText[i] == ',' && nBracketLevel == 0 && nCurlyLevel == 0)
				{
					items.Add(szText.Substring(nStart, i - nStart).Trim());
					nStart = i + 1;
				}
			}
			items.Add(szText.Substring(nStart, szText.Length - nStart).Trim());

			aRet = new JSONparser[items.Count];
			for (int i = 0; i < items.Count; i++)
				aRet[i] = new JSONparser((string)items[i]);

			return aRet;
		}

		public JSONparser[] ObjArray(string name)
		{
			if (string.IsNullOrWhiteSpace(name))
				return ObjArray();

			return Obj(name).ObjArray();
		}

		public JSONparser Obj(string name)
		{
			string sRet = "";
			JSONparser ret = new JSONparser("");
			JSONparser[] aItems = ObjArray();
			foreach (JSONparser item in aItems)
			{
				if (item.ToString().StartsWith(@"""" + name + @""":"))
				{
					sRet = item.ToString().Remove(0, name.Length + 3);
					if ((sRet.StartsWith(@"""") && sRet.EndsWith(@"""")) || (sRet.StartsWith(@"'") && sRet.EndsWith(@"'")))
						sRet = sRet.Remove(sRet.Length - 1, 1).Remove(0, 1);

					return new JSONparser(sRet);
				}
			}

			return ret;
		}

		public Dictionary<string, JSONparser> EnumObj(string objname = "")
		{
			Dictionary<string, JSONparser> resparray = new Dictionary<string, JSONparser>();
			JSONparser[] aItems = string.IsNullOrWhiteSpace(objname) ? ObjArray() : ObjArray(objname);
			string sTemp, name, value;
			foreach (JSONparser item in aItems)
			{
				sTemp = item.ToString();
				if (sTemp.Length > 0 && sTemp[0] == '{' && sTemp[sTemp.Length - 1] == '}')
					sTemp = sTemp.Substring(1, sTemp.Length - 2);

				string[] aParts = Regex.Split(sTemp, @"^['""]([^,{}'""]+?)['""]:", RegexOptions.Singleline | RegexOptions.IgnoreCase);
				if (aParts.Length == 1)
					continue;
				name = aParts[1];
				value = aParts.Length > 1 ? aParts[2] : "";
				if (!resparray.ContainsKey(name))
					resparray.Add(name, new JSONparser(value));
			}

			return resparray;
		}

		public JSONparser[] EnumObjValues(string objname = "")
		{
			List<JSONparser> resparray = new List<JSONparser>();
			JSONparser[] aItems = string.IsNullOrWhiteSpace(objname) ? ObjArray() : ObjArray(objname);
			string sTemp, name, value;
			foreach (JSONparser item in aItems)
			{
				sTemp = item.ToString();
				if (sTemp.Length > 0 && sTemp[0] == '{' && sTemp[sTemp.Length - 1] == '}')
					sTemp = sTemp.Substring(1, sTemp.Length - 2);

				string[] aParts = Regex.Split(sTemp, @"^['""]([^,{}'""]+?)['""]:", RegexOptions.Singleline | RegexOptions.IgnoreCase);
				if (aParts.Length == 1)
					continue;
				name = aParts[1];
				value = aParts.Length > 1 ? aParts[2] : "";
				resparray.Add(new JSONparser(value));
			}

			return resparray.ToArray();
		}


		public string Value(string name)
		{
			string sRet = "";
			JSONparser[] aItems = ObjArray();
			foreach (JSONparser item in aItems)
			{
				if (item.ToString().StartsWith(@"""" + name + @""":"))
				{
					sRet = item.ToString().Remove(0, name.Length + 3);
					sRet = sRet.Trim();
					if ((sRet.StartsWith(@"""") && sRet.EndsWith(@"""")) || (sRet.StartsWith(@"'") && sRet.EndsWith(@"'")))
						sRet = sRet.Remove(sRet.Length - 1, 1).Remove(0, 1);

					return sRet;
				}
			}

			return sRet;
		}


		public string[] ValueArray(string name)
		{
			string[] sRets = null;
			string sVal = "";
			JSONparser[] aItems = ObjArray();
			foreach (JSONparser item in aItems)
			{
				if (item.ToString().StartsWith(@"""" + name + @""":"))
				{
					sVal = item.ToString().Remove(0, name.Length + 3).Trim();
					if (sVal.StartsWith(@"[") && sVal.EndsWith(@"]"))
						sVal = sVal.Remove(sVal.Length - 1, 1).Remove(0, 1).Trim();
					sRets = sVal.Split(new char[] { ',' });
					for (int i = 0; i < sRets.Length; i++)
					{
						sRets[i] = sRets[i].Trim();
						if ((sRets[i].StartsWith(@"""") && sRets[i].EndsWith(@"""")) || (sRets[i].StartsWith(@"'") && sRets[i].EndsWith(@"'")))
							sRets[i] = sRets[i].Remove(sRets[i].Length - 1, 1).Remove(0, 1);
					}

					return sRets;
				}
			}

			return sRets;
		}

	}

}