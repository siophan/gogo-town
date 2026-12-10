// Complete native leaf arithmetic/flag predicates; native offsets and opcodes retained in evidence.
namespace GGT.Recovery.States { public static class RestoredNativeSmallPredicatesCodex {
 [Restores("Core.UI.Menus.Storage.UIV_UIFloater","ShouldSetToPending")]
 public static bool Read000(global::Core.UI.Menus.Storage.UIV_UIFloater self)=>self.@m_delayTime>0f;
 [Restores("Core.UI.Menus.Manage.UIV_ManageInfo","IsMoreNext")]
 public static bool Read001(global::Core.UI.Menus.Manage.UIV_ManageInfo self)=>unchecked(self.@m_currentPage+1)<self.@m_totalPages;
 [Restores("Core.Managers.Common.EnviroManager/WeatherState","IsActive")]
 public static bool Read002(global::Core.Managers.Common.EnviroManager.WeatherState self)=>self.@timer>0f;
 [Restores("Core.Debugging.DebugManager","IsPendingScreenshot")]
 public static bool Read003(global::Core.Debugging.DebugManager self)=>self.@m_pendingScreenshotCounter>=0;
 [Restores("Core.Grids.GridColliderShape_CardinalDirection","get_AllowJump")]
 public static bool Read004(global::Core.Grids.GridColliderShape_CardinalDirection self)=>(unchecked((uint)global::Core.Grids.GridColliderShape_CardinalDirection.__f_flags(self)) & 64u)!=0;
}}
