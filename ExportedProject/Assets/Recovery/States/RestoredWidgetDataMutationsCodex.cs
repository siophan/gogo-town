using Core.Commands;using Core.Networking;using Core.Widgets;using WC=Core.Actors.Modules.PlayerModules.WidgetDataModule.Component;
namespace GGT.Recovery.States {public static class RestoredWidgetDataMutationsCodex {
 const string T="Core.Actors.Modules.PlayerModules.WidgetDataModule/Component";
 [Restores(T,"AddOrUpdateWidget")]public static void Add(ref WC component,GameData_WidgetData.Def def)=>WC.AddOrUpdateWidget(ref component,def.Data,def.Dock,def.Position);
 [Restores(T,"AddOrUpdateWidget")]public static void Add(int actor,WidgetHUDDef def,GameData_WidgetData.EDock dock,int position){if(!WC.Components.TryGet(actor,out var component))return;WC.AddOrUpdateWidget(ref component,def,dock,position);component.Commit(true);if(NetworkState.CurrentState==NetworkState.ENetworkState.Client)CMD_WidgetData_Add.Run(actor,def,dock,position);}
 [Restores(T,"RemoveWidget")]public static void Remove(ref WC component,WidgetHUDDef def){var list=component.Widgets;if(list==null)return;for(int i=0;i<list.Count;i++)if(list[i].Data==def){list.RemoveAt(i);return;}}
 [Restores(T,"RemoveWidget")]public static void Remove(int actor,WidgetHUDDef def){if(!WC.Components.TryGet(actor,out var component))return;WC.RemoveWidget(ref component,def);component.Commit(true);if(NetworkState.CurrentState==NetworkState.ENetworkState.Client)CMD_WidgetData_Remove.Run(actor,def);}
}}
