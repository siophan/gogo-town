using UnityEngine.InputSystem;using W=DWC_Input.UI_DialogueActions;using C=DWC_Input.IUI_DialogueActions;
namespace GGT.Recovery.States {public static class RestoredDialogueInputWrapperCodex {
 const string T="DWC_Input/UI_DialogueActions";
 [Restores("DWC_Input","get_UI_Dialogue")]public static W Dialogue(DWC_Input self)=>new W(self);
 [Restores(T,".ctor")]public static void Init(ref W self,DWC_Input wrapper)=>W.__f_m_Wrapper(ref self)=wrapper;
 [Restores(T,"get_Continue")]public static InputAction Continue(ref W self)=>DWC_Input.__f_m_UI_Dialogue_Continue(W.__f_m_Wrapper(ref self));
 [Restores(T,"get_Continue_Specific")]public static InputAction Specific(ref W self)=>DWC_Input.__f_m_UI_Dialogue_Continue_Specific(W.__f_m_Wrapper(ref self));
 [Restores(T,"Get")]public static InputActionMap Get(ref W self)=>DWC_Input.__f_m_UI_Dialogue(W.__f_m_Wrapper(ref self));
 [Restores(T,"Enable")]public static void Enable(ref W self)=>self.Get().Enable();
 [Restores(T,"Disable")]public static void Disable(ref W self)=>self.Get().Disable();
 [Restores(T,"get_enabled")]public static bool Enabled(ref W self)=>self.Get().enabled;
 [Restores(T,"op_Implicit",IsStatic=true)]public static InputActionMap Convert(W set)=>set.Get();
 [Restores(T,"AddCallbacks")]public static void Add(ref W self,C instance){if(instance==null||DWC_Input.__f_m_UI_DialogueActionsCallbackInterfaces(W.__f_m_Wrapper(ref self)).Contains(instance))return;DWC_Input.__f_m_UI_DialogueActionsCallbackInterfaces(W.__f_m_Wrapper(ref self)).Add(instance);self.Continue.started+=instance.OnContinue;self.Continue.performed+=instance.OnContinue;self.Continue.canceled+=instance.OnContinue;self.Continue_Specific.started+=instance.OnContinue_Specific;self.Continue_Specific.performed+=instance.OnContinue_Specific;self.Continue_Specific.canceled+=instance.OnContinue_Specific;}
 [Restores(T,"UnregisterCallbacks")]public static void Unregister(ref W self,C instance){self.Continue.started-=instance.OnContinue;self.Continue.performed-=instance.OnContinue;self.Continue.canceled-=instance.OnContinue;self.Continue_Specific.started-=instance.OnContinue_Specific;self.Continue_Specific.performed-=instance.OnContinue_Specific;self.Continue_Specific.canceled-=instance.OnContinue_Specific;}
 [Restores(T,"RemoveCallbacks")]public static void Remove(ref W self,C instance){if(DWC_Input.__f_m_UI_DialogueActionsCallbackInterfaces(W.__f_m_Wrapper(ref self)).Remove(instance))self.UnregisterCallbacks(instance);}
 [Restores(T,"SetCallbacks")]public static void Set(ref W self,C instance){foreach(var old in DWC_Input.__f_m_UI_DialogueActionsCallbackInterfaces(W.__f_m_Wrapper(ref self)))self.UnregisterCallbacks(old);DWC_Input.__f_m_UI_DialogueActionsCallbackInterfaces(W.__f_m_Wrapper(ref self)).Clear();self.AddCallbacks(instance);}
}}
