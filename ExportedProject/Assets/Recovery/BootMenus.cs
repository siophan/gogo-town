using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace GGT.Recovery {
    // Original menu prefabs/layer membership with immediate Editor transitions.
    // Network, save/load selection and DOTween transitions remain outside this startup slice.
    public static class BootMenus {
        static readonly List<Component> opened=new List<Component>();
        static object frontState;
        static bool enteringTown;
        public static string Localized(object value) {
            if(value==null)return null;
            var uid=R.Get(value,"m_uid");var texts=(IDictionary)R.Get(R.Get(BootFlow.Manager("Core.Localization.LocalizationManager"),"m_library"),"m_text");
            return uid!=null&&texts.Contains(uid)?(string)R.Get(texts[uid],"Value"):null;
        }
        public static string LocalizedKey(string key) {
            // m_quickLookup is only a lazy cache filled by the native RuntimeLibrary.GetUIDForKey, so resolve through it.
            var library=(Core.Localization.Libraries.RuntimeLibrary)R.Get(BootFlow.Manager("Core.Localization.LocalizationManager"),"m_library");
            var uid=library.GetUIDForKey(key);
            if(!uid.IsValid()||!Core.Localization.Libraries.RuntimeLibrary.__f_m_text(library).TryGetValue(uid,out var entry))throw new KeyNotFoundException("Missing localization key: "+key);
            return entry.Value;
        }
        public static object Label(object component) {
            var label=R.Get(component,"m_label") as Component;
            if(label==null){label=((Component)component).GetComponents<Component>().FirstOrDefault(x=>x!=null&&x.GetType().FullName=="TMPro.TextMeshProUGUI");if(label!=null)R.Set(component,"m_label",label);}
            return label;
        }
        public static void SetLocalized(object component,object value,object owner) {R.Set(component,"m_text",value);R.Set(component,"m_ownerIdentifier",owner);RefreshLocalized(component);}
        public static void SetLocalizedUid(object component,object uid,object owner) {var value=Activator.CreateInstance(R.Type("Core.Localization.LocalizedString"));R.Set(value,"m_uid",uid);SetLocalized(component,value,owner);}
        public static void RefreshLocalized(object component) {
            var value=Localized(R.Get(component,"m_text"));if(value==null)return;
            var label=R.Get(component,"m_label");if(label==null)label=((Component)component).GetComponents<Component>().FirstOrDefault(x=>x!=null&&x.GetType().FullName=="TMPro.TextMeshProUGUI");
            if(label==null)throw new InvalidOperationException("LocalizedTextComponent has no TMP label");
            R.Set(component,"m_label",label);R.Set(component,"m_prevLanguage",R.Get(BootFlow.Manager("Core.Localization.LocalizationManager"),"m_activeLanguageCode"));label.GetType().GetProperty("text").SetValue(label,value);
        }
        public static void SetButtonLabel(object button,string text) {
            var label=R.Get(button,"m_label") as Component;
            if(label==null)throw new InvalidOperationException("Original label button has no label");
            var local=label.GetComponent(R.Type("Core.Localization.Components.LocalizedTextComponent")) as Behaviour;if(local!=null)local.enabled=false;
            label.GetType().GetProperty("text").SetValue(label,text);
        }
        static void EnumField(object target,string name,string member) {var field=R.Field(target.GetType(),name);if(field!=null)field.SetValue(target,Enum.Parse(field.FieldType,member));}
        static void Visible(Component component,bool visible) {
            EnumField(component,"m_active",visible?"True":"False");EnumField(component,"m_desiredActiveState",visible?"True":"False");
            var group=R.Get(component,"m_canvasGroup") as CanvasGroup;
            if(group==null)group=component.GetComponent<CanvasGroup>();
            if(group!=null){group.alpha=visible?1:0;group.interactable=visible;group.blocksRaycasts=visible;}
        }
        static object Layer(object stack,object definition)=>((IEnumerable)R.Get(stack,"m_layers")).Cast<object>().FirstOrDefault(x=>ReferenceEquals(R.Get(x,"Def"),definition));
        static Component Open(string typeName) {
            var type=R.Type(typeName);var existing=opened.FirstOrDefault(x=>x!=null&&x.GetType()==type);if(existing!=null)return existing;
            var ui=BootFlow.Manager("Core.UI.UIManager");var registry=R.Get(ui,"m_registry");var menus=(IDictionary)R.Get(registry,"m_menuCollection");
            var prefab=menus[type] as Component;if(prefab==null)throw new InvalidOperationException("Menu not registered: "+typeName);
            var stack=R.Get(ui,"m_primaryStack");var layer=Layer(stack,R.Get(prefab,"m_layer"));
            if(layer==null)throw new InvalidOperationException("Menu layer is missing: "+typeName);
            var parent=(RectTransform)R.Get(layer,"Transform");var instance=UnityEngine.Object.Instantiate(prefab.gameObject,parent,false);instance.SetActive(true);
            var menu=instance.GetComponent(type);BootServices.Collections(menu);R.Set(menu,"m_stack",stack);R.Set(menu,"m_layerContainer",parent);R.Set(menu,"m_openFrame",Time.frameCount);R.Set(menu,"<IsOpen>k__BackingField",true);
            if(R.Get(stack,"m_focusMenu") is Component previous)EnumField(previous,"m_focus","False");
            R.Set(stack,"m_focusMenu",menu);EnumField(menu,"m_focus","True");
            ((IList)R.Ensure(layer,"Menus")).Add(menu);if(Convert.ToInt32(R.Get(menu,"m_type"))==1)R.Set(layer,"LayerMenuInstance",menu);opened.Add(menu);
            var children=R.Ensure(menu,"m_children");var add=children.GetType().GetMethod("Add");
            foreach(var child in instance.GetComponentsInChildren(R.Type("Core.UI.UIBehaviour"),true)) {
                R.Set(child,"m_parent",child==menu?null:menu);R.Set(child,"m_rectTransform",child.transform as RectTransform);if(child!=menu)add.Invoke(children,new object[]{child});
                var start=R.Get(child,"m_startingState");if(start!=null&&start.ToString()!="None")Visible(child,start.ToString()=="True");
            }
            Visible(menu,true);
            foreach(var localized in instance.GetComponentsInChildren(R.Type("Core.Localization.Components.LocalizedTextComponent"),true))RefreshLocalized(localized);
            return menu;
        }
        static void Close(Component menu) {
            if(menu==null)return;var stack=R.Get(menu,"m_stack");var layer=Layer(stack,R.Get(menu,"m_layer"));
            if(layer!=null){((IList)R.Get(layer,"Menus")).Remove(menu);if(ReferenceEquals(R.Get(layer,"LayerMenuInstance"),menu))R.Set(layer,"LayerMenuInstance",null);}opened.Remove(menu);R.Set(menu,"<IsOpen>k__BackingField",false);EnumField(menu,"m_focus","False");Visible(menu,false);
            var previous=opened.LastOrDefault(x=>x!=null);R.Set(stack,"m_focusMenu",previous);if(previous!=null)EnumField(previous,"m_focus","True");UnityEngine.Object.Destroy(menu.gameObject);
        }
        static void Bind(Component wrapper,Action action) {
            var selectable=R.Get(wrapper,"m_button") as Component??wrapper;var click=selectable.GetComponent<RecoveryMenuAction>()??selectable.gameObject.AddComponent<RecoveryMenuAction>();click.Action=action;
            foreach(var graphic in selectable.GetComponentsInChildren<Graphic>(true))if(graphic.enabled)graphic.raycastTarget=true;
        }
        public static void FrontEnd(object state,object previous) {
            frontState=state;enteringTown=false;
            if(EventSystem.current==null){var es=new GameObject("Recovery UI Input fallback",typeof(EventSystem));var input=es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();input.AssignDefaultActions();}
            var ui=BootFlow.Manager("Core.UI.UIManager");((Canvas)R.Get(ui,"m_rootCanvas")).gameObject.SetActive(true);
            Open("Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase");var menu=Open("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd");
            var gameMenu=R.Get(menu,"m_gameMenu");BootServices.Collections(gameMenu);var container=(RectTransform)R.Get(gameMenu,"m_buttonContainer");
            var defs=((IEnumerable)R.Get(gameMenu,"m_largeButtonDefs")).Cast<object>();var definition=defs.Single(d=>R.Get(d,"Type").ToString()=="New");
            var overridePrefab=R.Get(definition,"m_overridePrefab") as Component;var prefab=overridePrefab!=null?overridePrefab:(Component)R.Get(gameMenu,"m_labelPrefab");
            if(prefab==null)throw new InvalidOperationException("New-town button prefab missing");
            var instance=UnityEngine.Object.Instantiate(prefab.gameObject,container,false);instance.SetActive(true);var button=instance.GetComponent(prefab.GetType());
            SetButtonLabel(button,Localized(R.Get(definition,"Title"))??throw new InvalidOperationException("New-town title is not localized"));Visible(button,true);Bind(button,()=>OpenTownCreate());
            ((IList)R.Ensure(gameMenu,"m_buttonVisuals")).Add(button);
            var panel=R.Get(gameMenu,"m_panel") as Component;if(panel!=null)Visible(panel,true);
            if(R.Get(gameMenu,"m_profileContainer") is GameObject profileContainer)profileContainer.SetActive(false);
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(container);
            Debug.Log("[Recovery] Front-end menus are registered in their original UI layer; New opens the original town-name dialog.");
            if(Application.isBatchMode)((MonoBehaviour)state).StartCoroutine(AutoEnter());
        }
        public static void OpenTownCreate() {
            if(enteringTown)return;
            var worlds=RecoveredProfiles.AvailableWorlds();if(worlds.Length!=1)throw new NotSupportedException("Multiple-world mode selection is not restored; refusing to silently choose a world.");
            RecoveredProfiles.SelectWorld(worlds[0]);var menu=Open("Core.UI.Menus.TownCreate.UIMenu_TownCreate");EnumField(menu,"m_mode","Create");R.Set(menu,"m_pending",false);
            var textInput=R.Get(menu,"m_textInput");var input=R.Get(textInput,"m_inputField") as Component;if(input==null)throw new InvalidOperationException("Town name input field missing");
            input.GetType().GetProperty("characterLimit")?.SetValue(input,32);input.GetType().GetProperty("text").SetValue(input,LocalizedKey("UI/DefaultTownName"));
            Bind((Component)R.Get(menu,"m_submitButton"),()=>SubmitCreate(menu));
            var cancel=menu.gameObject.GetComponent<RecoveryMenuCancel>()??menu.gameObject.AddComponent<RecoveryMenuCancel>();cancel.Action=()=>{
                if(input.GetType().GetProperty("isFocused")?.GetValue(input) is bool focused&&focused){var deactivate=input.GetType().GetMethod("DeactivateInputField",new[]{typeof(bool)});if(deactivate!=null)deactivate.Invoke(input,new object[]{false});else input.GetType().GetMethod("DeactivateInputField",Type.EmptyTypes)?.Invoke(input,null);return;}
                Close(menu);
            };
            EventSystem.current?.SetSelectedGameObject(input.gameObject);
        }
        static void SubmitCreate(Component menu) {
            if(enteringTown||R.Flag(menu,"m_pending"))return;
            var input=R.Get(R.Get(menu,"m_textInput"),"m_inputField");string name=(string)input.GetType().GetProperty("text").GetValue(input);
            if(string.IsNullOrEmpty(name))return;
            var world=RecoveredProfiles.SelectedWorld;
            if(R.Flag(world,"m_promptForTutorial"))throw new NotSupportedException("Tutorial-choice dialog must be restored for this world before starting.");
            R.Set(menu,"m_pending",true);try{RecoveredProfiles.CreatePending(name);R.Set(menu,"m_pending",false);StartTown();}catch{R.Set(menu,"m_pending",false);throw;}
        }
        static IEnumerator AutoEnter(){yield return new WaitForSecondsRealtime(1);OpenTownCreate();yield return null;SubmitCreate(opened.Single(x=>x.GetType()==R.Type("Core.UI.Menus.TownCreate.UIMenu_TownCreate")));}
        static void StartTown() {
            if(enteringTown)return;if(!RecoveredProfiles.PendingCreated)throw new InvalidOperationException("New town has no pending profile");enteringTown=true;
            foreach(var menu in opened.ToArray())Close(menu);
            var ui=BootFlow.Manager("Core.UI.UIManager");((Canvas)R.Get(ui,"m_rootCanvas")).gameObject.SetActive(false);
            BootCompletion.Transition(frontState,"GameState_Run_In");
        }
    }
    public sealed class RecoveryMenuAction:MonoBehaviour,IPointerClickHandler,ISubmitHandler {
        public Action Action;public void OnPointerClick(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)Action?.Invoke();}public void OnSubmit(BaseEventData e)=>Action?.Invoke();
    }
    public sealed class RecoveryMenuCancel:MonoBehaviour {
        public Action Action;void Update(){var key=UnityEngine.InputSystem.Keyboard.current;if(key!=null&&key.escapeKey.wasPressedThisFrame)Action?.Invoke();}
    }
}
