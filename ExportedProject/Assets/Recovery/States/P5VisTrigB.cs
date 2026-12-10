using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Managers;
using Core.Managers.Common;
using Core.Utils;
using Core.Visuals.Types.Components;
using UnityEngine;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // par5 (vistrig): VisTrigger_MoodRing, VisTrigger_TreeTopple, VisTrigger_Fireworks, GroundFracture.
    // Translated from native code (disassembly; float constants read from the binary).
    public static class P5VisTrigB {
        // ================= VisTrigger_MoodRing =================
        const string VMR = "VisTrigger_MoodRing";

        [Restores(VMR, "OnClearBindsInternal")]
        public static void Mood_OnClearBindsInternal(VisTrigger_MoodRing self) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(VMR, "OnSetBindsInternal")]
        public static void Mood_OnSetBindsInternal(VisTrigger_MoodRing self, bool a_isFreshlyCreated) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(VMR, "InitInternal")]
        public static void Mood_InitInternal(VisTrigger_MoodRing self) {
            self.m_originColor = self.m_defaultCol;
            if (self.m_materialInst != null) return;
            Material[] materials = self.m_rendererTarget.sharedMaterials;
            self.m_materialInst = new Material(materials[self.m_materialIDX]);
            materials[self.m_materialIDX] = self.m_materialInst;
            self.m_rendererTarget.sharedMaterials = materials;
        }

        [Restores(VMR, "TriggerPlay")]
        public static void Mood_TriggerPlay(VisTrigger_MoodRing self, bool a_isRectify) {
            if (!a_isRectify) { self.PlayMatAnim(); return; }
            self.m_timer = 0f;
        }

        [Restores(VMR, "TriggerStop")]
        public static void Mood_TriggerStop(VisTrigger_MoodRing self) {
            self.m_timer = 0f;
        }

        [Restores(VMR, "EndMatAnim")]
        public static void Mood_EndMatAnim(VisTrigger_MoodRing self, bool a_isRectify) {
            self.m_timer = 0f;
        }

        [Restores(VMR, "OnUpdate")]
        public static void Mood_OnUpdate(VisTrigger_MoodRing self) {
            float timer = self.m_timer;
            if (!(timer > 0f)) return;
            timer -= SingletonManager<TimeManager>.Instance.AppTime_LastDelta / self.m_fadeTimer;
            self.m_timer = timer;
            float alpha = Mathf.Clamp01(1f - timer);
            // Inlined SetCol(alpha).
            self.m_materialInst.SetColor(self.m_colourRefName, Color.Lerp(self.m_originColor, self.m_targetColor, alpha));
            if (0f >= self.m_timer) self.m_timer = 0f;
        }

        [Restores(VMR, "SetCol")]
        public static void Mood_SetCol(VisTrigger_MoodRing self, float alpha) {
            self.m_materialInst.SetColor(self.m_colourRefName, Color.Lerp(self.m_originColor, self.m_targetColor, alpha));
        }

        [Restores(VMR, "PlayMatAnim")]
        public static void Mood_PlayMatAnim(VisTrigger_MoodRing self) {
            self.m_timer = 1f;
            Color current = self.m_materialInst.GetColor(self.m_colourRefName);
            self.m_originColor = current;
            Color.RGBToHSV(current, out float h, out float s, out float v);
            float hue = UnityEngine.Random.value * 0.5f + (h + 0.25f);
            hue = hue - Mathf.Floor(hue); // inlined BaseExtensions.Frac
            self.m_targetColor = UnityEngine.Random.ColorHSV(hue, hue, 0.8f, 1f, 0.7f, 1f, 1f, 1f);
        }

        // ================= VisTrigger_TreeTopple =================
        const string VTT = "VisTrigger_TreeTopple";

        [Restores(VTT, ".ctor")]
        public static void Tree_Ctor(VisTrigger_TreeTopple self) {
            self.m_toppleTime = 0.66f;
            self.m_rotationPct = 0.9f;
        }

        [Restores(VTT, "OnClearBindsInternal")]
        public static void Tree_OnClearBindsInternal(VisTrigger_TreeTopple self) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(VTT, "OnSetBindsInternal")]
        public static void Tree_OnSetBindsInternal(VisTrigger_TreeTopple self, bool a_isFreshlyCreated) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(VTT, "InitInternal")]
        public static void Tree_InitInternal(VisTrigger_TreeTopple self) {
            self.m_baseLocalRotation = self.m_originalToMatchGO.transform.localRotation;
        }

        // Topples away from the actor that used the tool (or in a random direction), around the horizontal axis
        // perpendicular to that direction.
        [Restores(VTT, "DeriveToppleDirection")]
        public static void Tree_DeriveToppleDirection(VisTrigger_TreeTopple self) {
            PosC position = default;
            ToolInteractionBind toolBind = self.m_toolBindRef;
            int interactor;
            if (toolBind != null && (interactor = self.m_toolBindRef.m_lastInteractorToolID) >= 0
                && PosC.Components.TryGet(interactor, out position)) {
                Vector3 actorPos = position.UnityWorldPosition;
                Vector3 treePos = self.m_originalToMatchGO.transform.position;
                self.m_toppleDirWS = new Vector3(actorPos.x - treePos.x, actorPos.y - treePos.y, actorPos.z - treePos.z);
            } else {
                self.m_toppleDirWS = UnityEngine.Random.onUnitSphere;
            }
            self.m_toppleDirWS.x = self.m_toppleDirWS.x + 0.0001f;
            self.m_toppleDirWS.y = 0f;
            self.m_toppleDirWS.Normalize();
            Vector3 axis = Vector3.Cross(self.m_toppleDirWS, Vector3.up).normalized;
            self.m_destWSRotation = Quaternion.AngleAxis(90f, axis);
        }

        [Restores(VTT, "TriggerPlay")]
        public static void Tree_TriggerPlay(VisTrigger_TreeTopple self, bool a_isRectify) {
            if (a_isRectify) { self.EndTopple(a_isRectify); return; }
            self.DeriveToppleDirection();
            // Inlined StartTopple().
            self.m_timer = 1f;
            self.m_toppleGO.SetActive(true);
        }

        [Restores(VTT, "TriggerStop")]
        public static void Tree_TriggerStop(VisTrigger_TreeTopple self) {
            self.EndTopple(true);
        }

        [Restores(VTT, "OnUpdate")]
        public static void Tree_OnUpdate(VisTrigger_TreeTopple self) {
            float timer = self.m_timer;
            if (!(timer > 0f)) return;
            timer -= SingletonManager<TimeManager>.Instance.AppTime_LastDelta / self.m_toppleTime;
            self.m_timer = timer;
            float curve = self.m_rotateCurve.Evaluate(Mathf.Clamp01(1f - timer));
            self.m_toppleGO.transform.localRotation = self.m_baseLocalRotation;
            Quaternion topple = Quaternion.Slerp(Quaternion.identity, self.m_destWSRotation, curve * self.m_rotationPct);
            Quaternion current = self.m_toppleGO.transform.rotation;
            self.m_toppleGO.transform.rotation = topple * current;
            if (0f >= self.m_timer) self.EndTopple(false);
        }

        [Restores(VTT, "StartTopple")]
        public static void Tree_StartTopple(VisTrigger_TreeTopple self) {
            self.m_timer = 1f;
            self.m_toppleGO.SetActive(true);
        }

        [Restores(VTT, "EndTopple")]
        public static void Tree_EndTopple(VisTrigger_TreeTopple self, bool a_isRectify) {
            self.m_timer = 0f;
            self.m_toppleGO.SetActive(false);
            VisTrigger[] triggers = self.m_postToppleTrigger;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(a_isRectify);
            self.m_toppleGO.transform.localRotation = self.m_baseLocalRotation;
        }

        // ================= VisTrigger_Fireworks =================
        const string VTF = "VisTrigger_Fireworks";

        [Restores(VTF, "OnSetBindsInternal")]
        public static void Fireworks_OnSetBindsInternal(VisTrigger_Fireworks self, bool a_isFreshlyCreated) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, self, updates.m_updates);
        }

        [Restores(VTF, "OnClearBindsInternal")]
        public static void Fireworks_OnClearBindsInternal(VisTrigger_Fireworks self) {
            self.m_fwFSM = VisTrigger_Fireworks.fwFSM.IDLE;
            self.m_timer = -1f;
            self.m_opId = -1;
            self.SetOpAnim(1f);
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_updateHandle, updates.m_updates);
        }

        [Restores(VTF, "OnUpdate")]
        public static void Fireworks_OnUpdate(VisTrigger_Fireworks self) {
            switch (self.m_fwFSM) {
                case VisTrigger_Fireworks.fwFSM.SEQ_EXPLODING: {
                    float timer = self.m_timer - SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
                    self.m_timer = timer;
                    if (0f < timer) return;
                    int op = self.m_opId + 1;
                    self.m_opId = op;
                    if (op >= self.m_opObjects.Length) {
                        self.m_fwFSM = VisTrigger_Fireworks.fwFSM.SEQ_RELOADING;
                        self.m_particleRootSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                        self.m_timer = 1f;
                        self.m_opId = -1;
                        VisTrigger[] onEnd = self.m_triggerOnEnd;
                        for (int i = 0; i < onEnd.Length; i++) onEnd[i].TriggerPlay(false);
                        return;
                    }
                    self.m_timer = self.m_explodeTime / (float)self.m_opObjects.Length;
                    Transform opObject = self.m_opObjects[op];
                    opObject.localScale = Vector3.one * 0.0001f;
                    self.m_particleRootSystem.transform.position = opObject.position;
                    if (self.m_opId == 0) self.m_particleRootSystem.Play(true);
                    VisTrigger[] perOp = self.m_triggerPerOp;
                    for (int i = 0; i < perOp.Length; i++) perOp[i].TriggerPlay(false);
                    return;
                }
                case VisTrigger_Fireworks.fwFSM.SEQ_RELOADING: {
                    float timer = self.m_timer - SingletonManager<TimeManager>.Instance.AppTime_LastDelta / self.m_reloadTime;
                    self.m_timer = timer;
                    if (0f >= timer) {
                        self.SetOpAnim(1f);
                        self.m_timer = -1f;
                        self.m_opId = -1;
                        self.m_fwFSM = VisTrigger_Fireworks.fwFSM.IDLE;
                    } else {
                        self.SetOpAnim(1f - timer);
                    }
                    return;
                }
            }
        }

        [Restores(VTF, "TriggerPlay")]
        public static void Fireworks_TriggerPlay(VisTrigger_Fireworks self, bool a_isRectify) {
            if (a_isRectify) return;
            VisTrigger[] onStart = self.m_triggerOnStart;
            self.m_timer = self.m_sequenceWait;
            self.m_fwFSM = VisTrigger_Fireworks.fwFSM.SEQ_EXPLODING;
            self.m_opId = -1;
            for (int i = 0; i < onStart.Length; i++) onStart[i].TriggerPlay(false);
        }

        [Restores(VTF, "TriggerStop")]
        public static void Fireworks_TriggerStop(VisTrigger_Fireworks self) { }

        // Scales the op objects back in one after another over the 0..1 time.
        [Restores(VTF, "SetOpAnim")]
        public static void Fireworks_SetOpAnim(VisTrigger_Fireworks self, float a_linearTime) {
            float step = 1f / (float)self.m_opObjects.Length;
            for (int i = 0; i < self.m_opObjects.Length; i++) {
                float scale = Mathf.Clamp01((a_linearTime - (float)i * step) / step);
                self.m_opObjects[i].localScale = Vector3.one * scale;
            }
        }

        // ================= GroundFracture =================
        const string GF = "GroundFracture";

        [Restores(GF, ".cctor")]
        public static void GF_Cctor() {
            GroundFracture.s_ColTintSV = Shader.PropertyToID("_AlbedoColor");
        }

        [Restores(GF, "Awake")]
        public static void GF_Awake(GroundFracture self) {
            self.m_stateData = new GroundFracture.StateData[self.m_groundPieces.Length];
            self.m_sharedMat = new Material(self.m_baseMaterial);
            for (int i = 0; i < self.m_groundPieces.Length; i++) {
                self.m_stateData[i] = new GroundFracture.StateData();
                self.m_stateData[i].m_cachedLocalPos = self.m_groundPieces[i].localPosition;
                self.m_stateData[i].m_cachedLocalRot = self.m_groundPieces[i].localRotation;
                self.m_stateData[i].m_moveAxis = self.m_stateData[i].m_cachedLocalPos;
                self.m_stateData[i].m_moveAxis.y = 0f;
                self.m_stateData[i].m_moveAxis.Normalize();
                self.m_stateData[i].m_rotateAxis = Vector3.Cross(self.m_stateData[i].m_moveAxis, Vector3.up);
                self.m_groundPieces[i].GetComponent<Renderer>().sharedMaterial = self.m_sharedMat;
            }
        }

        [Restores(GF, "OnDestroy")]
        public static void GF_OnDestroy(GroundFracture self) {
            if (self.m_sharedMat != null) UnityEngine.Object.Destroy(self.m_sharedMat);
        }

        [Restores(GF, "PlayGroundFracture")]
        public static void GF_PlayGroundFracture(GroundFracture self, Vector3 a_tintCol, Transform a_originTransform) {
            self.gameObject.SetActive(true);
            self.m_sharedMat.SetVector(GroundFracture.s_ColTintSV, new Vector4(a_tintCol.x, a_tintCol.y, a_tintCol.z, 0f));
            self.m_originTransform = a_originTransform;
            for (int i = 0; i < self.m_groundPieces.Length; i++) {
                self.m_groundPieces[i].gameObject.SetActive(true);
                self.m_stateData[i].m_moveDist = UnityEngine.Random.Range(self.m_moveDistRange.x, self.m_moveDistRange.y);
                self.m_stateData[i].m_vertDist = UnityEngine.Random.Range(self.m_vertDistRange.x, self.m_vertDistRange.y);
                self.m_stateData[i].m_rotAmount = UnityEngine.Random.Range(self.m_rotationRange.x, self.m_rotationRange.y);
                self.m_stateData[i].m_timeToDest = UnityEngine.Random.Range(self.m_playTimeRange.x, self.m_playTimeRange.y);
                self.m_stateData[i].m_playTimer = 1f;
            }
        }

        // Each piece flies from the origin transform to its cached place along a quadratic bezier, un-rotating and
        // scaling in on the way; the whole object switches itself off when no piece is playing.
        [Restores(GF, "LateUpdate")]
        public static void GF_LateUpdate(GroundFracture self) {
            bool anyPlaying = false;
            if (self.m_originTransform != null) {
                for (int i = 0; i < self.m_groundPieces.Length; i++) {
                    GroundFracture.StateData state = self.m_stateData[i];
                    float playTimer = state.m_playTimer;
                    if (!(0f < playTimer)) continue;
                    anyPlaying = true;
                    state.m_playTimer = playTimer - Time.deltaTime / state.m_timeToDest;
                    Transform piece = self.m_groundPieces[i];
                    Vector3 dest = self.transform.TransformPoint(state.m_cachedLocalPos);
                    float t = 1f - state.m_playTimer;
                    Vector3 start = self.m_originTransform.position;
                    Vector3 origin = self.m_originTransform.position;
                    float moveDist = state.m_moveDist;
                    Vector3 rotateAxis = state.m_rotateAxis;
                    float midX = (dest.x - origin.x) * 0.8f + origin.x + moveDist * rotateAxis.x;
                    float midY = (dest.y - origin.y) * 0.8f + origin.y + moveDist * rotateAxis.y;
                    float midZ = (dest.z - origin.z) * 0.8f + origin.z + moveDist * rotateAxis.z;
                    float inv = 1f - t;
                    float w0 = inv * inv;
                    float w1 = (inv + inv) * t;
                    float w2 = t * t;
                    piece.position = new Vector3(
                        w1 * midX + w0 * start.x + w2 * dest.x,
                        w1 * midY + w0 * start.y + w2 * dest.y,
                        w1 * midZ + w0 * start.z + w2 * dest.z);
                    Quaternion cachedRot = state.m_cachedLocalRot;
                    piece.localRotation = cachedRot * Quaternion.AngleAxis((1f - t) * state.m_rotAmount, state.m_rotateAxis);
                    float fadeOut = Mathf.Clamp01(state.m_playTimer * 6f);
                    float fadeIn = Mathf.Clamp01(t * 3f);
                    float scale = (1f - (1f - fadeIn) * (1f - fadeIn)) * (1f - (1f - fadeOut) * (1f - fadeOut));
                    piece.localScale = Vector3.one * scale;
                    if (state.m_playTimer <= 0f) piece.gameObject.SetActive(false);
                }
                if (anyPlaying) return;
            }
            self.gameObject.SetActive(false);
        }
    }
}
