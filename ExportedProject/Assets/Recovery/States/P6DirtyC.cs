using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors.Types;
using Core.AI;
using Core.Colours;
using Core.Couriers;
using Core.Items;
using Core.NPC;
using Core.Pooling;
using Core.Produce;
using Core.Sim;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.States {
    // par6 "dirty" area, part C: debug-only text (GetDebugInfo, ToString, PrintItems, DebugStatus, GetDebug).
    public static class P6DirtyC {
        // ------------------------------------------------------------------ Core.Couriers

        // Native keeps only the walk over the order's items (the debug text was stripped from the build).
        [Restores("Core.Couriers.CourierComponent", "GetDebugInfo")]
        public static void CourierComponent_GetDebugInfo(ref CourierComponent self, ref StringBuilder a_builder) {
            if (self.ActiveOrderClient > 0) {
                CourierOrder order = self.GetOrder();
                foreach (KeyValuePair<ItemActorType, int> _ in order.ItemsToCollect) { }
            }
        }

        [Restores("Core.Couriers.CourierClientModule/Component", "GetDebugInfo")]
        public static void CourierClient_GetDebugInfo(ref CourierClientModule.Component self, ref StringBuilder a_builder) {
            if (self.ActiveOrders == null || self.ActiveOrders.Count <= 0) return;
            foreach (CourierOrder order in self.ActiveOrders) {
                StringBuilder builder = a_builder;
                builder.Append(string.Format("Active Order [{0}]", order.CourierId));
                builder.Append(Environment.NewLine);
                foreach (KeyValuePair<ItemActorType, int> item in order.ItemsToCollect) {
                    builder = a_builder;
                    builder.Append(string.Format("► {0} x {1}", item.Key.name, item.Value));
                    builder.Append(Environment.NewLine);
                }
            }
        }

        [Restores("Core.Couriers.CourierOrder", "ToString")]
        public static string CourierOrder_ToString(ref CourierOrder self) {
            if (self.ItemsToCollect == null) return "";
            string text = "";
            foreach (KeyValuePair<ItemActorType, int> item in self.ItemsToCollect)
                text = text + string.Format("{0} x {1}, ", item.Value, item.Key);
            return text;
        }

        [Restores("Core.Couriers.CourierSystem", "PrintItems")]
        public static void CourierSystem_PrintItems(StringBuilder a_sb, Dictionary<ItemActorType, int> a_items, string a_title) {
            a_sb.Append("  " + a_title);
            a_sb.Append(Environment.NewLine);
            if (a_items.Count == 0) {
                a_sb.Append("    ► none");
                a_sb.Append(Environment.NewLine);
                return;
            }
            foreach (KeyValuePair<ItemActorType, int> item in a_items) {
                // native reads the key's m_threadSafeName field directly (inlined name getter)
                a_sb.Append(string.Format("    ► {0} x {1}", item.Key.m_threadSafeName, item.Value));
                a_sb.Append(Environment.NewLine);
            }
        }

        // ------------------------------------------------------------------ ToString of data types

        [Restores("Core.NPC.NPCVisualData", "ToString")]
        public static string NPCVisualData_ToString(NPCVisualData self) {
            string text = "NPCVisualData: " + self.GetString(self.m_head, ActorVisualHumanBase.BodyItemType.HEAD);
            text = text + self.GetString(self.m_facialFeatures, ActorVisualHumanBase.BodyItemType.FACIAL_FEATURES);
            text = text + self.GetString(self.m_torso, ActorVisualHumanBase.BodyItemType.TORSO);
            text = text + self.GetString(self.m_legs, ActorVisualHumanBase.BodyItemType.LEGS);
            text = text + self.GetString(self.m_hat, ActorVisualHumanBase.BodyItemType.HAT);
            text = text + self.GetString(self.m_faceAccessory, ActorVisualHumanBase.BodyItemType.FACIAL_ACCESSORY);
            text = text + self.GetString(self.m_hair, ActorVisualHumanBase.BodyItemType.HAIR);
            text = text + self.GetString(self.m_facialHair, ActorVisualHumanBase.BodyItemType.FACIAL_HAIR);
            text = text + self.GetString(self.m_backpack, ActorVisualHumanBase.BodyItemType.BACKPACK);
            // inlined GetString(PaletteCollectionSO[]) for m_clothingPalettes
            PaletteCollectionSO[] palettes = self.m_clothingPalettes;
            string paletteText;
            if (palettes == null || palettes.Length == 0) {
                paletteText = string.Empty;
            } else {
                paletteText = "\nPalette Collection :: ";
                for (int i = 0; i < palettes.Length; i++) {
                    paletteText = paletteText + palettes[i].name;
                    if (i < palettes.Length - 1) paletteText = paletteText + " >> ";
                }
            }
            return text + paletteText;
        }

        [Restores("Core.Produce.WeightedQuantityProduce/ProduceItem", "ToString")]
        public static string ProduceItem_ToString(WeightedQuantityProduce.ProduceItem self) {
            string name = self.Produce != null ? self.Produce.name : "null";
            return string.Format("{0} x {1}", name, self.Quantity);
        }

        [Restores("Core.AI.SchedulePerformance/Timing", "ToString")]
        public static string Timing_ToString(ref SchedulePerformance.Timing self) {
            int framesAgo = SimThreadSafeVars.FrameCount - self.Frame;
            string frames = framesAgo.ToString();
            if (framesAgo > 10000) frames = "10000+";
            return string.Format("{0}ms {1} frames ago", self.Duration, frames);
        }

        // ------------------------------------------------------------------ pools / storage

        // Native inlines UnityEngine.Pool.ObjectPool<T>.CountActive / CountInactive / CountAll.
        [Restores("Core.Pooling.GenericObjectPool`1", "DebugStatus")]
        public static string GenericObjectPool_DebugStatus<T>() where T : GenericObjectPool.Item, new() {
            var pool = GenericObjectPool<T>.__f_s_pool();
            return string.Format("active:{0} / inactive:{1} ({2})", pool.CountActive, pool.CountInactive, pool.CountAll);
        }

        [Restores("Core.Items.ItemStorage`1", "GetDebug")]
        public static string ItemStorage_GetDebug<TQuantityKey>(ItemStorage<TQuantityKey> self) {
            string text = "";
            List<ItemStorage<TQuantityKey>.Item> items = ItemStorage<TQuantityKey>.__f_m_items(self);
            for (int i = 0; i < items.Count; i++) {
                ItemStorage<TQuantityKey>.Item item = items[i];
                text = text + string.Format("[{0}] .  Size {1}\n", item.Value, item.Size);
                items = ItemStorage<TQuantityKey>.__f_m_items(self);
            }
            return text;
        }
    }
}
