using System.Collections.Generic;using System.Text;using Core.Localization;using Core.Localization.Libraries;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredLocalizationStorageCodex {
 const string V="Core.Localization.LocalizationVariables",L="Core.Localization.Libraries.RuntimeLibrary";
 [Restores(V,".ctor")]public static void Variables(LocalizationVariables self)=>LocalizationVariables.__f_m_uidVariables(self)=new Dictionary<string,UID>();
 [Restores(V,"Clear")]public static void Clear(LocalizationVariables self)=>LocalizationVariables.__f_m_uidVariables(self).Clear();
 [Restores(V,"Set")]public static void Set(LocalizationVariables self,string key,UID value)=>LocalizationVariables.__f_m_uidVariables(self)[key]=value;
 [Restores(V,"TryGet")]public static bool TryGet(LocalizationVariables self,string key,out UID value)=>LocalizationVariables.__f_m_uidVariables(self).TryGetValue(key,out value);
 [Restores(V,"HasVariable")]public static bool Has(LocalizationVariables self,string key)=>LocalizationVariables.__f_m_uidVariables(self).TryGetValue(key,out var value)&&value.IsValid();
 [Restores(L,".ctor")]public static void Library(RuntimeLibrary self){RuntimeLibrary.__f_m_keys(self)=new Dictionary<UID,string>();RuntimeLibrary.__f_m_text(self)=new Dictionary<UID,RuntimeLibrary.Entry>();RuntimeLibrary.__f_m_quickLookup(self)=new Dictionary<string,UID>();}
 [Restores(L,".cctor")]public static void LibraryStatic()=>RuntimeLibrary.__f_s_locBuilder()=new StringBuilder();
 [Restores("Core.Localization.LocalizationManager",".ctor")]public static void Manager(LocalizationManager self){self.m_globalVariables=new LocalizationVariables();self.OnLanguageChanged=new Callback();}
}}
