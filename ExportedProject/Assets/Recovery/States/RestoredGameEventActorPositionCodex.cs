using System;using Core.Actors;using Core.Actors.Modules;using Core.GameEvents;
namespace GGT.Recovery.States {public static class RestoredGameEventActorPositionCodex {
 [Restores("Core.GameEvents.IGameEventActor","GetPosition")]
 public static PositionModule.Component.LevelPosition Position(int id){var collection=PositionModule.Components;if(collection==null)throw new NullReferenceException();return ComponentCollection<PositionModule.Component>.__f_s_actorIdToComponent().TryGetValue(id,out var component)?PositionModule.Component.__f_m_levelPosition(ref component):default;}
}}
