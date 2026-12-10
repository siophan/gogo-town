using System.Collections.Generic;using Core.Localization;
namespace GGT.Recovery.States {public static class RestoredLocalizedParameterWritesCodex {
 const string T="Core.Localization.LocalizedString";
 [Restores(T,"SetParameter")]public static void Integer(ref LocalizedString self,string key,int value){ref var parameters=ref LocalizedString.__f_m_stringParameters(ref self);if(parameters==null)parameters=new Dictionary<string,string>();var current=parameters;current[key]=LocalizationUtils.FormatNumber(value);}
 [Restores(T,"SetParameter")]public static void String(ref LocalizedString self,string key,string value){ref var parameters=ref LocalizedString.__f_m_stringParameters(ref self);if(parameters==null)parameters=new Dictionary<string,string>();parameters[key]=value;}
 [Restores(T,"AddParameter")]public static void Add(ref LocalizedString self,string key,string value){ref var parameters=ref LocalizedString.__f_m_stringParameters(ref self);if(parameters==null)parameters=new Dictionary<string,string>();parameters.Add(key,value);}
 [Restores(T,"SetParameter")]public static bool Localized(ref LocalizedString self,string key,LocalizedString value){ref var parameters=ref LocalizedString.__f_m_localizedParameters(ref self);if(parameters==null)parameters=new Dictionary<string,LocalizedString>();if(parameters.TryGetValue(key,out var old)&&old.Equals(value))return false;parameters[key]=value;return true;}
 [Restores(T,"ClearParameters")]public static void Clear(ref LocalizedString self){LocalizedString.__f_m_stringParameters(ref self)?.Clear();LocalizedString.__f_m_localizedParameters(ref self)?.Clear();}
 [Restores("Core.Localization.LocalizationUtils","FormatNumber")]public static string FormatInteger(int value)=>value.ToString("N0",LocalizationManager.__bf_CurrentCulture());
 [Restores("Core.Localization.LocalizationUtils","FormatNumber")]public static string FormatFloat(float value)=>value.ToString("N0",LocalizationManager.__bf_CurrentCulture());
}}
