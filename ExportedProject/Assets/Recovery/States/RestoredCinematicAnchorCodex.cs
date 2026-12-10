using System.Collections.Generic;using Core.Actors;using Core.Cinematics;using Core.Player;using UnityEngine;using PC=Core.Actors.Modules.PositionModule.Component;
namespace GGT.Recovery.States {public static class RestoredCinematicAnchorCodex {
 [Restores("Core.Cinematics.CinematicSO",".cctor",IsStatic=true)]
 public static void StaticCtor(){CinematicSO.s_globalCinePosOffset=Vector3.up*500f;}
 [Restores("Core.Cinematics.CinematicSO","GetAnchorPosition")]
 public static Vector3 Anchor(CinematicSO self,out PC.LevelPosition level){level=default;switch((int)self.m_cinematicLocation){case 0:return CinematicSO.s_globalCinePosOffset;case 1:var collection=PC.Components;var player=collection.Get(PlayerManager.Instance.LocalPrimaryPlayer.Id);level=PC.__f_m_levelPosition(ref player);return player.UnityWorldPosition;case 3:using(ThreadSafeListPool<Actor>.Get(out List<Actor> actors)){ActorManager.Instance.GetActorsOfType(self.m_actorType,ref actors,false);if(actors.Count==0)return Vector3.zero;var component=PC.Components.Get(actors[0].Id);level=PC.__f_m_levelPosition(ref component);return component.UnityWorldPosition;}default:return Vector3.zero;}}
}}
