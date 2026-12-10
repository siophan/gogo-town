using System;using Core.Calendar;using Core.Localization;
namespace GGT.Recovery.States {public static class RestoredLocalizedDisplayFormatCodex {
 const string T="Core.Localization.LocalizationUtils";
 // Mono may retain extra precision even after C# float casts. A byte round trip
 // reproduces each native CVTDQ2PS / DIVSS single-precision rounding point.
 static float Single(float value)=>BitConverter.ToSingle(BitConverter.GetBytes(value),0);
 [Restores(T,"FormatCappedNumber")]public static string Capped(int value,int cap){string text=LocalizationUtils.FormatNumber(value);return cap>0?string.Concat(text,"<size=50%>/",LocalizationUtils.FormatNumber(cap),"</size>"):text;}
 [Restores(T,"FormatMinutes")]public static string Minutes(int time){var data=CalendarManager.Instance.m_data;if(time<data.MinutesPerHour)return string.Format("{0}m",time);double floor=Math.Floor((double)Single(Single(time)/Single(data.MinutesPerHour)));int hours=double.IsNaN(floor)||floor>=2147483648d||floor< -2147483648d?int.MinValue:(int)floor;return string.Format("{0}h {1}m",hours,unchecked(time-hours*data.MinutesPerHour));}
}}
