using System.Collections.Generic;using Core.UI.Visuals.Prompts;using Unity.Profiling;namespace GGT.Recovery.States {public static class RestoredUIPromptGroupQueriesCodex {const string G="Core.UI.Visuals.Prompts.UIV_PromptGroup",P="Core.UI.Visuals.Prompts.UIV_Prompt";
[Restores(G,".ctor")]public static void Ctor(UIV_PromptGroup self){self.m_promptPool=new List<UIV_Prompt>();self.m_activePrompts=new List<UIV_Prompt>();}
[Restores(G,".cctor")]public static void StaticCtor(){UIV_PromptGroup.s_marker_Reposition=new ProfilerMarker("PromptGroup.Reposition");}
[Restores(G,"HasPrompt")]public static bool Has(UIV_PromptGroup self,UIV_Prompt.Data data){foreach(var prompt in self.m_activePrompts)if(prompt.Is(data))return true;return false;}
[Restores(G,"HasPrompt")]public static bool HasOut(UIV_PromptGroup self,UIV_Prompt.Data data,out UIV_Prompt value){foreach(var prompt in self.m_activePrompts)if(prompt.Is(data)){value=prompt;return true;}value=null;return false;}
[Restores(G,"Is")]public static bool Is(UIV_PromptGroup self,UIV_Prompt.Data[] data){foreach(var value in data)if(!self.HasPrompt(value))return false;return true;}
[Restores(G,"ShowContainer")]public static void Show(UIV_PromptGroup self){self.m_container.gameObject.SetActive(true);}
[Restores(G,"HideContainer")]public static void Hide(UIV_PromptGroup self){self.m_container.gameObject.SetActive(false);}
[Restores(P,"Is")]public static bool PromptIs(UIV_Prompt self,UIV_Prompt.Data data){return self.m_action==data.ActionReference&&self.m_label.m_text.Equals(data.Label);}
[Restores(P,"IsAny")]public static bool Any(UIV_Prompt self,List<UIV_Prompt.Data> data){foreach(var value in data)if(self.Is(value))return true;return false;}
}}