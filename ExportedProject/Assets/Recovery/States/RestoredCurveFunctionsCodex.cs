using System;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredCurveFunctionsCodex {
        const string C="Core.Utils.CurveHelper";
        [Restores(C,"CurveInOut")]
        public static float InOut(float x)=>(3f-(x+x))*(x*x);
        [Restores(C,"CurveIn")]
        public static float In(float x)=>-(MathF.Sqrt(1f-x*x)-1f);
        [Restores(C,"CurveOut")]
        public static float Out(float x){float shifted=x-1f;return MathF.Sqrt(1f-shifted*shifted);}
        [Restores(C,"CurveElasticOut")]
        public static float Elastic(float value)=>MathF.Sin(((value-.075f)*6.2831855f)/.3f)*MathF.Pow(2f,value*-10f)+1f;
    }
}
