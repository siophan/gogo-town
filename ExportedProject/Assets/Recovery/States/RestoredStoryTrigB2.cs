using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids.Pathing;
using Core.Sim.Systems;
using Core.Story;
using Core.Story.Elements.Triggers;
using Core.Widgets;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryElement_Trigger_*.txt (second half of the storytrigB area).
    public static class RestoredStoryTrigB2
    {
        const string NS = "Core.Story.Elements.Triggers.";

        // ---- StoryElement_Trigger_RemoveFromInventory ----
        const string UAPP = NS + "StoryElement_Trigger_UnlockApp";

        const string RFI = NS + "StoryElement_Trigger_RemoveFromInventory";

        [Restores(RFI, ".ctor")]
        public static void RFI_Ctor(StoryElement_Trigger_RemoveFromInventory self)
        {
        }

        [Restores(RFI, "Apply")]
        public static bool RFI_Apply(StoryElement_Trigger_RemoveFromInventory self, StoryExecutor a_executor)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_Props props);
            PropActorType[] propTypes = StoryElement_Trigger_RemoveFromInventory.__f_m_props(self);
            for (int i = 0; i < propTypes.Length; i++)
                props.RemoveEntry(propTypes[i]); // inlined natively
            return true;
        }

        // ---- StoryElement_Trigger_Log ----
        const string LOG = NS + "StoryElement_Trigger_Log";

        [Restores(LOG, ".ctor")]
        public static void Log_Ctor(StoryElement_Trigger_Log self)
        {
        }

        [Restores(LOG, "ExecuteInternal")]
        public static void Log_ExecuteInternal(StoryElement_Trigger_Log self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            // native: the log call is compiled out of the shipped build; only the completion remains
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_UnlockWidget ----
        const string UW = NS + "StoryElement_Trigger_UnlockWidget";

        [Restores(UW, ".ctor")]
        public static void UW_Ctor(StoryElement_Trigger_UnlockWidget self)
        {
        }

        [Restores(UW, "ExecuteInternal")]
        public static void UW_ExecuteInternal(StoryElement_Trigger_UnlockWidget self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            if (GameDataManager.Instance.TryGetData(out GameData_WidgetData widgets))
            {
                GameData_WidgetData.__f_m_widgetsFromStories(widgets).Add(StoryElement_Trigger_UnlockWidget.__f_m_widget(self));
                widgets.RecalculateAvailableWidgets();
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_MoveStoryActor ----
        const string MSA = NS + "StoryElement_Trigger_MoveStoryActor";

        [Restores(MSA, ".ctor")]
        public static void MSA_Ctor(StoryElement_Trigger_MoveStoryActor self)
        {
        }

        [Restores(MSA, "ExecuteInternal")]
        public static void MSA_ExecuteInternal(StoryElement_Trigger_MoveStoryActor self, StoryExecutor a_executor, StoryElement_Trigger_MoveStoryActor.ElementData a_data)
        {
            int actorId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_MoveStoryActor.__f_m_targetStoryActor(self).StaticTarget);
            int targetId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_MoveStoryActor.__f_m_targetPosition(self).StaticTarget);
            if (actorId == -1 || targetId == -1
                || !PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component actorPos)
                || !PositionModule.Component.Components.TryGet(targetId, out PositionModule.Component targetPos))
            {
                a_executor.CompleteElement(self, true);
                return;
            }

            Vector3 heading = new Vector3(0f, 0f, -1f);
            if (StoryElement_Trigger_MoveStoryActor.__f_m_useDestinationRotation(self)
                && RotationModule.Component.Components.TryGet(targetId, out RotationModule.Component rotation))
                heading = rotation.Heading;

            LevelPosition actorLevelPos = PositionModule.Component.__f_m_levelPosition(ref actorPos);
            LevelPosition targetLevelPos = PositionModule.Component.__f_m_levelPosition(ref targetPos);
            Vector2 offset = StoryElement_Trigger_MoveStoryActor.__f_m_offset(self);
            Vector3 targetWorld = targetLevelPos.WorldPosition; // inlined natively
            Vector3 destination = targetWorld + new Vector3(offset.x, 0f, offset.y);
            LevelPosition end = new LevelPosition(destination, targetLevelPos.Level); // inlined natively
            PathDestination path = new PathDestination(actorLevelPos, end, targetWorld + heading, PathFilter.NONE, PathFilter.NONE, 0f); // inlined natively
            RoutingSystem.Component.RouteTo(actorId, path);

            if (!StoryElement_Trigger_MoveStoryActor.__f_m_waitForComplete(self))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            a_data.Listen(actorId); // inlined natively
        }

        [Restores(MSA, "CleanInternal")]
        public static void MSA_CleanInternal(StoryElement_Trigger_MoveStoryActor self, StoryExecutor a_executor, StoryElement_Trigger_MoveStoryActor.ElementData a_data)
        {
            if (StoryElement_Trigger_MoveStoryActor.__f_m_waitForComplete(self))
                a_data.StopListen(); // inlined natively
        }

        // ---- StoryElement_Trigger_MoveStoryActor.ElementData ----
        const string MSA_D = MSA + "/ElementData";

        [Restores(MSA_D, ".ctor")]
        public static void MSAData_Ctor(StoryElement_Trigger_MoveStoryActor.ElementData self)
        {
        }

        [Restores(MSA_D, "Listen")]
        public static void MSAData_Listen(StoryElement_Trigger_MoveStoryActor.ElementData self, int a_actorId)
        {
            StoryElement_Trigger_MoveStoryActor.ElementData.__f_m_targetActorId(self) = a_actorId;
            ComponentManager.Instance.Events.AddEventListener<RoutingSystem.Component>(a_actorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnRoutingChanged));
        }

        [Restores(MSA_D, "StopListen")]
        public static void MSAData_StopListen(StoryElement_Trigger_MoveStoryActor.ElementData self)
        {
            ComponentManager.Instance.Events.RemoveEventListener<RoutingSystem.Component>(
                StoryElement_Trigger_MoveStoryActor.ElementData.__f_m_targetActorId(self),
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnRoutingChanged));
        }

        [Restores(MSA_D, "OnRoutingChanged")]
        public static void MSAData_OnRoutingChanged(StoryElement_Trigger_MoveStoryActor.ElementData self, int a_actorid)
        {
            int target = StoryElement_Trigger_MoveStoryActor.ElementData.__f_m_targetActorId(self);
            if (a_actorid != target)
                return;
            RoutingSystem.Component routing = RoutingSystem.Component.Components.Get(target);
            if (routing.Status == RoutingSystem.Component.ERouteStatus.Complete)
                StoryManager.Instance.CompleteElement(self);
        }

        // ---- editor descriptions (story editor labels) ----

        [Restores(NS + "StoryElement_Trigger_PauseTimeOfDay", "get_ElementEditorDescription")]
        public static string PTOD_get_ElementEditorDescription(StoryElement_Trigger_PauseTimeOfDay self)
        {
            return (StoryElement_Trigger_PauseTimeOfDay.__f_m_pause(self) ? "Pause" : "Resume") + " time of day";
        }

        [Restores(NS + "StoryElement_Trigger_SetDialogueRepeatable", "get_ElementEditorDescription")]
        public static string SDR_get_ElementEditorDescription(StoryElement_Trigger_SetDialogueRepeatable self)
        {
            return "Repeatable dialogue " + (StoryElement_Trigger_SetDialogueRepeatable.__f_m_repeatable(self) ? "On" : "Off");
        }

        [Restores(NS + "StoryElement_Trigger_Spawn", "get_ElementEditorDescription")]
        public static string Spawn_get_ElementEditorDescription(StoryElement_Trigger_Spawn self)
        {
            return string.Format("Trigger {0}{1}", StoryElement_Trigger_Spawn.__f_m_spawnEvent(self),
                StoryElement_Trigger_Spawn.__f_m_immediately(self) ? " Immediately" : "Next Available");
        }

        [Restores(UAPP, "get_ElementEditorDescription")]
        public static string UnlockApp_get_ElementEditorDescription(StoryElement_Trigger_UnlockApp self)
        {
            Core.Phone.PhoneAppDef app = StoryElement_Trigger_UnlockApp.__f_m_phoneApp(self);
            return "Unlock Phone App: " + (app ? app.name : "null");
        }

        [Restores(UW, "get_ElementEditorDescription")]
        public static string UW_get_ElementEditorDescription(StoryElement_Trigger_UnlockWidget self)
        {
            WidgetHUDDef widget = StoryElement_Trigger_UnlockWidget.__f_m_widget(self);
            return "Unlock Widget: " + (widget ? widget.name : "null");
        }

        [Restores(NS + "StoryElement_Trigger_UnlockGuideEntry", "get_ElementEditorDescription")]
        public static string UGE_get_ElementEditorDescription(StoryElement_Trigger_UnlockGuideEntry self)
        {
            string[] entries = StoryElement_Trigger_UnlockGuideEntry.__f_m_guideEntries(self);
            return "Unlock Guide Entry: " + (entries != null ? string.Join(", ", entries) : "");
        }
    }
}
