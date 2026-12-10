using System.Text;using Core.Pooling;using UnityEngine.Pool;
namespace GGT.Recovery.States {public static class RestoredStringBuilderPoolCodex {
 [Restores("Core.Pooling.StringBuilderPool",".cctor")]public static void Init(){StringBuilderPool.__f_s_pool()=new ObjectPool<StringBuilder>(StringBuilderPool.Pool_OnCreate,StringBuilderPool.Pool_OnGet,StringBuilderPool.Pool_OnRelease,StringBuilderPool.Pool_OnDestroy,true,10,10000);}
 [Restores("Core.Pooling.StringBuilderPool","Pool_OnCreate",IsStatic=true)]public static StringBuilder Create()=>new StringBuilder();
 [Restores("Core.Pooling.StringBuilderPool","Pool_OnGet",IsStatic=true)]public static void OnGet(StringBuilder builder){builder.Length=0;}
 [Restores("Core.Pooling.StringBuilderPool","Pool_OnRelease",IsStatic=true)]public static void OnRelease(StringBuilder builder){builder.Length=0;}
 [Restores("Core.Pooling.StringBuilderPool","Get",IsStatic=true)]public static StringBuilder Get()=>StringBuilderPool.__f_s_pool().Get();
 [Restores("Core.Pooling.StringBuilderPool","Return",IsStatic=true)]public static void Return(StringBuilder builder){StringBuilderPool.__f_s_pool().Release(builder);}
 [Restores("Core.Pooling.StringBuilderPool","Get",IsStatic=true)]public static PooledObject<StringBuilder> Get(out StringBuilder builder)=>StringBuilderPool.__f_s_pool().Get(out builder);
}}
