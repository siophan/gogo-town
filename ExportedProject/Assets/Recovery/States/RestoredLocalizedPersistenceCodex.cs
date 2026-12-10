using System.Collections.Generic;using Core.Localization;using Core.Serialization;
namespace GGT.Recovery.States {public static class RestoredLocalizedPersistenceCodex {
 static readonly Serializer.ActionRefT<string,string> StringPair=Strings;
 static readonly Serializer.ActionRefT<string,LocalizedString> LocalizedPair=Localized;
 [Restores("Core.Localization.LocalizedString","Serialize")]public static void Serialize(ref LocalizedString self,Serializer serializer)=>serializer.SerializeStruct(ref self);
 [Restores("Core.Localization.LocalizedString","SerializeChild")]public static void Child(ref LocalizedString self,Serializer serializer){LocalizedString.__f_m_uid(ref self).AddSerialize(serializer,14);serializer.AddDictionary(14,ref LocalizedString.__f_m_stringParameters(ref self),serializer.IsReading?new Dictionary<string,string>():null,StringPair);serializer.AddDictionary(14,ref LocalizedString.__f_m_localizedParameters(ref self),serializer.IsReading?new Dictionary<string,LocalizedString>():null,LocalizedPair);}
 // Exact bodies of the original cached pair callbacks. Their original compiler-generated
 // entries/cctor are not claimed as separately restored methods.
 static void Strings(ref string key,ref string value,Serializer serializer){serializer.AddString(14,ref key,string.Empty);serializer.AddString(14,ref value,string.Empty);}
 static void Localized(ref string key,ref LocalizedString value,Serializer serializer){serializer.AddString(14,ref key,string.Empty);serializer.SerializeStruct(ref value);}
}}
