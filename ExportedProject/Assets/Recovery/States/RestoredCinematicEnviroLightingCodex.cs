using System;using Core.Cameras;using Core.Cinematics;using Core.Input.Wrapper;using Core.Player;
namespace GGT.Recovery.States {public static class RestoredCinematicEnviroLightingCodex {
 [Restores("Core.Player.PlayerManager","GetWrapperOfType")]
 public static T Wrapper<T>(PlayerManager self,int id)where T:PlayerWrapperBase{if(!self.m_players.TryGetValue(id,out var wrapper))throw new Exception(string.Format("Unable to find player with id {0}",id));if(wrapper is T typed)return typed;throw new Exception(string.Format("Player {0} has wrapper of type {1} not {2}",id,wrapper.GetType().Name,typeof(T).Name));}
 [Restores("Core.Cinematics.CinematicEvent_SetEnviroLighting","InternalTriggerEvent")]
 public static bool Trigger(CinematicEvent_SetEnviroLighting self){var camera=CameraManager.Instance.PrimaryCamera;var players=PlayerManager.Instance;var player=players.GetWrapperOfType<PlayerWrapper_Local>(camera.Source.ActorId);var enviro=player.m_enviroModule;if(self.m_setEnviro)enviro.SetEnviro(self.m_enviroData);if(self.m_setTimeOfDay)enviro.OverrideTimeOfDayData(self.m_timeOfDayData);return true;}
 [Restores("Core.Cinematics.CinematicEvent_SetEnviroLighting","Tick")]
 public static bool Tick(CinematicEvent_SetEnviroLighting self,float delta)=>!self.m_isDelayWaiting;
}}
