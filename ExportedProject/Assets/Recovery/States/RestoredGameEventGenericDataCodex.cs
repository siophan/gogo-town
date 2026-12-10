using Core.GameEvents.Collections;using Core.Localization;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGameEventGenericDataCodex {
 const string D="Core.GameEvents.Collections.GameEventCollection_Generic/Data";
 [Restores(D,"get_ID")]public static UID Id(GameEventCollection_Generic.Data self){return GameEventCollection_Generic.Data.__f_m_id(self);}
 [Restores(D,"set_ID")]public static void Id(GameEventCollection_Generic.Data self,UID id){GameEventCollection_Generic.Data.__f_m_id(self)=id;}
 [Restores(D,"get_DebugName")]public static string Name(GameEventCollection_Generic.Data self){return GameEventCollection_Generic.Data.__f_m_eventName(self);}
 [Restores(D,"get_String")]public static LocalizedString Text(GameEventCollection_Generic.Data self){return GameEventCollection_Generic.Data.__f_m_string(self);}
 [Restores(D,"get_SendToClients")]public static bool Send(GameEventCollection_Generic.Data self){return true;}
}}
