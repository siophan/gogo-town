using Core.Actors.Modules;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredPropBoundsCodex
    {
        [Restores("Core.Actors.Modules.ActorBoundsModule", "GetBoundsForProp")]
        public static Bounds GetBoundsForProp(int actorId)
        {
            var position = PositionModule.Components.Get(actorId);
            var footprint = FootprintModule.Components.Get(actorId);
            RectInt rectangle = FootprintModule.GetBounds(footprint.Footprint, true);
            var bounds = new Bounds(
                new Vector3(rectangle.x + rectangle.width * 0.5f, 0f, rectangle.y + rectangle.height * 0.5f),
                new Vector3(rectangle.width, 0f, rectangle.height));
            bounds.extents += new Vector3(0f, 0.05f, 0f);
            bounds.center += position.UnityWorldPosition;
            return bounds;
        }
    }
}
