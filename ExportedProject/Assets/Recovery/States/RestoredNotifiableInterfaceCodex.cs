using Core.Common;using Core.UI.Visuals;using Seen=Core.Actors.Modules.PlayerModules.SeenDataModule.Component;
namespace GGT.Recovery.States {public static class RestoredNotifiableInterfaceCodex {
 const string T="Core.UI.Visuals.UIV_NotifyCount/INotifiable`1";
 [Restores(T,"MarkAsSeen")]public static void Mark<TObject>(UIV_NotifyCount.INotifiable<TObject> self,int player,TObject obj)where TObject:ScriptableObjectWithGUID=>Seen.MarkAsSeen(player,obj);
 [Restores(T,"IsSeen")]public static bool IsSeen<TObject>(UIV_NotifyCount.INotifiable<TObject> self,int player,TObject obj)where TObject:ScriptableObjectWithGUID=>Seen.IsSeen(player,obj);
}}
