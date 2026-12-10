using Core.Actors;using Core.Actors.Modules;using Core.Actors.Types;using Core.Actors.Treasure;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredCameraFootprintCentreCodex {
 [Restores("Core.Actors.Modules.FootprintModule","GetCentreOffset")]
 public static Vector2 Centre(int id){var type=ActorManager.Instance.GetActorType(id);if(type is AgentActorType||type is ItemActorType||type is PlayerActorType||type is VehicleActorType||type is TreasureActorType||type is TreasureProxyActorType)return Vector2.zero;if(!FootprintModule.Components.TryGet(id,out var footprint))return Vector2.zero;var bounds=FootprintModule.GetBounds(footprint.Footprint,true);return new Vector2(bounds.x+bounds.width*.5f,bounds.y+bounds.height*.5f);}
}}
