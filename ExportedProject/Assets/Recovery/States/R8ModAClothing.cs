using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Managers;
using Core.NPC;
using Core.Serialization;
using Core.Visuals;
using ClothC = Core.Actors.Modules.ClothingModule.Component;
using NpcDefC = Core.Actors.Modules.NPCDefinitionModule.Component;
using ProxyC = Core.Actors.Modules.ActorEventProxyProviderModule.Component;
using ProviderMap = Core.Actors.Modules.ActorEventProxyProviderModule.ProviderMap;

namespace GGT.Recovery.States {
    // Round 8, area modA: ClothingModule.Component (ISIL ClothingModule_NestedType_Component.txt), GarbageBinModule
    // .HasPermissions, ActorEventProxyProviderModule (+Component). get_ActorId / set_ActorId are auto-property accessors.
    public static class R8ModAClothing {
        const string CLOTH = "Core.Actors.Modules.ClothingModule";
        const string CLOTHC = "Core.Actors.Modules.ClothingModule/Component";
        const string GARB = "Core.Actors.Modules.GarbageBinModule";
        const string GARBC = "Core.Actors.Modules.GarbageBinModule/Component";
        const string PROXY = "Core.Actors.Modules.ActorEventProxyProviderModule";
        const string PROXYC = "Core.Actors.Modules.ActorEventProxyProviderModule/Component";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ================================================================ ClothingModule

        // Empty natively (base ctor only).
        [Restores(CLOTH, ".ctor")]
        public static void ClothingModule_Ctor(ClothingModule self) { }

        [Restores(CLOTHC, "Serialize")]
        public static void ClothC_Serialize(ref ClothC self, Serializer a_serializer) { }

        [Restores(CLOTHC, "SerializeChild")]
        public static void ClothC_SerializeChild(ref ClothC self, Serializer a_serializer) { }

        [Restores(CLOTHC, "SetDefaultValues")]
        public static void ClothC_SetDefaultValues(ref ClothC self) { }

        [Restores(CLOTHC, "GetValue")]
        public static T ClothC_GetValue<T>(ref ClothC self, string a_command, T a_default) => a_default;

        [Restores(CLOTHC, "Wear", IsStatic = true)]
        public static bool ClothC_Wear(int a_agentId, ClothingItemActorType a_clothing) {
            if (!ClothC.Components.TryGet(a_agentId, out ClothC clothC)) return false;
            if (!clothC.CanWear(a_clothing)) return false;
            if (clothC.Clothing == null) clothC.Clothing = new List<ClothingItemActorType>();
            clothC.RemoveExistingBodyType(a_clothing.Template.m_bodyItemType);
            clothC.Clothing.Add(a_clothing);
            ClothC.Components.Commit(clothC, true);
            if (NpcDefC.Components.TryGet(a_agentId, out NpcDefC npcDefC)) {
                NpcDefC.__f_m_customClothing(ref npcDefC).SetClothingTemplate(a_clothing.Template);
                npcDefC.RebuildOpStack();
                NpcDefC.Components.Commit(npcDefC, true);
            }
            return true;
        }

        // Native does not check the TryGetValue result (a missing actor NREs).
        [Restores(CLOTHC, "Wear", IsStatic = true)]
        public static bool ClothC_Wear(int a_agentId, int a_targetId) {
            Actors.m_actors.TryGetValue(a_targetId, out Actor actor);
            if (Actor.__f_m_actorType(actor) is ClothingItemActorType clothing) return ClothC.Wear(a_agentId, clothing);
            return false;
        }

        [Restores(CLOTHC, "RemoveExistingBodyType")]
        public static void ClothC_RemoveExistingBodyType(ref ClothC self, ActorVisualHumanBase.BodyItemType a_templateBodyItemType) {
            List<ClothingItemActorType> clothing = self.Clothing;
            for (int i = 0; i < clothing.Count; i++) {
                if (clothing[i].Template.m_bodyItemType == a_templateBodyItemType) {
                    clothing.RemoveAt(i);
                    return;
                }
            }
        }

        [Restores(CLOTHC, "CanWear")]
        public static bool ClothC_CanWear(ref ClothC self, ClothingItemActorType a_clothing) {
            if (self.Clothing.Contains(a_clothing)) return false;
            if (!NpcDefC.Components.TryGet(self.ActorId, out NpcDefC npcDefC)) return true;
            return npcDefC.CanWear(a_clothing);
        }

        // ================================================================ GarbageBinModule

        [Restores(GARB, "HasPermissions")]
        public static bool GarbageBin_HasPermissions(GarbageBinModule self, int a_agentId) {
            if (GarbageBinModule.__f_m_allowedToDestroy(self)) return GarbageBinModule.__f_m_allowedToDestroy(self).CheckPermissions(a_agentId);
            return true;
        }

        [Restores(GARBC, "Serialize")]
        public static void GarbC_Serialize(ref GarbageBinModule.Component self, Serializer a_serializer) { }

        [Restores(GARBC, "SerializeChild")]
        public static void GarbC_SerializeChild(ref GarbageBinModule.Component self, Serializer a_serializer) { }

        [Restores(GARBC, "SetDefaultValues")]
        public static void GarbC_SetDefaultValues(ref GarbageBinModule.Component self) { }

        [Restores(GARBC, "GetValue")]
        public static T GarbC_GetValue<T>(ref GarbageBinModule.Component self, string a_command, T a_default) => a_default;

        // ================================================================ ActorEventProxyProviderModule

        [Restores(PROXY, "TryGetProxy")]
        public static bool Proxy_TryGetProxy(Tag a_tag, ref ProviderMap[] a_proxies, out ActorEventProxy a_proxyEvent) {
            if (a_proxies != null) {
                ProviderMap[] proxies = a_proxies;
                for (int i = 0; i < proxies.Length; i++) {
                    if (proxies[i].Tag == a_tag) {
                        a_proxyEvent = proxies[i].Proxy;
                        return true;
                    }
                }
            }
            a_proxyEvent = null;
            return false;
        }

        [Restores(PROXYC, "Serialize")]
        public static void ProxyC_Serialize(ref ProxyC self, Serializer a_serializer) { }

        [Restores(PROXYC, "SerializeChild")]
        public static void ProxyC_SerializeChild(ref ProxyC self, Serializer a_serializer) { }

        [Restores(PROXYC, "SetDefaultValues")]
        public static void ProxyC_SetDefaultValues(ref ProxyC self) { }

        [Restores(PROXYC, "GetProxy")]
        public static ActorEventProxy ProxyC_GetProxy(ref ProxyC self, Tag tag) {
            if (!ActorEventProxyProviderModule.TryGetProxy(tag, ref self.Source.Proxies, out ActorEventProxy proxy)) return null;
            return proxy;
        }

        // Own component first, then a component in the children; failing that, the item category's provider or the first
        // NPC animation definition that has proxies.
        [Restores(PROXYC, "TryGetProxyEvent")]
        public static bool ProxyC_TryGetProxyEvent(int a_actorId, Tag a_tag, out ActorEventProxy a_proxyEvent) {
            ActorEventProxy proxy;
            if (ProxyC.Components.TryGet(a_actorId, out ProxyC proxyC)) {
                if (!ActorEventProxyProviderModule.TryGetProxy(a_tag, ref proxyC.Source.Proxies, out proxy)) proxy = null;
                if (proxy) {
                    a_proxyEvent = proxy;
                    return true;
                }
            } else if (ProxyC.Components.TryGetInChildren(a_actorId, out ProxyC childC, out int _)) {
                if (!ActorEventProxyProviderModule.TryGetProxy(a_tag, ref childC.Source.Proxies, out proxy)) proxy = null;
                if (proxy) {
                    a_proxyEvent = proxy;
                    return true;
                }
            }

            ActorType type = Actors.GetActorType(a_actorId);
            if (type is ItemActorType item && item.ItemCategory.TryResolve(out ActorCategoryCollection_Items.Data category)
                && category.ProxyProvider != null) {
                return ActorEventProxyProviderModule.TryGetProxy(a_tag, ref category.ProxyProvider.Proxies, out a_proxyEvent);
            }
            if (NpcDefC.Components.TryGet(a_actorId, out NpcDefC npcDefC)) {
                foreach (NPCAnimationDefinitionSO anim in npcDefC.m_animDefinitionStack) {
                    if (anim.Proxies != null) return ActorEventProxyProviderModule.TryGetProxy(a_tag, ref anim.Proxies, out a_proxyEvent);
                }
            }
            a_proxyEvent = null;
            return false;
        }
    }
}
