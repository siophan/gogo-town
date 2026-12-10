using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.GameData;
using Core.Managers;
using Core.Utils;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    public static class RestoredDockableInventoryCodex {
        const string D="Core.Actors.Dockable.DockableActorType";
        [Restores(D,"get_CanRotate")]
        public static bool CanRotate(DockableActorType self)=>self.m_canRotate;
        [Restores(D,"get_CanMove")]
        public static bool CanMove(DockableActorType self)=>true;
        [Restores(D,"get_CanDelete")]
        public static bool CanDelete(DockableActorType self)=>true;
        [Restores(D,"CanProduce")]
        public static bool CanProduce(DockableActorType self)=>true;
        [Restores(D,"Collect")]
        public static void Collect(DockableActorType self,int a_sourceActor,int a_targetActor,int a_quantity,out int a_actualQuantity,out UID a_uid) {
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Dockable_Inventory inventory);
            inventory.Add(a_targetActor,true,self,a_quantity,false);
            a_actualQuantity=a_quantity;
            a_uid=self.GUID;
        }
        [Restores(D,"TryGetSprite")]
        public static bool Sprite(DockableActorType self,out AssetReferenceSprite a_sprite) {
            var module=self.GetModule<IconModule>();
            a_sprite=(object)module!=null?module.m_iconSprite:null;
            return a_sprite!=null;
        }
        [Restores(D,".ctor")]
        public static void Construct(DockableActorType self) {
            self.m_canRotate=true;
            self.m_showInCollections=true;
            self.m_radiositySingleHeight=-1f;
            self.VisPriority=(ActorType.VisiblityPriority)1;
        }
    }
}
