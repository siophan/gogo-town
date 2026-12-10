using System;
using System.Collections.Generic;
using Core.Cameras;
namespace GGT.Recovery.States {
 public static class RestoredCameraBindContainersCodex {
  const string T="PerCameraDrawingOptions";
  [Restores(T,".ctor")]public static void Ctor(PerCameraDrawingOptions self)=>self.m_playerCameraBinds=new Dictionary<int,Func<PlayerCamera,bool>>();
  [Restores(T,"AddBindToPlayerCamera")]public static void Add(PerCameraDrawingOptions self,int player,Func<PlayerCamera,bool> validate){if(!self.m_playerCameraBinds.ContainsKey(player))self.m_playerCameraBinds.Add(player,validate);}
  [Restores(T,"RemoveBindToPlayerCamera")]public static void Remove(PerCameraDrawingOptions self,int player)=>self.m_playerCameraBinds.Remove(player);
  [Restores(T,"RemoveAllPlayerCameraBinds")]public static void Clear(PerCameraDrawingOptions self)=>self.m_playerCameraBinds.Clear();
 }
}
