using System;using Core.UI;using Core.UI.Style;
namespace GGT.Recovery.States {public static class RestoredUIStylePrefabQueryCodex {
 [Restores("Core.UI.Style.UIStylePrefabManager","TryGetPrefab")]public static bool Prefab<T>(UIStylePrefabManager self,out T a_prefab)where T:UIVisualBase{foreach(var candidate in self.m_defaultPrefabs){var value=candidate as T;if(!ReferenceEquals(value,null)){a_prefab=value;return true;}}a_prefab=null;return false;}
 [Restores("Core.UI.Style.UIStylePrefabManager","TryGetVariant")]public static bool Variant<T>(UIStylePrefabManager self,UIStylePrefabManager.EVariants a_variants,out T a_value)where T:UIVisualBase{if(a_variants!=UIStylePrefabManager.EVariants.LabelButton_Left)throw new ArgumentOutOfRangeException("a_variants",a_variants,null);a_value=self.m_buttonLeftPrefab as T;return a_value;}
}}
