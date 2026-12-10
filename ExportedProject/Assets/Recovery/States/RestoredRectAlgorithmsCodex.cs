using System;
using System.Collections.Generic;
using UnityEngine;
using Core.Tools.Extensions;
namespace GGT.Recovery.States {
 public static class RestoredRectAlgorithmsCodex {
  const string T="Core.Tools.Extensions.RectExtensions";
  [Restores(T,"Encapsulate")]
  public static Rect Point(Rect rect,Vector2 point){
   if(rect.width==0||rect.height==0)return new Rect(point.x,point.y,1,1);
   if(rect.Contains(point))return rect;
   rect.xMin=Mathf.Min(rect.xMin,point.x);rect.xMax=Mathf.Max(rect.xMax,point.x);
   rect.yMin=Mathf.Min(rect.yMin,point.y);rect.yMax=Mathf.Max(rect.yMax,point.y);return rect;
  }
  [Restores(T,"Expand")]
  public static Rect Expand(Rect rect,float value){rect.xMin-=value;rect.xMax+=value;rect.yMin-=value;rect.yMax+=value;return rect;}
  [Restores(T,"Expand")]
  public static RectInt ExpandInt(RectInt rect,int value){unchecked{rect.xMin-=value;rect.xMax+=value;rect.yMin-=value;rect.yMax+=value;}return rect;}
  [Restores(T,"Encapsulate")]
  public static RectInt Points(RectInt rect,List<Vector2Int> points){foreach(var point in points)rect=RectExtensions.Encapsulate(rect,point);return rect;}
  [Restores(T,"Encapsulate")]
  public static RectInt PointInt(RectInt rect,Vector2Int point){
   if(rect.width==0||rect.height==0)return new RectInt(point.x,point.y,1,1);
   if(rect.Contains(point))return rect;
   rect.xMin=Math.Min(rect.xMin,point.x);rect.xMax=Math.Max(rect.xMax,point.x);
   rect.yMin=Math.Min(rect.yMin,point.y);rect.yMax=Math.Max(rect.yMax,point.y);return rect;
  }
  [Restores(T,"Clamp")]
  public static Vector2 Clamp(Rect rect,Vector2 point)=>new Vector2(Mathf.Clamp(point.x,rect.xMin,rect.xMax),Mathf.Clamp(point.y,rect.yMin,rect.yMax));
  [Restores(T,"Map")]
  public static void Map(RectInt rect,int width,int height,ref HashSet<int> cells){
   int fromX=Math.Max(rect.x,0),toX=Math.Min(unchecked(rect.x+rect.width),width),fromY=Math.Max(rect.y,0),toY=Math.Min(unchecked(rect.y+rect.height),height);
   for(int y=fromY;y<toY;y++)for(int x=fromX;x<toX;x++)cells.Add(unchecked(y*width+x));
  }
  [Restores(T,"AddArea")]
  public static void Area(int fromX,int width,int fromY,int height,RectInt rect,int gridWidth,int gridHeight,ref HashSet<int> cells){
   // Native never reads rect, and only dereferences cells for an in-grid cell.
   for(int row=0;row<height;row++,fromY=unchecked(fromY+1)){
    if(fromY<0||fromY>=gridHeight||width<=0)continue;
    int x=fromX;do{if(x>=0&&x<gridWidth)cells.Add(unchecked(fromY*gridWidth+x));x=unchecked(x+1);}while(unchecked(x-fromX)<width);
   }
  }
  [Restores(T,"GetNewCells")]
  public static void NewCells(RectInt oldRect,RectInt newRect,int width,int height,ref HashSet<int> cells){
   if(oldRect.width==0&&oldRect.height==0){RectExtensions.AddArea(newRect.xMin,newRect.width,newRect.yMin,newRect.height,newRect,width,height,ref cells);return;}
   if(newRect.xMin<oldRect.xMin){int span=unchecked(oldRect.xMin-newRect.xMin);RectExtensions.AddArea(unchecked(oldRect.xMin-span),span,newRect.yMin,newRect.height,newRect,width,height,ref cells);}
   if(newRect.xMax>oldRect.xMax){int span=unchecked(newRect.xMax-oldRect.xMax);RectExtensions.AddArea(oldRect.xMax,span,newRect.yMin,newRect.height,newRect,width,height,ref cells);}
   if(oldRect.yMin>newRect.yMin){int span=unchecked(oldRect.yMin-newRect.yMin);RectExtensions.AddArea(newRect.xMin,newRect.width,unchecked(oldRect.yMin-span),span,newRect,width,height,ref cells);}
   // Original final branch starts at NEW yMax; preserve this native behavior.
   if(oldRect.yMax<newRect.yMax){int span=unchecked(newRect.yMax-oldRect.yMax);RectExtensions.AddArea(newRect.xMin,newRect.width,newRect.yMax,span,newRect,width,height,ref cells);}
  }
 }
}
