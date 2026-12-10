using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredNativeUIColorsCodex
    {
        [Restores("Core.Actors.ActionStage.Logic.LogicElementGroup_Stage", "get_Colour")]
        public static Color ReadColour(global::Core.Actors.ActionStage.Logic.LogicElementGroup_Stage self) => new Color(0.519999981f, 0.709999979f, 0.280000001f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self) => new Color(0.25f, 0.75f, 0.699999988f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_ForTime", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_ForTime self) => new Color(0.25f, 0.75f, 0.699999988f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel self) => new Color(0.649999976f, 0.800000012f, 0.699999988f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While self) => new Color(0.25f, 0.75f, 0.699999988f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.LogicElementGroup", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.LogicElementGroup self) => new Color(0.25f, 0.5f, 0.699999988f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.LogicElement_ActorEvent", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.LogicElement_ActorEvent self) => new Color(0.379999995f, 0.270000011f, 0.730000019f, 0.670000017f);

        [Restores("Core.GameLogic.Logic.Elements.LogicElement_Logic", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.LogicElement_Logic self) => new Color(0.779999971f, 0.439999998f, 0.140000001f, 0.75999999f);

        [Restores("Core.GameLogic.Logic.Elements.LogicElement_PopElement", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.LogicElement_PopElement self) => new Color(0.75f, 0.349999994f, 0.200000003f, 1f);

        [Restores("Core.GameLogic.Logic.Elements.LogicElement_ShooPest", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Logic.Elements.LogicElement_ShooPest self) => new Color(0.170000002f, 0.550000012f, 0.349999994f, 1f);

        [Restores("Core.GameLogic.Queries.LogicQueryElement", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Queries.LogicQueryElement self) => new Color(0.699999988f, 0.370000005f, 0.469999999f, 1f);

        [Restores("Core.GameLogic.Queries.LogicQueryGroup", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Queries.LogicQueryGroup self) => new Color(0.319999993f, 0.670000017f, 0.75f, 0.75f);

        [Restores("Core.GameLogic.Queries.LogicQueryOperation", "get_Colour")]
        public static Color ReadColour(global::Core.GameLogic.Queries.LogicQueryOperation self) => new Color(0.419999987f, 0.569999993f, 1f, 1f);

        [Restores("Core.Nesting.INestedElement", "get_Colour")]
        public static Color ReadColour(global::Core.Nesting.INestedElement self) => new Color(0.699999988f, 0.370000005f, 0.469999999f, 1f);

        [Restores("Core.Story.Elements.Conditions.StoryElement_Condition_CaptureConstructedActor", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Conditions.StoryElement_Condition_CaptureConstructedActor self) => new Color(0.430000007f, 0.680000007f, 0.75f, 1f);

        [Restores("Core.Story.Elements.Conditions.StoryElement_Condition_CaptureCreatedActor", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Conditions.StoryElement_Condition_CaptureCreatedActor self) => new Color(0.430000007f, 0.680000007f, 0.75f, 1f);

        [Restores("Core.Story.Elements.Conditions.StoryElement_Condition_Wait", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Conditions.StoryElement_Condition_Wait self) => new Color(0.550000012f, 0.439999998f, 0.310000002f, 1f);

        [Restores("Core.Story.Elements.Conditions.StoryElement_Condition_WaitForStub", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Conditions.StoryElement_Condition_WaitForStub self) => new Color(0.550000012f, 0.0900000036f, 0.150000006f, 1f);

        [Restores("Core.Story.Elements.Get.StoryElement_Get_ChildWithComponent", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Get.StoryElement_Get_ChildWithComponent self) => new Color(0.430000007f, 0.680000007f, 0.75f, 1f);

        [Restores("Core.Story.Elements.Get.StoryElement_Get_GetActorWithTag", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Get.StoryElement_Get_GetActorWithTag self) => new Color(0.430000007f, 0.680000007f, 0.75f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_AddPropToInventory", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_AddPropToInventory self) => new Color(1f, 0.600000024f, 0.560000002f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_BlockManage", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_BlockManage self) => new Color(1f, 0.230000004f, 0.280000001f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Cinematic", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Cinematic self) => new Color(0.75f, 0.49000001f, 0.25f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_CinematicDialogue", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_CinematicDialogue self) => new Color(0.75f, 0.49000001f, 0.25f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_ClearRecipes", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_ClearRecipes self) => new Color(1f, 0.400000006f, 0.409999996f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_ClearWanderTarget", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_ClearWanderTarget self) => new Color(0.529999971f, 0.50999999f, 0.289999992f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_CompleteLeaderboardChallenge", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_CompleteLeaderboardChallenge self) => new Color(0.75999999f, 0.579999983f, 0.319999993f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_DynamicCinematic", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_DynamicCinematic self) => new Color(0.75f, 0.49000001f, 0.25f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_EndTutorial", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_EndTutorial self) => new Color(0.540000021f, 0.550000012f, 1f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_GameFlags", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_GameFlags self) => new Color(0.340000004f, 0.529999971f, 0.319999993f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_InjectSpawnable", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_InjectSpawnable self) => new Color(0.730000019f, 0.709999979f, 0.409999996f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_RemoveFromInventory", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_RemoveFromInventory self) => new Color(0.460000008f, 0.330000013f, 0.550000012f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_SetActorActivated", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_SetActorActivated self) => new Color(0.200000003f, 0.400000006f, 0.699999988f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_SetWanderTarget", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_SetWanderTarget self) => new Color(0.529999971f, 0.50999999f, 0.289999992f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Spawn", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Spawn self) => new Color(0.529999971f, 0.50999999f, 0.289999992f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_SpawnItemsInStorage", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_SpawnItemsInStorage self) => new Color(0.200000003f, 0.400000006f, 0.579999983f, 0.879999995f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Story", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Story self) => new Color(0.150000006f, 0.49000001f, 0.270000011f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Stub", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Stub self) => new Color(1f, 0.5f, 0.5f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Todo", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Todo self) => new Color(0.469999999f, 0.289999992f, 0.670000017f, 1f);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_TownieRequest", "get_Colour")]
        public static Color ReadColour(global::Core.Story.Elements.Triggers.StoryElement_Trigger_TownieRequest self) => new Color(1f, 0.600000024f, 0.379999995f, 1f);

        [Restores("Core.Story.StoryElementBase", "get_Colour")]
        public static Color ReadColour(global::Core.Story.StoryElementBase self) => new Color(0.5f, 0.5f, 0.5f, 1f);

        [Restores("Core.Todo.TodoElementBase", "get_Colour")]
        public static Color ReadColour(global::Core.Todo.TodoElementBase self) => new Color(0.5f, 0.5f, 0.5f, 1f);

    }
}
