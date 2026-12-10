using Core.Actors.Modules;
using Core.Grids;
using Core.UI;
using Core.UI.Visuals;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredWorldSpaceActorAttachCodex
    {
        [Restores("Core.UI.Visuals.UIV_WorldSpaceActorAttach", "DoLateUpdateInternal")]
        public static void LateUpdate(UIV_WorldSpaceActorAttach self, float deltaTime)
        {
            if (self.m_active != UIBehaviour.ETransitioningState.True || self.BindTarget <= 0)
            {
                return;
            }

            var position = PositionModule.Components.Get(self.BindTarget);
            var grid = GridManager.Instance[self.OwnerPlayerId];
            if (position.Level != grid.Level)
            {
                self.Deactivate(true);
                return;
            }

            Vector3 targetPosition = position.GridWorldPosition + self.m_worldOffset;
            if (!self.TryGetWorldToScreenPoint(targetPosition, out Vector2 screenPosition))
            {
                self.Deactivate(true);
                return;
            }

            self.Activate(true);
            self.transform.position = new Vector3(screenPosition.x, screenPosition.y, 0f);
        }
    }
}
