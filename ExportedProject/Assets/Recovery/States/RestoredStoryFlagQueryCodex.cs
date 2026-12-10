using System;
using System.Collections.Generic;
using Core.Common.Data;
using Core.GameData;
using Core.Sandbox;
using Core.Story;
using Core.TownSettings;
using Core.Utils;
using FlagData=Core.Common.Data.DataSourceValue<Core.Story.GameFlagCollection.GameFlag>.Data;
namespace GGT.Recovery.States {
public static class RestoredStoryFlagQueryCodex {
 const string S="Core.Story.StoryManager";
 [Restores(S,".ctor")] public static void Constructor(StoryManager self){self.m_flags=new Dictionary<UID,bool>();self.m_storyExecutors=new List<StoryExecutor>();self.OnGameFlagStateChanged=new Callback<UID,bool>();self.OnStoryComplete=new Callback<StoryExecutor>();self.OnStoryBegin=new Callback<StoryExecutor>();}
 [Restores("Core.TownSettings.TownSettingsSO/Instance",".ctor")] public static void SettingsConstructor(TownSettingsSO.Instance self){TownSettingsSO.Instance.__f_m_elementStates(self)=new Dictionary<UID,bool>();TownSettingsSO.Instance.__f_m_gameFlagOverrides(self)=new Dictionary<UID,bool>();}
 [Restores(S,"TryResolveFlag")] public static bool Resolve(StoryManager self,string a_debugName,out UID a_id){foreach(var data in self.Collection.m_gameFlagCollection.Values)if(data.DebugName==a_debugName){a_id=data.ID;return true;}a_id=UID.Invalid;return false;}
 [Restores("Core.Story.GameFlagCollection","GetFlagWithName")] public static UID? Named(GameFlagCollection self,string a_name){foreach(var data in self.Values)if(data.DebugName==a_name)return data.ID;return null;}
 [Restores(S,"GetFlagValue")] public static bool Value(StoryManager self,UID a_id){var settings=GameDataManager.Instance.m_townSettings;if(settings!=null&&TownSettingsSO.Instance.__f_m_gameFlagOverrides(settings).TryGetValue(a_id,out var overridden))return overridden;if(self.m_flags.TryGetValue(a_id,out var value))return value;return self.Collection.GetDefaultValue(a_id);}
 [Restores("Core.Story.StoryCollection","GetDefaultValue")] public static bool DefaultValue(StoryCollection self,UID a_value){var instance=self.m_gameFlagCollectionInstance;if(instance&&self.m_gameFlagCollection.TryGetOverride(instance,a_value,out var overwritten))return overwritten.Value.StartingState;if(self.m_gameFlagCollection.TryGetValue(a_value,out var value))return value.Value.StartingState;return false;}
 [Restores("Core.Sandbox.SandboxModeHelper","get_IsSandboxMode")] public static bool Sandbox(){if(!StoryManager.Instance)throw new Exception("Can only call IsSandboxMode when flags are active");if(!SandboxModeHelper.__f_s_sandboxModeFlag().IsValid()&&!StoryManager.Instance.TryResolveFlag("IS_SANDBOX_MODE",out SandboxModeHelper.__f_s_sandboxModeFlag()))throw new Exception("Unable to find Sandbox mode flag");return StoryManager.Instance.GetFlagValue(SandboxModeHelper.__f_s_sandboxModeFlag());}
 [Restores(S,"IsFlagActive")] public static bool ActiveId(StoryManager self,UID a_id)=>self.GetFlagValue(a_id);
 [Restores(S,"IsFlagActive")] public static bool ActiveName(StoryManager self,string a_flagName){var id=self.Collection.m_gameFlagCollection.GetFlagWithName(a_flagName);return id.HasValue&&self.GetFlagValue(id.Value);}
 [Restores(S,"IsFlagActive")] public static bool ActiveRef(StoryManager self,DataSource<FlagData>.Ref a_ref){return self.Collection&&a_ref.TryResolve(self.Collection.m_gameFlagCollection,out var value)&&self.GetFlagValue(value.ID);}
}}
