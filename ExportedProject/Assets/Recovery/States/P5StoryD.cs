using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Calendar;
using Core.Cinematics;
using Core.Common;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Pooling;
using Core.Visuals.Types;
using Core.Items;
using Core.Level;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.Transitions.Subways;
using Core.Visuals.Types.Components;
using UnityEngine;
using UnityEngine.Pool;

namespace GGT.Recovery.States {
    // par5 "story" area, part D: Core.Transitions.Subways (SubwayManager.TryGetLine, SubwayColourBind),
    // Core.Items (ItemTemplate, GameData_ItemDropTime), Core.Cinematics.NetworkMessage_Cinematic.
    // Translated from isil-annotated/<Type>.txt and objdis.
    public static class P5StoryD {
        const string BIND = "Core.Transitions.Subways.SubwayColourBind";
        const string DROP = "Core.Items.GameData_ItemDropTime";
        const string NETMSG = "Core.Cinematics.NetworkMessage_Cinematic";

        // ================================================================ SubwayManager

        [Restores("Core.Transitions.Subways.SubwayManager", "TryGetLine", IsStatic = true)]
        public static bool Subway_TryGetLine(int a_actorId, out SubwayLineDef a_def, bool a_checkTransition) {
            a_def = null;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!Actor.__f_m_actorType(actor).HasModule<SubwayModule>(out SubwayModule module)) return false;
            if (module.LineDef != null) {
                a_def = module.LineDef;
                return true;
            }
            if (!a_checkTransition) return false;
            if (!TransitionModule.Component.Components.TryGet(a_actorId, out TransitionModule.Component transition)) return false;
            if (!transition.IsLinked) return false;
            ref LevelData.LevelRef levelRef = ref TransitionModule.Component.__f_m_levelRef(ref transition);
            int target;
            if (!levelRef.HasTarget) target = TransitionModule.Component.__f_m_targetId(ref transition);
            else target = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(levelRef.StaticTarget);
            return SubwayManager.TryGetLine(target, out a_def, false);
        }

        // ================================================================ SubwayColourBind

        [Restores(BIND, "OnSetBindsInternal")]
        public static void Bind_OnSetBindsInternal(SubwayColourBind self, bool a_isFreshlyCreated) {
            self.m_transitionId = self.AddListener<TransitionModule.Component>(self.EVENT_UpdateSubwayCols);
            self.EVENT_UpdateSubwayCols(self.m_actorId);
        }

        [Restores(BIND, "OnClearBindsInternal")]
        public static void Bind_OnClearBindsInternal(SubwayColourBind self) {
            if (self.m_transitionId <= 0) return;
            self.RemoveListener<TransitionModule.Component>(self.m_transitionId, self.EVENT_UpdateSubwayCols);
        }

        [Restores(BIND, "EVENT_UpdateSubwayCols")]
        public static void Bind_EVENT_UpdateSubwayCols(SubwayColourBind self, int a_actorid) {
            if (!SubwayManager.TryGetLine(self.m_actorId, out SubwayLineDef def, true)) {
                // inlined OnLineUnset
                self.SetIcon(Color.white);
                self.SetMats(Color.white);
                if (self.m_optionalLightMod != null) self.m_optionalLightMod.m_codeHookEnabled = false;
                return;
            }
            // inlined OnLineSet(def)
            Color colour = def.Colour;
            self.SetIcon(colour * self.m_iconColorMul);
            self.SetMats(colour);
            if (self.m_optionalLightMod != null) {
                self.m_optionalLightMod.m_cachedColor = colour;
                self.m_optionalLightMod.m_codeHookEnabled = true;
            }
        }

        [Restores(BIND, "EnsureMatRefs")]
        public static bool Bind_EnsureMatRefs(SubwayColourBind self) {
            if (self.m_materialTargets == null || self.m_materialTargets.Length == 0) return false;
            if (self.matRefs != null) return true;
            self.matRefs = new Material[self.m_materialTargets.Length];
            for (int i = 0; i < self.m_materialTargets.Length; i++) {
                SubwayColourBind.RendererMaterialTarget target = self.m_materialTargets[i];
                self.matRefs[i] = new Material(target.m_targetRenderer.sharedMaterials[target.m_materialIndex]);
            }
            for (int i = 0; i < self.m_materialTargets.Length; i++) {
                SubwayColourBind.RendererMaterialTarget target = self.m_materialTargets[i];
                Material[] materials = target.m_targetRenderer.sharedMaterials;
                materials[target.m_materialIndex] = self.matRefs[i];
                target.m_targetRenderer.sharedMaterials = materials;
            }
            return true;
        }

        [Restores(BIND, "SetIcon")]
        public static void Bind_SetIcon(SubwayColourBind self, Color a_col) {
            if (self.m_iconDisplay == null) return;
            self.m_iconDisplay.IconMatInstance.SetColor(IconDisplay.s_svColor, a_col);
        }

        [Restores(BIND, "SetMats")]
        public static void Bind_SetMats(SubwayColourBind self, Color a_col) {
            if (!self.EnsureMatRefs()) return;
            for (int i = 0; i < self.m_materialTargets.Length; i++) {
                string[] paramRefs = self.m_materialTargets[i].m_paramRefs;
                for (int j = 0; j < paramRefs.Length; j++) self.matRefs[i].SetColor(paramRefs[j], a_col);
            }
        }

        [Restores(BIND, "SetLight")]
        public static void Bind_SetLight(SubwayColourBind self, Color a_col) {
            if (self.m_optionalLightMod == null) return;
            self.m_optionalLightMod.m_cachedColor = a_col;
            self.m_optionalLightMod.m_codeHookEnabled = true;
        }

        [Restores(BIND, "DisableLight")]
        public static void Bind_DisableLight(SubwayColourBind self) {
            if (self.m_optionalLightMod == null) return;
            self.m_optionalLightMod.m_codeHookEnabled = false;
        }

        [Restores(BIND, "OnLineSet")]
        public static void Bind_OnLineSet(SubwayColourBind self, SubwayLineDef a_lineDef) {
            Color colour = a_lineDef.Colour;
            self.SetIcon(colour * self.m_iconColorMul);
            self.SetMats(colour);
            // inlined SetLight(colour)
            if (self.m_optionalLightMod != null) {
                self.m_optionalLightMod.m_cachedColor = colour;
                self.m_optionalLightMod.m_codeHookEnabled = true;
            }
        }

        [Restores(BIND, "OnLineUnset")]
        public static void Bind_OnLineUnset(SubwayColourBind self) {
            self.SetIcon(Color.white);
            self.SetMats(Color.white);
            // inlined DisableLight
            if (self.m_optionalLightMod != null) self.m_optionalLightMod.m_codeHookEnabled = false;
        }

        // ================================================================ ItemTemplate

        // Native does not call base.InitActorWithTemplateInternal.
        [Restores("Core.Items.ItemTemplate", "InitActorWithTemplateInternal")]
        public static void ItemTemplate_InitActorWithTemplateInternal(ItemTemplate self, Actor a_actor) {
            if (ItemSizeModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out ItemSizeModule.Component size)) {
                size.Source = self.m_itemSize;
                ItemSizeModule.Component.Components.Commit(size, true);
            }
            if (!self.m_iconModule.Override) return;
            if (IconModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out IconModule.Component icon)) {
                icon.Source = OverrideValue<IconModule>.__f_m_value(ref self.m_iconModule);
                IconModule.Component.Components.Commit(icon, true);
            }
        }

        // ================================================================ GameData_ItemDropTime

        [Restores(DROP, "EVENT_OnItemEnterStorage")]
        public static void Drop_EVENT_OnItemEnterStorage(GameData_ItemDropTime self, int a_itemId, int a_storageId) {
            if (StorageModule.Component.Components.TryGet(a_storageId, out StorageModule.Component storage) && StorageModule.__f_m_destroyOnBloodMoon(storage.Source)) {
                self.MarkItemAsDropped(a_itemId, SingletonManager<CalendarManager>.Instance.m_time);
                return;
            }
            // inlined MarkItemAsPickedUp(a_itemId)
            if (NetworkState.IsHostMachine) GameData_ItemDropTime.__f_m_droppedItemTimes(self).Remove(a_itemId);
        }

        [Restores(DROP, "OnNewDay")]
        public static void Drop_OnNewDay(GameData_ItemDropTime self) {
            self.TriggerBloodMoon(12);
        }

        [Restores(DROP, "TriggerBloodMoon")]
        public static void Drop_TriggerBloodMoon(GameData_ItemDropTime self, int a_timeSince) {
            int hourCount = SingletonManager<CalendarManager>.Instance.m_time.HourCount;
            using (CollectionPool<List<int>, int>.Get(out List<int> expired)) {
                foreach (KeyValuePair<int, int> entry in GameData_ItemDropTime.__f_m_droppedItemTimes(self)) {
                    if (entry.Value > hourCount - a_timeSince) continue;
                    if (!self.CanRemove(entry.Key)) continue;
                    expired.Add(entry.Key);
                }
                foreach (int item in expired) {
                    int parent = Actor.GetParentActor(item);
                    if (parent != item && StorageModule.Component.Components.TryGet(parent, out StorageModule.Component storage)) {
                        storage.Take(item);
                        storage.Commit(true);
                    }
                    SingletonManager<ActorManager>.Instance.DestroyActor(item, false);
                    GameData_ItemDropTime.__f_m_droppedItemTimes(self).Remove(item);
                }
            }
        }

        [Restores(DROP, "CanRemove")]
        public static bool Drop_CanRemove(GameData_ItemDropTime self, int a_item) {
            int parent = Actor.GetParentActor(a_item);
            if (parent == a_item) return true;
            if (StorageModule.Component.Components.TryGet(parent, out StorageModule.Component storage) && storage.Source != null)
                return StorageModule.__f_m_destroyOnBloodMoon(storage.Source);
            return false;
        }

        // ================================================================ NetworkMessage_Cinematic

        [Restores(NETMSG, "Dispatch", IsStatic = true)]
        public static void NetMsg_Dispatch(CinematicSequence.Data a_data) {
            if (!NetworkState.IsOnlineCoopHost) return;
            if (a_data.InjectedDialogue == null) return;
            NetworkMessage_Cinematic message = new NetworkMessage_Cinematic();
            message.Sequence = a_data.InjectedDialogue;
            DialogueCinematic.Sequence.Data data = new DialogueCinematic.Sequence.Data();
            data.SourceActor = a_data.SourceActor;
            data.Speaker = a_data.Speaker;
            message.Data = data;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.CINEMATIC, message.Serialize(), false);
        }

        [Restores(NETMSG, "Dispatch", IsStatic = true)]
        public static void NetMsg_Dispatch(CinematicController a_controller) {
            if (!NetworkState.IsOnlineCoopHost) return;
            if (!(CinematicController.__f_m_source(a_controller) is ScriptableObjectWithGUID)) return;
            NetworkMessage_Cinematic message = new NetworkMessage_Cinematic();
            message.Sequence = CinematicController.__f_m_source(a_controller);
            message.Data = a_controller.Data;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.CINEMATIC, message.Serialize(), false);
        }

        [Restores(NETMSG, "Serialize")]
        public static byte[] NetMsg_Serialize(NetworkMessage_Cinematic self) {
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            Serializer.__f_m_bw(writer).WriteSO<ScriptableObjectWithGUID>((ScriptableObjectWithGUID)self.Sequence);
            Serializer.__f_m_bw(writer).Write(self.Data != null);
            if (self.Data != null) self.Sequence.WriteNetworkData(self.Data, writer);
            Serializer.__f_m_bw(writer).Flush();
            return Serializer.__f_m_ms(writer).ToArray();
        }

        [Restores(NETMSG, "DeserializeMessage")]
        public static void NetMsg_DeserializeMessage(NetworkMessage_Cinematic self, byte[] a_bytes) {
            SerializerNetworkRead reader = new SerializerNetworkRead(a_bytes);
            self.Sequence = Serializer.__f_m_br(reader).ReadSO<ScriptableObjectWithGUID>() as ICinematicSource;
            if (!Serializer.__f_m_br(reader).ReadBoolean()) {
                self.Data = null;
                return;
            }
            self.Data = self.Sequence.ReadNetworkData(reader);
        }

        [Restores(NETMSG, "Validate")]
        public static bool NetMsg_Validate(NetworkMessage_Cinematic self) {
            return (self.Sequence as ScriptableObjectWithGUID) is object;
        }
        // ================================================================ ActorItemStorage

        [Restores("Core.Items.ActorItemStorage", "Sort")]
        public static void ActorItemStorage_Sort(ActorItemStorage self, int a_storageId) {
            using (ThreadSafeListPool<int>.Get(out List<int> items)) {
                foreach (int value in self.Values) items.Add(value);
                if (items.Count == 0) return;
                VisualItemSorting.__f_m_storages(Singleton<VisualItemSorting>.Instance).Remove(a_storageId);
                self.Clear();
                for (int i = 0; i < items.Count; i++) {
                    int item = items[i];
                    FluxOp_ItemLaunch.From(item, true);
                    ItemSizeModule.Component size = ItemSizeModule.Component.Components.Get(item);
                    ItemSize itemSize = ItemSizeModule.__f_m_itemSize(size.Source);
                    // inlined ItemStorage`1.CanAdd(Vector3Int)
                    if (!self.CanAdd(itemSize.m_itemSize)) {
                        Log.Error(string.Format("Whoops, can't seem to fit {0} back into storage.  I'll drop it", item));
                        Actor.DetachChild(item, false, false);
                        PositionModule.Component position = PositionModule.Component.Components.Get(item);
                        PositionModule.Component.LevelPosition levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
                        GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPosition).LevelIndex];
                        grid.TryGetNearestPathablePos(levelPosition, out PositionModule.Component.LevelPosition posOut, (PathFilter)1, -1, null, false, -1, false);
                        PositionModule.Component.SetPosition(item, posOut, true, false, false);
                        continue;
                    }
                    self.Add(itemSize.m_itemSize, item);
                }
            }
        }

        [Restores(BIND, "EDITOR_IconColorSet")]
        public static void Bind_EDITOR_IconColorSet(SubwayColourBind self, Color a_col) {
            self.SetMats(a_col);
        }

        // GuideEntry.ID setter (backing field m_id).
        [Restores("Core.Guide.GuideCollection/GuideEntry", "set_ID")]
        public static void GuideEntry_set_ID(ref Core.Guide.GuideCollection.GuideEntry self, Core.Utils.UID value) {
            Core.Guide.GuideCollection.GuideEntry.__f_m_id(ref self) = value;
        }
    }
}
