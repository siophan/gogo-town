using System.Collections.Generic;using Core.GameEvents;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGameEventSearchGroupsCodex {
 [Restores("Core.Utils.IRansackSearchable/SearchGroup",".ctor")]
 public static void Ctor(IRansackSearchable.SearchGroup self,string name,List<string> terms){self.SearchTerms=new List<string>();self.Name=name;self.SearchTerms.AddRange(terms);}
 [Restores("Core.GameEvents.GameEventCollection","GetSearchGroups")]
 public static List<IRansackSearchable.SearchGroup> Get(GameEventCollection self){var result=new List<IRansackSearchable.SearchGroup>();foreach(var item in self.Values){var name=item.DebugName;var terms=new List<string>{item.ID.ToString(),item.ID.ToStringSwapEndianness(),item.DebugName};result.Add(new IRansackSearchable.SearchGroup(name,terms));}return result;}
}}
