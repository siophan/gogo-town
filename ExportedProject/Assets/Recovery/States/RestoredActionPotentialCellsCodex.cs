using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Grids;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredActionPotentialCellsCodex {
  // Native 0x180EA6DD0. The caller owns the cell list; only the arc list is cleared.
  [Restores("Core.Actors.Actions.ActionUtils", "CalculatePotentialCells")]
  public static void Calculate(int a_actorId, ActionMap a_actionMap, ref List<Vector2Int> a_cells, ref List<Vector2> a_arcPoints) {
   PositionModule.Components.TryGet(a_actorId, out var position);
   RotationModule.Component.Components.TryGet(a_actorId, out var rotation);
   Vector3 centre = position.GridWorldPosition;
   float halfAngle = a_actionMap.ActionAngle * .5f;
   Vector3 direction = (rotation.Rotation * Vector3.forward).normalized;
   Vector3 endpoint = position.GridWorldPosition + direction * a_actionMap.ActionRange.y;
   float angle = MathF.Atan2(endpoint.z - centre.z, endpoint.x - centre.x);
   float from = angle - halfAngle * .01745329238474369f;
   float to = angle + halfAngle * .01745329238474369f;
   if (a_arcPoints == null) a_arcPoints = new List<Vector2>();
   a_arcPoints.Clear();
   ShapeHelper.GenerateArc(centre, a_actionMap.ActionRange.y, from, to, 10, ref a_arcPoints);
   ShapeHelper.GenerateArc(centre, a_actionMap.ActionRange.x, to, from, 10, ref a_arcPoints);
   float outer = a_actionMap.ActionRange.y, inner = a_actionMap.ActionRange.x;
   int minX = Mathf.FloorToInt(centre.x - outer), maxX = Mathf.FloorToInt(centre.x + outer);
   int maxZ = Mathf.FloorToInt(centre.z + outer), minZ = Mathf.FloorToInt(centre.z - outer);
   if (ActionUtils.s_arcPoints == null) ActionUtils.s_arcPoints = new List<Vector2>{Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero};
   for (int z = maxZ; z >= minZ; z--) for (int x = minX; x <= maxX; x++) {
    ActionUtils.s_arcPoints[0] = new Vector2(x,z);
    ActionUtils.s_arcPoints[1] = new Vector2(x+1,z);
    ActionUtils.s_arcPoints[2] = new Vector2(x+1,z+1);
    ActionUtils.s_arcPoints[3] = new Vector2(x,z+1);
    if (ShapeHelper.IsInArc(ActionUtils.s_arcPoints,a_arcPoints)) a_cells.Add(new Vector2Int(x,z));
   }
   Vector3 origin = position.GridWorldPosition;
   Vector2 sortCentre = new Vector2(origin.x+direction.x*inner, origin.z+direction.z*inner);
   RuntimeHelpers.RunClassConstructor(typeof(GridHelper).TypeHandle);
   a_cells.Sort((a,b)=> {
    float ax=a.x+.5f-sortCentre.x, ay=a.y+.5f-sortCentre.y;
    float bx=b.x+.5f-sortCentre.x, by=b.y+.5f-sortCentre.y;
    return (ax*ax+ay*ay).CompareTo(bx*bx+by*by);
   });
  }
  // Native 0x180C41100: Get (not TryGet), resolve the actor's level grid, append its neighbours.
  [Restores("Core.Sim.Systems.PlayerActionSystem", "AddSurroundingCells")]
  public static void Surrounding(Actor a_actor, ref List<Vector2Int> a_potentialCells) {
   var position = PositionModule.Components.Get(a_actor.Id);
   position.GetGridRef().GetSurroundingCells(position.GridWorldPosition, ref a_potentialCells);
  }
 }
}
