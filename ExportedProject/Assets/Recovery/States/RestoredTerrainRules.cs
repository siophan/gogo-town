using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids.Expandable;
using Core.Level;
using Core.Level.InitData;
using Core.Managers;
using Core.Serialization;
using Core.Story;
using Core.Utils;
using Core.Zones;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Level.LevelData (+ nested data elements) and TerrainTypeRuleset (+ Ruleset, TileChoice),
    // translated from native code (Recovery/isil-annotated/LevelData*.txt, TerrainTypeRuleset*.txt).
    public static class RestoredTerrainRules {
        const string LD = "Core.Level.LevelData";
        const string TTR = "TerrainTypeRuleset";

        // ================================================================ TerrainTypeRuleset

        [Restores("TerrainTypeRuleset/TileChoice", "Contains")]
        public static bool TileChoice_Contains(ref TerrainTypeRuleset.TileChoice self, TerrainType a_terrainType) {
            bool found = false;
            if (self.TerrainGroups != null) {
                for (int i = 0; i < self.TerrainGroups.Length; i++) {
                    TerrainTypeGroup group = self.TerrainGroups[i];
                    if (group != null && group.Tiles.Contains(a_terrainType)) {
                        found = true;
                        break;
                    }
                }
            }
            if (!found) {
                if (self.IncludeTiles == null) return false;
                found = self.IncludeTiles.Contains(a_terrainType);
                if (!found) return false;
            }
            if (self.ExcludeTiles == null) return found;
            return self.ExcludeTiles.Contains(a_terrainType) ? false : found;
        }

        [Restores("TerrainTypeRuleset/Ruleset", "IsValidPlaceOnTop")]
        public static bool Ruleset_IsValidPlaceOnTop(ref TerrainTypeRuleset.Ruleset self, TerrainType a_oldTerrain, TerrainType a_newTerrain) {
            if (!self.ToPlace.Contains(a_newTerrain)) return false;
            return self.CanBePlacedOn.Contains(a_oldTerrain);
        }

        [Restores("TerrainTypeRuleset/Ruleset", "IsValidPlaceable")]
        public static bool Ruleset_IsValidPlaceable(ref TerrainTypeRuleset.Ruleset self, TerrainType a_terrain) =>
            self.ToPlace.Contains(a_terrain);

        [Restores(TTR, "CanPlace")]
        public static bool CanPlace(TerrainTypeRuleset self, TerrainType a_oldTerrain, TerrainType a_newTerrain) {
            if (TerrainTypeRuleset.CheckValidPlaceOnTopRules(self.Rules, a_oldTerrain, a_newTerrain)) return true;
            if (self.FlaggedRules == null) return false;
            if (SingletonManager<StoryManager>.Instance == null) return false;
            foreach (TerrainTypeRuleset.FlaggedRuleSet flagged in self.FlaggedRules) {
                if (!SingletonManager<StoryManager>.Instance.IsFlagActive(flagged.GameFlag)) continue;
                if (TerrainTypeRuleset.CheckValidPlaceOnTopRules(flagged.Rules, a_oldTerrain, a_newTerrain)) return true;
            }
            return false;
        }

        [Restores(TTR, "CheckValidPlaceOnTopRules")]
        public static bool CheckValidPlaceOnTopRules(List<TerrainTypeRuleset.Ruleset> a_rules, TerrainType a_oldTerrain, TerrainType a_newTerrain) {
            if (a_rules == null) return false;
            foreach (TerrainTypeRuleset.Ruleset rule in a_rules) {
                // IsValidPlaceOnTop inlined.
                if (rule.ToPlace.Contains(a_newTerrain) && rule.CanBePlacedOn.Contains(a_oldTerrain)) return true;
            }
            return false;
        }

        [Restores(TTR, "CanPlace")]
        public static bool CanPlace(TerrainTypeRuleset self, TerrainType a_terrain) {
            if (TerrainTypeRuleset.CheckValidPlaceableRules(self.Rules, a_terrain)) return true;
            if (self.FlaggedRules == null) return false;
            if (SingletonManager<StoryManager>.Instance == null) return false;
            foreach (TerrainTypeRuleset.FlaggedRuleSet flagged in self.FlaggedRules) {
                if (!SingletonManager<StoryManager>.Instance.IsFlagActive(flagged.GameFlag)) continue;
                if (TerrainTypeRuleset.CheckValidPlaceableRules(flagged.Rules, a_terrain)) return true;
            }
            return false;
        }

        [Restores(TTR, "CheckValidPlaceableRules")]
        public static bool CheckValidPlaceableRules(List<TerrainTypeRuleset.Ruleset> a_rules, TerrainType a_terrain) {
            if (a_rules == null) return false;
            foreach (TerrainTypeRuleset.Ruleset rule in a_rules) {
                // IsValidPlaceable inlined.
                if (rule.ToPlace.Contains(a_terrain)) return true;
            }
            return false;
        }

        // Native body only calls the ScriptableObject base constructor.
        [Restores(TTR, ".ctor")]
        public static void TTR_Ctor(TerrainTypeRuleset self) { }

        // ================================================================ LevelData

        [Restores(LD, ".ctor")]
        public static void Ctor(LevelData self) {
            self.m_canEdit = true;
            self.m_hasMap = true;
            self.m_canHaveWeather = true;
            self.m_buildModeCameraBorderBounds = default;
            self.m_softMapEdge = true;
        }

        [Restores(LD, "get_Width")]
        public static int get_Width(LevelData self) => self.m_world.Width;

        [Restores(LD, "get_Height")]
        public static int get_Height(LevelData self) => self.m_world.Height;

        [Restores(LD, "get_AllowTerraform")]
        public static bool get_AllowTerraform(LevelData self) => self.m_defaultTerrainRules != null;

        [Restores(LD, "GetTerrainRulesAtPos")]
        public static TerrainTypeRuleset GetTerrainRulesAtPos(LevelData self, LevelPosition a_position) {
            if (self.m_zoneSpecificRules != null) {
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                    ZonedPropActorType.GetZonesAtPosition(a_position, false, ref zones, false);
                    if (zones.Count < 1) {
                        LevelData.ZoneTerrainRules[] rules = self.m_zoneSpecificRules;
                        for (int i = 0; i < rules.Length; i++) {
                            if (rules[i].Zone == null) return rules[i].TerrainRules;
                        }
                    } else {
                        foreach (int zoneId in zones) {
                            if (ZoneBlockerModule.Component.Components.Has(zoneId)) return null;
                        }
                        foreach (int zoneId in zones) {
                            ActorType zoneType = SingletonManager<ActorManager>.Instance.GetActorType(zoneId);
                            LevelData.ZoneTerrainRules[] rules = self.m_zoneSpecificRules;
                            for (int i = 0; i < rules.Length; i++) {
                                if (zoneType == rules[i].Zone) return rules[i].TerrainRules;
                            }
                        }
                    }
                }
            }
            return self.m_defaultTerrainRules;
        }

        [Restores(LD, "CanDisplayTerrain")]
        public static bool CanDisplayTerrain(LevelData self, TerrainType a_terrain) {
            if (self.m_zoneSpecificRules != null) {
                LevelData.ZoneTerrainRules[] rules = self.m_zoneSpecificRules;
                for (int i = 0; i < rules.Length; i++) {
                    TerrainTypeRuleset ruleset = rules[i].TerrainRules;
                    if (ruleset != null && ruleset.CanPlace(a_terrain)) return true;
                }
            }
            if (self.m_defaultTerrainRules == null) return true;
            return self.m_defaultTerrainRules.CanPlace(a_terrain);
        }

        // Native inlines the ExpandableGrid(string, int, int) constructor.
        [Restores(LD, "CreateWorld")]
        public static void CreateWorld(LevelData self, int a_width, int a_height) {
            self.m_world = new ExpandableGrid<TerrainType>("World", a_width, a_height);
        }

        [Restores(LD, "Resize")]
        public static Vector2Int Resize(LevelData self, int a_left, int a_top, int a_right, int a_bottom) {
            Vector2Int offset = self.m_world.ResizeGrid(a_left, a_top, a_right, a_bottom);
            if (offset.x != 0 || offset.y != 0) {
                foreach (LevelData.ActorData actor in self.m_actorData) actor.Position += offset;
                foreach (LevelData.ZoneData zone in self.m_zoneData) zone.Coordinates.Shift(offset, true);
            }
            return offset;
        }

        [Restores(LD, "Resize")]
        public static void Resize(LevelData self, int a_width, int a_height) {
            if (a_width == self.m_world.Width && self.m_world.Height == a_height) return;
            self.m_world.ResizeGrid(a_width, a_height);
        }

        [Restores(LD, "Rotate")]
        public static void Rotate(LevelData self) => self.m_world.Rotate();

        [Restores(LD, "GetActorType")]
        public static ActorType GetActorType(LevelData self, UID a_guid) {
            foreach (LevelData.ActorData actor in self.m_actorData) {
                if (actor.InstanceUID == a_guid) return actor.ActorType;
            }
            foreach (LevelData.ZoneData zone in self.m_zoneData) {
                if (zone.InstanceUID == a_guid) return zone.ActorType;
            }
            return null;
        }

        [Restores(LD, "GetActor")]
        public static LevelData.ActorData GetActor(LevelData self, UID a_guid) {
            foreach (LevelData.ActorData actor in self.m_actorData) {
                if (actor.InstanceUID == a_guid) return actor;
            }
            return null;
        }

        [Restores(LD, "GetZone")]
        public static LevelData.ZoneData GetZone(LevelData self, UID a_guid) {
            foreach (LevelData.ZoneData zone in self.m_zoneData) {
                if (zone.InstanceUID == a_guid) return zone;
            }
            return null;
        }

        [Restores(LD, "UIDSourceCount")]
        public static int UIDSourceCount(LevelData self, int a_validatorIndex) =>
            self.m_actorData.Count + self.m_zoneData.Count;

        [Restores(LD, "GetUIDSourceAt")]
        public static Core.Common.UIDValidation.IUIDSource GetUIDSourceAt(LevelData self, int a_validatorIndex, int a_index) {
            if (a_index < self.m_actorData.Count) return self.m_actorData[a_index];
            return self.m_zoneData[a_index - self.m_actorData.Count];
        }

        [Restores(LD, "SetUIDSourceAt")]
        public static void SetUIDSourceAt(LevelData self, int a_validatorIndex, int a_index, UID a_uid) {
            LevelData.DataElement element;
            if (a_index < self.m_actorData.Count) element = self.m_actorData[a_index];
            else element = self.m_zoneData[a_index - self.m_actorData.Count];
            element.ID = a_uid;
        }

        // ================================================================ LevelData.Level / LevelRef

        // Native body is empty.
        [Restores(LD + "/Level", "SetDefaultValues")]
        public static void Level_SetDefaultValues(ref LevelData.Level self) { }

        [Restores(LD + "/LevelRef", "Serialize")]
        public static void LevelRef_Serialize(ref LevelData.LevelRef self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(LD + "/LevelRef", "SerializeChild")]
        public static void LevelRef_SerializeChild(ref LevelData.LevelRef self, Serializer a_serializer) {
            a_serializer.AddSO<LevelData>(14, ref self.LevelData, null);
            self.StaticTarget.AddSerialize(a_serializer, 14);
        }

        // Native body is empty.
        [Restores(LD + "/LevelRef", "SetDefaultValues")]
        public static void LevelRef_SetDefaultValues(ref LevelData.LevelRef self) { }

        [Restores(LD + "/LevelRef", ".ctor")]
        public static void LevelRef_Ctor(ref LevelData.LevelRef self, LevelData a_levelData, UID a_id) {
            self.LevelData = a_levelData;
            self.StaticTarget = a_id;
        }

        // ================================================================ DataElement<T>

        [Restores(LD + "/DataElement`1", ".ctor")]
        public static void DataElement1_Ctor<T>(LevelData.DataElement<T> self) where T : ActorType {
            LevelData.DataElement<T>.__bf_FillColour(self) = new Color(1f, 1f, 1f, 1f);
        }

        [Restores(LD + "/DataElement`1", "get_ID")]
        public static UID DataElement1_get_ID<T>(LevelData.DataElement<T> self) where T : ActorType =>
            LevelData.DataElement<T>.__f_m_instanceUID(self);

        [Restores(LD + "/DataElement`1", "set_ID")]
        public static void DataElement1_set_ID<T>(LevelData.DataElement<T> self, UID value) where T : ActorType {
            LevelData.DataElement<T>.__f_m_instanceUID(self) = value;
        }

        [Restores(LD + "/DataElement`1", "get_BorderColour")]
        public static Color DataElement1_get_BorderColour<T>(LevelData.DataElement<T> self) where T : ActorType =>
            ColourUtils.Darken(self.FillColour, 0.4f);

        [Restores(LD + "/DataElement`1", "TryGetInitData")]
        public static bool DataElement1_TryGetInitData<T, TInitData>(LevelData.DataElement<T> self, LevelData a_data, out TInitData a_initData)
                where T : ActorType where TInitData : LevelInitData {
            foreach (LevelInitData.Group group in a_data.m_levelInitData) {
                if (!(group.Target.StaticTarget == LevelData.DataElement<T>.__f_m_instanceUID(self))) continue;
                foreach (LevelInitData data in group.Data) {
                    if (data is TInitData match) {
                        a_initData = match;
                        return true;
                    }
                }
            }
            a_initData = null;
            return false;
        }

        [Restores(LD + "/DataElement`1", "GenerateGUID")]
        public static void DataElement1_GenerateGUID<T>(LevelData.DataElement<T> self) where T : ActorType {
            LevelData.DataElement<T>.__f_m_instanceUID(self) = UID.Create();
        }

        [Restores(LD + "/DataElement`1", "Create")]
        public static void DataElement1_Create<T>(LevelData.DataElement<T> self, LevelData a_level, T a_data) where T : ActorType {
            self.Data = a_data;
            LevelData.DataElement<T>.__f_m_instanceUID(self) = UID.Create();
            self.CreateInternal(a_level);
        }

        // Native: Coordinates = new ExpandableGrid<bool>("", 0, 0), then the DataElement<T> constructor.
        [Restores(LD + "/GridDataElement`1", ".ctor")]
        public static void GridDataElement1_Ctor<T>(LevelData.GridDataElement<T> self) where T : ActorType {
            self.Coordinates = new ExpandableGrid<bool>("", 0, 0);
            LevelData.DataElement<T>.__bf_FillColour(self) = new Color(1f, 1f, 1f, 1f);
        }

        // ================================================================ ActorData

        [Restores(LD + "/ActorData", ".ctor")]
        public static void ActorData_Ctor(LevelData.ActorData self) {
            LevelData.DataElement<ActorType>.__bf_FillColour(self) = new Color(1f, 1f, 1f, 1f);
        }

        [Restores(LD + "/ActorData", "CreateInternal")]
        public static void ActorData_CreateInternal(LevelData.ActorData self, LevelData a_level) =>
            a_level.m_actorData.Add(self);

        [Restores(LD + "/ActorData", "get_TypeUID")]
        public static UID ActorData_get_TypeUID(LevelData.ActorData self) => self.Data.GUID;

        [Restores(LD + "/ActorData", "get_FriendlyName")]
        public static string ActorData_get_FriendlyName(LevelData.ActorData self) {
            ref string name = ref LevelData.ActorData.__f_m_friendlyName(self);
            if (name == null || name.Length <= 0) {
                string typeName = self.Data.name;
                name = typeName.Substring(10, typeName.Length - 10);
            }
            return name;
        }

        // ================================================================ ZoneData

        // Native body only calls the GridDataElement<ZonedPropActorType> constructor.
        [Restores(LD + "/ZoneData", ".ctor")]
        public static void ZoneData_Ctor(LevelData.ZoneData self) { }

        [Restores(LD + "/ZoneData", "get_FillColour")]
        public static Color ZoneData_get_FillColour(LevelData.ZoneData self) =>
            self.Data.GetModule<ColourModule>().Colour;

        [Restores(LD + "/ZoneData", "CreateInternal")]
        public static void ZoneData_CreateInternal(LevelData.ZoneData self, LevelData a_level) =>
            a_level.m_zoneData.Add(self);

        [Restores(LD + "/ZoneData", "get_TypeUID")]
        public static UID ZoneData_get_TypeUID(LevelData.ZoneData self) => self.Data.GUID;

        [Restores(LD + "/ZoneData", "get_FriendlyName")]
        public static string ZoneData_get_FriendlyName(LevelData.ZoneData self) =>
            string.Format("{0} (Size: {1})", self.Data.name, self.Coordinates.FilledCellCount);

        // ================================================================ empty data constructors

        // Native bodies are empty (no field initialisers).
        [Restores(LD + "/DataElement", ".ctor")]
        public static void DataElement_Ctor(LevelData.DataElement self) { }

        [Restores(LD + "/FitoutData", ".ctor")]
        public static void FitoutData_Ctor(LevelData.FitoutData self) { }

        [Restores(LD + "/PermissionsData", ".ctor")]
        public static void PermissionsData_Ctor(LevelData.PermissionsData self) { }

        [Restores(LD + "/StorageData", ".ctor")]
        public static void StorageData_Ctor(LevelData.StorageData self) { }

        [Restores(LD + "/TownieData", ".ctor")]
        public static void TownieData_Ctor(LevelData.TownieData self) { }
    }
}
