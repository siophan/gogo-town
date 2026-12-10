using Core.UI.Visuals.Buttons;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredMapContextPromptCtorCodex {
 [Restores("Core.UI.Visuals.Buttons.UIV_ContextPromptButton",".ctor")]public static void Constructor(UIV_ContextPromptButton self){self.m_registerPromptEvents=true;self.OnDown=new Callback<bool>();self.OnSubmitted=new Callback();}
}}
