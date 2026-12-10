using Core.Calendar;
namespace GGT.Recovery.States {
 public static class RestoredCalendarWindowQueriesCodex {
  const string T="Core.Calendar.CalendarManager";
  [Restores(T,"IsInTimeWindow")]
  public static bool Window(CalendarManager self,TimeWindow window)=>window.IsInTimeWindow(self.m_data,self.m_time);
  [Restores(T,"IsInTimeWindow")]
  public static bool Offset(CalendarManager self,TimeWindow window,float seconds)=>window.IsInTimeWindow(self.m_data,seconds,self.m_time);
  [Restores(T,"GameTimeToMinutes")]
  public static float Minutes(CalendarData data,float time)=>time*data.GameTimePerSeconds/data.SecondsPerMinute;
 }
}
