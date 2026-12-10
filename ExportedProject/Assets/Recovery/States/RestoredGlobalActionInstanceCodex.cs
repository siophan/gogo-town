using Core.Actors.Actions;
using Core.Data;
namespace GGT.Recovery.States
{
 public static class RestoredGlobalActionInstanceCodex
 {
  // Native 0x180EA7AC0: Unity liveness guards the cached reference, then the original global lookup.
  [Restores("Core.Actors.Actions.GlobalVars_Actions", "get_Instance", IsStatic = true)]
  public static GlobalVars_Actions Instance()
  {
   if (!GlobalVars_Actions.s_instance)
    GlobalVars_Actions.s_instance = GlobalVariableManager.Get<GlobalVars_Actions>();
   return GlobalVars_Actions.s_instance;
  }
 }
}
