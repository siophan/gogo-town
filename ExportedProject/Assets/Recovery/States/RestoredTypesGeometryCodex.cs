using System;
using System.Collections.Generic;
using Core.Types;
using Core.Actors.Modules;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredTypesGeometryCodex {
  [Restores("Core.Types.GridRect","AddCell")]
  public static void Add(ref GridRect self,Vector2Int position){if(self.Cells==null)self.Cells=new Dictionary<Vector2Int,bool>();self.Cells.Add(position,true);}
  [Restores("Core.Types.GridRect","GetSize")]
  public static Vector2Int Size(ref GridRect self){
   if(self.Cells.Count==0)return default;
   int minX=int.MaxValue,minY=int.MaxValue,maxX=0,maxY=0;
   foreach(var p in self.Cells.Keys){minX=Math.Min(minX,p.x);maxX=Math.Max(maxX,p.x);minY=Math.Min(minY,p.y);maxY=Math.Max(maxY,p.y);}
   return new Vector2Int(unchecked(maxX-minX+1),unchecked(maxY-minY+1));
  }
  [Restores("Core.Types.GridRect","CanFit")]
  public static bool Fits(ref GridRect self,Vector2Int size){
   var bounds=self.GetSize();if(bounds.x<size.x||bounds.y<size.y)return false;
   foreach(var p in self.Cells)if(self.CanFit(p.Key,size))return true;
   return false;
  }
  [Restores("Core.Types.GridRect","CanFit")]
  public static bool FitsAt(ref GridRect self,Vector2Int start,Vector2Int size){
   int endX=unchecked(start.x+size.x),endY=unchecked(start.y+size.y);
   for(int x=start.x;x<endX;x++)for(int y=start.y;y<endY;y++)if(!self.Cells.ContainsKey(new Vector2Int(x,y)))return false;
   return true;
  }
  [Restores("Core.Types.FacingPosition",".ctor")]
  public static void Facing(ref FacingPosition self,PositionModule.Component.LevelPosition position,Vector3 heading){self.Position=position;self.Heading=heading;}
 }
}
