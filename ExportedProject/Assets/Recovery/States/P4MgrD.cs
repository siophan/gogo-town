using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Colours;
using Core.Managers;
using Core.Managers.Common;
using Core.Mascot;
using Core.NPC;
using Core.Networking;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using SwatchRef = Core.Common.UIDCollectionBase<Core.GFX.Colours.ColourSwatchCollectionSO.Swatch>.Ref;

namespace GGT.Recovery.States {
    // Pass par4, area "mgr": MascotManager (town mascot: bound elements, palette, runtime outfit, composed sprite)
    // and MascotColourSerializer. Translated from native code (Recovery/isil-annotated/MascotManager*.txt,
    // MascotColourSerializer*.txt; disassembly sections for float/vector arguments).
    public static class P4MgrD {
        // ==== MascotColourSerializer ===============================================================
        // <>c.<Serialize>b__0_0 is written inline (key int + child-serialised swatch ref, both version 0).
        [Restores("Core.Managers.Common.MascotColourSerializer", "Serialize")]
        public static void Colour_Serialize(MascotColourSerializer self, Serializer a_serializer, ref Dictionary<int, SwatchRef> value) {
            a_serializer.AddDictionary(0, ref value, new Dictionary<int, SwatchRef>(),
                (ref int a_key, ref SwatchRef a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddInt(0, ref a_key, 0);
                    a_dictSerializer.AddChildSerialize(0, ref a_value);
                });
        }

        [Restores("Core.Managers.Common.MascotColourSerializer", "Write")]
        public static void Colour_Write(MascotColourSerializer self, SerializerNetworkWrite writer, Dictionary<int, SwatchRef> value) {
            self.Serialize(writer, ref value);
        }

        [Restores("Core.Managers.Common.MascotColourSerializer", "Read")]
        public static Dictionary<int, SwatchRef> Colour_Read(MascotColourSerializer self, SerializerNetworkRead reader) {
            Dictionary<int, SwatchRef> value = new Dictionary<int, SwatchRef>();
            self.Serialize(reader, ref value);
            return value;
        }

        // ==== MascotManager: construction ==========================================================
        [Restores("Core.Managers.Common.MascotManager", ".cctor")]
        public static void Mascot_cctor() {
            MascotManager.s_SVTriColorR = Shader.PropertyToID("_TriColorR");
            MascotManager.s_SVTriColorG = Shader.PropertyToID("_TriColorG");
            MascotManager.s_SVTriColorB = Shader.PropertyToID("_TriColorB");
            MascotManager.s_SVSpriteScaleOffSet = Shader.PropertyToID("_SpriteScaleOffset");
            MascotManager.s_PassType_ClearAndBlitTriCol = 0;
            MascotManager.s_PassType_ComposeBlitTricol = 1;
            MascotManager.s_PassType_ComposeBlit = 2;
            MascotManager.s_PassType_ClearAndBlit = 3;
        }

        [Restores("Core.Managers.Common.MascotManager", ".ctor")]
        public static void Mascot_ctor(MascotManager self) {
            self.m_customPalette = new Dictionary<int, SwatchRef>();
            self.OnMascotElementChanged = new NetworkCallback<int, MascotElementSO>(
                NetworkMessage.MessageType.MASCOT_ELEMENT_UPDATED, NetworkSerializers.EncodedInt, new NetworkValue_SO<MascotElementSO>(), false);
            self.OnMascotColourChanged = new NetworkCallback<Dictionary<int, SwatchRef>>(
                NetworkMessage.MessageType.MASCOT_COLOUR_UPDATED, new MascotColourSerializer(), false);
        }

        // ==== MascotManager: manager life cycle ====================================================
        [Restores("Core.Managers.Common.MascotManager", "InitInternal")]
        public static void Mascot_InitInternal(MascotManager self) {
            self.__base_InitInternal();
            self.EnsureResources();
            self.SetStartupDefaults();
        }

        [Restores("Core.Managers.Common.MascotManager", "OnGameStart")]
        public static void Mascot_OnGameStart(MascotManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            if (a_isNewGame) self.SetStartupDefaults();
            self.RebuildMascot();
            self.OnMascotElementChanged.AddListener(self.NETWORK_OnMascotElementChanged);
            self.OnMascotColourChanged.AddListener(self.NETWORK_OnMascotColourChanged);
        }

        [Restores("Core.Managers.Common.MascotManager", "OnGameExitInternal")]
        public static void Mascot_OnGameExitInternal(MascotManager self) {
            self.ReleaseMascotResources();
            self.OnMascotElementChanged.RemoveListener(self.NETWORK_OnMascotElementChanged);
            self.OnMascotColourChanged.RemoveListener(self.NETWORK_OnMascotColourChanged);
        }

        // ==== MascotManager: network events (clients only) =========================================
        [Restores("Core.Managers.Common.MascotManager", "NETWORK_OnMascotElementChanged")]
        public static void Mascot_NETWORK_OnMascotElementChanged(MascotManager self, int a_arg1, MascotElementSO a_arg2) {
            if (NetworkState.IsHostMachine) return;
            self.m_boundElements[a_arg1] = a_arg2;
            self.RebuildMascot();
        }

        [Restores("Core.Managers.Common.MascotManager", "NETWORK_OnMascotColourChanged")]
        public static void Mascot_NETWORK_OnMascotColourChanged(MascotManager self, Dictionary<int, SwatchRef> a_obj) {
            if (NetworkState.IsHostMachine) return;
            self.m_customPalette = a_obj;
            if (self.m_mascotOutfitRuntimeInstance != null) {
                NPCVisualData data = self.m_mascotOutfitRuntimeInstance.GetVisualData;
                foreach (KeyValuePair<int, SwatchRef> entry in self.m_customPalette) data.SetCustomColour(entry.Value, entry.Key);
            }
            self.RebuildMascot();
        }

        // ==== MascotManager: save data =============================================================
        // <>c.<Serialize>b__19_0 is written inline. After reading: palette is pushed into the runtime outfit, missing
        // element types are filled from the defaults (inlined VerifyRequiredMascotElements) and the mascot is rebuilt.
        [Restores("Core.Managers.Common.MascotManager", "Serialize")]
        public static void Mascot_Serialize(MascotManager self, Serializer a_serializer) {
            a_serializer.AddArraySO(14, ref self.m_boundElements, self.m_boundElements);
            a_serializer.AddDictionary(14, ref self.m_customPalette, new Dictionary<int, SwatchRef>(),
                (ref int a_key, ref SwatchRef a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddInt(14, ref a_key, 0);
                    a_dictSerializer.AddChildSerialize(14, ref a_value);
                });
            if (!Serializer.__f_m_isReading(a_serializer)) return;
            if (self.m_mascotOutfitRuntimeInstance != null) {
                NPCVisualData data = self.m_mascotOutfitRuntimeInstance.GetVisualData;
                foreach (KeyValuePair<int, SwatchRef> entry in self.m_customPalette) data.SetCustomColour(entry.Value, entry.Key);
            }
            self.VerifyRequiredMascotElements();
            self.RebuildMascot();
        }

        // Every default element whose type has no bound element gets bound.
        [Restores("Core.Managers.Common.MascotManager", "VerifyRequiredMascotElements")]
        public static void Mascot_VerifyRequiredMascotElements(MascotManager self) {
            MascotElementSO[] defaults = self.m_defaultElements;
            for (int i = 0; i < defaults.Length; i++) {
                MascotElementSO element = defaults[i];
                MascotElementType type = element.m_mascotElementType;
                MascotElementSO[] bound = self.m_boundElements;
                bool found = false;
                for (int j = 0; j < bound.Length; j++) {
                    if (bound[j].m_mascotElementType == type) { found = true; break; }
                }
                if (!found) self.BindElement(element);
            }
        }

        [Restores("Core.Managers.Common.MascotManager", "SetStartupDefaults")]
        public static void Mascot_SetStartupDefaults(MascotManager self) {
            MascotElementSO[] defaults = self.m_defaultElements;
            for (int i = 0; i < defaults.Length; i++) {
                MascotElementSO element = defaults[i];
                self.m_boundElements[(int)element.m_mascotElementType] = element;
            }
        }

        [Restores("Core.Managers.Common.MascotManager", "BindElement")]
        public static void Mascot_BindElement(MascotManager self, MascotElementSO a_elementIn) {
            self.m_boundElements[(int)a_elementIn.m_mascotElementType] = a_elementIn;
        }

        // ==== MascotManager: changes ===============================================================
        [Restores("Core.Managers.Common.MascotManager", "PostColourChange")]
        public static void Mascot_PostColourChange(MascotManager self) {
            SingletonManager<MascotManager>.Instance.RebuildMascot();
            self.OnMascotColourChanged.Invoke(self.m_customPalette);
        }

        [Restores("Core.Managers.Common.MascotManager", "RebuildMascot")]
        public static void Mascot_RebuildMascot(MascotManager self) {
            self.EnsureResources();
            self.GenerateOutfit();
            self.GenerateSprite();
            self.m_mascotOutfitRuntimeInstance.GetVisualData.ClonePalette(ref self.m_customPalette);
            NPCVisualDefinition_Outfit_BaseSO.RebindAll(self.m_mascotOutfitRuntimeInstance);
        }

        [Restores("Core.Managers.Common.MascotManager", "TestRebuild")]
        public static void Mascot_TestRebuild(MascotManager self) {
            self.RebuildMascot();
        }

        [Restores("Core.Managers.Common.MascotManager", "TestRebind")]
        public static void Mascot_TestRebind(MascotManager self) {
            NPCVisualDefinition_Outfit_BaseSO.RebindAll(self.m_mascotOutfitRuntimeInstance);
        }

        [Restores("Core.Managers.Common.MascotManager", "SetElement")]
        public static void Mascot_SetElement(MascotManager self, MascotElementType a_elementType, MascotElementSO a_element) {
            self.m_boundElements[(int)a_elementType] = a_element;
            self.OnMascotElementChanged.Invoke((int)a_elementType, a_element);
        }

        [Restores("Core.Managers.Common.MascotManager", "GetElement")]
        public static MascotElementSO Mascot_GetElement(MascotManager self, MascotElementType a_elementType) {
            return self.m_boundElements[(int)a_elementType];
        }

        // ==== MascotManager: resources =============================================================
        [Restores("Core.Managers.Common.MascotManager", "EnsureResources")]
        public static void Mascot_EnsureResources(MascotManager self) {
            if (self.m_areResourcesResident) return;
            if (self.m_boundElements == null) self.m_boundElements = new MascotElementSO[5];
            if (self.m_sprites == null) self.m_sprites = new Texture2D[5];
            GraphicsDebugWindow.RegisterRT(self.m_mascotSpriteRTT, "Mascot Sprite");
            GraphicsDebugWindow.RegisterRT(self.m_mascotSpriteFaceOnlyRTT, "Mascot Sprite (Face Only)");
            self.m_mascotRTTArray = new RenderTexture[] { self.m_mascotSpriteRTT, self.m_mascotSpriteFaceOnlyRTT };
            self.m_compositeMaterialInstance = new Material(self.m_spriteCompMat);
            self.m_cbSprite = new CommandBuffer();
            self.m_cbSprite.name = "CB_MascotSpriteUpdate";
            self.m_areResourcesResident = true;
        }

        [Restores("Core.Managers.Common.MascotManager", "ReleaseMascotResources")]
        public static void Mascot_ReleaseMascotResources(MascotManager self) {
            GraphicsDebugWindow.UnregisterRT(self.m_mascotSpriteRTT);
            GraphicsDebugWindow.UnregisterRT(self.m_mascotSpriteFaceOnlyRTT);
            self.m_cbSprite = null;
            self.m_customPalette.Clear();
            if (self.m_mascotOutfitRuntimeInstance != null) {
                UnityEngine.Object.Destroy(self.m_mascotOutfitRuntimeInstance);
                self.m_mascotOutfitRuntimeInstance = null;
            }
            self.m_areResourcesResident = false;
        }

        // ==== MascotManager: sprite composition ====================================================
        // Counts the bound elements that own a sprite (inlined MascotElementSO.HasSprite), then asks every element
        // for its texture; the composition runs once all of them arrived (<>c__DisplayClass49_0.<GenerateSprite>b__0).
        [Restores("Core.Managers.Common.MascotManager", "GenerateSprite")]
        public static void Mascot_GenerateSprite(MascotManager self) {
            self.m_spriteCountTotal = 0;
            self.m_spritesLoaded = 0;
            for (int i = 0; i < self.m_boundElements.Length; i++) {
                MascotElementSO element = self.m_boundElements[i];
                if (element.m_sprite != null && element.m_sprite.RuntimeKeyIsValid()) self.m_spriteCountTotal++;
            }
            if (self.m_spriteCountTotal <= 0) {
                self.ExecuteCommandWhenLoaded();
                return;
            }
            for (int i = 0; i < self.m_boundElements.Length; i++) {
                int index = i;
                self.m_boundElements[i].AsyncGetSpriteTexture(tex => {
                    self.m_sprites[index] = tex;
                    self.m_spritesLoaded++;
                    if (self.m_spritesLoaded == self.m_spriteCountTotal) self.ExecuteCommandWhenLoaded();
                });
            }
        }

        // Rebuilds the command buffer: frame, legs, torso, head (tri-colour passes), then the face scaled by the
        // head's draw offset; the face alone goes to the second target.
        [Restores("Core.Managers.Common.MascotManager", "ExecuteCommandWhenLoaded")]
        public static void Mascot_ExecuteCommandWhenLoaded(MascotManager self) {
            self.m_cbSprite.Clear();
            NPCVisualData data = self.m_mascotOutfitRuntimeInstance.GetVisualData;
            // inlined NPCVisualData.HasColourOverrides(out palette)
            ColourPalette palette = NPCVisualData.__f_m_runtimeCustomPalette(data);
            if (NPCVisualData.__f_m_isCustomClothing(data) && palette.IsValid) {
                self.m_compositeMaterialInstance.SetColor(MascotManager.s_SVTriColorR, ColourPalette.__f_m_colour1(ref palette));
                self.m_compositeMaterialInstance.SetColor(MascotManager.s_SVTriColorG, ColourPalette.__f_m_colour2(ref palette));
                self.m_compositeMaterialInstance.SetColor(MascotManager.s_SVTriColorB, ColourPalette.__f_m_colour3(ref palette));
            }
            Vector4 unit = new Vector4(1f, 1f, 0f, 0f);
            self.BlitSpriteElement(self.m_boundElements[4], MascotManager.s_PassType_ClearAndBlitTriCol, unit, self.m_mascotSpriteRTT);
            self.BlitSpriteElement(self.m_boundElements[2], MascotManager.s_PassType_ComposeBlitTricol, unit, self.m_mascotSpriteRTT);
            self.BlitSpriteElement(self.m_boundElements[1], MascotManager.s_PassType_ComposeBlitTricol, unit, self.m_mascotSpriteRTT);
            self.BlitSpriteElement(self.m_boundElements[0], MascotManager.s_PassType_ComposeBlitTricol, unit, self.m_mascotSpriteRTT);
            self.BlitSpriteElement(self.m_boundElements[3], MascotManager.s_PassType_ComposeBlit,
                self.m_boundElements[0].m_spriteDrawScaleOffset, self.m_mascotSpriteRTT);
            self.BlitSpriteElement(self.m_boundElements[3], MascotManager.s_PassType_ClearAndBlit, unit, self.m_mascotSpriteFaceOnlyRTT);
            Graphics.ExecuteCommandBuffer(self.m_cbSprite);
        }

        [Restores("Core.Managers.Common.MascotManager", "BlitSpriteElement")]
        public static void Mascot_BlitSpriteElement(MascotManager self, MascotElementSO a_element, int a_pass, Vector4 a_scaleOffset, RenderTexture a_rttTarget) {
            if (a_element == null) return;
            Texture2D texture = self.m_sprites[(int)a_element.m_mascotElementType];
            if (texture == null) return;
            a_scaleOffset.y /= texture.width / texture.height;   // integer division, as in native
            self.m_cbSprite.SetGlobalVector(MascotManager.s_SVSpriteScaleOffSet, a_scaleOffset);
            self.m_cbSprite.Blit(texture, new RenderTargetIdentifier(a_rttTarget), self.m_compositeMaterialInstance, a_pass);
        }

        // ==== MascotManager: palette / outfit ======================================================
        [Restores("Core.Managers.Common.MascotManager", "GetSwatch")]
        public static SwatchRef Mascot_GetSwatch(MascotManager self, int a_index) {
            if (self.m_customPalette.TryGetValue(a_index, out SwatchRef swatch)) return swatch;
            switch (a_index) {
                case 0: return self.m_defaultColour1;
                case 1: return self.m_defaultColour2;
                case 2: return self.m_defaultColour3;
                default: throw new ArgumentOutOfRangeException("a_index", a_index, null);
            }
        }

        // Creates the runtime outfit on first use (three palette slots through the inlined GetSwatch), then applies the
        // clothing of every bound head/torso/legs element; a head with a face asset also forces its facial feature.
        [Restores("Core.Managers.Common.MascotManager", "GenerateOutfit")]
        public static void Mascot_GenerateOutfit(MascotManager self) {
            if (self.m_mascotOutfitRuntimeInstance == null) {
                self.m_mascotOutfitRuntimeInstance = UnityEngine.Object.Instantiate(self.m_globalMascotOutfitBase);
                NPCVisualData created = self.m_mascotOutfitRuntimeInstance.GetVisualData;
                created.SetCustomColour(self.GetSwatch(0), 0);
                created.SetCustomColour(self.GetSwatch(1), 1);
                created.SetCustomColour(self.GetSwatch(2), 2);
            }
            NPCVisualData data = self.m_mascotOutfitRuntimeInstance.GetVisualData;
            MascotElementSO[] bound = self.m_boundElements;
            for (int i = 0; i < bound.Length; i++) {
                MascotElementSO element = bound[i];
                if (element == null) continue;
                MascotElementType type = element.m_mascotElementType;
                if (type != MascotElementType.Head && type != MascotElementType.Torso && type != MascotElementType.Legs) continue;
                data.SetClothingTemplate(element.m_npcOutfit);
                if (element.m_mascotElementType == MascotElementType.Head && element.HasFaceAsset())
                    data.SetClothingTemplate(element.m_npcForcedFacialFeature);
            }
        }

        [Restores("Core.Managers.Common.MascotManager", "GetMascotRuntimeOutfit")]
        public static NPCVisualDefinition_OutfitSO Mascot_GetMascotRuntimeOutfit(MascotManager self) {
            if (self.m_mascotOutfitRuntimeInstance == null) self.RebuildMascot();
            return self.m_mascotOutfitRuntimeInstance;
        }

        [Restores("Core.Managers.Common.MascotManager", "AsyncGetFaceTexture")]
        public static void Mascot_AsyncGetFaceTexture(MascotManager self, Action<Texture2D> a_onComplete) {
            self.m_boundElements[3].AsyncGetSpriteTexture(a_onComplete);
        }
    }
}
