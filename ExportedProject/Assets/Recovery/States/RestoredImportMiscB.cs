using System;
using System.Collections.Generic;
using System.Text;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Collectables;
using Core.Common.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.ImportExport;
using Core.Localization;
using Core.Managers;
using Core.Pooling;
using Core.Sandbox;
using Core.Serialization;
using Core.Utils;
using UnityEngine.AddressableAssets;
using DroneC = Core.ImportExport.ImportDroneModule.Component;
using ExportItem = Core.ImportExport.ExportCatalogueSO.ExportItem;
using ImportItem = Core.ImportExport.ImportCatalogueSO.ImportItem;

namespace GGT.Recovery.States {
    // Import drone state machine, ImportExportModule child lookup, export slots, export / import catalogue entries and
    // the actor-type import/export item. Translated from Ghidra pseudocode + ISIL of GameAssembly.dll.
    public static class RestoredImportMiscB {
        const string DRONE = "Core.ImportExport.ImportDroneModule/Component";
        const string IEM = "Core.ImportExport.ImportExportModule";
        const string SLOT = "Core.ImportExport.ExportSlot";
        const string EI = "Core.ImportExport.ExportCatalogueSO/ExportItem";
        const string II = "Core.ImportExport.ImportCatalogueSO/ImportItem";
        const string IEI = "Core.ImportExport.ImportExportItem";
        const string IEAT = "Core.ImportExport.ImportExportItem_ActorType";

        // CalendarManager time in whole minutes, inlined by native (floor(TotalTimeInSeconds / SecondsPerMinute)).
        static int NowInMinutes() {
            double seconds = SingletonManager<CalendarManager>.Instance.m_time.TotalTimeInSeconds;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            return (int)Math.Floor(seconds / (double)data.SecondsPerMinute);
        }

        // ================================================================ ImportDroneModule.Component

        [Restores(DRONE, "SerializeChild")]
        public static void Drone_SerializeChild(ref DroneC self, Serializer a_serializer) {
            a_serializer.AddInt(64, ref self.OwnerPlayerId, 0);
            a_serializer.AddFloat(64, ref self.DroneSpawnTime, 0f);
            a_serializer.RemoveFloat(64, 68);
            a_serializer.AddEnum(64, ref self.DroneState, ImportDroneModule.EDroneState.Waiting);
            if (a_serializer.IsReading && self.DroneState == ImportDroneModule.EDroneState.Init)
                self.DroneState = ImportDroneModule.EDroneState.Waiting;
            a_serializer.AddChildSerialize(68, ref self.DroneTimeCounter);
        }

        [Restores(DRONE, "ProcessDroneState")]
        public static bool ProcessDroneState(ref DroneC a_droneC, ImportExportSO.HostInstance a_hostInstance,
            CalendarTime a_time) {
            switch (a_droneC.DroneState) {
                case ImportDroneModule.EDroneState.Init:
                    return false;
                case ImportDroneModule.EDroneState.Waiting: {
                    a_droneC.DroneState = ImportDroneModule.EDroneState.Entering;
                    TimeCounter counter = default;
                    counter.SetTimeRemaining(a_hostInstance.Source.DroneEnterDuration);
                    a_droneC.DroneTimeCounter = counter;
                    return false;
                }
                case ImportDroneModule.EDroneState.Entering: {
                    if (!a_droneC.DroneTimeCounter.IsComplete(a_time)) return false;
                    TimeCounter counter = default;
                    counter.SetTimeRemaining(a_hostInstance.Source.DroneDropDuration);
                    a_droneC.DroneState = ImportDroneModule.EDroneState.Dropping;
                    a_droneC.DroneTimeCounter = counter;
                    return false;
                }
                case ImportDroneModule.EDroneState.Dropping: {
                    if (!a_droneC.DroneTimeCounter.IsComplete(a_time)) return false;
                    a_hostInstance.SpawnDroneContents(a_droneC.OwnerPlayerId, a_droneC.ActorId);
                    TimeCounter counter = default;
                    counter.SetTimeRemaining(a_hostInstance.Source.DroneExitDuration);
                    a_droneC.DroneState = ImportDroneModule.EDroneState.Exiting;
                    a_droneC.DroneTimeCounter = counter;
                    return false;
                }
                case ImportDroneModule.EDroneState.Exiting:
                    if (!a_droneC.DroneTimeCounter.IsComplete(a_time)) return false;
                    a_droneC.DroneTimeCounter.Clear();
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ================================================================ ImportExportModule

        [Restores(IEM, "get_Id")]
        public static string ImportExportModule_get_Id(ImportExportModule self) => self.ImportExportType.ToString();

        [Restores(IEM, "TryGetComponentInChildren")]
        public static bool TryGetComponentInChildren(int a_target, ImportExportModule.EImportExportType a_type,
            out ImportExportModule.Component a_component) {
            if (ImportExportModule.Component.Components.TryGet(a_target, out a_component) &&
                a_component.Source.ImportExportType == a_type)
                return true;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_target, out Actor actor)) return false;
            foreach (int child in Actor.__f_m_children(actor)) {
                if (ImportExportModule.TryGetComponentInChildren(child, a_type, out a_component)) return true;
            }
            return false;
        }

        [Restores(IEM + "/Component", "SerializeChild")]
        public static void ImportExportC_SerializeChild(ref ImportExportModule.Component self, Serializer a_serializer) {
        }

        // ================================================================ ExportSlot

        [Restores(SLOT, ".ctor")]
        public static void Slot_Ctor(ExportSlot self) {
            ExportSlot.__f_m_quantityExported(self) = new Dictionary<ItemActorType, int>();
        }

        [Restores(SLOT, "get_ExpireTimeInMinutes")]
        public static int Slot_get_ExpireTimeInMinutes(ExportSlot self) {
            if (!ExportSlot.__f_m_hasExpireTime(self)) return -1;
            return ExportSlot.__f_m_expireTime(self) - NowInMinutes();
        }

        [Restores(SLOT, "Serialize")]
        public static void Slot_Serialize(ExportSlot self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        [Restores(SLOT, "SerializeChild")]
        public static void Slot_SerializeChild(ExportSlot self, Serializer a_serializer) {
            ExportSlot.__f_m_activeExport(self).AddSerialize(a_serializer, 14);
            a_serializer.AddTallyDictionary(14, ref ExportSlot.__f_m_quantityExported(self),
                new Dictionary<ItemActorType, int>());
            a_serializer.AddInt(14, ref ExportSlot.__f_m_expireTimeInMinutes_old(self), 0);
            a_serializer.AddBool(14, ref ExportSlot.__f_m_hasExpireTime(self), false);
            a_serializer.AddInt(64, ref ExportSlot.__f_m_expireTime(self), 0);
            if (a_serializer.Version < 64 && ExportSlot.__f_m_hasExpireTime(self)) {
                ExportSlot.__f_m_expireTime(self) = NowInMinutes() + ExportSlot.__f_m_expireTimeInMinutes_old(self);
            }
        }

        [Restores(SLOT, "SetDefaultValues")]
        public static void Slot_SetDefaultValues(ExportSlot self) {
        }

        [Restores(SLOT, "TryGetExportedQuantity")]
        public static bool Slot_TryGetExportedQuantity(ExportSlot self, ItemActorType a_item, out int quantity) {
            if (ExportSlot.__f_m_quantityExported(self).TryGetValue(a_item, out quantity)) return true;
            quantity = 0;
            return false;
        }

        [Restores(SLOT, "GetCollectedTally")]
        public static int Slot_GetCollectedTally(ExportSlot self) {
            int total = 0;
            foreach (KeyValuePair<ItemActorType, int> pair in ExportSlot.__f_m_quantityExported(self)) total += pair.Value;
            return total;
        }

        [Restores(SLOT, "AddToExports")]
        public static void Slot_AddToExports(ExportSlot self, ItemActorType a_item) {
            Dictionary<ItemActorType, int> exported = ExportSlot.__f_m_quantityExported(self);
            if (!exported.TryGetValue(a_item, out int _)) ExportSlot.__f_m_quantityExported(self)[a_item] = 0;
            Dictionary<ItemActorType, int> dict = ExportSlot.__f_m_quantityExported(self);
            dict[a_item] = dict[a_item] + 1;
        }

        [Restores(SLOT, "SetActive")]
        public static void Slot_SetActive(ExportSlot self, ExportSlot a_slot, ExportItem a_exportItem) {
            ExportSlot.__f_m_activeExport(self) = ExportSlot.__f_m_activeExport(a_slot);
            self.SetTime(DataSourceValue<int>.GetOrElse(a_exportItem.MinutesToComplete, 0));
            ExportSlot.__f_m_quantityExported(self).Clear();
        }

        [Restores(SLOT, "Clear")]
        public static void Slot_Clear(ExportSlot self) {
            ExportSlot.__f_m_activeExport(self) = UID.Invalid;
            ExportSlot.__f_m_quantityExported(self).Clear();
            ExportSlot.__f_m_expireTime(self) = -1;
            ExportSlot.__f_m_hasExpireTime(self) = false;
        }

        [Restores(SLOT, "AddToPendingSlot")]
        public static void Slot_AddToPendingSlot(ExportSlot self, UID a_chosenId, int a_duration) {
            ExportSlot.__f_m_activeExport(self) = a_chosenId;
            self.SetTime(a_duration);
        }

        [Restores(SLOT, "SetTime")]
        public static void Slot_SetTime(ExportSlot self, int a_duration) {
            ExportSlot.__f_m_hasExpireTime(self) = a_duration > 0;
            if (a_duration <= 0) {
                ExportSlot.__f_m_expireTime(self) = -1;
                return;
            }
            ExportSlot.__f_m_expireTime(self) = NowInMinutes() + a_duration;
        }

        // ================================================================ ExportCatalogueSO (+ ExportItem, ItemQuantity)

        [Restores("Core.ImportExport.ExportCatalogueSO", ".ctor")]
        public static void ExportCatalogue_Ctor(ExportCatalogueSO self) {
        }

        [Restores(EI, "set_ID")]
        public static void ExportItem_set_ID(ref ExportItem self, UID value) {
            ExportItem.__f_m_id(ref self) = value;
        }

        [Restores(EI, "get_DebugName")]
        public static string ExportItem_get_DebugName(ref ExportItem self) {
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                // Reward.DebugName / Quantity.DebugName are inlined by native as the Ref's Name field.
                builder.Append(string.Format("T{0} [Reward: {1} ", self.RequiredTier, self.Reward.Name));
                builder.Length = builder.Length - 1;
                builder.Append("] (");
                if (self.Items != null) {
                    bool any = false;
                    for (int i = 0; i < self.Items.Length; i++) {
                        ExportItem.ItemQuantity quantity = self.Items[i];
                        if (quantity.Item == null) continue;
                        any = true;
                        builder.Append(quantity.Quantity.Name).Append(" x ").Append(quantity.Item.name).Append(", ");
                    }
                    if (any) builder.Length = builder.Length - 2;
                }
                builder.Append(")");
                return builder.ToString();
            }
        }

        [Restores(EI, "get_DisplayName")]
        public static LocalizedString ExportItem_get_DisplayName(ref ExportItem self) {
            if (ExportItem.__f_m_displayName(ref self).IsEmpty && self.Items.Length == 1)
                return self.Items[0].Item.DisplayName;
            return ExportItem.__f_m_displayName(ref self);
        }

        [Restores(EI, "OnBeforeSerialize")]
        public static void ExportItem_OnBeforeSerialize(ref ExportItem self) {
        }

        [Restores(EI, "OnAfterDeserialize")]
        public static void ExportItem_OnAfterDeserialize(ref ExportItem self) {
        }

        [Restores(EI, "GetTime")]
        public static int ExportItem_GetTime(ref ExportItem self, bool a_isActive) {
            DataSourceValue<int>.Data data;
            if (a_isActive) {
                if (!self.MinutesToComplete.TryResolve(out data, true)) return 0;
            } else {
                if (!self.MinutesToChoose.TryResolve(out data, true)) return 0;
            }
            return data.Value;
        }

        [Restores(EI + "/ItemQuantity", "GetQuantity")]
        public static int ItemQuantity_GetQuantity(ref ExportItem.ItemQuantity self) {
            if (!self.Quantity.TryResolve(out DataSourceValue<int>.Data data, true)) return 0;
            return data.Value;
        }

        // ================================================================ ImportCatalogueSO (+ ImportItem)

        [Restores("Core.ImportExport.ImportCatalogueSO", ".ctor")]
        public static void ImportCatalogue_Ctor(ImportCatalogueSO self) {
        }

        [Restores(II, "set_ID")]
        public static void ImportItem_set_ID(ImportItem self, UID value) {
            ImportItem.__f_m_id(self) = value;
        }

        [Restores(II, "get_DebugName")]
        public static string ImportItem_get_DebugName(ImportItem self) {
            string text = self.Contents == null
                ? "Null"
                : string.Format("${0} {1}x{2}", self.Cost, self.Contents.DisplayName, self.Quantity);
            return text ?? "";
        }

        [Restores(II, "get_HasLimitedQuantity")]
        public static bool ImportItem_get_HasLimitedQuantity(ImportItem self) {
            if (SandboxModeHelper.IsSandboxMode) return false;
            return self.HasLimitedQuantityBeforeRestock;
        }

        [Restores(II, "OnBeforeSerialize")]
        public static void ImportItem_OnBeforeSerialize(ImportItem self) {
        }

        [Restores(II, "OnAfterDeserialize")]
        public static void ImportItem_OnAfterDeserialize(ImportItem self) {
        }

        [Restores(II, "OnApply")]
        public static void ImportItem_OnApply(ImportItem self, int a_playerId, int a_sourceId) {
            if (self.Contents == null) return;
            int quantity = DataSourceValue<int>.GetOrElse(self.Quantity, 0);
            if (quantity <= 0) return;
            self.Contents.OnApply(a_playerId, a_sourceId, quantity);
        }

        // ================================================================ ImportExportItem (+ _ActorType)

        [Restores(IEI, ".ctor")]
        public static void ImportExportItem_Ctor(ImportExportItem self) {
        }

        [Restores(IEI, "Contains")]
        public static bool ImportExportItem_Contains(ImportExportItem self, ActorType a_actorType) => false;

        [Restores(IEAT, ".ctor")]
        public static void ActorTypeItem_Ctor(ImportExportItem_ActorType self) {
        }

        [Restores(IEAT, "Contains")]
        public static bool ActorTypeItem_Contains(ImportExportItem_ActorType self, ActorType a_actorType) =>
            self.Actor == a_actorType;

        [Restores(IEAT, "get_DisplayName")]
        public static LocalizedString ActorTypeItem_get_DisplayName(ImportExportItem_ActorType self) {
            if (self.Actor != null) return self.Actor.DisplayName;
            return LocalizedString.Empty;
        }

        [Restores(IEAT, "get_Icon")]
        public static AssetReferenceSprite ActorTypeItem_get_Icon(ImportExportItem_ActorType self) =>
            IconModule.GetIcon(self.Actor);

        [Restores(IEAT, "get_DebugName")]
        public static string ActorTypeItem_get_DebugName(ImportExportItem_ActorType self) {
            if (self.Actor != null) return self.Actor.name;
            return "No ActorType Set";
        }

        [Restores(IEAT, "get_ExportIdentifier")]
        public static string ActorTypeItem_get_ExportIdentifier(ImportExportItem_ActorType self) {
            if (self.Actor != null) return self.Actor.name;
            return "";
        }

        [Restores(IEAT, "get_IsDiscovered")]
        public static bool ActorTypeItem_get_IsDiscovered(ImportExportItem_ActorType self) {
            ActorType actor = self.Actor;
            if (actor is PropActorType) {
                SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Props props);
                return props.IsDiscovered(actor.GUID);
            }
            if (actor is VehicleActorType && GameData_Inventory_GenericCollection.Instance != null)
                return GameData_Inventory_GenericCollection.Instance.IsDiscovered(actor.GUID);
            return IDiscoverable.IsDiscovered(actor);
        }

        [Restores(IEAT, "OnApply")]
        public static void ActorTypeItem_OnApply(ImportExportItem_ActorType self, int a_playerId, int a_sourceActor,
            int a_quantity) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_sourceActor);
            if (self.Actor is ItemActorType || self.Actor is VehicleActorType) {
                SingletonManager<ActorManager>.Instance.CreateAndLaunchActors(a_sourceActor, self.Actor,
                    PositionModule.Component.__f_m_levelPosition(ref posC), a_quantity, 0.5f, 2f, true, -1f);
            } else if (self.Actor is ICollectable collectable) {
                CollectableSystem.CreateCollectableForType(a_sourceActor, collectable, a_quantity);
            } else {
                Log.Error(self.Actor.name + " is not supported in import");
                return;
            }
            Singleton<AchievementStats>.Instance.AddValue(a_playerId, AchievementStatUnlock.ECode.IMPORT_ITEMS,
                self.Actor, a_quantity);
        }
    }
}
