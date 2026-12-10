using System;
using System.Text;
using Core.Alerts;
using Core.Alerts.Binds;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.Input.Wrapper;
using Core.Nesting;
using Core.Pooling;
using Core.Todo.Tasks;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Descriptions / ToString / inspector label code of Core.Alerts, Core.Conditions and Core.Todo (low priority group).
    public static class P5EventsD
    {
        // ---------------------------------------------------------------- Core.Alerts

        [Restores("Core.Alerts.Binds.AlertBind/Instance", "ToString")]
        public static string AlertBindInstance_ToString(ref AlertBind.Instance self)
        {
            return string.Format("Primary:{0}, Alt1:{1}, Alt2:{2}", self.PrimaryBindId, self.AltBind1, self.AltBind2);
        }

        [Restores("Core.Alerts.Binds.ComponentAlertBind", "ToString")]
        public static string ComponentAlertBind_ToString(ComponentAlertBind self)
        {
            // approx: inlined TypeRef.get_Type (native reads the cached m_type field)
            return self.ComponentType.Type.GetFriendlyName() ?? "";
        }

        [Restores("Core.Alerts.DynamicDynamicAlert", "ToString")]
        public static string DynamicDynamicAlert_ToString(DynamicDynamicAlert self)
        {
            object source = self.Source;
            string type = DynamicDynamicAlert.__f_m_type(self) != null
                ? string.Concat("(", DynamicDynamicAlert.__f_m_type(self).name, ")")
                : "";
            return string.Format("{0} {1}", source, type);
        }

        [Restores("Core.Alerts.IAlertDef", "PrintBinds")]
        public static string IAlertDef_PrintBinds(string a_prefix, IAlertDef a_def)
        {
            if (a_def == null || a_def.Binds == null)
                return string.Concat(a_prefix, "null");
            using (StringBuilderPool.Get(out StringBuilder builder))
            {
                for (int i = 0; i < a_def.Binds.Length; i++)
                {
                    builder.Append(a_prefix);
                    builder.Append(a_def.Binds[i].ToString());
                    if (i < a_def.Binds.Length - 1)
                        builder.Append(Environment.NewLine);
                }
                return builder.ToString();
            }
        }

        // ---------------------------------------------------------------- Core.Todo

        [Restores("Core.Todo.Tasks.RuntimeTodoTask", "ToString")]
        public static string RuntimeTodoTask_ToString(RuntimeTodoTask self)
        {
            string source = RuntimeTodoTask.__f_m_source(self) != null
                ? RuntimeTodoTask.__f_m_source(self).Source.name
                : "No Source";
            return string.Concat(new string[]
            {
                "RuntimeTask on ",
                source,
                " -> ",
                self.GetType().GetFriendlyName(),
                " : '",
                self.Title.GetTranslation(ELocalPlayerId.None),
                "'"
            });
        }

        // ---------------------------------------------------------------- Core.Conditions

        [Restores("Core.Conditions.ConditionElement", "GUI_DrawGUI")]
        public static void ConditionElement_GUI_DrawGUI(ConditionElement self, INestedElementGroup a_parent, Rect a_rect, ref bool a_isDirty, bool a_isExpanded)
        {
            self.GUI_DrawGUIInternal(a_rect, ref a_isDirty);
        }

        [Restores("Core.Conditions.ConditionElement", "GUI_DrawGUIInternal")]
        public static void ConditionElement_GUI_DrawGUIInternal(ConditionElement self, Rect a_rect, ref bool a_isDirty)
        {
            self.GUI_DrawGUIContentInternal(a_rect, ref a_isDirty);
        }

        [Restores("Core.Conditions.ConditionElement", "GUI_DrawGUIContentInternal")]
        public static void ConditionElement_GUI_DrawGUIContentInternal(ConditionElement self, Rect a_rect, ref bool a_isDirty)
        {
            GUIHelper.Label(a_rect, self.GUI_Description);
        }

        [Restores("Core.Conditions.Logic.Condition_HasHeldItem", "get_GUI_Description")]
        public static string Condition_HasHeldItem_get_GUI_Description(Condition_HasHeldItem self)
        {
            return Condition_HasHeldItem.__f_m_checkConsumable(self) ? "Has Held Consumable Item" : "Has Held Item";
        }

        [Restores("Core.Conditions.Common.Condition_ConsumedItemPrice", "get_GUI_Description")]
        public static string Condition_ConsumedItemPrice_get_GUI_Description(Condition_ConsumedItemPrice self)
        {
            string text = "Consumed Item Price: ";
            for (int i = 0; i < self.ItemCategory.Length; i++)
                text = string.Concat(text, self.ItemCategory[i].DebugName, ",");
            return string.Concat(text, " ", self.Comparison.ToString());
        }

        [Restores("Core.Conditions.Common.Condition_OwnerOutputPrice", "get_GUI_Description")]
        public static string Condition_OwnerOutputPrice_get_GUI_Description(Condition_OwnerOutputPrice self)
        {
            string text = "Output Item Price: ";
            for (int i = 0; i < self.ItemCategory.Length; i++)
                text = string.Concat(text, self.ItemCategory[i].DebugName, ",");
            return string.Concat(text, " ", self.Comparison.ToString());
        }
    }
}
