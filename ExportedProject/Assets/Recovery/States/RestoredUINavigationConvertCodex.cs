using System;using System.Collections.Generic;using UnityEngine.UI;using Core.UI;
namespace GGT.Recovery.States {public static class RestoredUINavigationConvertCodex {
 [Restores("Core.UI.UINavigationHelper","VerticalNavigation")]
 public static void VerticalList<T>(List<T> objects,Converter<T,Selectable> getSelectableProc,int columns,bool clearExisting)=>UINavigationHelper.VerticalNavigation(objects.ConvertAll(getSelectableProc),columns,clearExisting);
 [Restores("Core.UI.UINavigationHelper","VerticalNavigation")]
 public static void VerticalArray<T>(T[] objects,Converter<T,Selectable> getSelectableProc,int columns,bool clearExisting)=>UINavigationHelper.VerticalNavigation(Array.ConvertAll(objects,getSelectableProc),columns,clearExisting);
 [Restores("Core.UI.UINavigationHelper","HorizontalNavigation")]
 public static void HorizontalList<T>(List<T> objects,Converter<T,Selectable> getSelectableProc)=>UINavigationHelper.HorizontalNavigation(objects.ConvertAll(getSelectableProc));
 [Restores("Core.UI.UINavigationHelper","HorizontalNavigation")]
 public static void HorizontalArray<T>(T[] objects,Converter<T,Selectable> getSelectableProc)=>UINavigationHelper.HorizontalNavigation(Array.ConvertAll(objects,getSelectableProc));
}}
