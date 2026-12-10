using System;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Items;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredDockableDimensionsCodex {
        const string M="Core.Actors.Dockable.DockableModule";
        [Restores("Core.Actors.Dockable.DockableActorType","get_DefaultModules")]
        public static Type[] Modules(DockableActorType self)=>new[]{typeof(PositionModule),typeof(RotationModule),typeof(FootprintModule),typeof(VisualModule),typeof(IconModule),typeof(DockableModule)};
        [Restores(M,"GetSize")]
        public static Vector3Int Size(DockableModule self) {
            switch((int)self.DockableType) {
                case 0:return new Vector3Int(self.Size.x,self.Height,self.Size.y);
                case 1:return new Vector3Int(self.Size.x,self.Size.y,self.Height);
                default:throw new ArgumentOutOfRangeException();
            }
        }
        [Restores(M,"GetWorldSize")]
        public static Vector3 WorldSize(DockableModule self)=>self.GetWorldSize(GlobalVars_Items.GetDockableUnitSize());
        [Restores(M,"GetWorldSize")]
        public static Vector3 WorldSize(DockableModule self,float a_scale) {
            var size=self.GetSize();return new Vector3(size.x*a_scale,size.y*a_scale,size.z*a_scale);
        }
        [Restores(M,"ValidateModule")]
        public static bool Validate(DockableModule self,out string a_reason) {
            a_reason=string.Empty;
            if(self.Size.x==0||self.Size.y==0){a_reason="Size is Zero";return false;}
            return self.__base_ValidateModule(ref a_reason);
        }
        [Restores(M,".ctor")]
        public static void Construct(DockableModule self)=>self.Name="Dockable";
    }
}
