using Core.Actors.Actions;using Core.Common;using Core.Localization;using Core.UI.Visuals;using UnityEngine.InputSystem;
namespace GGT.Recovery.States {public static class RestoredUIContextMappingCodex {
 const string T="Core.UI.Visuals.UIV_ContextPrompt";
 [Restores(T,"Set")]public static void Def(UIV_ContextPrompt self,ActionArchetype.Def definition){self.Unsubscribe();self.m_actionReference=definition.Action.Override?OverrideValue<InputActionReference>.__f_m_value(ref definition.Action):null;self.Subscribe();self.m_customLabel=definition.Label.Override?OverrideValue<LocalizedString>.__f_m_value(ref definition.Label):LocalizedString.Empty;self.m_hide=false;self.Refresh();}
 [Restores(T,"Set")]public static void Mapping(UIV_ContextPrompt self,ActionMap.Mapping mapping){ref var over=ref ActionMap.Mapping.__f_m_archetypeOverride(mapping);var own=OverrideValue<ActionArchetype.Def>.__f_m_value(ref over);var source=mapping.Archetype.Definition.Label;var label=over.Override&&own.Label.Override?OverrideValue<LocalizedString>.__f_m_value(ref own.Label):OverrideValue<LocalizedString>.__f_m_value(ref source);var action=mapping.ActionReference;self.Set(action,label,mapping.Hide);}
 [Restores(T,"Set")]public static void MappingLabel(UIV_ContextPrompt self,ActionMap.Mapping mapping,LocalizedString label){var action=mapping.ActionReference;self.Set(action,label,mapping.Hide);}
 [Restores(T,"Is")]public static bool IsMapping(UIV_ContextPrompt self,ActionMap.Mapping mapping)=>(int)self.m_mode==0&&self.m_actionReference==mapping.ActionReference;
 [Restores(T,"Is")]public static bool IsDef(UIV_ContextPrompt self,ActionArchetype.Def definition)=>(int)self.m_mode==0&&self.m_actionReference==OverrideValue<InputActionReference>.__f_m_value(ref definition.Action);
}}
