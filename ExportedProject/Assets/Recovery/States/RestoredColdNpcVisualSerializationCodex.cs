using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Common;
using Core.Items;
using Core.NPC;
using Core.Serialization;
using SwatchRef = Core.Common.UIDCollectionBase<Core.GFX.Colours.ColourSwatchCollectionSO.Swatch>.Ref;

namespace GGT.Recovery.States
{
    public static class RestoredColdNpcVisualSerializationCodex
    {
        [Restores("Core.Actors.Modules.NPCDefinitionModule/Component", "SerializeChild")]
        public static void SerializeNpc(ref NPCDefinitionModule.Component self, Serializer serializer)
        {
            serializer.AddListSO(14, ref self.m_visualDefinitionStack, new List<NPCVisualDefinition_Outfit_BaseSO>());
            serializer.AddListSO(14, ref self.m_animDefinitionStack, new List<NPCAnimationDefinitionSO>());
            serializer.AddListSO(14, ref NPCDefinitionModule.Component.__f_m_visualDefinitionStackPending(ref self), new List<NPCVisualDefinition_Outfit_BaseSO>());
            serializer.AddListSO(14, ref NPCDefinitionModule.Component.__f_m_visualDefinitionStackPendingRemove(ref self), new List<NPCVisualDefinition_Outfit_BaseSO>());
            serializer.AddSO(14, ref self.m_npcDef, null);
            serializer.AddChildSerialize(14, ref NPCDefinitionModule.Component.__f_m_customClothing(ref self));
            serializer.AddInt(14, ref NPCDefinitionModule.Component.__f_m_visualSeed(ref self), -1);
            serializer.AddBool(14, ref NPCDefinitionModule.Component.__f_m_backpackForcedVisible(ref self), false);
            if (serializer.IsReading)
            {
                self.ForceRegeneration();
            }
        }

        [Restores("Core.NPC.NPCVisualData", "Serialize")]
        public static void SerializeVisual(NPCVisualData self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores("Core.NPC.NPCVisualData", "SerializeChild")]
        public static void SerializeVisualChild(NPCVisualData self, Serializer serializer)
        {
            serializer.AddBool(14, ref NPCVisualData.__f_m_isCustomClothing(self), false);
            serializer.AddArraySO(14, ref self.m_head, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_facialFeatures, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_torso, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_legs, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_hat, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_faceAccessory, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_hair, Array.Empty<ItemTemplateHair>());
            serializer.AddArraySO(14, ref self.m_facialHair, Array.Empty<ItemTemplateClothing>());
            serializer.AddArraySO(14, ref self.m_clothingPalettes, Array.Empty<PaletteCollectionSO>());
            serializer.AddArraySO(14, ref self.m_eyeMaterial, Array.Empty<ItemTemplateMaterial>());
            serializer.AddArraySO(14, ref self.m_mouthMaterial, Array.Empty<ItemTemplateMaterial>());
            serializer.AddDictionary(14, ref NPCVisualData.__f_m_customPalette(self),
                serializer.IsReading ? new Dictionary<int, SwatchRef>() : null, SerializePalette);
            serializer.AddDictionary(14, ref NPCVisualData.__f_m_customColours(self),
                serializer.IsReading ? new Dictionary<NPCVisualData.EColouredElement, SwatchRef>() : null, SerializeColour);
            serializer.AddArraySO(14, ref self.m_backpack, Array.Empty<ItemTemplateClothing>());
            if (serializer.IsReading)
            {
                self.RegenerateCustomPalette();
            }
        }

        private static void SerializePalette(ref int key, ref SwatchRef value, Serializer serializer)
        {
            serializer.AddInt(14, ref key, 0);
            serializer.AddChildSerialize(14, ref value);
        }

        private static void SerializeColour(ref NPCVisualData.EColouredElement key, ref SwatchRef value, Serializer serializer)
        {
            serializer.AddEnum(14, ref key, default);
            serializer.AddChildSerialize(14, ref value);
        }
    }
}
