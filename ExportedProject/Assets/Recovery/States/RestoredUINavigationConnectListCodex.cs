using System;using System.Collections.Generic;using Core.UI;using UnityEngine.UI;
namespace GGT.Recovery.States {public static class RestoredUINavigationConnectListCodex {
 [Restores("Core.UI.UINavigationHelper","ConnectList")]
 public static void Connect<T>(List<T> from,T to,UINavigationHelper.EDirection direction,Func<T,Selectable> getSelectable,bool oneWay){if(from==null||ReferenceEquals(to,null)||from.Count==0)return;var target=getSelectable(to);foreach(var value in from)UINavigationHelper.Connect(getSelectable(value),target,direction,oneWay);}
}}
