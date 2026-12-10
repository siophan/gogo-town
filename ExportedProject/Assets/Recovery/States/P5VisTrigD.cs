using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States {
    // par5 (vistrig): small visual utility components (material pooling, ping visuals, debug line cube,
    // particle velocity scaler, particle floor plane). Translated from native code.
    public static class P5VisTrigD {
        // ================= MaterialPooling / MaterialInstanceHandle =================
        const string MP = "MaterialPooling";

        // The two fields are public readonly (no ref accessor): assigned through reflection.
        static readonly FieldInfo s_mihPrefab = typeof(MaterialInstanceHandle).GetField("PrefabMaterial");
        static readonly FieldInfo s_mihInstance = typeof(MaterialInstanceHandle).GetField("Instance");

        [Restores("MaterialInstanceHandle", ".ctor")]
        public static void MIH_Ctor(MaterialInstanceHandle self, Material prefab, Material instance) {
            s_mihPrefab.SetValue(self, prefab);
            s_mihInstance.SetValue(self, instance);
        }

        [Restores(MP, ".cctor")]
        public static void MP_Cctor() {
            MaterialPooling.__f_s_pool() = new Dictionary<Material, Stack<Material>>();
        }

        [Restores(MP, "Get")]
        public static MaterialInstanceHandle MP_Get(Material prefab) {
            if (prefab == null) return null;
            Material instance;
            if (MaterialPooling.__f_s_pool().TryGetValue(prefab, out Stack<Material> stack) && stack.Count != 0)
                instance = stack.Pop();
            else
                instance = UnityEngine.Object.Instantiate(prefab);
            return new MaterialInstanceHandle(prefab, instance);
        }

        [Restores(MP, "Return")]
        public static void MP_Return(MaterialInstanceHandle handle) {
            if (handle == null) return;
            if (handle.Instance == null) return;
            if (handle.PrefabMaterial == null) return;
            if (!MaterialPooling.__f_s_pool().TryGetValue(handle.PrefabMaterial, out Stack<Material> stack)) {
                stack = new Stack<Material>();
                MaterialPooling.__f_s_pool()[handle.PrefabMaterial] = stack;
            }
            stack.Push(handle.Instance);
        }

        // ================= PingVisualMapper =================
        const string PING = "PingVisualMapper";

        [Restores(PING, "ApplyMaterialInstances")]
        public static void Ping_ApplyMaterialInstances(PingVisualMapper self, Material[] materials) {
            for (int i = 0; i < self.m_rendererRefs.Length; i++)
                self.m_rendererRefs[i].material = materials[i];
        }

        [Restores(PING, "SetVisible")]
        public static void Ping_SetVisible(PingVisualMapper self, bool a_isVisible) {
            Renderer[] renderers = self.m_rendererRefs;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].forceRenderingOff = !a_isVisible;
        }

        // ================= LineRendererShape =================
        const string LRS = "LineRendererShape";

        [Restores(LRS, ".ctor")]
        public static void LRS_Ctor(LineRendererShape self) {
            self.lineWidth = 0.1f;
        }

        [Restores(LRS, "Start")]
        public static void LRS_Start(LineRendererShape self) => self.CreateCube();

        [Restores(LRS, "CreateCube")]
        public static void LRS_CreateCube(LineRendererShape self) {
            Vector3[] vertices = new Vector3[8] {
                new Vector3(-0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f),
                new Vector3(0.5f, -0.5f, 0.5f),
                new Vector3(0.5f, 0.5f, 0.5f),
                new Vector3(-0.5f, 0.5f, 0.5f),
            };
            // <PrivateImplementationDetails> 427E4108... (12 x 2 ints, read from global-metadata.dat)
            int[,] edges = new int[12, 2] {
                { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 },
                { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 4 },
                { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 },
            };
            for (int i = 0; i < edges.GetLength(0); i++)
                self.CreateEdge(vertices[edges[i, 0]], vertices[edges[i, 1]]);
        }

        [Restores(LRS, "CreateEdge")]
        public static void LRS_CreateEdge(LineRendererShape self, Vector3 startPoint, Vector3 endPoint) {
            GameObject go = new GameObject(string.Format("LineEdge_{0}_{1}", startPoint, endPoint));
            go.transform.SetParent(self.transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.material = self.lineMaterial;
            line.startWidth = self.lineWidth;
            line.endWidth = self.lineWidth;
            line.numCapVertices = self.endCapVertices;
            line.positionCount = 2;
            line.SetPosition(0, startPoint);
            line.SetPosition(1, endPoint);
        }

        // ================= ParticleVelocityScaler =================
        const string PVS = "ParticleVelocityScaler";

        [Restores(PVS, ".ctor")]
        public static void PVS_Ctor(ParticleVelocityScaler self) {
            self.m_lowVelocity = 0.25f;
            self.m_highVelocity = 0.5f;
            self.m_teleportDetectVelocity = 1f;
            self.m_lowSize = 0.5f;
            self.m_highSize = 2f;
            self.m_lowLife = 0.5f;
            self.m_highLife = 2f;
            self.m_lowEmitRate = 0.5f;
            self.m_highEmitRate = 2f;
        }

        [Restores(PVS, "Start")]
        public static void PVS_Start(ParticleVelocityScaler self) {
            self.prevPos = self.transform.position;
        }

        // Scales particle size / lifetime / distance emission by how fast the transform moved this frame.
        [Restores(PVS, "Update")]
        public static void PVS_Update(ParticleVelocityScaler self) {
            Vector3 position = self.transform.position;
            if (!(SingletonManager<TimeManager>.Instance.AppTime_LastDelta > float.Epsilon)) {
                self.m_particleRef.Clear(true);
                self.prevPos = position;
                return;
            }
            float moved = (position - self.prevPos).magnitude;
            if (moved > self.m_teleportDetectVelocity) {
                self.m_particleRef.Clear(true);
                self.prevPos = position;
                return;
            }
            float t = Mathf.Clamp01((moved / SingletonManager<TimeManager>.Instance.AppTime_LastDelta - self.m_lowVelocity)
                                    / (self.m_highVelocity - self.m_lowVelocity));
            ParticleSystem.MainModule main = self.m_particleRef.main;
            if (self.m_doSizeMul) main.startSizeMultiplier = Mathf.Lerp(self.m_lowSize, self.m_highSize, t);
            if (self.m_doLifeMul) main.startLifetimeMultiplier = Mathf.Lerp(self.m_lowLife, self.m_highLife, t);
            if (self.m_doEmitMul) {
                ParticleSystem.EmissionModule emission = self.m_particleRef.emission;
                float rate = Mathf.Lerp(self.m_lowEmitRate, self.m_highEmitRate, t);
                if (self.m_doZeroEmitBelowLowPoint && t <= float.Epsilon) rate = 0f;
                emission.rateOverDistanceMultiplier = rate;
            }
            self.prevPos = position;
        }

        // ================= ParticleColliderFloorPlane =================
        const string PCF = "ParticleColliderFloorPlane";

        [Restores(PCF, "CheckGrid")]
        public static bool PCF_CheckGrid(ParticleColliderFloorPlane self, out GridManager.Grid a_gridOut) {
            GridManager grids = SingletonManager<GridManager>.Instance;
            a_gridOut = grids.GetGridAtUnityWorldPos(self.transform.position);
            return a_gridOut != null;
        }

        [Restores(PCF, "LateUpdate")]
        public static void PCF_LateUpdate(ParticleColliderFloorPlane self) => self.UpdateTransformFloorHeight();

        // Snaps the collision plane to the floor height of the grid below it.
        [Restores(PCF, "UpdateTransformFloorHeight")]
        public static void PCF_UpdateTransformFloorHeight(ParticleColliderFloorPlane self) {
            // Inlined CheckGrid.
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.GetGridAtUnityWorldPos(self.transform.position);
            if (grid != null) {
                Vector3 position = self.transform.position;
                GridManager grids = SingletonManager<GridManager>.Instance;
                LevelData.Level level = Grid2D.__f_m_level(grid);
                // Inlined GridHelper.UnityWorldToGridSpace -> GridManager.GetGridUnityOffset(grid).
                if (!SingletonManager<GridManager>.Instance.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(grid), out Vector3 offset))
                    throw new Exception(string.Format("Unable to find world offset for {0}", grid));
                position.y = grids.SampleFloorHeight(level, position - offset);
                self.transform.position = position;
                self.transform.position = position;
            }
            if (self.m_ensureWorldSpaceUpOrientation) self.transform.rotation = Quaternion.identity;
        }
    }
}
