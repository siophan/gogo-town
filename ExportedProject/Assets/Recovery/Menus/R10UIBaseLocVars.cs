using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.Emotes;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Interfaces;
using Core.Localization;
using Core.Managers;
using Core.NPC;
using Core.Stats;
using Core.Types;
using Core.Player;
using Core.Pooling;
using Core.Seeds;
using Core.Utils;

namespace GGT.Recovery.Menus {
    // Pass 10, area uibase: Core.Localization.LocalizationVariables (formula variables used by localized strings).
    public static class R10UIBaseLocVars {
        const string T = "Core.Localization.LocalizationVariables";

        [Restores(T, "GetArchetypeDesireList")]
        public static string GetArchetypeDesireList(LocalizationVariables self, ScriptableObjectWithGUID a_obj) {
            if (!(a_obj is NPCArchetypeSO archetype)) return string.Empty;
            string result;
            using (ThreadSafeHashSetPool<StatType_Desire>.Get(out HashSet<StatType_Desire> desires)) {
                // native: OverrideValue<StatType[]> read inline (Override flag, else GlobalVars_Stats.DesireStats)
                StatType[] stats = !archetype.CustomDesires.Override
                    ? GlobalVars_Stats.Instance.DesireStats
                    : OverrideValue<StatType[]>.__f_m_value(ref archetype.CustomDesires);
                for (int i = 0; i < stats.Length; i++) {
                    if (stats[i] is StatType_Desire desire && desire.m_checkExitValue)
                        desires.Add(desire);
                }
                using (StringBuilderPool.Get(out StringBuilder builder)) {
                    if (desires.Count > 0) {
                        builder.Append("<style=\"GuideHeading\">{UI/Traits/Heading/Desires}</style>");
                        builder.Append(Environment.NewLine);
                        builder.Append("<margin=20>");
                        foreach (StatType_Desire desire in desires) {
                            builder.Append("{" + desire.DisplayName.GetKey() + "}");
                            builder.Append(Environment.NewLine);
                        }
                    }
                    result = builder.ToString();
                }
            }
            return result;
        }

        [Restores(T, "GetArchetypeTraitList")]
        public static string GetArchetypeTraitList(LocalizationVariables self, ScriptableObjectWithGUID a_obj) {
            if (!(a_obj is NPCArchetypeSO archetype)) return string.Empty;
            string result;
            using (ThreadSafeHashSetPool<NPCArchetypeTraitSO>.Get(out HashSet<NPCArchetypeTraitSO> common))
            using (ThreadSafeHashSetPool<NPCArchetypeTraitSO>.Get(out HashSet<NPCArchetypeTraitSO> uncommon)) {
                NPCArchetypeSO.TraitChance[] chances = archetype.m_traitChances;
                for (int i = 0; i < chances.Length; i++) {
                    NPCArchetypeSO.TraitChance chance = chances[i];
                    if (chance.Trait.m_isHidden) continue;
                    if (chance.Chance.Value >= chance.Chance.Chance)
                        common.Add(chance.Trait);
                    else if (chance.Chance.Value != 0 && chance.Chance.Chance != 0)
                        uncommon.Add(chance.Trait);
                }
                using (StringBuilderPool.Get(out StringBuilder builder)) {
                    if (common.Count > 0) {
                        builder.Append("<style=\"GuideHeading\">{UI/Traits/Heading/CommonTraits}</style>");
                        builder.Append(Environment.NewLine);
                        builder.Append("<margin=20>");
                        foreach (NPCArchetypeTraitSO trait in common) {
                            builder.Append(string.Concat("<b>{", trait.m_displayName.GetKey(), "}</b>\n{", trait.m_description.GetKey(), "}"));
                            builder.Append(Environment.NewLine);
                            builder.Append(Environment.NewLine);
                        }
                        builder.Append("</margin>");
                    }
                    if (uncommon.Count > 0) {
                        builder.Append("<style=\"GuideHeading\">{UI/Traits/Heading/UncommonTraits}</style>");
                        builder.Append(Environment.NewLine);
                        builder.Append("<margin=20>");
                        foreach (NPCArchetypeTraitSO trait in uncommon) {
                            builder.Append(string.Concat("<b>{", trait.m_displayName.GetKey(), "}</b>\n{", trait.m_description.GetKey(), "}"));
                            builder.Append(Environment.NewLine);
                            builder.Append(Environment.NewLine);
                        }
                        builder.Append("</margin>");
                    }
                    result = builder.ToString().TrimEnd(); // native: String.TrimWhiteSpaceHelper(TrimType 1)
                }
            }
            return result;
        }

        [Restores(T, "GetDiscoveredName")]
        public static string GetDiscoveredName(LocalizationVariables self, ScriptableObjectWithGUID a_asset, ELocalPlayerId a_playerId) {
            if (!a_asset) return "";
            if (a_asset is IDiscoverable discoverable && !IDiscoverable.IsDiscovered(discoverable))
                return "???";
            return self.GetDisplayName(a_asset.GUID, a_playerId, false);
        }

        [Restores(T, "GetDisplayName")]
        public static string GetDisplayName(LocalizationVariables self, UID a_uid, ELocalPlayerId a_playerId, bool a_withStyleAndIcon) {
            ScriptableObjectWithGUID asset = AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(a_uid);
            if (!asset) return string.Empty;
            LocalizedString name;
            if (asset is ActorType actorType)
                name = a_withStyleAndIcon ? actorType.DisplayNameWithIcon : actorType.m_displayName;
            else if (asset is SeedType seedType)
                name = seedType.m_displayName;
            else
                return string.Empty;
            return name.GetTranslation(a_playerId);
        }

        [Restores(T, "GetCurrentEmote")]
        public static string GetCurrentEmote(LocalizationVariables self, ELocalPlayerId a_playerId) {
            if (a_playerId != ELocalPlayerId.None
                && SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(a_playerId, out PlayerWrapper_Local wrapper)
                && EmoteProviderModule.Component.Components.TryGet(wrapper.ActorId, out EmoteProviderModule.Component component)
                && component.TryGetEmote(out IPlayerEmote emote)) {
                return ((IDisplayItem)emote).DisplayName.GetTranslation(ELocalPlayerId.None);
            }
            LocalizationManager manager = SingletonManager<LocalizationManager>.Instance;
            UID uid = manager.m_library.GetUIDForKey("Context/Prompts/Emote_Default");
            return manager.m_library.Translate(uid, new Func<string, ELocalPlayerId, string>(manager.GetParam_Common), a_playerId);
        }

        [Restores(T, "GetFitouts")]
        public static string GetFitouts(LocalizationVariables self, ScriptableObjectWithGUID a_asset, ELocalPlayerId a_playerId) {
            if (!(a_asset is BuildingShellActorType shell)) return "";
            FitoutModule module = shell.GetModule<FitoutModule>();
            if ((object)module == null) return "";
            string result;
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                for (int i = 0; i < module.Fitouts.Length; i++) {
                    BuildingFitoutActorType fitout = module.Fitouts[i];
                    if (!IDiscoverable.IsDiscovered(fitout))
                        builder.Append("???");
                    else
                        builder.Append((object)fitout.m_displayName);
                    if (i < module.Fitouts.Length - 1)
                        builder.Append(Environment.NewLine);
                }
                result = builder.ToString();
            }
            return result;
        }

        [Restores(T, "GetPlacedQuantity")]
        public static string GetPlacedQuantity(LocalizationVariables self, UID a_uid) {
            ScriptableObjectWithGUID asset = AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(a_uid);
            if (!asset || !(asset is PropActorType propType)) return string.Empty;
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(propType, out HashSet<int> actors))
                return "0";
            int count = 0;
            foreach (int id in actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                // approx: inlined UID.IsValid() on the actor's static UID, written out (m_data != null, Length == 2,
                // [0] != 0, [1] != 0 unsigned): actors with a valid static UID are not counted
                long[] data = UID.__f_m_data(ref Actor.__f_m_staticUID(actor));
                if (data != null && data.Length == 2 && data[0] != 0 && data[1] != 0) continue;
                count++;
            }
            return LocalizationUtils.FormatNumber(count);
        }

        [Restores(T, "GetInventoryQuantity")]
        public static string GetInventoryQuantity(LocalizationVariables self, UID a_uid) {
            ScriptableObjectWithGUID asset = AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(a_uid);
            if (!asset || !(asset is SeedType)) return string.Empty;
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_SeedType data);
            return data.GetCount(asset.GUID).ToString();
        }
    }
}
