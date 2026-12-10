using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Data;
using Core.GameLogic;

namespace GGT.Recovery.States
{
    public static class RestoredMakerActionInjectorCodex
    {
        private const string Type = "Core.Actors.Makers.MakerModule";
        private const string Injector = "Core.Actors.Modules.IActionsModuleInjector.";

        [Restores(Type, Injector + "ShouldInjectActions")]
        public static bool ShouldInject(MakerModule self, Actor actor) =>
            self.AddManageAction || self.AddStorageActions;

        [Restores(Type, Injector + "InitialiseActionsComponent")]
        public static ActionsModule.Component Initialise(MakerModule self)
        {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            var actions = new List<ActionsModule.ActionDefinition>();
            if (self.AddManageAction) actions.Add(logic.ManageAction);
            if (self.AddStorageActions)
            {
                actions.Add(logic.Maker_Place);
                actions.Add(logic.Maker_Take);
            }
            module.SetActions(actions);
            return new ActionsModule.Component { Source = module };
        }

        // The managed export implements the native interface's default member with an empty forwarding slot.
        [Restores(Type, Injector + "TryAddActionsComponent")]
        public static void TryAdd(MakerModule self, Actor actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, actor);
    }
}
