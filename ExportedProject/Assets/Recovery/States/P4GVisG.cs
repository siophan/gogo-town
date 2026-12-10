using System;
using UnityEngine;

namespace GGT.Recovery.States {
    // SODSolverV3 (second order dynamics solver, global namespace, outside every area): the two methods the drone
    // visual needs. Without them ActorVisualDrone never moves towards its target.
    // Translated from the native disassembly (objdis).
    public static class P4GVisG {
        const string T = "SODSolverV3";

        [Restores(T, "SetConstants")]
        public static void SetConstants(SODSolverV3 self, float a_tailLength, float a_settle, float a_overshoot) {
            float w = a_tailLength * 6.2831855f;
            SODSolverV3.__f__w(self) = w;
            SODSolverV3.__f__z(self) = a_settle;
            SODSolverV3.__f__d(self) = w * Mathf.Sqrt(Mathf.Abs(a_settle * a_settle - 1f));
            SODSolverV3.__f_k1(self) = a_settle / (a_tailLength * 3.1415927f);
            SODSolverV3.__f_k2(self) = 1f / (w * w);
            SODSolverV3.__f_k3(self) = a_overshoot * a_settle / w;
        }

        [Restores(T, "Evaluate")]
        public static Vector3 Evaluate(SODSolverV3 self, float a_deltaTime, Vector3 a_newPos) {
            if (float.Epsilon >= a_deltaTime) return SODSolverV3.__f_stateEval(self);
            Vector3 prev = SODSolverV3.__f_statePrev(self);
            Vector3 inputVel = (a_newPos - prev) / a_deltaTime;
            SODSolverV3.__f_statePrev(self) = a_newPos;
            float w = SODSolverV3.__f__w(self);
            float z = SODSolverV3.__f__z(self);
            float k1 = SODSolverV3.__f_k1(self);
            float k2Stable;
            if (z > a_deltaTime * w) {
                k2Stable = Mathf.Max(SODSolverV3.__f_k2(self), a_deltaTime * k1 * 0.5f + a_deltaTime * a_deltaTime * 0.5f, a_deltaTime * k1);
            }
            else {
                float t1 = Mathf.Exp(-z * w * a_deltaTime);
                float d = SODSolverV3.__f__d(self);
                float c = 1f >= z ? Mathf.Cos(d * a_deltaTime) : MathF.Cosh(d * a_deltaTime);
                k2Stable = a_deltaTime / (t1 * t1 + 1f - (t1 + t1) * c) * a_deltaTime;
            }
            Vector3 vel = SODSolverV3.__f_stateVel(self);
            Vector3 eval = SODSolverV3.__f_stateEval(self);
            eval = new Vector3(vel.x * a_deltaTime + eval.x, vel.y * a_deltaTime + eval.y, vel.z * a_deltaTime + eval.z);
            SODSolverV3.__f_stateEval(self) = eval;
            float k3 = SODSolverV3.__f_k3(self);
            SODSolverV3.__f_stateVel(self) = new Vector3(
                (k3 * inputVel.x + a_newPos.x - eval.x - k1 * vel.x) * a_deltaTime / k2Stable + vel.x,
                (k3 * inputVel.y + a_newPos.y - eval.y - k1 * vel.y) * a_deltaTime / k2Stable + vel.y,
                (k3 * inputVel.z + a_newPos.z - eval.z - k1 * vel.z) * a_deltaTime / k2Stable + vel.z);
            return eval;
        }
    }
}
