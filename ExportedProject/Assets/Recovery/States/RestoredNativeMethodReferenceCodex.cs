// Native reference field getters only; exact field offset proof in native-method-reference-audit/verified-fields.json.
// Reference identity is preserved, including null and destroyed Unity objects. No lifetime or loading behavior is added.
namespace GGT.Recovery.States {
    public static class RestoredNativeMethodReferenceCodex {
        // mov rax,[rcx+20h]; ret; Core.UI.Anims.AnimableText._caretEffects
        [Restores("Core.UI.Anims.AnimableText","GetCaretEffects")]
        public static global::System.Collections.Generic.IDictionary<System.Int32,Core.UI.Anims.CaretEffect> Read000(global::Core.UI.Anims.AnimableText self)=>self.@_caretEffects;
        // mov rax,[rcx+90h]; ret; Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Group.m_data
        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Group","Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.IWidgetHolder.get_Data")]
        public static global::Core.TownInfo.TownInfoRuntimeData.SectionData Read001(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Group self)=>self.@m_data;
        // mov rax,[rcx+80h]; ret; Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Group.m_contentsContainer
        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Group","Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.IWidgetHolder.get_WidgetContainer")]
        public static global::UnityEngine.RectTransform Read002(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Group self)=>self.@m_contentsContainer;
        // mov rax,[rcx+58h]; ret; Core.Managers.Common.EnviroManager.m_defaultEnviro
        [Restores("Core.Managers.Common.EnviroManager","FallbackEnvironment")]
        public static global::EnviroDataSO Read003(global::Core.Managers.Common.EnviroManager self)=>self.@m_defaultEnviro;
        // mov rax,[rcx+0D8h]; ret; Core.Managers.Common.MascotManager.m_mascotRTTArray
        [Restores("Core.Managers.Common.MascotManager","GetMascotRenderTextures")]
        public static global::UnityEngine.RenderTexture[] Read004(global::Core.Managers.Common.MascotManager self)=>self.@m_mascotRTTArray;
        // mov rax,[rcx+48h]; ret; Core.Audio.SoundData_Basic.clip
        [Restores("Core.Audio.SoundData_Basic","GetClip")]
        public static global::UnityEngine.AudioClip Read005(global::Core.Audio.SoundData_Basic self)=>self.@clip;
        // mov rax,[rcx+28h]; ret; Core.Audio.AudioManager/AudioEvent.m_clip
        [Restores("Core.Audio.AudioManager/AudioEvent","GetClip")]
        public static global::UnityEngine.AudioClip Read006(global::Core.Audio.AudioManager.AudioEvent self)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_clip(self);
        // mov rax,[rcx+0B0h]; ret; Core.Audio.AudioManager.m_radio
        [Restores("Core.Audio.AudioManager","GetRadio")]
        public static global::Radio Read007(global::Core.Audio.AudioManager self)=>self.@m_radio;
        // mov rax,[rcx+0B8h]; ret; Core.Audio.AudioManager.m_activeEvents
        [Restores("Core.Audio.AudioManager","GetDebugActiveEvents")]
        public static global::System.Collections.Generic.List<Core.Audio.AudioManager.AudioEvent> Read008(global::Core.Audio.AudioManager self)=>self.@m_activeEvents;
        // mov rax,[rcx+0C0h]; ret; Core.Audio.AudioManager.m_pooledAO
        [Restores("Core.Audio.AudioManager","GetDebugAOPooled")]
        public static global::System.Collections.Generic.List<Core.Audio.AudioManager.AudioObject> Read009(global::Core.Audio.AudioManager self)=>self.@m_pooledAO;
        // mov rax,[rcx+0C8h]; ret; Core.Audio.AudioManager.m_activeAO
        [Restores("Core.Audio.AudioManager","GetDebugAOActive")]
        public static global::System.Collections.Generic.List<Core.Audio.AudioManager.AudioObject> Read010(global::Core.Audio.AudioManager self)=>self.@m_activeAO;
        // mov rax,[rcx+140h]; ret; Core.Audio.AudioManager.ambienceStack
        [Restores("Core.Audio.AudioManager","GetAmbienceStack")]
        public static global::System.Collections.Generic.Dictionary<Core.Audio.SoundData_Ambience,Core.Audio.AudioManager.AmbienceData> Read011(global::Core.Audio.AudioManager self)=>self.@ambienceStack;
        // mov rax,[rcx+38h]; ret; Core.Audio.SegmentBumperData.bumperClip
        [Restores("Core.Audio.SegmentBumperData","GetAudioClip")]
        public static global::UnityEngine.AudioClip Read012(global::Core.Audio.SegmentBumperData self)=>self.@bumperClip;
        // mov rax,[rcx+38h]; ret; Core.Audio.MusicData.musicClip
        [Restores("Core.Audio.MusicData","GetAudioClip")]
        public static global::UnityEngine.AudioClip Read013(global::Core.Audio.MusicData self)=>self.@musicClip;
        // mov rax,[rcx+38h]; ret; Core.Audio.SegmentData.segmentClip
        [Restores("Core.Audio.SegmentData","GetAudioClip")]
        public static global::UnityEngine.AudioClip Read014(global::Core.Audio.SegmentData self)=>self.@segmentClip;
        // mov rax,[rcx+30h]; ret; Core.Audio.SoundData_Ambience.clipLoop
        [Restores("Core.Audio.SoundData_Ambience","GetClip")]
        public static global::UnityEngine.AudioClip Read015(global::Core.Audio.SoundData_Ambience self)=>self.@clipLoop;
        // mov rax,[rcx+88h]; ret; Core.TechTree.Package.PackageContents_Runtime.m_sprite
        [Restores("Core.TechTree.Package.PackageContents_Runtime","GetSpriteInternal")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read016(global::Core.TechTree.Package.PackageContents_Runtime self)=>global::Core.TechTree.Package.PackageContents_Runtime.__f_m_sprite(self);
        // mov rax,[rcx+0B8h]; ret; Core.Level.TerrainType.UISprite
        [Restores("Core.Level.TerrainType","GetSpriteRef")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read017(global::Core.Level.TerrainType self)=>self.@UISprite;
        // mov rax,[rcx+70h]; ret; Core.Level.LevelData.m_enviro
        [Restores("Core.Level.LevelData","GetEnviro")]
        public static global::EnviroDataSO Read018(global::Core.Level.LevelData self)=>self.@m_enviro;
        // mov rax,[rcx+30h]; ret; Core.Emotes.PlayerEmoteSO.Icon
        [Restores("Core.Emotes.PlayerEmoteSO","GetSpriteRef")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read019(global::Core.Emotes.PlayerEmoteSO self)=>self.@Icon;
        // mov rax,[rcx+30h]; ret; Core.Emotes.LocateEmergencyEmote.m_icon
        [Restores("Core.Emotes.LocateEmergencyEmote","GetSpriteRef")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read020(global::Core.Emotes.LocateEmergencyEmote self)=>self.@m_icon;
        // mov rax,[rcx+30h]; ret; Core.Emotes.PlayerPingEmote.m_icon
        [Restores("Core.Emotes.PlayerPingEmote","GetSpriteRef")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read021(global::Core.Emotes.PlayerPingEmote self)=>self.@m_icon;
    }
}
