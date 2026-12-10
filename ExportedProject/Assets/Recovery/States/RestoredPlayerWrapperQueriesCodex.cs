using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Player;
using UnityEngine.InputSystem;
namespace GGT.Recovery.States {
 public static class RestoredPlayerWrapperQueriesCodex {
  [Restores("Core.Player.PlayerManager","TryGetWrapper")]
  public static bool Wrapper(PlayerManager self,PlayerInput input,out PlayerWrapperBase wrapper){wrapper=input.GetComponent<PlayerWrapperBase>();if(wrapper&&wrapper.m_disposed)wrapper=null;return wrapper;}
  [Restores("Core.Player.PlayerManager","GetNextLocalId")]
  public static ELocalPlayerId Next(PlayerManager self){var values=Enum.GetValues(typeof(ELocalPlayerId));using(ThreadSafeListPool<ELocalPlayerId>.Get(out List<ELocalPlayerId> free)){for(int i=1;i<values.Length;i++)if(!self.m_localPlayers.ContainsKey((ELocalPlayerId)i))free.Add((ELocalPlayerId)i);if(free.Count==0)throw new Exception("No more player ids available");return free[0];}}
 }
}
