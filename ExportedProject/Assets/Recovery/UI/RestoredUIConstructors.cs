using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.UI;
using Core.UI.Prompts;
using Core.UI.Transitions;
using Core.Utils;
using UnityEngine;
using MC = Core.UI.UIMenuController;
using Dir = Core.UI.Transitions.UITransition.EDirection;

namespace GGT.Recovery.UI {
    // Constructors / field initialisers of the UI framework types, translated from native code.
    // RuntimePatch keeps each constructor's base call and runs the helper before it returns.
    public static class RestoredUIConstructors {
        [Restores("Core.UI.UIVisualBase", ".ctor")]
        public static void VisualBase(UIVisualBase self) {
            self.m_startingState = UIBehaviour.EState.True;
            self.m_inOverride = -1f; self.m_inDelayOverride = -1f;
            self.m_outOverride = -1f; self.m_outDelayOverride = -1f;
        }

        [Restores("Core.UI.UIMenuController", ".ctor")]
        public static void MenuController(MC self) => self.m_children = new HashSet<UIBehaviour>();

        [Restores("Core.UI.UILayer", ".ctor")]
        public static void Layer(UILayer self, UIStack stack, UILayerDef def, RectTransform transform) {
            self.Menus = new List<MC>();
            self.PooledMenus = new List<MC>();
            self.Stack = stack;
            self.Def = def;
            self.Transform = transform;
        }

        [Restores("Core.UI.UIStack", ".ctor")]
        public static void Stack(UIStack self, ELocalPlayerId ownerId, Canvas canvas, bool isShared) {
            self.m_deferredClose = new List<MC>();
            self.m_layers = new List<UILayer>();
            UIStack.__bf_Transitions(self) = new TransitionManager();
            self.m_activeViewCache = new List<MC>();
            self.m_oldViewCache = new List<MC>();
            self.m_newViewCache = new List<MC>();
            self.m_ownerId = ownerId;
            self.m_canvas = canvas;
            self.m_isShared = isShared;
            if (canvas.gameObject.TryGetComponent<UICanvas>(out var uiCanvas)) {
                self.m_container = uiCanvas.Container;
                self.m_rectMask2D = uiCanvas.RectMask;
            } else {
                self.m_container = canvas.transform as RectTransform;
                self.m_rectMask2D = null;
            }
            self.InitLayers();
        }

        [Restores("Core.UI.UIRegistry", ".ctor")]
        public static void Registry(UIRegistry self) {
            self.m_menuCollection = new Dictionary<Type, MC>();
            self.m_layerMenus = new Dictionary<UILayerDef, MC>();
            self.m_menus = new List<Type>();
        }

        [Restores("Core.UI.Prompts.UIPromptManager", ".ctor")]
        public static void PromptManager(UIPromptManager self) => self.OnPromptChange = new Callback<int>();

        [Restores("Core.UI.UIManager", ".ctor")]
        public static void Manager(UIManager self) {
            self.m_playerStacks = new Dictionary<ELocalPlayerId, UIStack>();
            UIManager.__bf_PromptManager(self) = new UIPromptManager();
        }

        [Restores("Core.UI.UIManager", "AddModulesInternal")]
        public static void ManagerAddModules(UIManager self) => self.AddModule(UIManager.__bf_PromptManager(self));

        [Restores("Core.UI.Transitions.TransitionManager", ".ctor")]
        public static void Transitions(TransitionManager self) {
            self.m_newTransitions = new HashSet<UITransition>();
            self.m_completedTransitions = new HashSet<UITransition>();
            self.m_activeTransitions = new HashSet<UITransition>();
        }

        [Restores("Core.UI.Transitions.UITransition", ".ctor")]
        public static void Transition(UITransition self) {
            UITransition.__bf_InMultiplier(self) = 1f;
            UITransition.__bf_OutMultiplier(self) = 1f;
            self.OnComplete = new Callback<UITransition, Dir>();
        }

        [Restores("Core.UI.Transitions.UITransition_Visual", ".ctor")]
        public static void TransitionVisual(UITransition_Visual self) {
            self.m_transitionInCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            self.m_transitionOutCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }
    }
}
