using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using UnityEngine;
using AURP_PosC = Core.Actors.Modules.PositionModule.Component;
using AURP_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Small leaves of the two IActorProxy structs (ISIL ActorProxy.txt, PotentialActorProxy.txt) that the generic
    // ActorUtils placement helpers call through their constrained interface calls.
    public static class RestoredActorUtilsRestProxies {
        const string AP = "Core.Actors.ActorProxy";
        const string PAP = "Core.Actors.PotentialActorProxy";

        // ---- ActorProxy (an existing actor) ----

        [Restores(AP, ".ctor")]
        public static void ActorProxy_Ctor(ref ActorProxy self, int a_id, ActorType a_type) {
            ActorProxy.__f_m_type(ref self) = a_type;
            self.Id = a_id;
            ActorProxy.__f_m_targetType(ref self) = null;
            if (ActorProxy.__f_m_type(ref self) is ConstructionActorType
                && ConstructionActorType.Component.Components.TryGet(self.Id, out ConstructionActorType.Component constructionC))
                ActorProxy.__f_m_targetType(ref self) = constructionC.Target;
            else
                ActorProxy.__f_m_targetType(ref self) = ActorProxy.__f_m_type(ref self);
        }

        [Restores(AP, "get_Rotation")]
        public static int ActorProxy_get_Rotation(ref ActorProxy self) {
            return FootprintModule.Component.Components.Get(self.Id).LocalRotation;
        }

        [Restores(AP, "get_LevelPosition")]
        public static AURP_LevelPosition ActorProxy_get_LevelPosition(ref ActorProxy self) {
            AURP_PosC posC = AURP_PosC.Components.Get(self.Id);
            return AURP_PosC.__f_m_levelPosition(ref posC);
        }

        [Restores(AP, "TryGetExistingId")]
        public static bool ActorProxy_TryGetExistingId(ref ActorProxy self, out int a_id) {
            a_id = self.Id;
            return true;
        }

        [Restores(AP, "HasRootActorMatch")]
        public static bool ActorProxy_HasRootActorMatch(ref ActorProxy self, int a_actorId) {
            // ActorUtils.HasRootActorMatch(Id, a_actorId), inlined.
            int id = self.Id;
            if (id <= 0 || a_actorId <= 0) return false;
            return Actor.GetRootActor(id) == Actor.GetRootActor(a_actorId);
        }

        [Restores(AP, "GetRotatedFootprint")]
        public static void ActorProxy_GetRotatedFootprint(ref ActorProxy self, ref List<Vector2Int> a_footprint) {
            if (FootprintModule.Component.Components.TryGet(self.Id, out FootprintModule.Component footprintC))
                a_footprint.AddRange(footprintC.Footprint);
        }

        [Restores(AP, "GetGridSpaceFootprint")]
        public static void ActorProxy_GetGridSpaceFootprint(ref ActorProxy self, ref List<Vector2Int> a_footprint) {
            FootprintModule.GetGridSpaceFootprint(self.Id, ref a_footprint);
        }

        [Restores(AP, "IsInCell")]
        public static bool ActorProxy_IsInCell(ref ActorProxy self, ref GridCell a_cell) {
            return a_cell.Actors.Contains(self.Id);
        }

        // ---- PotentialActorProxy (an actor that is about to be placed) ----

        [Restores(PAP, ".ctor")]
        public static void PotentialActorProxy_Ctor(ref PotentialActorProxy self, ActorType a_type, int a_rotation, AURP_LevelPosition a_position, int a_sourceActorId) {
            PotentialActorProxy.__bf_SourceActorId(ref self) = a_sourceActorId;
            PotentialActorProxy.__f_m_type(ref self) = a_type;
            PotentialActorProxy.__f_m_rotation(ref self) = a_rotation;
            PotentialActorProxy.__f_m_position(ref self) = a_position;
        }

        [Restores(PAP, "get_LevelPosition")]
        public static AURP_LevelPosition PotentialActorProxy_get_LevelPosition(ref PotentialActorProxy self) {
            return PotentialActorProxy.__f_m_position(ref self);
        }

        [Restores(PAP, "GetRotatedFootprint")]
        public static void PotentialActorProxy_GetRotatedFootprint(ref PotentialActorProxy self, ref List<Vector2Int> a_footprint) {
            if (PotentialActorProxy.__f_m_type(ref self).HasModule<FootprintModule>(out FootprintModule footprint))
                footprint.GetRotatedFootprint(PotentialActorProxy.__f_m_rotation(ref self), ref a_footprint);
        }

        [Restores(PAP, "TryGetExistingId")]
        public static bool PotentialActorProxy_TryGetExistingId(ref PotentialActorProxy self, out int a_id) {
            a_id = PotentialActorProxy.__bf_SourceActorId(ref self);
            return a_id > 0;
        }

        [Restores(PAP, "HasRootActorMatch")]
        public static bool PotentialActorProxy_HasRootActorMatch(ref PotentialActorProxy self, int a_actorId) {
            if (a_actorId == -1) return false;
            // ActorUtils.HasRootActorMatch(SourceActorId, a_actorId), inlined.
            int source = PotentialActorProxy.__bf_SourceActorId(ref self);
            if (source <= 0 || a_actorId <= 0) return false;
            return Actor.GetRootActor(source) == Actor.GetRootActor(a_actorId);
        }
    }
}
