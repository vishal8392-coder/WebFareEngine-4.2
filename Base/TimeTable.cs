using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Data;
using System.Data.Linq;
using System.Data.Linq.Mapping;
using System.Configuration;


namespace WebFarePlugin
{

	public class TimeTableData
	{

		[Table(Name = "TimeTable")]
		public class timeTable
		{
			[Column]
			public string Carrier;
			[Column]
			public System.Int16 FlightNumber;
			[Column]
			public string DepartureAirport;
			[Column]
			public DateTime DepartureTime;
			[Column]
			public string ArrivalAirport;
			[Column]
			public DateTime ArrivalTime;
			[Column]
			public DateTime ValidFrom;
			[Column]
			public DateTime ValidTo;
			[Column]
			public int DayFlags;
		}


		public class TimeTableDB : DataContext
		{
			public Table<timeTable> TimeTable;

			public TimeTableDB(string connect)
					: base(connect)
			{

			}

		}

		static string ConnectionString = null;

		public static string GetConnectionString()
		{
			try
			{
				if (ConnectionString == null)
					ConnectionString = ConfigurationManager.AppSettings.GetValues("TimeTable")[0];
			}
			catch (Exception ex)
			{
			}
			return ConnectionString;
		}


		public static string[] GetRouting(string carrierCode, string TransactionID, string departureCode = "", string arrivalCode = "", string dateFrom = "", string dateTo = "")
		{
			string logFileD = carrierCode.Substring(0, 2) + "|d|" + TransactionID;
			string logFileE = carrierCode.Substring(0, 2) + "|e|" + TransactionID;

			try
			{
				GetConnectionString();
				if (!string.IsNullOrWhiteSpace(ConnectionString))
				{
					using (TimeTableDB database = new TimeTableDB(ConnectionString))
					{
						if (database.DatabaseExists())
						{
							LogFileWriter.LogWriter.AddToLog(logFileD, "Database search start");
							departureCode = departureCode ?? "";
							arrivalCode = arrivalCode ?? "";
							DateTime? dateF = !string.IsNullOrEmpty(dateFrom) ? DateTime.ParseExact(dateFrom, "yyyyMMdd", CultureInfo.InvariantCulture) : default(DateTime);
							DateTime? dateT = !string.IsNullOrEmpty(dateTo) ? DateTime.ParseExact(dateTo, "yyyyMMdd", CultureInfo.InvariantCulture) : default(DateTime);
							try
							{
								var routes =
											 (from tt in database.TimeTable
												where tt.Carrier == carrierCode
												where departureCode == "" || tt.DepartureAirport == departureCode
												where arrivalCode == "" || tt.ArrivalAirport == arrivalCode
												where dateF == default(DateTime) || tt.ValidFrom <= dateF
												where dateT == default(DateTime) || tt.ValidTo >= dateT
												select new { dep = tt.DepartureAirport, arr = tt.ArrivalAirport });

								if (routes != null)
								{
									LogFileWriter.LogWriter.AddToLog(logFileD, "Database result: " + routes.Count());
									Dictionary<string, string> routings = new Dictionary<string, string>();
									foreach (var route in routes)
									{
										string r = route?.dep + route?.arr;
										if (!string.IsNullOrEmpty(r) && !routings.ContainsKey(r))
											routings[r] = "";
									}
									return routings.Keys.ToArray();
								}
							}
							catch (Exception ex)
							{
								LogFileWriter.LogWriter.AddToLog(logFileE, "SQL error: " + ex.ToString());
							}
							return null;
						}
						else
							LogFileWriter.LogWriter.AddToLog(logFileE, "No SQL database");
					}
				}
			}
			catch (Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(logFileE, "SQL error: " + ex.ToString());
			}
			return null;
		}


		public static int CheckTimeTable(string carrierCode, string TransactionID, string departureCode, string arrivalCode, string departureDate, int CheckBack, int CheckAhead)
		{
			string logFileD = carrierCode.Substring(0, 2) + "|d|" + TransactionID;
			string logFileE = carrierCode.Substring(0, 2) + "|e|" + TransactionID;

			try
			{
				string connectionString = GetConnectionString();
				if (!string.IsNullOrWhiteSpace(connectionString))
				{
					using (TimeTableDB database = new TimeTableDB(connectionString))
					{
						if (database.DatabaseExists())
						{
							LogFileWriter.LogWriter.AddToLog(logFileD, "Database search: " + connectionString);
							DateTime depdate = DateTime.ParseExact(departureDate, "yyyyMMdd", CultureInfo.InvariantCulture);
							int ret = 0;
							for (int i = -CheckBack; i <= CheckAhead; i++)
							{
								try
								{
									int day = (int)depdate.AddDays(i).DayOfWeek;
									if (day == 0)
										day = 7;
									day = (int)Math.Pow(2, day);

									ret = database.TimeTable.Where(tt =>
													tt.Carrier == carrierCode &&
													tt.DepartureAirport == departureCode &&
													tt.ArrivalAirport == arrivalCode &&
													tt.ValidFrom <= depdate &&
													tt.ValidTo >= depdate &&
													(tt.DayFlags & day) > 0).Count();

									LogFileWriter.LogWriter.AddToLog(logFileD, "Database search result: " + ret);
									if (ret > 0)
										break;
								}
								catch (Exception ex)
								{
									LogFileWriter.LogWriter.AddToLog(logFileE, "SQL error: " + ex.ToString());
									ret = -1;
								}
								if (ret < 0)
									break;
							}
							return ret;
						}
						else
							LogFileWriter.LogWriter.AddToLog(logFileE, "No SQL database");
					}
				}
			}
			catch (Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(logFileE, "SQL error: " + ex.ToString());
			}
			return -1;
		}


		public static List<DateTime> CheckTimeTable2(string carrierCode, string TransactionID, string departureCode, string arrivalCode, string departureDate, int CheckBack, int CheckAhead)
		{
			List<DateTime> retList = new List<DateTime>();
			string logFileD = carrierCode.Substring(0, 2) + "|d|" + TransactionID;
			string logFileE = carrierCode.Substring(0, 2) + "|e|" + TransactionID;

			try
			{
				string connectionString = GetConnectionString();
				if (!string.IsNullOrWhiteSpace(connectionString))
				{
					using (TimeTableDB database = new TimeTableDB(connectionString))
					{
						if (database.DatabaseExists())
						{
							LogFileWriter.LogWriter.AddToLog(logFileD, "Database search: " + connectionString);
							DateTime depdate = DateTime.ParseExact(departureDate, "yyyyMMdd", CultureInfo.InvariantCulture);
							int ret = 0;
							for (int i = 0; i <= Math.Max(CheckBack, CheckAhead); i++)
							{
								for (int j = -1; j <= 1; j += 2)
								{
									if ((j < 0 && i > CheckBack) || (j > 0 && i > CheckAhead))
										continue;

									try
									{
										int day = (int)depdate.AddDays(i * j).DayOfWeek;
										if (day == 0)
											day = 7;
										day = (int)Math.Pow(2, day);

										ret = database.TimeTable.Where(tt =>
														tt.Carrier == carrierCode &&
														tt.DepartureAirport == departureCode &&
														tt.ArrivalAirport == arrivalCode &&
														tt.ValidFrom <= depdate &&
														tt.ValidTo >= depdate &&
														(tt.DayFlags & day) > 0).Count();

										LogFileWriter.LogWriter.AddToLog(logFileD, "Database search result: " + ret);
										if (ret > 0)
											retList.Add(depdate.AddDays(i *j));
									}
									catch (Exception ex)
									{
										LogFileWriter.LogWriter.AddToLog(logFileE, "SQL error: " + ex.ToString());
										ret = -1;
									}
									if (ret < 0)
										break;
								}
							}
						}
						else
							LogFileWriter.LogWriter.AddToLog(logFileE, "No SQL database");
					}
				}
			}
			catch (Exception ex)
			{
				LogFileWriter.LogWriter.AddToLog(logFileE, "SQL error: " + ex.ToString());
			}
			return retList;
		}


	}

}


