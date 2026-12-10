// Native pointer-presence tests: CLR reference identity, not Unity overloaded equality or collection count.
namespace GGT.Recovery.States { public static class RestoredNativeReferencePresenceCodex {
 [Restores("Core.Cinematics.CinematicController","get_IsReady")]
 public static bool Read000(global::Core.Cinematics.CinematicController self)=>!object.ReferenceEquals(global::Core.Cinematics.CinematicController.__f_m_sequence(self),null);
 [Restores("Core.UI.Inventory.Modes.InventoryMode_Move","get_HasTarget")]
 public static bool Read001(global::Core.UI.Inventory.Modes.InventoryMode_Move self)=>!object.ReferenceEquals(self.@m_activeMode,null);
 [Restores("Core.Common.UIDValidation.UIDValidationReport","get_HasValidators")]
 public static bool Read002(global::Core.Common.UIDValidation.UIDValidationReport self)=>!object.ReferenceEquals(global::Core.Common.UIDValidation.UIDValidationReport.__f_m_validators(self),null);
 [Restores("Core.Twitch.TwitchSDKManager","get_IsSetUp")]
 public static bool Read003(global::Core.Twitch.TwitchSDKManager self)=>!object.ReferenceEquals(self.@m_httpClient,null);
 [Restores("Core.Player.PlayerManager","get_HasLocalPrimaryPlayer")]
 public static bool Read004(global::Core.Player.PlayerManager self)=>!object.ReferenceEquals(self.@m_localPrimaryPlayer,null);
}}
