using System;using Core.Actors;using Core.Actors.Actions.Positions;using Core.Actors.Modules;using Core.Actors.Modules.Interaction;using Core.Actors.Types;using Core.Actors.Treasure;using Core.Common.Data;using Core.GameData;using Core.Tools.Extensions;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredTriggerPositionGeometryCodex {
 const string T="Core.Actors.Actions.Positions.TriggerPosition";
 [Restores(T,"GetTriggerPosition")]public static TriggerPosition Resolve(int a_ownerId,ActionsModule.ActionDefinition a_action){
  if(StorageModule.Component.Components.TryGet(a_ownerId,out var storage)&&StorageModule.__f_m_addDefaultActions(storage.Source)&&storage.Source.DefaultTriggerPosition.Override)return storage.Source.DefaultTriggerPosition.Value;
  if(a_action.DefaultTriggerPosition.Override)return a_action.DefaultTriggerPosition.Value;
  if(ActionPositionModule.TryGet(a_ownerId,out var module)&&module.TriggerPosition.Override)return module.TriggerPosition.Value;
  return TriggerPosition.GetTriggerPositionFallback(a_ownerId);
 }
 [Restores(T,"GetTriggerPositionFallback")]public static TriggerPosition Fallback(int a_ownerId){if(ActionsModule.Components.TryGet(a_ownerId,out var actions)&&actions.Source.DefaultTriggerPosition.Override)return actions.Source.DefaultTriggerPosition.Value;return GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.DefaultTriggerPosition;}
 [Restores(T,"GetTriggerDistance")]public static float Distance(ref TriggerPosition self,float a_default){if(a_default<0&&GameDataManager.Instance&&GameDataManager.Instance.m_worldInstanceData.ActiveWorldData)a_default=GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.DefaultTriggerPosition.GetTriggerDistance(0);return DataSourceValue<float>.GetOrElse(self.TriggerDistance,a_default);}
 [Restores(T,"GetTriggerAngle")]public static int Angle(ref TriggerPosition self,int a_default){if(a_default<0&&GameDataManager.Instance&&GameDataManager.Instance.m_worldInstanceData.ActiveWorldData)a_default=GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.DefaultTriggerPosition.GetTriggerAngle(0);return DataSourceValue<int>.GetOrElse(self.TriggerAngle,a_default);}
 [Restores(T,"GetLocalTriggerPosition")]public static Vector3 Local(ref TriggerPosition self,int a_agentId,int a_ownerId){
  bool has=FootprintModule.Components.TryGet(a_ownerId,out var footprint);Vector2 point;
  switch(TriggerPosition.__f_m_positionType(ref self)){
   case TriggerPosition.EPositionType.Specific:point=TriggerPosition.__f_LocalTriggerPosition(ref self);if(has&&footprint.LocalRotation!=0)point=point.RotateAroundPoint(footprint.Source!=null?footprint.Source.TriggerPositionPivot:new Vector2(.5f,.5f),footprint.LocalRotation);break;
   case TriggerPosition.EPositionType.Centre_Footprint:point=FootprintModule.GetCentreOffset(a_ownerId);break;
   case TriggerPosition.EPositionType.Bounds_Footprint:if(has){var owner=PositionModule.Components.Get(a_ownerId);var agent=PositionModule.Components.Get(a_agentId);var world=agent.GridWorldPosition;var origin=owner.GridWorldPosition;return new Vector3(world.x-origin.x,0,world.z-origin.z);}point=Vector2.zero;break;
   default:throw new ArgumentOutOfRangeException();
  }return new Vector3(point.x,0,point.y);
 }
 [Restores(T,"Contains")]public static bool Contains(ref TriggerPosition self,int a_ownerId,Vector3 a_checkPosition,Vector3 a_originPosition){
  Vector2 check=new Vector2(a_checkPosition.x,a_checkPosition.z),origin=new Vector2(a_originPosition.x,a_originPosition.z);
  if(check.IsBasically(origin))return true;
  Vector2 heading=self.TriggerHeading;if(heading==Vector2.zero)heading=(check-origin).normalized;
  if(FootprintModule.Components.TryGet(a_ownerId,out var footprint)&&footprint.LocalRotation!=0)heading=heading.RotateAroundPoint(Vector2.zero,footprint.LocalRotation);
  Vector2 difference=check-origin;float distance=self.GetTriggerDistance(-1);int angle=self.GetTriggerAngle(-1);
  if(angle==360||angle==0)return distance*distance>=difference.sqrMagnitude;
  if(difference.sqrMagnitude>distance*distance)return false;
  float dot=difference.y*heading.y+difference.x*heading.x+0f;
  float degrees=MathF.Acos(dot/(heading.magnitude*difference.magnitude))*57.29578f;
  return angle*.5f>degrees;
 }
}}
