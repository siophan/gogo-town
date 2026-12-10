using Core.Actors.Types;
namespace GGT.Recovery.States {
    public static class RestoredPropPlacementDataCodex {
        const string P="Core.Actors.Types.PropActorType";
        [Restores(P,"get_CanPlaceOutsideZones")]
        public static bool OutsideZones(PropActorType self)=>self.m_canPlaceOutsideZones;
        [Restores(P,"get_CanPlaceAnywhere")]
        public static bool Anywhere(PropActorType self)=>self.m_canPlaceAnywhere;
        [Restores(P,"get_AllowTerraform")]
        public static bool Terraform(PropActorType self)=>self.m_allowTerraform;
        [Restores(P,"get_CanOnlyPlaceInStartingLevel")]
        public static bool StartingLevel(PropActorType self)=>self.m_canOnlyPlaceInStartingLevel;
        [Restores(P,"get_ConstructionZones")]
        public static PropActorType.ConstructionZone[] Zones(PropActorType self)=>self.m_constructionZones;
        [Restores(P,"set_ConstructionZones")]
        public static void SetZones(PropActorType self,PropActorType.ConstructionZone[] value)=>self.m_constructionZones=value;
        [Restores(P,"get_ConstructionDuration")]
        public static int Duration(PropActorType self)=>self.m_constructionDuration;
    }
}
