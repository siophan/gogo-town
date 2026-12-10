using System;
using Core.Actors.Modules;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Round 8 (visbindB): PipeTechBind (draws the simulated pipe and pins the tool's spool to the pipe end).
    public static class R8VisBindBPipe {
        const string PT = "Core.Visuals.Types.Components.PipeTechBind";

        [Restores(PT, ".ctor")]
        public static void PT_Ctor(PipeTechBind self) => self.m_eventId = -1;

        [Restores(PT, ".cctor")]
        public static void PT_Cctor() {
            PipeTechBind.s_SVPoints = Shader.PropertyToID("_Points");
            PipeTechBind.s_SVPipeEngaged = Shader.PropertyToID("_PipeEngaged");
        }

        [Restores(PT, "OnSetBindsInternal")]
        public static void PT_OnSetBindsInternal(PipeTechBind self, bool a_isFreshlyCreated) {
            self.m_toolRef.m_OnOverrideTransform.AddListener(new Action(self.OverrideSpoolPosition));
            self.m_eventId = self.AddListener<PipeTechModule.Component>(new EventDelegate(self.OnPipeSimUpdated));
            if (self.m_meshFilterRef != null) return;
            if (!PipeTechModule.Component.Components.TryGetInChildren(self.m_actorId, out PipeTechModule.Component pipe, out int _)) {
                Core.Debugging.Log.Error((object)"ERROR: Pipetech couldn't be found!", (UnityEngine.Object)null);
                return;
            }
            self.m_meshFilterRef = self.gameObject.AddComponent<MeshFilter>();
            self.m_rendererRef = self.gameObject.AddComponent<MeshRenderer>();
            self.m_rendererRef.material = self.m_materialPrefab;
            self.shaderArray = new Vector4[PipeTechModule.__f_m_maxSimPoints(PipeTechModule.Component.__f_m_parentModule(ref pipe)) + 3];
            self.m_pipeMPB = new MaterialPropertyBlock();
        }

        [Restores(PT, "OnClearBindsInternal")]
        public static void PT_OnClearBindsInternal(PipeTechBind self) {
            self.m_toolRef.m_OnOverrideTransform.RemoveListener(new Action(self.OverrideSpoolPosition));
            self.RemoveListener<PipeTechModule.Component>(self.m_eventId, new EventDelegate(self.OnPipeSimUpdated));
            self.m_eventId = -1;
        }

        [Restores(PT, "OnPipeSimUpdated")]
        public static void PT_OnPipeSimUpdated(PipeTechBind self, int a_actorid) {
            PipeTechModule.Component pipe = PipeTechModule.Component.Components.Get(a_actorid);
            // Native draws from a copy; the flags and sim points below are read from the original value.
            PipeTechModule.Component drawn = pipe;
            if (drawn.UpdateDrawing(self.m_meshFilterRef, ref self.shaderArray)) {
                self.m_pipeMPB.SetVectorArray(PipeTechBind.s_SVPoints, self.shaderArray);
                self.m_pipeMPB.SetFloat(PipeTechBind.s_SVPipeEngaged, PipeTechModule.Component.__f_m_engagedTimer(ref pipe));
                self.m_rendererRef.SetPropertyBlock(self.m_pipeMPB);
            }
            self.m_overrideSpoolPos = PipeTechModule.Component.__f_m_spoolIn(ref pipe);
            if (!self.m_overrideSpoolPos) return;
            self.m_spoolRot = drawn.GetEndPointRotation();
            self.m_spoolPos = PipeTechModule.Component.__f_m_simPoints(ref pipe)[0].position;
        }

        // While spooling in, the tool is moved so its pipe connection sits on the pipe end point.
        [Restores(PT, "OverrideSpoolPosition")]
        public static void PT_OverrideSpoolPosition(PipeTechBind self) {
            if (!self.m_overrideSpoolPos) return;
            Transform root = self.transform;
            root.rotation = self.m_spoolRot * Quaternion.Inverse(self.pipeToolConnectionTransform.rotation);
            Transform moved = self.transform;
            Vector3 spool = self.m_spoolPos;
            Vector3 own = self.transform.position;
            Vector3 tool = self.pipeToolConnectionTransform.position;
            moved.position = own - tool + spool;
        }

        [Restores(PT, "GetToolAttachPosition")]
        public static Vector3 PT_GetToolAttachPosition(PipeTechBind self) => self.pipeToolConnectionTransform.position;

        [Restores(PT, "GetAnchorAttachLocalPosition")]
        public static Vector3 PT_GetAnchorAttachLocalPosition(PipeTechBind self) => self.pipeAnchorConnectionTransform.localPosition;
    }
}
