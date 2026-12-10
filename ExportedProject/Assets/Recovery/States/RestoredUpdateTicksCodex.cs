using System;using Core.Managers.Common;
namespace GGT.Recovery.States {public static class RestoredUpdateTicksCodex {
 static readonly Action<UpdatableBase> UpdateAction=behaviour=>behaviour.OnUpdate();
 static readonly Action<UpdatableBase> LateAction=behaviour=>behaviour.OnLateUpdate();
 [Restores("Core.Managers.Common.UpdateManager","DoUpdate")]
 public static void Update(UpdateManager self,float delta){self.__base_DoUpdate(delta);self.InternalUpdate(self.m_updates,UpdateAction);}
 [Restores("Core.Managers.Common.UpdateManager","DoLateUpdate")]
 public static void Late(UpdateManager self,float delta){self.__base_DoLateUpdate(delta);self.InternalUpdate(self.m_lateUpdates,LateAction);for(int i=self.m_updateables.Count-1;i>=0;i--)self.m_updateables[i].DoLateUpdate(delta);}
}}
