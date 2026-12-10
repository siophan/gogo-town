using System.Collections.Generic;
using Core.Actors;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Types;

namespace GGT.Recovery.States
{
    public static class RestoredComponentManagerSaveCodex
    {
        const string Manager = "Core.Actors.ComponentManager";

        static bool HadOmittedPayload(int index)
        {
            switch(index)
            {
                case 2: // Core.Actors.Modules.BlackboardComponent
                case 10: // Core.Actors.Modules.ActionMapModule.Component
                case 13: // Core.Actors.Modules.ActorStateModule.Component
                case 14: // Core.Actors.Modules.AnimationModule.Component
                case 15: // Core.Actors.Modules.ColourModule.Component
                case 21: // Core.Actors.Modules.ItemSizeModule.Component
                case 22: // Core.Actors.Modules.ManagerModule.Component
                case 25: // Core.Actors.Modules.ObstacleModule.Component
                case 27: // Core.Actors.Modules.PathCollisionModule.Component
                case 29: // Core.Actors.Modules.PipeTechModule.Component
                case 33: // Core.Actors.Modules.ScareWildlifeModule.Component
                case 37: // Core.Actors.Modules.ToolInteractionModule.Component
                case 39: // Core.Actors.Modules.ToolModule.Component
                case 40: // Core.Actors.Modules.ToolStationModule.Component
                case 44: // Core.Actors.Modules.VisBlockerModule.Component
                case 48: // Core.Actors.Modules.ZoneModule.Component
                case 50: // Core.Actors.Modules.ActionMapProviderModule.Component
                case 51: // Core.Actors.Modules.IconModule.Component
                case 55: // Core.Actors.Modules.ActorEventProxyProviderModule.Component
                case 57: // Core.Actors.Modules.AudioEventModule.Component
                case 60: // Core.Actors.Modules.ItemModule.Component
                case 61: // Core.Bags.BagModule.Component
                case 62: // Core.Actors.Modules.ClothingModule.Component
                case 63: // Core.Actors.Modules.FishingModule.Component
                case 68: // Core.Actors.Modules.ActionTargetModule.Component
                case 70: // Core.Actors.Modules.ForageModule.Component
                case 71: // Core.Actors.Modules.OpenDoorModule.Component
                case 72: // Core.Actors.Modules.GarbageBinModule.Component
                case 78: // Core.Bags.BaggedComponent
                case 79: // Core.Actors.Modules.SpeedBoostModule.Component
                case 83: // Core.Actors.Modules.AutoForagerModule.Component
                case 86: // Core.Actors.Modules.BubbleMoundModule.Component
                case 90: // Core.Actors.Modules.RPSStageModule.Component
                case 97: // Core.Actors.Modules.GhostingModule.Component
                case 98: // Core.SpawnZoning.SpawnZoneActorType.Component
                case 99: // Core.Actors.Modules.ForceVisualVisibleModule.Component
                case 104: // Core.SpawnZoning.DynamicSpawnZoneComponent
                case 106: // Core.Actors.Modules.ZoneAnchorModule.Component
                case 107: // Core.SpawnZoning.SpawnZoneOutputComponent
                case 113: // Core.Actors.Modules.PersonalItemModule.Component
                case 115: // Core.NPC.BodyModModule.Component
                case 126: // Core.Actors.Modules.ProgressModule.Component
                case 132: // Core.Actors.Modules.StinkProviderModule.Component
                case 134: // Core.Actors.Modules.TutorialStateModule.Component
                case 136: // Core.Actors.Modules.SprinklerModule.Component
                case 138: // Core.Actors.Modules.PlayerLocationHistoryModule.Component
                    return true;
                default: return false;
            }
        }
        [Restores(Manager, "Serialize")]
        public static void Serialize(ComponentManager self, Serializer serializer) => serializer.SerializeClass(self);

        [Restores(Manager, "SerializeChild")]
        public static void SerializeRegistries(ComponentManager self, Serializer serializer)
        {
            int count = TypeFactory.SerializedTypes.Length;
            serializer.AddInt(14, ref count, 0);
            var layout = RecoveredComponentSaveLayout.Open(serializer);
            for (int typeIndex = 0; typeIndex < count; typeIndex++)
            {
                var component = TypeFactory.GetTypeInstance<IActorComponent>(typeIndex);
                if (!serializer.IsReading)
                {
                    component.WriteComponents(serializer, 14);
                    continue;
                }

                layout?.Observe(component.GetType());
                var rowIds = layout == null ? null : new HashSet<int>();
                var entries = component.GetComponentsCopy();
                var previous = DictionaryExtensions.Clone(entries);
                int currentType = typeIndex;
                void ReadEntry(ref int key, ref IActorComponent item, Serializer input)
                {
                    input.AddInt(14, ref key, 0);
                    int actorId = key;
                    IActorComponent Create()
                    {
                        if (!previous.TryGetValue(actorId, out var value))
                            value = TypeFactory.GetTypeInstance<IActorComponent>(currentType);
                        value.ActorId = actorId;
                        return value;
                    }
                    layout?.TrackActor(key, rowIds);
                    if (layout != null && layout.ValidateRegistries)
                    {
                        if (layout.HasHistoricalOutputOrIcon(component.GetType()))
                        {
                            item = Create();
                            layout.ReadHistoricalOutputOrIcon(component.GetType());
                            return;
                        }
                        if (layout.HasHistoricalInteraction(component.GetType()))
                        {
                            item = Create();
                            layout.ReadHistoricalInteraction(ref item);
                            return;
                        }
                        if (layout.ReadHistoricalEvents(component.GetType()))
                        {
                            item = Create();
                            layout.ReadOmittedEvents(ref item);
                            return;
                        }
                        if (layout.Historical && HadOmittedPayload(currentType))
                        {
                            layout.ReadOmittedComponent();
                            item = Create();
                            return;
                        }
                    }
                    input.AddChildSerialize(14, ref item, Create);
                }
                serializer.AddDictionary(14, ref entries, new Dictionary<int, IActorComponent>(), ReadEntry);
                foreach (var entry in previous)
                    if (!entries.ContainsKey(entry.Key))
                        entries.Add(entry.Key, entry.Value);
                component.SetComponents(entries);
            }
            layout?.VerifyActorTail();
        }
    }
}
