using Core.UI;
using Core.UI.Visuals;
namespace GGT.Recovery.States {
    public static class RestoredUIActorBindCodex {
        const string T="Core.UI.Visuals.UIV_ActorBind";
        [Restores(T,"Bind")]
        public static void Bind(UIV_ActorBind self,int a_actorId) {
            if(UIV_ActorBind.__bf_BindTarget(self)==a_actorId)return;
            if(UIV_ActorBind.__bf_BindTarget(self)!=-1)self.RemoveBinds();
            UIV_ActorBind.__bf_BindTarget(self)=a_actorId;
            if(a_actorId==-1)return;
            self.AddBinds();self.BindsChanged();
        }
        [Restores(T,"Clear")]
        public static void Clear(UIV_ActorBind self) {
            if(UIV_ActorBind.__bf_BindTarget(self)==-1)return;
            self.RemoveBinds();UIV_ActorBind.__bf_BindTarget(self)=-1;
        }
        [Restores(T,"OnDeactivateInternal")]
        public static void Deactivate(UIV_ActorBind self,bool a_saveDesiredState) {
            self.Clear();
            if(a_saveDesiredState&&self.m_desiredActiveState!=UIBehaviour.EState.None)
                self.m_desiredActiveState=UIBehaviour.EState.False;
        }
    }
}
