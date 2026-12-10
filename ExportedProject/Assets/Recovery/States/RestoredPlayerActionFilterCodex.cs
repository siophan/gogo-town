using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Sim.Systems;
using Core.Story;
namespace GGT.Recovery.States {
public static class RestoredPlayerActionFilterCodex {
 const string T="Core.Sim.Systems.PlayerActionSystem";
 [Restores(T,"HasArchetypeMatch")] public static bool MatchOne(ActionsModule.ActionDefinition action,ActionMap map,ActionMap.Mapping mapping){switch((int)action.Mode){case 0:return action.Action.Archetype==mapping.Archetype;case 1:return action.ValidVariableGroupMaps==null||action.ValidVariableGroupMaps.Length==0||action.ValidVariableGroupMaps.Contains(map);default:throw new ArgumentOutOfRangeException();}}
 [Restores(T,"HasArchetypeMatch")] public static bool MatchMany(ActionsModule.ActionDefinition action,ActionMap map,List<ActionMap.Mapping> mappings){switch((int)action.Mode){case 0:foreach(var mapping in mappings)if(mapping.Archetype==action.Action.Archetype)return true;return false;case 1:return action.ValidVariableGroupMaps!=null&&action.ValidVariableGroupMaps.Length>0&&action.ValidVariableGroupMaps.Contains(map);default:throw new ArgumentOutOfRangeException();}}
 [Restores(T,"IsInheritedAction")] public static bool Inherited(int agent,int owner)=>agent==owner||Actor.IsChildOf(agent,owner);
 [Restores(T,"IgnoreArchetype")] public static bool Ignore(PlayerActionSystem self,ActionArchetype archetype,List<ActionArchetype> order){if(archetype.Definition.IgnoreIfGameFlagActive&&StoryManager.Instance.IsFlagActive(archetype.Definition.IgnoreFlag))return true;var ignored=archetype.Definition.IgnoreIfActive;if(ignored!=null)foreach(var other in ignored)if(order.Contains(other))return true;return false;}
 [Restores(T,"ClampToArchetypes")] public static void Clamp(PlayerActionSystem self,ref PotentialAction.Collection actions,List<ActionArchetype> order){for(int i=actions.Count-1;i>=0;i--)if(actions[i].Archetype&&!order.Contains(actions[i].Archetype))actions.RemoveAt(i);}
 [Restores(T,"Group")] public static void Group(PlayerActionSystem self,PotentialAction.Collection actions,ref ActionTargetModule.Component target){for(int i=0;i<actions.Count;i++){var action=actions[i];if(target.PotentialActions==null)target.PotentialActions=new Dictionary<ActionArchetype,PotentialAction.Collection>();if(!target.PotentialActions.TryGetValue(action.Archetype,out var group)){group=PotentialAction.Collection.Get();target.PotentialActions.Add(action.Archetype,group);}group.Add(action);}}
 [Restores("Core.Actors.Actions.PotentialAction","SetValidPositions")] public static void Positions(PotentialAction self,List<PotentialPosition> positions){var target=PotentialAction.__f_m_validActionPositions(self);target.Clear();foreach(var position in positions)target.Add(position);target.Sort((a,b)=>b.Score.CompareTo(a.Score));}
}}
