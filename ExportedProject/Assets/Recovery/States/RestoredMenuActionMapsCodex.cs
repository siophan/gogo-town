using Core.Actors;
using Core.Actors.Modules;
using Core.Managers.Common;
using Core.Networking;
using Core.UI;

namespace GGT.Recovery.States
{
    public static class RestoredMenuActionMapsCodex
    {
        [Restores("Core.UI.ActionMapMenu", "get_ActionMap")]
        public static Core.Actors.Actions.ActionMap Map(ActionMapMenu self) => self.m_actionMap;

        [Restores("Core.UI.ActionMapMenu/IActionMapMenu", "PushMap", IsStatic = true)]
        public static void Push(int actorId, ActionMapMenu.IActionMapMenu menu)
        {
            if (NetworkState.IsOnlineCoopClient) return;
            var component = ActionMapModule.Components.Get(actorId);
            component.PushMap(menu.ActionMap, -1, true);
            ActionMapModule.Components.Commit(component, true);
        }

        [Restores("Core.UI.ActionMapMenu/IActionMapMenu", "PopMap", IsStatic = true)]
        public static void Pop(int actorId, ActionMapMenu.IActionMapMenu menu)
        {
            if (NetworkState.IsOnlineCoopClient || GameManager.IsQuitting || actorId < 1 || actorId > 4) return;
            if (!ActorManager.Instance.HasActor(actorId, true)) return;
            var component = ActionMapModule.Components.Get(actorId);
            component.PopMap(menu.ActionMap);
            ActionMapModule.Components.Commit(component, true);
        }
    }
}
