using System.Collections.Generic;
using Core.GameData.Data;
using Core.Serialization;
using Core.Utils;
using W=Core.Widgets.GameData_WidgetData;
namespace GGT.Recovery.States {
    // Native GameData_WidgetData{,_NestedType_Def}.txt / GameData_MapFilters.txt.
    // Serialize retains BOTH the explicit base call and typed SerializeClass call seen at
    // 0x180B86600; current original interface dispatch serializes the virtual child twice.
    // Old global player preferences are read only before v63; modern layout lives on actors.
    public static class RestoredWidgetPersistenceCodex {
        [Restores("Core.Widgets.GameData_WidgetData","Serialize")]
        public static void WidgetSerialize(W self,Serializer a_serializer) {
            self.__base_Serialize(a_serializer);
            a_serializer.SerializeClass(self);
        }
        [Restores("Core.Widgets.GameData_WidgetData","SerializeChild")]
        public static void WidgetChild(W self,Serializer a_serializer) {
            self.__base_SerializeChild(a_serializer);
            if(a_serializer.IsReading&&a_serializer.Version<63) {
                a_serializer.AddChildList(14,ref W.__f_m_widgets_old(self),new List<W.Def>());
                a_serializer.AddList(14,ref W.__f_m_seenWidgets_old(self),new List<UID>());
                W.__f_m_legacyDataPort(self)=true;
            }
        }
        [Restores("Core.Widgets.GameData_WidgetData/Def","Serialize")]
        public static void DefSerialize(W.Def self,Serializer a_serializer)=>a_serializer.SerializeClass(self);
        [Restores("Core.Widgets.GameData_WidgetData/Def","SerializeChild")]
        public static void DefChild(W.Def self,Serializer a_serializer) {
            a_serializer.AddSO(14,ref self.Data);
            if(!a_serializer.IsReading)a_serializer.WriteEncodedIntInternal((int)self.Dock);
            else self.Dock=a_serializer.Version<14?default:(W.EDock)a_serializer.ReadEncodedIntInternal();
            a_serializer.AddInt(14,ref self.Position,0);
        }
        [Restores("Core.GameData.Data.GameData_MapFilters","SerializeChild")]
        public static void MapChild(GameData_MapFilters self,Serializer a_serializer) {
            self.__base_SerializeChild(a_serializer);
            if(a_serializer.IsReading&&a_serializer.Version<63) {
                a_serializer.AddDictionary(14,ref GameData_MapFilters.__f_m_filterStates(self),new Dictionary<UID,bool>(),SerializeMapEntry);
                GameData_MapFilters.__f_m_legacyUpdate(self)=true;
            }
        }
        static void SerializeMapEntry(ref UID key,ref bool value,Serializer serializer) {
            key.AddSerialize(serializer,14);
            serializer.AddBool(14,ref value,false);
        }
    }
}
