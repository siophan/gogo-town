using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.GameData;
using Core.ImportExport;
using Core.Common.Data;
using Core.Localization;
using Core.Managers;
using Core.Produce;
using Core.Sandbox;
using Core.Sim.Systems;
using Core.Spawning;
using Core.Twitch;
using Core.Twitch.Commands;
using Core.Utils;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Data;
using Core.GameLogic;
using Core.Tools.Extensions;
using Jailbreak;
using UnityEngine;

namespace GGT.Recovery.States
{
    /// <summary>par7 twitchB: Twitch chat commands (Core.Twitch.Commands) and small Twitch data types.</summary>
    public static class P7TwitchBB
    {
        // ---------------------------------------------------------------- small data types

        [Restores("Core.Twitch.DeviceCodeInfo", ".ctor")]
        public static void DeviceCodeInfo_ctor(ref DeviceCodeInfo self, string userCode, string verificationUri, int expiresInSeconds)
        {
            // approx: readonly struct fields are set through a boxed copy (they cannot be assigned from a helper)
            object boxed = self;
            typeof(DeviceCodeInfo).GetField("UserCode").SetValue(boxed, userCode);
            typeof(DeviceCodeInfo).GetField("VerificationUri").SetValue(boxed, verificationUri);
            typeof(DeviceCodeInfo).GetField("ExpiresInSeconds").SetValue(boxed, expiresInSeconds);
            self = (DeviceCodeInfo)boxed;
        }

        [Restores("Core.Twitch.TwitchConfig", ".ctor")]
        public static void TwitchConfig_ctor(TwitchConfig self)
        {
            self.ClientId = "bwaiopgbc3acij1grhne35w6mj560i";
            self.Scopes = new string[] { "user:read:chat", "moderator:read:chatters" };
            self.RefreshMargin = TimeSpan.FromMinutes(5.0);
        }

        [Restores("Core.Twitch.TwitchConfig", "get_ScopeString")]
        public static string TwitchConfig_get_ScopeString(TwitchConfig self)
        {
            return string.Join(" ", self.Scopes);
        }

        static readonly System.Reflection.FieldInfo s_exceptionMessage = typeof(Exception).GetField("_message",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        [Restores("Core.Twitch.TwitchNeedsReauthException", ".ctor")]
        public static void TwitchNeedsReauthException_ctor(TwitchNeedsReauthException self, string a_message)
        {
            // approx: native calls base Exception(string); the placeholder ctor already ran Exception(), so the message
            // field is set by reflection
            s_exceptionMessage?.SetValue(self, a_message);
        }

        // ---------------------------------------------------------------- TwitchCommandsSO

        [Restores("Core.Twitch.Commands.TwitchCommandsSO", "GetAllCommands")]
        public static void TwitchCommandsSO_GetAllCommands(TwitchCommandsSO self, ref List<string> a_commands)
        {
            a_commands.Add("!chat message");
            TwitchCommandsSO.CommandDef[] defs = self.TouristCommands;
            for (int i = 0; i < defs.Length; i++)
                a_commands.Add("!" + defs[i].CommandCode);
        }

        [Restores("Core.Twitch.Commands.TwitchCommandsSO", "TryTrigger")]
        public static bool TwitchCommandsSO_TryTrigger(TwitchCommandsSO self, string a_userId, bool a_isDev, bool a_isTourist,
            int a_touristActorId, string a_keyword, TwitchCommandRouter a_router, out TwitchCommand.EFailReason a_failReason)
        {
            a_failReason = default;
            if (a_isDev)
            {
                TwitchCommandsSO.DevCommandDef[] devs = self.DevCommands;
                for (int i = 0; i < devs.Length; i++)
                {
                    TwitchCommandsSO.DevCommandDef def = devs[i];
                    if (!def.CommandCode.Equals(a_keyword, StringComparison.InvariantCultureIgnoreCase)) continue;
                    TwitchCommand command = def.Command;
                    if (command == null) continue;
                    if (command is TargetedTwitchCommand targeted)
                    {
                        if (!targeted.CanTrigger(1, out a_failReason)) return false;
                        targeted.Trigger(1);
                        return true;
                    }
                    if (command is GlobalTwitchCommand global)
                    {
                        if (!global.CanTrigger(out a_failReason)) return false;
                        global.Trigger();
                        if (!def.Notification.IsEmpty)
                            self.m_notification.Trigger(def.Notification);
                        return true;
                    }
                }
                a_failReason = TwitchCommand.EFailReason.Deny;
                return false;
            }
            if (!a_isTourist || !SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_touristActorId, out Actor _))
            {
                a_failReason = TwitchCommand.EFailReason.Deny;
                return false;
            }
            TwitchCommandsSO.CommandDef[] defs = self.TouristCommands;
            for (int i = 0; i < defs.Length; i++)
            {
                TwitchCommandsSO.CommandDef def = defs[i];
                if (!def.CommandCode.Equals(a_keyword, StringComparison.InvariantCultureIgnoreCase)) continue;
                if (a_router.IsCommandOnCooldown(a_userId, a_keyword, def)) break;
                if (!def.Command.CanTrigger(a_touristActorId, out a_failReason)) continue;
                def.Command.Trigger(a_touristActorId);
                if (!def.Notification.IsEmpty)
                {
                    LocalizedString text = def.Notification;
                    ActorComponent actorC = ActorComponent.Components.Get(a_touristActorId);
                    text.SetParameter("NAME", actorC.CustomUserString);
                    self.m_notification.Trigger(text);
                }
                return true;
            }
            a_failReason = TwitchCommand.EFailReason.Deny;
            return false;
        }

        // ---------------------------------------------------------------- global commands

        [Restores("Core.Twitch.Commands.GlobalTwitchCommand_Gift", "CanTrigger")]
        public static bool GlobalGift_CanTrigger(GlobalTwitchCommand_Gift self, out TwitchCommand.EFailReason a_reason)
        {
            a_reason = TwitchCommand.EFailReason.NONE;
            return true;
        }

        [Restores("Core.Twitch.Commands.GlobalTwitchCommand_Gift", "Trigger")]
        public static void GlobalGift_Trigger(GlobalTwitchCommand_Gift self)
        {
            TargetedTwitchCommand_Gift.Bespoke_Gift(1);
        }

        [Restores("Core.Twitch.Commands.GlobalTwitchCommand_Jailbreak", "CanTrigger")]
        public static bool GlobalJailbreak_CanTrigger(GlobalTwitchCommand_Jailbreak self, out TwitchCommand.EFailReason a_reason)
        {
            a_reason = TwitchCommand.EFailReason.Deny;
            if (!SingletonManager<GameDataManager>.Instance.IsJailbreakEnabled) return false;
            JailbreakSO.Instance jailbreak = SingletonManager<GameDataManager>.Instance.m_jailbreak;
            if (!jailbreak.Source.FindElementWithCode(self.JailbreakCommand, out JailbreakElementCollection.JailbreakElement element,
                    out DataSource<JailbreakElementCollection.JailbreakElement>.Ref elementRef))
                return false;
            return JailbreakCanTriggerInline(jailbreak, elementRef, element);
        }

        // approx: inlined JailbreakSO.Instance.CanTrigger (still a placeholder when this was written)
        static bool JailbreakCanTriggerInline(JailbreakSO.Instance a_jailbreak,
            DataSource<JailbreakElementCollection.JailbreakElement>.Ref a_ref, JailbreakElementCollection.JailbreakElement a_element)
        {
            if (a_element.IsDisabled) return false;
            if (a_element.Operations == null) return false;
            JailbreakOperation[] ops = a_element.Operations;
            for (int i = 0; i < ops.Length; i++)
                if (!ops[i].CanTrigger()) return false;
            if (!JailbreakSO.Instance.__f_m_history(a_jailbreak).TryGetValue(a_ref, out int count)) return true;
            if (a_element.NumTriggers <= 0) return true;
            return count < a_element.NumTriggers;
        }

        [Restores("Core.Twitch.Commands.GlobalTwitchCommand_Jailbreak", "Trigger")]
        public static void GlobalJailbreak_Trigger(GlobalTwitchCommand_Jailbreak self)
        {
            if (!SingletonManager<GameDataManager>.Instance.IsJailbreakEnabled) return;
            JailbreakSO.Instance jailbreak = SingletonManager<GameDataManager>.Instance.m_jailbreak;
            if (!jailbreak.Source.FindElementWithCode(self.JailbreakCommand, out JailbreakElementCollection.JailbreakElement element,
                    out DataSource<JailbreakElementCollection.JailbreakElement>.Ref elementRef))
                return;
            if (!JailbreakCanTriggerInline(jailbreak, elementRef, element)) return;
            jailbreak.Trigger(elementRef, element);
        }

        // ---------------------------------------------------------------- targeted commands

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Coins", "CanTrigger")]
        public static bool Coins_CanTrigger(TargetedTwitchCommand_Coins self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            a_reason = TwitchCommand.EFailReason.NONE;
            return true;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Coins", "Trigger")]
        public static void Coins_Trigger(TargetedTwitchCommand_Coins self, int a_target)
        {
            MiniExportModule.Component.TriggerCoins(self.Amount, a_target);
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Emote", "CanTrigger")]
        public static bool Emote_CanTrigger(TargetedTwitchCommand_Emote self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            if (TargetedTwitchCommand_Emote.__f_m_emote(self) != null)
            {
                a_reason = TwitchCommand.EFailReason.NONE;
                return true;
            }
            a_reason = TwitchCommand.EFailReason.Deny;
            return false;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Emote", "Trigger")]
        public static void Emote_Trigger(TargetedTwitchCommand_Emote self, int a_target)
        {
            TargetedTwitchCommand_Emote.__f_m_emote(self).Trigger(a_target);
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Gift", "CanTrigger")]
        public static bool Gift_CanTrigger(TargetedTwitchCommand_Gift self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            if (SandboxModeHelper.IsSandboxMode)
            {
                a_reason = TwitchCommand.EFailReason.Deny;
                return false;
            }
            a_reason = TwitchCommand.EFailReason.NONE;
            return true;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Gift", "Trigger")]
        public static void Gift_Trigger(TargetedTwitchCommand_Gift self, int a_target)
        {
            TargetedTwitchCommand_Gift.Bespoke_Gift(a_target);
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Logic", "CanTrigger")]
        public static bool Logic_CanTrigger(TargetedTwitchCommand_Logic self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            if (TargetedTwitchCommand_Logic.__f_m_logic(self) == null)
            {
                a_reason = TwitchCommand.EFailReason.Deny;
                return false;
            }
            a_reason = TwitchCommand.EFailReason.Delay;
            if (!LogicSystem.CanInterrupt(a_target)) return false;
            if (VehicleDriverModule.Component.Components.TryGet(a_target, out VehicleDriverModule.Component driverC)
                && (VehicleDriverModule.Component.__f_m_isDriving(ref driverC) || VehicleDriverModule.Component.__f_m_isPassenger(ref driverC)))
                return false; // approx: inlined IsDriving / IsPassenger getters
            return LogicSystem.CanExecute(0, a_target, a_target, TargetedTwitchCommand_Logic.__f_m_logic(self).VariableGroup);
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Logic", "Trigger")]
        public static void Logic_Trigger(TargetedTwitchCommand_Logic self, int a_target)
        {
            LogicSystem.TerminateAll(a_target, true, true);
            LogicSystem.Execute(0, a_target, a_target, TargetedTwitchCommand_Logic.__f_m_logic(self).VariableGroup);
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Spawn", ".ctor")]
        public static void Spawn_ctor(TargetedTwitchCommand_Spawn self)
        {
            TargetedTwitchCommand_Spawn.__f_m_amount(self) = 1;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Spawn", "CanTrigger")]
        public static bool Spawn_CanTrigger(TargetedTwitchCommand_Spawn self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            a_reason = TwitchCommand.EFailReason.Deny;
            if ((ISpawnable)TargetedTwitchCommand_Spawn.__f_m_spawnable(self) == null) return false;
            return TargetedTwitchCommand_Spawn.__f_m_amount(self) > 0;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Gift", "Bespoke_Gift")]
        public static void Gift_Bespoke_Gift(int a_sourceId)
        {
            if (Core.Sandbox.SandboxModeHelper.IsSandboxMode) return;
            using (ThreadSafeListPool<Core.Trader.TraderDataSO>.Get(out List<Core.Trader.TraderDataSO> traders))
            using (ThreadSafeListPool<Core.Stock.StockItem>.Get(out List<Core.Stock.StockItem> stock))
            {
                SingletonManager<Core.Assets.AssetManager>.Instance.GetAssetsOfType(ref traders);
                traders.Shuffle(); // approx: inlined ListExtensions.Shuffle
                foreach (Core.Trader.TraderDataSO trader in traders)
                {
                    Core.Stock.StockItemCollection inventory = trader.Inventory;
                    if (inventory == null) continue;
                    stock.Clear();
                    foreach (Core.Stock.StockItem item in inventory.m_inventory)
                    {
                        if (item.Item.IsHiddenContent()) continue;
                        stock.Add(item);
                    }
                    stock.Shuffle(); // approx: inlined ListExtensions.Shuffle
                    foreach (Core.Stock.StockItem item in stock)
                    {
                        if (!item.IsDiscovered()) continue;
                        item.Item.Spawn(a_sourceId > 0 ? a_sourceId : 1);
                        return;
                    }
                }
            }
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Spawn", "Trigger")]
        public static void Spawn_Trigger(TargetedTwitchCommand_Spawn self, int a_target)
        {
            ISpawnable spawnable = (ISpawnable)TargetedTwitchCommand_Spawn.__f_m_spawnable(self);
            if (spawnable == null) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_target);
            ref PositionModule.Component.LevelPosition targetPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[
                PositionModule.Component.LevelPosition.__f_m_level(ref targetPos).LevelIndex];
            using (ThreadSafeListPool<int>.Get(out List<int> cells))
            {
                // approx: inlined LevelPosition.WorldPosition
                Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref targetPos) == 0
                    ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref targetPos)
                    : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref targetPos);
                float fx = world.x - 2f;
                float fz = world.z - 2f;
                int minX = Mathf.FloorToInt(fx);
                int minZ = Mathf.FloorToInt(fz);
                int maxX = Mathf.CeilToInt(fx + 4f);
                int maxZ = Mathf.CeilToInt(fz + 4f);
                int index = 0;
                for (int z = minZ; z < maxZ; z++)
                {
                    if (z < 0 || z >= grid.Height) continue;
                    for (int x = minX; x < maxX; x++)
                    {
                        if (x < 0 || x >= grid.Width) continue;
                        if (GridHelper.GetIndexForCoordinates(grid, new Vector2Int(x, z), out index))
                            cells.Add(index);
                    }
                }
                for (int i = 0; i < TargetedTwitchCommand_Spawn.__f_m_amount(self); i++)
                {
                    cells.Shuffle(); // approx: inlined ListExtensions.Shuffle<int>
                    foreach (int cellIndex in cells)
                    {
                        GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex];
                        TerrainType terrain = cell.Terrain;
                        if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) continue;
                        if ((terrain.m_allowedPathingAgents & PathFilter.WALKABLE) == 0) continue;
                        if (!cell.IsFreeFromProps()) continue;
                        Vector3 cellPos = cell.WorldPosition;
                        Vector3 spawnPos = new Vector3(cellPos.x + 0.5f, cellPos.y + 0f, cellPos.z + 0.5f);
                        // approx: inlined LevelPosition(Vector3, Level) constructor
                        var levelPos = new PositionModule.Component.LevelPosition(spawnPos, Grid2D.__f_m_level(grid));
                        levelPos = PositionModule.Component.ShufflePosition(levelPos, 0f, 0.75f, false);
                        Actor actor = spawnable.Spawn(levelPos);
                        GlobalVars_Logic logicVars = GlobalVars.Get<GlobalVars_Logic>();
                        logicVars.TriggerSpawnIn(Actor.__f_m_id(actor));
                        break;
                    }
                }
            }
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_SpawnCollectable", "CanTrigger")]
        public static bool SpawnCollectable_CanTrigger(TargetedTwitchCommand_SpawnCollectable self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            a_reason = TwitchCommand.EFailReason.Deny;
            return true;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_SpawnCollectable", "Trigger")]
        public static void SpawnCollectable_Trigger(TargetedTwitchCommand_SpawnCollectable self, int a_target)
        {
            TargetedTwitchCommand_SpawnCollectable.Package[] packages = TargetedTwitchCommand_SpawnCollectable.__f_m_packages(self);
            for (int i = 0; i < packages.Length; i++)
            {
                TargetedTwitchCommand_SpawnCollectable.Package package = packages[i];
                Core.Common.ScriptableObjectWithGUID[] objects = package.Objects;
                for (int j = 0; j < objects.Length; j++)
                    IProduce.SpawnProduce((IProduce)objects[j], a_target, -1, a_target, package.Quantity,
                        IProduce.EProduceFlux.ItemLaunch, false, false);
            }
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Stink", "CanTrigger")]
        public static bool Stink_CanTrigger(TargetedTwitchCommand_Stink self, int a_target, out TwitchCommand.EFailReason a_reason)
        {
            a_reason = TwitchCommand.EFailReason.Deny;
            if (!StinkReceiverModule.Component.Components.TryGet(a_target, out StinkReceiverModule.Component stinkC)) return false;
            return StinkReceiverModule.Component.__f_m_minStinkAmount(ref stinkC) <= 0;
        }

        [Restores("Core.Twitch.Commands.TargetedTwitchCommand_Stink", "Trigger")]
        public static void Stink_Trigger(TargetedTwitchCommand_Stink self, int a_target)
        {
            if (!StinkReceiverModule.Component.Components.TryGet(a_target, out StinkReceiverModule.Component stinkC)) return;
            StinkReceiverModule.Component.__f_m_minStinkAmount(ref stinkC) = 1;
            stinkC.CleanState = StinkReceiverModule.Component.ECleanState.RequiresClean;
            stinkC.Commit(true);
        }
    }
}
