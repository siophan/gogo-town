using System;

namespace GGT.Recovery.States
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    internal sealed class SingleVariableIteratorAttribute : Attribute
    {
        public SingleVariableIteratorAttribute(string elementType, string iteratorType, string sourceField) { }
    }

    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_ConditionalTriggerLogic", "Core.GameLogic.Logic.Elements.LogicElement_ConditionalTriggerLogic/<get_ExposedVariables>d__11", "m_timeOut")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_ConsumeItem", "Core.GameLogic.Logic.Elements.LogicElement_ConsumeItem/<get_ExposedVariables>d__6", "m_itemActor")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_DestroyActor", "Core.GameLogic.Logic.Elements.LogicElement_DestroyActor/<get_ExposedVariables>d__4", "m_actor")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_DriverVisDefAttachDetach", "Core.GameLogic.Logic.Elements.LogicElement_DriverVisDefAttachDetach/<get_ExposedVariables>d__3", "m_actorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_EnableSchedule", "Core.GameLogic.Logic.Elements.LogicElement_EnableSchedule/<get_ExposedVariables>d__6", "m_targetActorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_ForceIdle", "Core.GameLogic.Logic.Elements.LogicElement_ForceIdle/<get_ExposedVariables>d__6", "m_targetActorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_HoldItem", "Core.GameLogic.Logic.Elements.LogicElement_HoldItem/<get_ExposedVariables>d__2", "m_holdTarget")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_NPCEmote", "Core.GameLogic.Logic.Elements.LogicElement_NPCEmote/<get_ExposedVariables>d__5", "m_actorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_NPCVoice", "Core.GameLogic.Logic.Elements.LogicElement_NPCVoice/<get_ExposedVariables>d__3", "m_actorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_PerformInteract", "Core.GameLogic.Logic.Elements.LogicElement_PerformInteract/<get_ExposedVariables>d__2", "m_duration")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_SetActionMap", "Core.GameLogic.Logic.Elements.LogicElement_SetActionMap/<get_ExposedVariables>d__12", "m_targetActorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_SetPosition", "Core.GameLogic.Logic.Elements.LogicElement_SetPosition/<get_ExposedVariables>d__4", "m_targetPosition")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_SpawnEmit", "Core.GameLogic.Logic.Elements.LogicElement_SpawnEmit/<get_ExposedVariables>d__4", "m_sourceActor")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_WaitActorEventsComplete", "Core.GameLogic.Logic.Elements.LogicElement_WaitActorEventsComplete/<get_ExposedVariables>d__3", "m_actorRef")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_WaitGameBeat", "Core.GameLogic.Logic.Elements.LogicElement_WaitGameBeat/<get_ExposedVariables>d__2", "m_waitBeatTime")]
    [SingleVariableIterator("Core.GameLogic.Logic.Elements.LogicElement_WearClothingItem", "Core.GameLogic.Logic.Elements.LogicElement_WearClothingItem/<get_ExposedVariables>d__2", "m_itemActor")]
    internal static class RestoredLogicVariableIteratorsCodex { }
}
