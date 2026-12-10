using Core.Commands;using Core.Managers.Common;using Core.Networking;using Core.UI;using Core.UI.Map;
namespace GGT.Recovery.States {public static class RestoredMapFilterDeactivateCodex {
 [Restores("Core.UI.Map.UIV_MapFilters","OnDeactivateInternal")]
 public static void Deactivate(UIV_MapFilters self,bool a_saveDesiredState){
  if(a_saveDesiredState&&self.m_desiredActiveState!=UIBehaviour.EState.None)self.m_desiredActiveState=UIBehaviour.EState.False;
  if(GameManager.IsQuitting||!self.m_filtersChanged||(int)NetworkState.CurrentState!=2)return;
  CMD_MapFilter_Set.Run(self.OwnerActorId);
 }
 [Restores("Core.Commands.CMD_MapFilter_Set","Run")]
 public static void Run(int a_playerId){using(CommandPool<CMD_MapFilter_Set>.Get(a_playerId,out var command)){command.Execute();}}
 [Restores("Core.Commands.CMD_MapFilter_Set","get_NetworkMessageType")]
 public static NetworkMessage.MessageType Type(CMD_MapFilter_Set self)=>(NetworkMessage.MessageType)85;
}}
