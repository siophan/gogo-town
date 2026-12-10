using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Serialization;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using PTC = Core.Actors.Modules.PipeTechModule.Component;
using SimPoint = Core.Actors.Modules.PipeTechModule.Component.SimPoint;

namespace GGT.Recovery.States
{
    // Native: PipeTechModule.txt, PipeTechModule_NestedType_Component*.txt (float code read from objdis).
    // A hose tool: a chain of sim points from the tool (index 0) to the anchor (last index), laid out while walking,
    // relaxed by a fake-physics pass and spooled back in when the hose runs out.
    public static class R8ModBPipe
    {
        const string PM = "Core.Actors.Modules.PipeTechModule";
        const string PC = "Core.Actors.Modules.PipeTechModule/Component";
        const string SP = "Core.Actors.Modules.PipeTechModule/Component/SimPoint";

        static ref SimPoint[] Points(ref PTC self) => ref PTC.__f_m_simPoints(ref self);
        static ref int Count(ref PTC self) => ref PTC.__f_m_simPointCount(ref self);

        // ================================================================ PipeTechModule

        [Restores(PM, "GetSharedMesh")]
        public static Mesh GetSharedMesh(PipeTechModule self)
        {
            int pointNum = PipeTechModule.__f_m_maxSimPoints(self);
            if (!PipeTechModule.__f_m_runtimeMeshDict().TryGetValue(pointNum, out Mesh mesh))
            {
                mesh = self.GenerateMesh(PipeTechModule.__f_m_maxSimPoints(self));
                PipeTechModule.__f_m_runtimeMeshDict().Add(PipeTechModule.__f_m_maxSimPoints(self), mesh);
            }
            return mesh;
        }

        // Empty vertex buffer (the shader places the vertices from the point array); two triangles per point.
        [Restores(PM, "GenerateMesh")]
        public static Mesh GenerateMesh(PipeTechModule self, int a_pointNum)
        {
            Mesh mesh = new Mesh();
            Vector3[] vertices = new Vector3[a_pointNum * PipeTechModule.__f_VERTICES_PER_POINT()];
            int[] triangles = new int[a_pointNum * PipeTechModule.__f_TRIANGLES_PER_POINT() * 3];
            for (int i = 0; i < a_pointNum; i++)
            {
                int t = i * PipeTechModule.__f_TRIANGLES_PER_POINT() * 3;
                int v = i * PipeTechModule.__f_VERTICES_PER_POINT();
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 1;
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 999f);
            return mesh;
        }

        // ================================================================ Component

        [Restores(PC, "SerializeChild")]
        public static void SerializeChild(ref PTC self, Serializer a_serializer)
        {
            if (!Serializer.__f_m_isReading(a_serializer))
            {
                List<SimPoint> points = new List<SimPoint>(Count(ref self));
                for (int i = 0; i < Count(ref self); i++) points.Add(Points(ref self)[i]);
                a_serializer.AddChildList<SimPoint>(14, ref points, new List<SimPoint>());
            }
            else
            {
                List<SimPoint> points = null;
                a_serializer.AddChildList<SimPoint>(14, ref points, new List<SimPoint>());
                Count(ref self) = points != null ? points.Count : 0;
                if (Points(ref self) == null || Points(ref self).Length < Count(ref self))
                    Points(ref self) = new SimPoint[Count(ref self) > 32 ? Count(ref self) : 32];
                for (int i = 0; i < Count(ref self); i++) Points(ref self)[i] = points[i];
            }
            a_serializer.AddFloat(14, ref PTC.__f_m_trackedLength(ref self), 0f);
            a_serializer.AddBool(14, ref PTC.__f_m_IsPiping(ref self), false);
            a_serializer.AddBool(14, ref PTC.__f_m_spoolIn(ref self), false);
            a_serializer.AddVec3(14, ref PTC.__f_m_baseAnchorPos(ref self), Vector3.zero);
            a_serializer.AddInt(14, ref PTC.__f_m_anchorActorAttachID(ref self), 0);
        }

        [Restores(PC, "get_HolderSimPoint")]
        public static ref SimPoint get_HolderSimPoint(ref PTC self) => ref Points(ref self)[0];

        [Restores(PC, "get_AnchorSimPoint")]
        public static ref SimPoint get_AnchorSimPoint(ref PTC self) => ref Points(ref self)[Count(ref self) - 1];

        [Restores(PC, "InsertSimPoint")]
        public static void InsertSimPoint(ref PTC self, int index, SimPoint point)
        {
            for (int i = Count(ref self); i > index; i--) Points(ref self)[i] = Points(ref self)[i - 1];
            Points(ref self)[index] = point;
            Count(ref self)++;
        }

        [Restores(PC, "RemoveSimPointAt")]
        public static void RemoveSimPointAt(ref PTC self, int index)
        {
            Count(ref self)--;
            for (int i = index; i < Count(ref self); i++) Points(ref self)[i] = Points(ref self)[i + 1];
            Points(ref self)[Count(ref self)] = default;
        }

        // Follows a moving anchor actor.
        [Restores(PC, "CheckAnchorSimPosChange")]
        public static void CheckAnchorSimPosChange(ref PTC self)
        {
            int anchorId = PTC.__f_m_anchorActorAttachID(ref self);
            if (anchorId <= 0) return;
            if (!PositionModule.Component.Components.TryGet(anchorId, out PositionModule.Component position)) return;
            Vector3 anchor = PTC.__f_m_baseAnchorPos(ref self);
            if ((anchor - position.UnityWorldPosition).sqrMagnitude <= 0.001f) return;
            PTC.__f_m_baseAnchorPos(ref self) = position.UnityWorldPosition;
            Points(ref self)[Count(ref self) - 1].position = PTC.__f_m_baseAnchorPos(ref self);
        }

        [Restores(PC, "BeginPiping")]
        public static void BeginPiping(ref PTC self, Vector3 a_anchorPointIn, int a_anchorActorAttachID)
        {
            PTC.__f_m_baseAnchorPos(ref self) = a_anchorPointIn;
            PTC.__f_m_anchorActorAttachID(ref self) = a_anchorActorAttachID;
            if (PTC.__f_m_IsPiping(ref self)) return;
            if (Count(ref self) <= 0)
            {
                Points(ref self)[Count(ref self)++] = new SimPoint(a_anchorPointIn, true);
                Points(ref self)[Count(ref self)++] = new SimPoint(a_anchorPointIn, true);
            }
            PTC.__f_m_IsPiping(ref self) = true;
            PTC.__f_m_spoolIn(ref self) = false;
        }

        [Restores(PC, "EndPiping")]
        public static void EndPiping(ref PTC self)
        {
            if (!PTC.__f_m_IsPiping(ref self)) return;
            PTC.__f_m_anchorActorAttachID(ref self) = -1;
            PTC.__f_m_IsPiping(ref self) = false;
            PTC.__f_m_spoolIn(ref self) = false;
        }

        [Restores(PC, "Clear")]
        public static void Clear(ref PTC self)
        {
            PTC.__f_m_IsPiping(ref self) = false;
            PTC.__f_m_spoolIn(ref self) = false;
            PTC.__f_m_engagedTimer(ref self) = 0f;
            PTC.__f_m_isEngaged(ref self) = false;
            Count(ref self) = 0;
        }

        [Restores(PC, "GetFurthestPoint")]
        public static ref SimPoint GetFurthestPoint(ref PTC self) => ref Points(ref self)[Count(ref self) - 2];

        [Restores(PC, "GetClosestPoint")]
        public static ref SimPoint GetClosestPoint(ref PTC self) => ref Points(ref self)[1];

        [Restores(PC, "TryGetVisualPipeTechBind")]
        public static bool TryGetVisualPipeTechBind(ref PTC self, out PipeTechBind a_pipeTechBind)
        {
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)
                && visuals.TryGetVisualForActor(self.ActorId, out ActorVisual visual))
                return visual.TryGetBindComponent(out a_pipeTechBind);
            a_pipeTechBind = null;
            return false;
        }

        // The bind's tool attach point when it has one, else the tool actor's position, else the holder point.
        [Restores(PC, "GetToolAttachPos")]
        public static Vector3 GetToolAttachPos(ref PTC self, PipeTechBind a_cachedBind)
        {
            if (!a_cachedBind) self.TryGetVisualPipeTechBind(out a_cachedBind);
            if (a_cachedBind && a_cachedBind.GetToolAttachPosition().sqrMagnitude > float.Epsilon)
                return a_cachedBind.GetToolAttachPosition();
            if (PositionModule.Component.Components.TryGet(self.ActorId, out PositionModule.Component position))
                return position.UnityWorldPosition;
            return Points(ref self)[0].position;
        }

        // GetAnchorAttachLocalPosition inlined natively.
        [Restores(PC, "GetAnchorAttachPos")]
        public static Vector3 GetAnchorAttachPos(ref PTC self, PipeTechBind a_cachedBind)
        {
            Vector3 result = PTC.__f_m_baseAnchorPos(ref self);
            if (!a_cachedBind) self.TryGetVisualPipeTechBind(out a_cachedBind);
            if (a_cachedBind) result += a_cachedBind.pipeAnchorConnectionTransform.localPosition;
            return result;
        }

        [Restores(PC, "GetHolderSimPointPos")]
        public static Vector3 GetHolderSimPointPos(ref PTC self) => Points(ref self)[0].position;

        [Restores(PC, "GetEndPointRotation")]
        public static Quaternion GetEndPointRotation(ref PTC self)
        {
            Vector3 holder = Points(ref self)[0].position;
            Vector3 furthest = Points(ref self)[Count(ref self) - 2].position;
            return Quaternion.LookRotation(holder - furthest, Vector3.up);
        }

        [Restores(PC, "SimUpdate")]
        public static bool SimUpdate(ref PTC self, float a_tDelta)
        {
            PipeTechBind bind = null;
            if (0f >= a_tDelta) return false;
            if (Count(ref self) <= 1 && !PTC.__f_m_IsPiping(ref self)) return false;
            self.CheckAnchorSimPosChange();
            if (!PTC.__f_m_spoolIn(ref self))
            {
                self.TryGetVisualPipeTechBind(out bind);
                SimPoint[] points = Points(ref self);
                points[0].position = self.GetToolAttachPos(bind);
                points = Points(ref self);
                int last = Count(ref self) - 1;
                points[last].position = self.GetAnchorAttachPos(bind);
            }
            if (PTC.__f_m_IsPiping(ref self)) self.LayPiping();
            if (!PTC.__f_m_spoolIn(ref self)) self.SimulateFakePhysics(a_tDelta);
            else self.SimulateSpoolIn(a_tDelta);
            float delta = a_tDelta;
            if (!PTC.__f_m_isEngaged(ref self)) delta = -delta;
            float timer = delta * 3f + PTC.__f_m_engagedTimer(ref self);
            if (0f > timer) timer = 0f;
            else if (timer > 1f) timer = 1f;
            PTC.__f_m_engagedTimer(ref self) = timer;
            return true;
        }

        static float Clamp01(float a_value)
        {
            if (0f > a_value) return 0f;
            if (a_value > 1f) return 1f;
            return a_value;
        }

        // Damped sag towards a hanging curve, then a 5-point smoothing pass. expf is Mathf.Exp here.
        [Restores(PC, "SimulateFakePhysics")]
        public static void SimulateFakePhysics(ref PTC self, float a_tDelta)
        {
            Vector3 holder = Points(ref self)[0].position;
            Vector3 anchor = Points(ref self)[Count(ref self) - 1].position;
            float stiffness = Clamp01(((float)Count(ref self) - 8f) * 0.0625f) * 0.8f + 0.2f;
            bool anchorPinned = Points(ref self)[Count(ref self) - 1].bPinned;

            for (int i = 1; i < Count(ref self) - 1; i++)
            {
                SimPoint[] points = Points(ref self);
                if (points[i].bPinned) continue;
                float t = Clamp01(i * 0.25f);
                float fromHolder = 1f - t * t;
                float y = (holder.y - 0.1f) * Clamp01(fromHolder * fromHolder) + 0.1f;
                if (anchorPinned)
                {
                    float u = Clamp01((Count(ref self) - i) / 3f);
                    float fromAnchor = 1f - u * u;
                    float y2 = (anchor.y - y) * Clamp01(fromAnchor * fromAnchor) + y;
                    if (!(y > y2)) y = y2;
                }
                float current = points[i].position.y;
                float k = Clamp01(1f - Mathf.Exp(-a_tDelta * 9.18f));
                points[i].position.y = (y - current) * k + current;
            }

            for (int i = 1; i < Count(ref self) - 1; i++)
            {
                int start = i - 2 > 0 ? i - 2 : 0;
                int end = i + 2;
                if (end >= Count(ref self) - 1) end = Count(ref self) - 1;
                Vector3 sum = Vector3.zero;
                for (int j = start; j <= end; j++) sum += Points(ref self)[j].position;
                float n = end - start + 1;
                Vector3 average = new Vector3(sum.x / n, sum.y / n, sum.z / n);
                SimPoint[] points = Points(ref self);
                Vector3 current = points[i].position;
                float k = Clamp01(1f - Mathf.Exp(-a_tDelta * stiffness * 16f));
                points[i].position = new Vector3((average.x - current.x) * k + current.x,
                    (average.y - current.y) * k + current.y, (average.z - current.z) * k + current.z);
            }
        }

        // Every point walks towards its neighbour on the anchor side; points that reach the anchor are dropped.
        [Restores(PC, "SimulateSpoolIn")]
        public static void SimulateSpoolIn(ref PTC self, float a_tDelta)
        {
            if (Count(ref self) > 1)
            {
                for (int i = Count(ref self) - 2; i >= 0; i--)
                {
                    SimPoint[] points = Points(ref self);
                    points[i].position = Vector3.MoveTowards(points[i].position, points[i + 1].position, a_tDelta * 12.5f);
                }
                Vector3 last = Points(ref self)[Count(ref self) - 1].position;
                Vector3 beforeLast = Points(ref self)[Count(ref self) - 2].position;
                if (!(0.001f > (beforeLast - last).sqrMagnitude)) return;
                self.RemoveSimPointAt(Count(ref self) - 2); // inlined natively
                if (Count(ref self) >= 2) return;
            }
            self.EndSpooling(); // inlined natively
        }

        [Restores(PC, "EndSpooling")]
        public static void EndSpooling(ref PTC self)
        {
            PTC.__f_m_spoolIn(ref self) = false;
            Clear(ref self); // inlined natively
        }

        // Adds a point behind the holder once it is a feeder distance away (XZ) from the next one, then drops
        // middle points that sit too close together.
        [Restores(PC, "LayPiping")]
        public static void LayPiping(ref PTC self)
        {
            if (Count(ref self) >= PipeTechModule.__f_m_maxSimPoints(PTC.__f_m_parentModule(ref self))) return;
            SimPoint[] points = Points(ref self);
            Vector3 p0 = points[0].position;
            Vector3 p1 = points[1].position;
            float dz = p1.z - p0.z;
            float dx = p1.x - p0.x;
            float sq = dz * dz + dx * dx;
            PTC.__f_m_trackedLength(ref self) = sq;
            if (!(sq < self.SqFeederMinDist))
            {
                Vector3 feed = Points(ref self)[Count(ref self) - 2].position;
                self.InsertSimPoint(Count(ref self) - 1, new SimPoint(feed, false)); // inlined natively
                for (int j = Count(ref self) - 2; j >= 1; j--)
                {
                    SimPoint[] pts = Points(ref self);
                    pts[j].position = pts[j - 1].position;
                }
                if (Count(ref self) >= PipeTechModule.__f_m_maxSimPoints(PTC.__f_m_parentModule(ref self))) self.ReachedEndOfPipe();
            }
            for (int i = Count(ref self) - 3; i >= 2; i--)
            {
                SimPoint[] pts = Points(ref self);
                Vector3 d = pts[i].position - pts[i + 1].position;
                if (self.SqOptimiseMinDist > d.y * d.y + d.x * d.x + d.z * d.z) self.RemoveSimPointAt(i);
            }
        }

        // The hose ran out: the holder drops the tool and the hose spools back in.
        [Restores(PC, "ReachedEndOfPipe")]
        public static void ReachedEndOfPipe(ref PTC self)
        {
            ToolModule.Component tool = ToolModule.Component.Components.Get(self.ActorId);
            ToolInteractorModule.Component interactor = ToolInteractorModule.Component.Components.Get(tool.InteractorId);
            interactor.DropTool();
            self.Event_ReSpool();
        }

        [Restores(PC, "Event_ReSpool")]
        public static void Event_ReSpool(ref PTC self)
        {
            if (PTC.__f_m_IsPiping(ref self))
            {
                PTC.__f_m_anchorActorAttachID(ref self) = -1;
                PTC.__f_m_IsPiping(ref self) = false;
            }
            PTC.__f_m_spoolIn(ref self) = true;
            Points(ref self)[0].bPinned = false;
        }

        [Restores(PC, "UpdateDrawing")]
        public static void UpdateDrawingLine(ref PTC self, LineRenderer a_lineRendererRef)
        {
            a_lineRendererRef.positionCount = Count(ref self);
            for (int i = 0; i < Count(ref self); i++) a_lineRendererRef.SetPosition(i, Points(ref self)[i].position);
        }

        // Points go to shaderArray[1..count] (w = running length), with extrapolated end caps; the rest get w = -1.
        [Restores(PC, "UpdateDrawing")]
        public static bool UpdateDrawingMesh(ref PTC self, MeshFilter a_mf, ref Vector4[] shaderArray)
        {
            if (Count(ref self) <= 0)
            {
                a_mf.sharedMesh = null;
                return false;
            }
            PipeTechModule parent = PTC.__f_m_parentModule(ref self);
            if (!PipeTechModule.__f_m_runtimeMeshDict().TryGetValue(PipeTechModule.__f_m_maxSimPoints(parent), out Mesh mesh))
            {
                mesh = parent.GenerateMesh(PipeTechModule.__f_m_maxSimPoints(parent));
                PipeTechModule.__f_m_runtimeMeshDict().Add(PipeTechModule.__f_m_maxSimPoints(parent), mesh);
            }
            a_mf.sharedMesh = mesh;
            float length = 0f;
            for (int i = 0; i < Count(ref self); i++)
            {
                if (i > 0) length += (Points(ref self)[i].position - Points(ref self)[i - 1].position).magnitude;
                Vector3 p = Points(ref self)[i].position;
                shaderArray[i + 1] = new Vector4(p.x, p.y, p.z, length);
            }
            shaderArray[0] = shaderArray[1] - shaderArray[2] + shaderArray[1];
            int count = Count(ref self);
            shaderArray[count + 1] = shaderArray[count] - shaderArray[count - 1] + shaderArray[count];
            shaderArray[count + 2] = (shaderArray[count] - shaderArray[count - 1]) * 2f + shaderArray[count];
            for (int i = Count(ref self) + 1; i < shaderArray.Length; i++) shaderArray[i].w = -1f;
            return true;
        }

        [Restores(PC, "GetValue")]
        public static T GetValue<T>(ref PTC self, string a_command, T a_default) => a_default;

        // ================================================================ SimPoint

        [Restores(SP, "Serialize")]
        public static void SimPoint_Serialize(ref SimPoint self, Serializer a_serializer) => self.SerializeChild(a_serializer);

        [Restores(SP, "SerializeChild")]
        public static void SimPoint_SerializeChild(ref SimPoint self, Serializer a_serializer)
        {
            a_serializer.AddBool(14, ref self.bPinned, false);
            a_serializer.AddVec3(14, ref self.position, Vector3.zero);
        }

        [Restores(SP, "SetDefaultValues")]
        public static void SimPoint_SetDefaultValues(ref SimPoint self) { }

        [Restores(SP, ".ctor")]
        public static void SimPoint_Ctor(ref SimPoint self, Vector3 a_PosIn, bool a_isPinned)
        {
            self.position = a_PosIn;
            self.bPinned = a_isPinned;
        }
    }
}
