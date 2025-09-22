using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;

using System.Xml.Linq;
using System.Dynamic;


using WebFareGeneral;

using WebFareIBSNDCAPI.IBSAPI;

namespace WebFarePlugin.IBSNDCAPI
{
    public static class Utils
    {
        static NumberFormatInfo nfi = new NumberFormatInfo() { NumberDecimalDigits = 2, NumberDecimalSeparator = "." };

        public static string ParsePrice(object obj)
        {
            string sPrice = "";

            if (obj is DetailCurrencyPriceType dcp)
            {
                var total = dcp.Item as CurrencyAmountOptType;
                var currency = total.Code;
                sPrice = currency + total.Value.ToString("F2", nfi);
            }
            return sPrice;
        }

        public static Surcharge ParsePrice(object obj, string requestedCurrency)
        {
            Surcharge surcharge = null;

            if (obj is DetailCurrencyPriceType dcp)
            {
                var total = dcp.Item as CurrencyAmountOptType;
                surcharge = new Surcharge(total.Code);
                surcharge.EquivAmount = total.Value.ToString("F2", nfi);
                surcharge.Amount = total.Value == 0 ? "0.00" : CurrencyConverter.TranslateCurrency(surcharge.EquivAmount, total.Code, requestedCurrency);
            } else if (obj is CurrencyAmountOptType total)
            {
                surcharge = new Surcharge(total.Code);
                surcharge.EquivAmount = total.Value.ToString("F2", nfi);
                surcharge.Amount = total.Value == 0 ? "0.00" : CurrencyConverter.TranslateCurrency(surcharge.EquivAmount, total.Code, requestedCurrency);
            }
            return surcharge;
        }

        public static string ParsePrice(object obj, out double price, out string currency)
        {
            string sPrice = "";
            price = 0;
            currency = "";
            if (obj is DetailCurrencyPriceType dcp)
            {
                var total = dcp.Item as CurrencyAmountOptType;
                currency = total.Code;
                price = Convert.ToDouble(total.Value);
                sPrice = currency + price.ToString("F2", nfi);
            }
            else if (obj is SimpleCurrencyPriceType scp)
            {
                currency = scp.Code;
                price = Convert.ToDouble(scp.Value);
                sPrice = currency + price.ToString("F2", nfi);
            }
            else if (obj is CurrencyAmountOptType)
            {
                var amount = obj as CurrencyAmountOptType;
                currency = amount.Code;
                price = Convert.ToDouble(amount.Value);
                sPrice = currency + price.ToString("F2", nfi);
            } else if (obj is PenaltyTypeDetailAmount)
            {
                PenaltyTypeDetailAmount pen = obj as PenaltyTypeDetailAmount;
                var amount = pen.Item as CurrencyAmountOptType;
                currency = amount.Code;
                price = Convert.ToDouble(amount.Value);
                sPrice = currency + price.ToString("F2", nfi);
            }

            return sPrice;
        }

        /*
        [System.Xml.Serialization.XmlElementAttribute("AwardPricing", typeof(AwardPriceUnitType), Order = 0)]
        [System.Xml.Serialization.XmlElementAttribute("CombinationPricing", typeof(CombinationPriceType), Order = 0)]
        [System.Xml.Serialization.XmlElementAttribute("DetailCurrencyPrice", typeof(DetailCurrencyPriceType), Order = 0)]
        [System.Xml.Serialization.XmlElementAttribute("EncodedCurrencyPrice", typeof(EncodedPriceType), Order = 0)]
        [System.Xml.Serialization.XmlElementAttribute("SimpleCurrencyPrice", typeof(SimpleCurrencyPriceType), Order = 0)]
        */

    }

    public class XmlToDynamic
    {
        public static void Parse(dynamic parent, XElement node)
        {
            if (node.HasElements)
            {
                if (node.Elements(node.Elements().First().Name.LocalName).Count() > 1)
                {
                    //list
                    var item = new ExpandoObject();
                    var list = new List<dynamic>();
                    foreach (var element in node.Elements())
                    {
                        Parse(list, element);
                    }

                    AddProperty(item, node.Elements().First().Name.LocalName, list);
                    AddProperty(parent, node.Name.ToString(), item);
                }
                else
                {
                    var item = new ExpandoObject();

                    foreach (var attribute in node.Attributes())
                    {
                        AddProperty(item, attribute.Name.ToString(), attribute.Value.Trim());
                    }

                    //element
                    foreach (var element in node.Elements())
                    {
                        Parse(item, element);
                    }

                    AddProperty(parent, node.Name.ToString(), item);
                }
            }
            else
            {
                AddProperty(parent, node.Name.ToString(), node.Value.Trim());
            }
        }

        private static void AddProperty(dynamic parent, string name, object value)
        {
            if (parent is List<dynamic>)
            {
                (parent as List<dynamic>).Add(value);
            }
            else
            {
                (parent as IDictionary<String, object>)[name] = value;
            }
        }
    }
}
