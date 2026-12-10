using Core.GameData;using Core.Networking;using Core.Story;using Core.UI;using Core.UI.Menus.Phone;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUIPhoneBootCodex {
 const string T="Core.UI.Menus.Phone.UIMenu_Phone";
 [Restores(T,"PlayBootSequence")]public static void Play(UIMenu_Phone self){self.m_bootTransform.gameObject.SetActive(true);self.m_rootTransform.gameObject.SetActive(false);self.m_bootAnimation.Play();self.m_bootSequenceSeen=true;self.m_bootSequencePlaying=true;}
 [Restores(T,"EndBootSequence")]public static void End(UIMenu_Phone self){self.m_bootTransform.gameObject.SetActive(false);self.m_rootTransform.gameObject.SetActive(true);self.m_bootSequenceSeen=true;self.m_bootSequencePlaying=false;self.m_navigation.Toggle(0,true);self.InitApps();self.RefreshAppIcons();if(self.m_appGridDirty){self.RegenerateNavigation();self.m_appGridDirty=false;}if(!self.ActiveApp)self.EnableAppButtons(true);}
 [Restores(T,"OnActivateComplete")]public static void Complete(UIMenu_Phone self){GGT.Recovery.UI.RestoredUIMenuController.OnActivateComplete(self);if(!self.m_bootSequenceSeen)self.PlayBootSequence();else self.EndBootSequence();}
 [Restores(T,"RefreshAppIcons")]public static void Refresh(UIMenu_Phone self){foreach(var icon in self.m_phoneApps)icon.Refresh();}
 [Restores(T,"RegenerateNavigation")]public static void Navigation(UIMenu_Phone self){UINavigationHelper.VerticalNavigation(self.m_phoneApps,icon=>icon.Button,3,true);}
 [Restores(T,"EnableAppButtons")]public static void Enable(UIMenu_Phone self,bool a_enable){self.m_appContainer.GetComponent<CanvasGroup>().interactable=a_enable;if(a_enable){self.m_phoneAppSelectionGroup.ResumeSelection();self.TryRegisterJailbreakAppListener();}else self.DeregisterJailbreakAppListener();}
 [Restores(T,"get_IsJailbreakFlagEnabled")]public static bool Flag(UIMenu_Phone self)=>StoryManager.Instance&&StoryManager.Instance.IsFlagActive(self.m_jailbreakFlag);
 [Restores(T,"TryRegisterJailbreakAppListener")]public static void Register(UIMenu_Phone self){if(NetworkState.IsHostMachine&&self.IsJailbreakFlagEnabled&&GameDataManager.Instance.IsJailbreakEnabled)GameDataManager.Instance.Jailbreak.RegisterJailbreakAppActivation();}
 [Restores(T,"DeregisterJailbreakAppListener")]public static void Deregister(UIMenu_Phone self){if(NetworkState.IsHostMachine&&self.IsJailbreakFlagEnabled&&GameDataManager.Instance.IsJailbreakEnabled)GameDataManager.Instance.Jailbreak.DeregisterJailbreakAppActivation();}
}}
