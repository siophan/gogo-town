using System;
using System.Collections.Generic;
using Core.Widgets;
using W=Core.Widgets.GameData_WidgetData;
using WC=Core.Actors.Modules.PlayerModules.WidgetDataModule.Component;
using SC=Core.Actors.Modules.PlayerModules.SeenDataModule.Component;
namespace GGT.Recovery.States {
    // Native GameData_WidgetData GetSlotFillData/GetUnseenCount and nested Def value methods.
    // GetSlotFillData APPENDS null slots (does not clear/allocate), writes original absolute
    // positions, and returns whether any Unity-null slot remains, not whether lookup succeeded.
    public static class RestoredWidgetQueriesCodex {
        const string WT="Core.Widgets.GameData_WidgetData";
        const string DT="Core.Widgets.GameData_WidgetData/Def";
        [Restores(WT,"GetSlotFillData")]
        public static bool FillSlots(W self,int a_actorId,W.EDock a_dock,ref List<WidgetHUDDef> a_value) {
            int capacity=W.GetDockSize(a_dock);
            for(int i=0;i<capacity;i++)a_value.Add(null);
            if(!WC.Components.TryGet(a_actorId,out var component)||component.Widgets==null)return false;
            foreach(var def in component.Widgets) {
                if(def.Dock!=a_dock)continue;
                for(int i=0;i<def.Data.Size;i++)a_value[unchecked(def.Position+i)]=def.Data;
            }
            foreach(var value in a_value)if(!value)return true;
            return false;
        }
        [Restores(WT,"GetUnseenCount")]
        public static int UnseenCount(W self,int a_playerId) {
            var widgets=W.__f_m_allAvailableWidgets(self);
            int count=widgets.Count;
            return count-SC.GetSeenCount(a_playerId,widgets);
        }
        [Restores(DT,"Equals")]
        public static bool DefEqualsObject(W.Def self,object obj)=>obj is W.Def other&&self.Data==other.Data&&self.Position==other.Position&&self.Dock==other.Dock;
        [Restores(DT,"Equals")]
        public static bool DefEqualsTyped(W.Def self,W.Def other)=>self.Data==other.Data&&self.Position==other.Position&&self.Dock==other.Dock;
        [Restores(DT,"GetHashCode")]
        public static int DefHash(W.Def self)=>HashCode.Combine(self.Data,self.Dock,self.Position);
        [Restores(DT,"op_Equality")]
        public static bool DefEqual(W.Def a_defA,W.Def a_defB) {
            if(ReferenceEquals(a_defA,null))return ReferenceEquals(a_defB,null);
            return !ReferenceEquals(a_defB,null)&&a_defA.Equals(a_defB);
        }
        [Restores(DT,"op_Inequality")]
        public static bool DefNotEqual(W.Def a_defA,W.Def a_defB) {
            if(ReferenceEquals(a_defA,null))return !ReferenceEquals(a_defB,null);
            return ReferenceEquals(a_defB,null)||!a_defA.Equals(a_defB);
        }
    }
}
