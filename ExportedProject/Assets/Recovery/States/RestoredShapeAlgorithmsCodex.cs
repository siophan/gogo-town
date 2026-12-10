using System;
using System.Collections.Generic;
using UnityEngine;
using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredShapeAlgorithmsCodex {
  const string T="Core.Utils.ShapeHelper";
  [Restores(T,"IsInArc")]
  public static bool InArc(List<Vector2> points,List<Vector2> arc){foreach(var p in points)if(ShapeHelper.IsPointInPolygon(arc,p))return true;foreach(var p in arc)if(ShapeHelper.IsPointInPolygon(points,p))return true;return false;}
  [Restores(T,"IsPointInPolygon")]
  public static bool InPolygon(List<Vector2> polygon,Vector2 point){
   bool inside=false;int previous=polygon.Count-1;
   for(int i=0;i<polygon.Count;i++){
    if((polygon[i].y<point.y&&polygon[previous].y>=point.y)||(polygon[previous].y<point.y&&polygon[i].y>=point.y)){
     float x=polygon[i].x+((point.y-polygon[i].y)/(polygon[previous].y-polygon[i].y))*(polygon[previous].x-polygon[i].x);
     if(point.x>x)inside=!inside;
    }
    previous=i;
   }
   return inside;
  }
  [Restores(T,"GenerateArc")]
  public static void Generate(Vector3 centre,float radius,float from,float to,int segments,ref List<Vector2> arc){
   float step=(to-from)/segments;
   arc.Add(new Vector2(MathF.Cos(from)*radius+centre.x,MathF.Sin(from)*radius+centre.z));
   for(int i=0;i<segments;i++){arc.Add(new Vector2(MathF.Cos(from+step)*radius+centre.x,MathF.Sin(from+step)*radius+centre.z));from+=step;}
  }
 }
}
