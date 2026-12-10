using System.Globalization;using Core.Calendar;using Core.Localization;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredLocalizedCalendarFormatCodex {
 const string T="Core.Localization.LocalizationUtils";
 [Restores(T,"FormatDate")]public static string Date(int day,int hour,int minute){var text=new LocalizedString("UI/CalendarTime/DayTime");text.AddParameter("DAY",unchecked(day+1).ToString());text.AddParameter("HOUR",hour.ToString("00"));text.AddParameter("MINUTE",minute.ToString("00"));return text.GetTranslation();}
 [Restores(T,"FormatDay")]public static string Day(int day){var text=new LocalizedString("UI/CalendarTime/Day");text.AddParameter("DAY",unchecked(day+1).ToString());return text.GetTranslation().Replace("\n",string.Empty);}
 [Restores(T,"FormatDateDD")]public static string DD(CalendarTime time)=>unchecked(time.CalendarDay+1).ToString("00");
 [Restores(T,"FormatDateDDMM")]public static string DDMM(CalendarTime time){string day=unchecked(time.CalendarDay+1).ToString("00"),month=unchecked(time.CalendarMonth+1).ToString("00");var format=CultureInfo.CurrentCulture.DateTimeFormat;bool monthFirst=format.MonthDayPattern.StartsWith("m",true,CultureInfo.CurrentCulture);return monthFirst?string.Concat(month,format.DateSeparator,day):string.Concat(day,format.DateSeparator,month);}
 [Restores(T,"FormatTOD")]public static string TOD(CalendarTime time){var separator=CultureInfo.CurrentCulture.DateTimeFormat.TimeSeparator;return string.Format("{0:00}{1}{2:00}",time.Hour,separator,time.Minute);}
 [Restores(T,"GetUIDForKey")]public static UID Uid(string key)=>LocalizationManager.Instance.m_library.GetUIDForKey(key);
 [Restores(T,"GetKeyForUID")]public static string Key(UID uid)=>LocalizationManager.Instance.m_library.GetKeyForUID(uid);
}}
