using System;
using System.Text;
using UnityEngine;
using Validation=Core.Items.ItemSize.BoundsValidation;
using Direction=Core.Items.ItemSize.BoundsValidation.Direction;
namespace GGT.Recovery.States {
    public static class RestoredItemBoundsCodex {
        const string B="Core.Items.ItemSize/BoundsValidation";
        const string D=B+"/Direction";
        [Restores(D,".ctor")]
        public static void DirectionCtor(ref Direction self,float a_min,float a_max,float a_validMin,float a_validMax) {
            self.MinDiff=a_min;self.MaxDiff=a_max;
            self.MinInner=a_validMin==0f||a_min>a_validMin;
            self.MinOuter=a_validMax==0f||a_min<a_validMax;
            self.MaxInner=a_validMin==0f||a_max>a_validMin;
            self.MaxOuter=a_validMax==0f||a_max<a_validMax;
        }
        [Restores(D,"get_IsValid")]
        public static bool DirectionValid(ref Direction self)=>self.MinInner&&self.MinOuter&&self.MaxInner&&self.MaxOuter;
        [Restores(B,"IsValid")]
        public static bool Valid(ref Validation self)=>self.XDiff.IsValid&&self.YDiff.IsValid&&self.ZDiff.IsValid;
        [Restores(B,".ctor")]
        public static void BoundsCtor(ref Validation self,Bounds a_bounds,Vector3 a_itemSize) {
            var min=a_bounds.min;var max=a_bounds.max;
            // Native names MinDiff/MaxDiff correspond to positive-side then absolute negative-side deltas.
            self.XDiff=new Direction((max.x-a_itemSize.x*.5f)/a_itemSize.x,(Math.Abs(min.x)-a_itemSize.x*.5f)/a_itemSize.x,0f,.1f);
            self.ZDiff=new Direction((max.z-a_itemSize.z*.5f)/a_itemSize.z,(Math.Abs(min.z)-a_itemSize.z*.5f)/a_itemSize.z,0f,.1f);
            self.YDiff=new Direction((max.y-a_itemSize.y*.5f)/a_itemSize.y,(Math.Abs(min.y)-a_itemSize.y*.5f)/a_itemSize.y,-.1f,0f);
        }
        [Restores(D,"Print")]
        public static void PrintDirection(ref Direction self,ref StringBuilder a_builder) {
            a_builder.Append("Min: ");
            Append(ref a_builder,self.MinDiff,self.MinInner,self.MinOuter);
            a_builder.Append(", Max: ");
            Append(ref a_builder,self.MaxDiff,self.MaxInner,self.MaxOuter);
        }
        static void Append(ref StringBuilder builder,float value,bool inner,bool outer) {
            if(!inner||!outer)builder.Append("<color=#FF0000>");
            builder.Append(string.Format("{0:P}",value));
            if(!inner)builder.Append(" (inner) ");
            if(!outer)builder.Append(" (outer) ");
            if(!inner||!outer)builder.Append("</color>");
        }
        [Restores(B,"Print")]
        public static string Print(ref Validation self) {
            var builder=new StringBuilder();
            builder.Append("X: ");self.XDiff.Print(ref builder);builder.AppendLine();
            builder.Append("Y: ");self.YDiff.Print(ref builder);builder.AppendLine();
            builder.Append("Z: ");self.ZDiff.Print(ref builder);builder.AppendLine();
            return builder.ToString();
        }
    }
}
