using System.Collections.Generic;
namespace GGT.Recovery.States {
 public static class RestoredValueSortingCodex {
  [Restores("Core.Common.Sorting","BubbleSort")]
  public static void FloatSort<T>(Dictionary<T,float> values,ref List<T> results,bool descending){
   results.Clear();results.AddRange(values.Keys);
   int count=results.Count;
   for(int pass=0;pass<count-1;pass++)for(int i=0;i<count-1-pass;i++){
    float left=values[results[i]],right=values[results[i+1]];
    if(descending?right>left:left>right){T next=results[i+1];T previous=results[i];results[i]=next;results[i+1]=previous;}
   }
  }
  [Restores("Core.Common.Sorting","BubbleSort")]
  public static void IntSort<T>(Dictionary<T,int> values,ref List<T> results,bool descending){
   results.Clear();results.AddRange(values.Keys);
   int count=results.Count;
   for(int pass=0;pass<count-1;pass++)for(int i=0;i<count-1-pass;i++){
    int left=values[results[i]],right=values[results[i+1]];
    if(descending?right>left:left>right){T next=results[i+1];T previous=results[i];results[i]=next;results[i+1]=previous;}
   }
  }
 }
}
