using Core.Achievements;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Components;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Modules.PlayerModules;
using Core.Actors.Modules.Spawning;
using Core.Assets;
using Core.Commands;
using Core.Couriers;
using Core.GameData;
using Core.GameLogic;
using Core.Managers;
using Core.Networking;
using Core.Recipes;
using Core.ResearchTree;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Sim.Systems.Emergency;
using Core.Todo;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Widgets;

namespace GGT.Recovery.States {
    // Game commands CMD_M..Z, part 2: manage menu, recipes, naming, logic triggers, stage, research tree, todo pins,
    // HUD widgets, achievement stats, unstuck. Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredCmdsB2 {
        const string COURIERPRIO = "Core.Commands.CMD_Manage_CourierPriority";
        const string MANAGEDOUT = "Core.Commands.CMD_Manage_SetManagedOutput";
        const string RECIPEBEGIN = "Core.Commands.CMD_Recipe_Begin";
        const string RECIPEPROG = "Core.Commands.CMD_Recipe_Progress";
        const string RECIPESUSP = "Core.Commands.CMD_Recipe_Suspend";
        const string CUSTOMNAME = "Core.Commands.CMD_SetCustomName";
        const string UNSTUCK = "Core.Commands.CMD_Unstuck";
        const string TRIGGERLOGIC = "Core.Commands.CMD_Trigger_Logic";
        const string STAGEPERF = "Core.Commands.CMD_SetStagePerformerData";
        const string RESEARCH = "Core.Commands.CMD_ResearchTree_UnlockPackage";
        const string TODOVIS = "Core.Commands.CMD_SetTodoVisibleState";
        const string WIDGETADD = "Core.Commands.CMD_WidgetData_Add";
        const string WIDGETREM = "Core.Commands.CMD_WidgetData_Remove";
        const string ACHSTAT = "Core.Commands.CMD_SetAchievementStat";
        const string CUSTCOMPLETE = "Core.Commands.CMD_OnCustomisationComplete";
        const string MAPFILTER = "Core.Commands.CMD_MapFilter_Set";

        // BinaryWriterExtensions.WriteFloat inlined: the float goes through the static converter union and is written as an int.
        static void WriteFloatInline(System.IO.BinaryWriter a_writer, float a_value) {
            BinaryWriterExtensions.__f_s_converter().FloatValue = a_value;
            a_writer.Write(BinaryWriterExtensions.__f_s_converter().IntValue);
        }

        // BinaryExtensions.ReadSO<T> inlined: ReadInt32 then AssetManager.GetSOByNetworkIndex(index, null).
        static T ReadSOInline<T>(System.IO.BinaryReader a_reader) where T : Core.Common.ScriptableObjectWithGUID {
            int index = a_reader.ReadInt32();
            return SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<T>(index, null);
        }

        // ---------------- CMD_Manage_CourierPriority (MsgType 31) ----------------

        [Restores(COURIERPRIO, "Run")]
        public static void CourierPriority_Run(int a_ownerId, int a_courierId, CourierClientModule.EManagedPriority a_priority) {
            using (CommandPool<CMD_Manage_CourierPriority>.Get(a_ownerId, out CMD_Manage_CourierPriority command)) {
                CMD_Manage_CourierPriority.__f_m_courierId(command) = a_courierId;
                CMD_Manage_CourierPriority.__f_m_priority(command) = a_priority;
                command.Execute();
            }
        }

        [Restores(COURIERPRIO, "SerializeInternal")]
        public static void CourierPriority_SerializeInternal(CMD_Manage_CourierPriority self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(CMD_Manage_CourierPriority.__f_m_courierId(self));
            BinaryExtensions.WriteEnum(a_writer.BinaryWriter, CMD_Manage_CourierPriority.__f_m_priority(self));
        }

        [Restores(COURIERPRIO, "DeserializeMessageInternal")]
        public static void CourierPriority_DeserializeMessageInternal(CMD_Manage_CourierPriority self, ref SerializerNetworkRead a_reader) {
            CMD_Manage_CourierPriority.__f_m_courierId(self) = a_reader.BinaryReader.ReadInt32();
            CMD_Manage_CourierPriority.__f_m_priority(self) = BinaryExtensions.ReadEnum<CourierClientModule.EManagedPriority>(a_reader.BinaryReader);
        }

        [Restores(COURIERPRIO, "ValidateInternal")]
        public static bool CourierPriority_ValidateInternal(CMD_Manage_CourierPriority self) {
            if (!CourierClientModule.Component.Components.TryGet(CMD_Manage_CourierPriority.__f_m_courierId(self), out CourierClientModule.Component clientC)) return false;
            return clientC.Source.CanManage;
        }

        [Restores(COURIERPRIO, "CanExecute")]
        public static bool CourierPriority_CanExecute(CMD_Manage_CourierPriority self) {
            if (!PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Manage)) return false;
            if (!CourierClientModule.Component.Components.TryGet(CMD_Manage_CourierPriority.__f_m_courierId(self), out CourierClientModule.Component clientC)) return false;
            return clientC.Source.CanManage;
        }

        [Restores(COURIERPRIO, "ExecuteInternal")]
        public static void CourierPriority_ExecuteInternal(CMD_Manage_CourierPriority self) {
            CourierClientModule.Component clientC = CourierClientModule.Component.Components.Get(CMD_Manage_CourierPriority.__f_m_courierId(self));
            clientC.ManagedPriority = CMD_Manage_CourierPriority.__f_m_priority(self);
            clientC.Commit(true);
        }

        [Restores(COURIERPRIO, ".ctor")]
        public static void CourierPriority_Ctor(CMD_Manage_CourierPriority self) { }

        // ---------------- CMD_Manage_SetManagedOutput (MsgType 32) ----------------

        [Restores(MANAGEDOUT, "Run")]
        public static void ManagedOutput_Run(int a_playerId, int a_ownerId, float a_normalizedValue) {
            using (CommandPool<CMD_Manage_SetManagedOutput>.Get(a_playerId, out CMD_Manage_SetManagedOutput command)) {
                CMD_Manage_SetManagedOutput.__f_m_ownerId(command) = a_ownerId;
                CMD_Manage_SetManagedOutput.__f_m_normalizedValue(command) = a_normalizedValue;
                command.Execute();
            }
        }

        [Restores(MANAGEDOUT, "SerializeInternal")]
        public static void ManagedOutput_SerializeInternal(CMD_Manage_SetManagedOutput self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(CMD_Manage_SetManagedOutput.__f_m_ownerId(self));
            WriteFloatInline(a_writer.BinaryWriter, CMD_Manage_SetManagedOutput.__f_m_normalizedValue(self));
        }

        [Restores(MANAGEDOUT, "DeserializeMessageInternal")]
        public static void ManagedOutput_DeserializeMessageInternal(CMD_Manage_SetManagedOutput self, ref SerializerNetworkRead a_reader) {
            CMD_Manage_SetManagedOutput.__f_m_ownerId(self) = a_reader.BinaryReader.ReadInt32();
            CMD_Manage_SetManagedOutput.__f_m_normalizedValue(self) = a_reader.BinaryReader.ReadSingle();
        }

        [Restores(MANAGEDOUT, "ValidateInternal")]
        public static bool ManagedOutput_ValidateInternal(CMD_Manage_SetManagedOutput self) =>
            ManagedOutputModule.Component.Components.Has(CMD_Manage_SetManagedOutput.__f_m_ownerId(self));

        [Restores(MANAGEDOUT, "CanExecute")]
        public static bool ManagedOutput_CanExecute(CMD_Manage_SetManagedOutput self) =>
            PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Manage);

        // An active spawn hub that is mid-spawn refuses an output of 0; outputs with DisableAtZero switch the actor on/off.
        [Restores(MANAGEDOUT, "ExecuteInternal")]
        public static void ManagedOutput_ExecuteInternal(CMD_Manage_SetManagedOutput self) {
            float value = CMD_Manage_SetManagedOutput.__f_m_normalizedValue(self);
            ManagedOutputModule.Component outputC = ManagedOutputModule.Component.Components.Get(CMD_Manage_SetManagedOutput.__f_m_ownerId(self));
            ActorComponent actorC = ActorComponent.Components.Get(CMD_Manage_SetManagedOutput.__f_m_ownerId(self));
            bool wasActive = actorC.IsActive;
            if (wasActive) {
                if (SpawnHubModule.Component.Components.TryGet(CMD_Manage_SetManagedOutput.__f_m_ownerId(self), out SpawnHubModule.Component hubC)
                    && hubC.State != 0 && value <= 0f) {
                    return;
                }
            }
            outputC.Data.HasValue = true;
            outputC.Data.Value = value;
            ManagedOutputModule.Component.Components.Commit(outputC, true);
            if (outputC.Source.OutputData.DisableAtZero) {
                bool active = value > 0f;
                if (wasActive != active) {
                    actorC.IsActive = active;
                    actorC.Commit(true);
                }
            }
        }

        [Restores(MANAGEDOUT, ".ctor")]
        public static void ManagedOutput_Ctor(CMD_Manage_SetManagedOutput self) { }

        // ---------------- CMD_Recipe_Begin ----------------

        [Restores(RECIPEBEGIN, "Run")]
        public static void RecipeBegin_Run(int a_playerId, int a_owner, Recipe a_recipe) {
            using (CommandPool<CMD_Recipe_Begin>.Get(a_playerId, out CMD_Recipe_Begin command)) {
                command.Owner = a_owner;
                command.Recipe = a_recipe;
                command.Execute();
            }
        }

        [Restores(RECIPEBEGIN, "SerializeInternal")]
        public static void RecipeBegin_SerializeInternal(CMD_Recipe_Begin self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.Owner);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Recipe);
        }

        [Restores(RECIPEBEGIN, "DeserializeMessageInternal")]
        public static void RecipeBegin_DeserializeMessageInternal(CMD_Recipe_Begin self, ref SerializerNetworkRead a_reader) {
            self.Owner = a_reader.BinaryReader.ReadInt32();
            self.Recipe = BinaryExtensions.ReadSO<Recipe>(a_reader.BinaryReader);
        }

        [Restores(RECIPEBEGIN, "ValidateInternal")]
        public static bool RecipeBegin_ValidateInternal(CMD_Recipe_Begin self) =>
            RecipeProgressComponent.Components.Has(self.Owner);

        // A different recipe in progress is suspended first; the owner is then flagged as Working.
        [Restores(RECIPEBEGIN, "ExecuteInternal")]
        public static void RecipeBegin_ExecuteInternal(CMD_Recipe_Begin self) {
            if (!RecipeProgressComponent.Components.TryGet(self.Owner, out RecipeProgressComponent progressC)) return;
            Recipe current = progressC.CurrentRecipe;
            if (current != null && current != self.Recipe) {
                RecipeProgressComponent.SuspendRecipe(self.Owner, current);
            }
            RecipeProgressComponent.BeginRecipe(self.PlayerId, self.Owner, self.Recipe, false);
            if (!ActorStateModule.Component.Components.TryGet(self.Owner, out ActorStateModule.Component stateC)) return;
            stateC.States.Add(ActorStateModule.EState.Working);
            ActorStateModule.Component.Components.Commit(stateC, true);
        }

        [Restores(RECIPEBEGIN, ".ctor")]
        public static void RecipeBegin_Ctor(CMD_Recipe_Begin self) { }

        // ---------------- CMD_Recipe_Progress ----------------

        [Restores(RECIPEPROG, "Run")]
        public static void RecipeProgress_Run(int a_playerId, int a_owner, float a_percent) {
            using (CommandPool<CMD_Recipe_Progress>.Get(a_playerId, out CMD_Recipe_Progress command)) {
                command.Owner = a_owner;
                command.Percent = a_percent;
                command.Execute();
            }
        }

        [Restores(RECIPEPROG, "SerializeInternal")]
        public static void RecipeProgress_SerializeInternal(CMD_Recipe_Progress self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.Owner);
            WriteFloatInline(a_writer.BinaryWriter, self.Percent);
        }

        [Restores(RECIPEPROG, "DeserializeMessageInternal")]
        public static void RecipeProgress_DeserializeMessageInternal(CMD_Recipe_Progress self, ref SerializerNetworkRead a_reader) {
            self.Owner = a_reader.BinaryReader.ReadInt32();
            self.Percent = a_reader.BinaryReader.ReadSingle();
        }

        [Restores(RECIPEPROG, "ValidateInternal")]
        public static bool RecipeProgress_ValidateInternal(CMD_Recipe_Progress self) =>
            RecipeProgressComponent.Components.Has(self.Owner);

        // RecipeProgressComponent.SetPlayerProgress inlined, then a completed recipe (percent >= 1) ends and creates its output.
        [Restores(RECIPEPROG, "ExecuteInternal")]
        public static void RecipeProgress_ExecuteInternal(CMD_Recipe_Progress self) {
            int playerId = self.PlayerId;
            int owner = self.Owner;
            float percent = self.Percent;
            if (!RecipeProgressComponent.Components.TryGet(owner, out RecipeProgressComponent progressC)) return;
            Recipe recipe = progressC.CurrentRecipe;
            if (!progressC.TryGetRecipeProgress(recipe, out RecipeProgressComponent.RecipeProgress _, out int index)) return;
            progressC.TryConsumeIngredients(playerId, owner, index, recipe);
            progressC.ProgressCounter.SetLockedPercent(percent);
            if (1f <= percent) {
                progressC.EndRecipe(recipe, false);
                RecipeInventoryModule.CreateOutput(owner, recipe);
            }
            progressC.Commit(true);
        }

        [Restores(RECIPEPROG, ".ctor")]
        public static void RecipeProgress_Ctor(CMD_Recipe_Progress self) { }

        // ---------------- CMD_Recipe_Suspend ----------------

        [Restores(RECIPESUSP, "Run")]
        public static void RecipeSuspend_Run(int a_playerId, int a_owner, Recipe a_recipe) {
            using (CommandPool<CMD_Recipe_Suspend>.Get(a_playerId, out CMD_Recipe_Suspend command)) {
                command.Owner = a_owner;
                command.Recipe = a_recipe;
                command.Execute();
            }
        }

        [Restores(RECIPESUSP, "SerializeInternal")]
        public static void RecipeSuspend_SerializeInternal(CMD_Recipe_Suspend self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.Owner);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Recipe);
        }

        [Restores(RECIPESUSP, "DeserializeMessageInternal")]
        public static void RecipeSuspend_DeserializeMessageInternal(CMD_Recipe_Suspend self, ref SerializerNetworkRead a_reader) {
            self.Owner = a_reader.BinaryReader.ReadInt32();
            self.Recipe = BinaryExtensions.ReadSO<Recipe>(a_reader.BinaryReader);
        }

        [Restores(RECIPESUSP, "ValidateInternal")]
        public static bool RecipeSuspend_ValidateInternal(CMD_Recipe_Suspend self) =>
            RecipeProgressComponent.Components.Has(self.Owner);

        [Restores(RECIPESUSP, "ExecuteInternal")]
        public static void RecipeSuspend_ExecuteInternal(CMD_Recipe_Suspend self) {
            RecipeProgressComponent.SuspendRecipe(self.Owner, self.Recipe);
            if (!ActorStateModule.Component.Components.TryGet(self.Owner, out ActorStateModule.Component stateC)) return;
            stateC.States.Remove(ActorStateModule.EState.Working);
            ActorStateModule.Component.Components.Commit(stateC, true);
        }

        [Restores(RECIPESUSP, ".ctor")]
        public static void RecipeSuspend_Ctor(CMD_Recipe_Suspend self) { }

        // ---------------- CMD_SetCustomName (MsgType 132) ----------------

        [Restores(CUSTOMNAME, "Run")]
        public static void CustomName_Run(int a_actorId, int a_target, string a_name) {
            using (CommandPool<CMD_SetCustomName>.Get(a_actorId, out CMD_SetCustomName command)) {
                CMD_SetCustomName.__f_m_target(command) = a_target;
                if (a_name != null && a_name.Length > 32) {
                    a_name = a_name.Substring(0, 32);
                }
                CMD_SetCustomName.__f_m_name(command) = a_name;
                command.Execute();
            }
        }

        [Restores(CUSTOMNAME, "SerializeInternal")]
        public static void CustomName_SerializeInternal(CMD_SetCustomName self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(CMD_SetCustomName.__f_m_target(self));
            a_writer.BinaryWriter.Write(CMD_SetCustomName.__f_m_name(self));
        }

        [Restores(CUSTOMNAME, "DeserializeMessageInternal")]
        public static void CustomName_DeserializeMessageInternal(CMD_SetCustomName self, ref SerializerNetworkRead a_reader) {
            CMD_SetCustomName.__f_m_target(self) = a_reader.BinaryReader.ReadInt32();
            CMD_SetCustomName.__f_m_name(self) = a_reader.BinaryReader.ReadString();
        }

        // ActorManager.TryGetActor + ActorType.HasModule<CustomNameModule> inlined.
        [Restores(CUSTOMNAME, "CanExecute")]
        public static bool CustomName_CanExecute(CMD_SetCustomName self) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(CMD_SetCustomName.__f_m_target(self), out Actor actor)) return false;
            return actor.ActorType.GetModule<CustomNameModule>() != null;
        }

        [Restores(CUSTOMNAME, "ExecuteInternal")]
        public static void CustomName_ExecuteInternal(CMD_SetCustomName self) =>
            CustomNameModule.ChangeName(CMD_SetCustomName.__f_m_target(self), CMD_SetCustomName.__f_m_name(self), self.PlayerId);

        [Restores(CUSTOMNAME, ".ctor")]
        public static void CustomName_Ctor(CMD_SetCustomName self) { }

        // ---------------- CMD_Unstuck (MsgType 94) ----------------

        [Restores(UNSTUCK, "Run")]
        public static void Unstuck_Run(int a_playerId) {
            using (CommandPool<CMD_Unstuck>.Get(a_playerId, out CMD_Unstuck command)) {
                command.Execute();
            }
        }

        [Restores(UNSTUCK, "SerializeInternal")]
        public static void Unstuck_SerializeInternal(CMD_Unstuck self, ref SerializerNetworkWrite a_writer) { }

        [Restores(UNSTUCK, "DeserializeMessageInternal")]
        public static void Unstuck_DeserializeMessageInternal(CMD_Unstuck self, ref SerializerNetworkRead a_reader) { }

        // Only player actors (ids 1..4) may request an unstuck.
        [Restores(UNSTUCK, "CanExecute")]
        public static bool Unstuck_CanExecute(CMD_Unstuck self) => self.PlayerId >= 1 && self.PlayerId <= 4;

        [Restores(UNSTUCK, "ExecuteInternal")]
        public static void Unstuck_ExecuteInternal(CMD_Unstuck self) => EmergencyExitSystem.TryUnstuck(self.PlayerId);

        [Restores(UNSTUCK, ".ctor")]
        public static void Unstuck_Ctor(CMD_Unstuck self) { }

        // ---------------- CMD_Trigger_Logic (MsgType 137) ----------------

        [Restores(TRIGGERLOGIC, "Run")]
        public static void TriggerLogic_Run(int a_playerId, int a_owner, VariableGroupSO a_group) {
            using (CommandPool<CMD_Trigger_Logic>.Get(a_playerId, out CMD_Trigger_Logic command)) {
                command.Owner = a_owner;
                command.Group = a_group;
                command.Execute();
            }
        }

        [Restores(TRIGGERLOGIC, "SerializeInternal")]
        public static void TriggerLogic_SerializeInternal(CMD_Trigger_Logic self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.Owner);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Group);
        }

        [Restores(TRIGGERLOGIC, "DeserializeMessageInternal")]
        public static void TriggerLogic_DeserializeMessageInternal(CMD_Trigger_Logic self, ref SerializerNetworkRead a_reader) {
            self.Owner = a_reader.BinaryReader.ReadInt32();
            self.Group = ReadSOInline<VariableGroupSO>(a_reader.BinaryReader);
        }

        [Restores(TRIGGERLOGIC, "ValidateInternal")]
        public static bool TriggerLogic_ValidateInternal(CMD_Trigger_Logic self) => self.Group != null;

        [Restores(TRIGGERLOGIC, "ExecuteInternal")]
        public static void TriggerLogic_ExecuteInternal(CMD_Trigger_Logic self) =>
            LogicSystem.Execute(0, self.Owner, self.PlayerId, self.Group.VariableGroup);

        [Restores(TRIGGERLOGIC, ".ctor")]
        public static void TriggerLogic_Ctor(CMD_Trigger_Logic self) { }

        // ---------------- CMD_SetStagePerformerData (MsgType 70) ----------------

        [Restores(STAGEPERF, "Run")]
        public static void StagePerformer_Run(int a_playerId, int a_ownerId, int a_key, int a_value) {
            using (CommandPool<CMD_SetStagePerformerData>.Get(a_playerId, out CMD_SetStagePerformerData command)) {
                command.OwnerId = a_ownerId;
                command.Key = a_key;
                command.Value = a_value;
                command.Execute();
            }
        }

        [Restores(STAGEPERF, "SerializeInternal")]
        public static void StagePerformer_SerializeInternal(CMD_SetStagePerformerData self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.OwnerId);
            a_writer.BinaryWriter.Write(self.Key);
            a_writer.BinaryWriter.Write(self.Value);
        }

        [Restores(STAGEPERF, "DeserializeMessageInternal")]
        public static void StagePerformer_DeserializeMessageInternal(CMD_SetStagePerformerData self, ref SerializerNetworkRead a_reader) {
            self.OwnerId = a_reader.BinaryReader.ReadInt32();
            self.Key = a_reader.BinaryReader.ReadInt32();
            self.Value = a_reader.BinaryReader.ReadInt32();
        }

        // Native passes a literal 0 as the key (the Key field is never read) and carries on with an empty component
        // after logging when the owner has no stage.
        [Restores(STAGEPERF, "ExecuteInternal")]
        public static void StagePerformer_ExecuteInternal(CMD_SetStagePerformerData self) {
            if (!ActionStageActorType.Component.Components.TryGet(self.OwnerId, out ActionStageActorType.Component stageC)) {
                UnityEngine.Debug.LogException(new System.Exception("Oh dear, RPS menu triggered  without a stage"));
            }
            stageC.SetPerformerData(self.PlayerId, 0, self.Value);
            stageC.Commit(true);
        }

        [Restores(STAGEPERF, ".ctor")]
        public static void StagePerformer_Ctor(CMD_SetStagePerformerData self) { }

        // ---------------- CMD_ResearchTree_UnlockPackage ----------------

        [Restores(RESEARCH, "Run")]
        public static void Research_Run(int a_playerId, UID a_packageId) {
            using (CommandPool<CMD_ResearchTree_UnlockPackage>.Get(a_playerId, out CMD_ResearchTree_UnlockPackage command)) {
                command.PackageId = a_packageId;
                command.Execute();
            }
        }

        [Restores(RESEARCH, "SerializeInternal")]
        public static void Research_SerializeInternal(CMD_ResearchTree_UnlockPackage self, ref SerializerNetworkWrite a_writer) =>
            BinaryExtensions.WriteUID(a_writer.BinaryWriter, self.PackageId);

        // BinaryExtensions.ReadUID inlined: two Int64 halves, then UID.Create.
        [Restores(RESEARCH, "DeserializeMessageInternal")]
        public static void Research_DeserializeMessageInternal(CMD_ResearchTree_UnlockPackage self, ref SerializerNetworkRead a_reader) {
            long a = a_reader.BinaryReader.ReadInt64();
            long b = a_reader.BinaryReader.ReadInt64();
            self.PackageId = UID.Create(a, b);
        }

        [Restores(RESEARCH, "ValidateInternal")]
        public static bool Research_ValidateInternal(CMD_ResearchTree_UnlockPackage self) => UID.IsValid(self.PackageId);

        [Restores(RESEARCH, "CanExecute")]
        public static bool Research_CanExecute(CMD_ResearchTree_UnlockPackage self) =>
            PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Purchase_EGO);

        // PurchasePackage inlined.
        [Restores(RESEARCH, "ExecuteInternal")]
        public static void Research_ExecuteInternal(CMD_ResearchTree_UnlockPackage self) {
            UID packageId = self.PackageId;
            ResearchTreeSO.Instance tree = SingletonManager<GameDataManager>.Instance.ResearchTree;
            if (tree != null) tree.TryPurchaseEntry(packageId);
        }

        [Restores(RESEARCH, "PurchasePackage")]
        public static void Research_PurchasePackage(UID a_packageId) {
            ResearchTreeSO.Instance tree = SingletonManager<GameDataManager>.Instance.ResearchTree;
            if (tree != null) tree.TryPurchaseEntry(a_packageId);
        }

        [Restores(RESEARCH, ".ctor")]
        public static void Research_Ctor(CMD_ResearchTree_UnlockPackage self) { }

        // ---------------- CMD_SetTodoVisibleState (MsgType 133) ----------------

        [Restores(TODOVIS, "Run")]
        public static void TodoVisible_Run(int a_playerId, TodoList a_list) {
            using (CommandPool<CMD_SetTodoVisibleState>.Get(a_playerId, out CMD_SetTodoVisibleState command)) {
                CMD_SetTodoVisibleState.__f_m_list(command) = a_list;
                command.Execute();
            }
        }

        [Restores(TODOVIS, "SerializeInternal")]
        public static void TodoVisible_SerializeInternal(CMD_SetTodoVisibleState self, ref SerializerNetworkWrite a_writer) =>
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, CMD_SetTodoVisibleState.__f_m_list(self));

        [Restores(TODOVIS, "DeserializeMessageInternal")]
        public static void TodoVisible_DeserializeMessageInternal(CMD_SetTodoVisibleState self, ref SerializerNetworkRead a_reader) =>
            CMD_SetTodoVisibleState.__f_m_list(self) = ReadSOInline<TodoList>(a_reader.BinaryReader);

        [Restores(TODOVIS, "ValidateInternal")]
        public static bool TodoVisible_ValidateInternal(CMD_SetTodoVisibleState self) => CMD_SetTodoVisibleState.__f_m_list(self) != null;

        // Toggles the pin: TodoPinModule.Component.IsHidden inlined, then SetHiddenState(!hidden).
        [Restores(TODOVIS, "ExecuteInternal")]
        public static void TodoVisible_ExecuteInternal(CMD_SetTodoVisibleState self) {
            int playerId = self.PlayerId;
            TodoList list = CMD_SetTodoVisibleState.__f_m_list(self);
            if (!SingletonManager<TodoManager>.Instance.HasActiveInstance(list)) return;
            if (!TodoPinModule.Component.Components.TryGet(playerId, out TodoPinModule.Component pinC)) return;
            bool hidden = TodoPinModule.Component.__f_m_hiddenTodoLists(ref pinC) != null ? TodoPinModule.Component.__f_m_hiddenTodoLists(ref pinC).Contains(list) : false;
            if (pinC.SetHiddenState(list, !hidden)) {
                pinC.Commit(true);
            }
        }

        [Restores(TODOVIS, ".ctor")]
        public static void TodoVisible_Ctor(CMD_SetTodoVisibleState self) { }

        // ---------------- CMD_WidgetData_Add (MsgType 83) ----------------

        [Restores(WIDGETADD, "Run")]
        public static void WidgetAdd_Run(int a_playerId, WidgetHUDDef a_widget, GameData_WidgetData.EDock a_dock, int a_position) {
            using (CommandPool<CMD_WidgetData_Add>.Get(a_playerId, out CMD_WidgetData_Add command)) {
                command.Widget = a_widget;
                command.Dock = a_dock;
                command.Position = a_position;
                command.Execute();
            }
        }

        [Restores(WIDGETADD, "SerializeInternal")]
        public static void WidgetAdd_SerializeInternal(CMD_WidgetData_Add self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Widget);
            BinaryExtensions.WriteEnum(a_writer.BinaryWriter, self.Dock);
            a_writer.BinaryWriter.Write(self.Position);
        }

        [Restores(WIDGETADD, "DeserializeMessageInternal")]
        public static void WidgetAdd_DeserializeMessageInternal(CMD_WidgetData_Add self, ref SerializerNetworkRead a_reader) {
            self.Widget = BinaryExtensions.ReadSO<WidgetHUDDef>(a_reader.BinaryReader);
            self.Dock = BinaryExtensions.ReadEnum<GameData_WidgetData.EDock>(a_reader.BinaryReader);
            self.Position = a_reader.BinaryReader.ReadInt32();
        }

        [Restores(WIDGETADD, "ValidateInternal")]
        public static bool WidgetAdd_ValidateInternal(CMD_WidgetData_Add self) => self.Widget != null;

        [Restores(WIDGETADD, "ExecuteInternal")]
        public static void WidgetAdd_ExecuteInternal(CMD_WidgetData_Add self) =>
            WidgetDataModule.Component.AddOrUpdateWidget(self.PlayerId, self.Widget, self.Dock, self.Position);

        [Restores(WIDGETADD, ".ctor")]
        public static void WidgetAdd_Ctor(CMD_WidgetData_Add self) { }

        // ---------------- CMD_WidgetData_Remove (MsgType 84) ----------------

        [Restores(WIDGETREM, "Run")]
        public static void WidgetRemove_Run(int a_playerId, WidgetHUDDef a_widget) {
            using (CommandPool<CMD_WidgetData_Remove>.Get(a_playerId, out CMD_WidgetData_Remove command)) {
                command.Widget = a_widget;
                command.Execute();
            }
        }

        [Restores(WIDGETREM, "SerializeInternal")]
        public static void WidgetRemove_SerializeInternal(CMD_WidgetData_Remove self, ref SerializerNetworkWrite a_writer) =>
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Widget);

        [Restores(WIDGETREM, "DeserializeMessageInternal")]
        public static void WidgetRemove_DeserializeMessageInternal(CMD_WidgetData_Remove self, ref SerializerNetworkRead a_reader) =>
            self.Widget = BinaryExtensions.ReadSO<WidgetHUDDef>(a_reader.BinaryReader);

        [Restores(WIDGETREM, "ValidateInternal")]
        public static bool WidgetRemove_ValidateInternal(CMD_WidgetData_Remove self) => self.Widget != null;

        [Restores(WIDGETREM, "ExecuteInternal")]
        public static void WidgetRemove_ExecuteInternal(CMD_WidgetData_Remove self) =>
            WidgetDataModule.Component.RemoveWidget(self.PlayerId, self.Widget);

        [Restores(WIDGETREM, ".ctor")]
        public static void WidgetRemove_Ctor(CMD_WidgetData_Remove self) { }

        // ---------------- CMD_SetAchievementStat ----------------

        [Restores(ACHSTAT, "Run")]
        public static void AchStat_Run(int a_playerId, AchievementSO a_achievement, int a_targetId, int a_value) {
            using (CommandPool<CMD_SetAchievementStat>.Get(a_playerId, out CMD_SetAchievementStat command)) {
                command.Achievement = a_achievement;
                command.TargetId = a_targetId;
                command.Value = a_value;
                command.Execute();
            }
        }

        [Restores(ACHSTAT, "SerializeInternal")]
        public static void AchStat_SerializeInternal(CMD_SetAchievementStat self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Achievement);
            a_writer.BinaryWriter.Write(self.TargetId);
            a_writer.BinaryWriter.Write(self.Value);
        }

        [Restores(ACHSTAT, "DeserializeMessageInternal")]
        public static void AchStat_DeserializeMessageInternal(CMD_SetAchievementStat self, ref SerializerNetworkRead a_reader) {
            self.Achievement = ReadSOInline<AchievementSO>(a_reader.BinaryReader);
            self.TargetId = a_reader.BinaryReader.ReadInt32();
            self.Value = a_reader.BinaryReader.ReadInt32();
        }

        [Restores(ACHSTAT, "ExecuteInternal")]
        public static void AchStat_ExecuteInternal(CMD_SetAchievementStat self) =>
            Singleton<AchievementStats>.Instance.SetValue(self.PlayerId, self.Achievement, self.TargetId, self.Value, false);

        [Restores(ACHSTAT, ".ctor")]
        public static void AchStat_Ctor(CMD_SetAchievementStat self) { }

        // ---------------- CMD_OnCustomisationComplete / CMD_MapFilter_Set leftovers ----------------

        [Restores(CUSTCOMPLETE, "SerializeInternal")]
        public static void CustComplete_SerializeInternal(CMD_OnCustomisationComplete self, ref SerializerNetworkWrite a_writer) { }

        [Restores(CUSTCOMPLETE, "DeserializeMessageInternal")]
        public static void CustComplete_DeserializeMessageInternal(CMD_OnCustomisationComplete self, ref SerializerNetworkRead a_reader) { }

        [Restores(CUSTCOMPLETE, ".ctor")]
        public static void CustComplete_Ctor(CMD_OnCustomisationComplete self) { }

        [Restores("Core.Commands.CMD_MarkAsSeen", ".ctor")]
        public static void MarkAsSeen_Ctor(CMD_MarkAsSeen self) { }

        [Restores(MAPFILTER, ".ctor")]
        public static void MapFilter_Ctor(CMD_MapFilter_Set self) { }
    }
}
