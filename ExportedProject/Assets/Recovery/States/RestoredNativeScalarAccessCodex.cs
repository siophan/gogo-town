namespace GGT.Recovery.States {
    public static class RestoredNativeScalarAccessCodex {
        // Native mov eax,[rcx+78h];ret. Metadata field is MascotElementType backed by Int32.
        [Restores("Core.Mascot.MascotElementSO","get_TypeIndex")]
        public static int MascotType(global::Core.Mascot.MascotElementSO self)=>(int)self.m_mascotElementType;
        // Native mov [rcx+10h],dl;ret. No callbacks or view refresh occurs in the setter.
        [Restores("Core.TownInfo.TownInfoRuntimeData","set_Dirty")]
        public static void Dirty(global::Core.TownInfo.TownInfoRuntimeData self,bool value)=>global::Core.TownInfo.TownInfoRuntimeData.__f_m_dirty(self)=value;
    }
}
