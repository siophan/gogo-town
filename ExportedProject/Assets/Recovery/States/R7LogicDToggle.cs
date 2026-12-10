using System;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Localization;
using Core.Managers.Common;
using Core.UI.Visuals.Notifications;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.GameLogic.Logic.Elements.LogicElement_ToggleActive (ISIL LogicElement_ToggleActive.txt): switches the owner
    // actor on / off (player toggle on a building). The bodies read are the LogicComponent instantiations (Owner +44).
    public static class R7LogicDToggle {
        const string TA = "Core.GameLogic.Logic.Elements.LogicElement_ToggleActive";

        [Restores(TA, ".ctor")]
        public static void Ctor(LogicElement_ToggleActive self) { }

        // An active spawn hub can only be switched off while idle.
        [Restores(TA, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_ToggleActive self, T a_owner) where T : ILogicOwner {
            ActorComponent actor = ActorComponent.Components.Get(a_owner.Owner);
            if (actor.IsActive && SpawnHubModule.Component.Components.TryGet(a_owner.Owner, out SpawnHubModule.Component hub)) {
                return hub.State == SpawnHubModule.Component.EState.Idle;
            }
            return true;
        }

        // Flips ActorComponent.IsActive, clears a zero managed output, toggles the collider override, optionally
        // notifies ("Notifications/ToggleActive" / "Notifications/ToggleDisabled" with the actor name as VALUE) and raises
        // ACTOR_ENABLED / ACTOR_DISABLED.
        [Restores(TA, "Execute")]
        public static bool Execute<T>(LogicElement_ToggleActive self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ActorComponent actor = ActorComponent.Components.Get(a_owner.Owner);
            bool active = !actor.IsActive;
            actor.IsActive = active;
            actor.Commit(true);
            if (ManagedOutputModule.Component.Components.TryGet(a_owner.Owner, out ManagedOutputModule.Component output)
                && output.Data.HasValue && output.Data.Value == 0f) {
                output.Data.HasValue = false;
                output.Commit(true);
            }
            if (FootprintCollisionModifierModule.Component.Components.TryGet(a_owner.Owner, out FootprintCollisionModifierModule.Component _)) {
                FootprintCollisionModifierModule.Component.ApplyColliderOverride(actor.ActorId, !active);
            }
            if (LogicElement_ToggleActive.__f_m_andNotify(self)) {
                LocalizedString text = new LocalizedString(active ? "Notifications/ToggleActive" : "Notifications/ToggleDisabled");
                text.AddParameter("VALUE", actor.DisplayName);
                NotificationStyleSO style = LogicElement_ToggleActive.__f_m_notificationStyle(self);
                if (style != null) style.Trigger(text);
                else NotificationData.Add(new NotificationStyleSO.TextNotification(text));
            }
            GameEvent_Actor.Trigger(active ? "ACTOR_ENABLED" : "ACTOR_DISABLED", a_owner.Owner);
            a_success = true;
            return true;
        }
    }
}
