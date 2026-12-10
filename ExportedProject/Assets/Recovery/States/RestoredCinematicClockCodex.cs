namespace GGT.Recovery.States {public static class RestoredCinematicClockCodex {
 [Restores("NetworkMessage","get_NowSec",IsStatic=true)] public static float Now()=>(float)NetworkMessage.__f_s_clock().Elapsed.TotalSeconds;
}}
