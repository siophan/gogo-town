using Core.Calendar;
using Core.Managers.Common;
namespace GGT.Recovery.States {
 public static class RestoredCalendarSleepCodex {
  const string T="Core.Calendar.CalendarManager";
  [Restores(T,"SleepTo")]
  public static void Hours(CalendarManager self,int hours,int minutes,int seconds){var data=self.m_data;int target=unchecked(hours*(data.SecondsPerMinute*data.MinutesPerHour)+seconds+minutes*data.SecondsPerMinute);self.SleepTo(target);}
  [Restores(T,"SleepTo")]
  public static void Definition(CalendarManager self,TimeDefinition definition){var data=self.m_data;int target=unchecked((data.MinutesPerHour*definition.Hour+definition.Minute)*data.SecondsPerMinute+definition.Second);self.SleepTo(target);}
  [Restores(T,"SleepTo")]
  public static void Seconds(CalendarManager self,int target){float current=self.m_time.TimeOfDayInSeconds;float duration;if(current>(float)target){var data=self.m_data;int day=unchecked(data.SecondsPerMinute*data.MinutesPerHour*data.HoursPerDay);duration=((float)day-current)+(float)target;}else duration=(float)target-current;self.m_acceleratedTimeDuration=duration;self.m_acceleratingTime=true;TimeManager.Instance.m_timeScaleOverrides.Set(self.m_timeScaleHandle,100f);}
 }
}
