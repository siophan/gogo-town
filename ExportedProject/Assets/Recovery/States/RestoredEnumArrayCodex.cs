using System;
namespace GGT.Recovery.States {
 public static class RestoredEnumArrayCodex {
  [Restores("Core.Tools.Extensions.ArrayExtensions","IndexOf")]
  public static int Index<T>(T[] array,T value){if(array!=null)for(int i=0;i<array.Length;i++)if((object)array[i]!=null&&array[i].Equals(value))return i;return -1;}
  [Restores("Core.Tools.Extensions.EnumExtensions","Next")]
  public static T Next<T>(T value)where T:struct{
   if(!typeof(T).IsEnum)throw new Exception("Argument "+typeof(T)+" is not an Enum");
   var values=(T[])Enum.GetValues(value.GetType());int index=Array.IndexOf(values,value)+1;return values[index==values.Length?0:index];
  }
  [Restores("Core.Tools.Extensions.EnumExtensions","Previous")]
  public static T Previous<T>(T value)where T:struct{
   if(!typeof(T).IsEnum)throw new Exception("Argument "+typeof(T)+" is not an Enum");
   var values=(T[])Enum.GetValues(value.GetType());int index=Array.IndexOf(values,value)-1;return values[index<0?values.Length-1:index];
  }
 }
}
