using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
namespace GGT.Recovery
{
    // Diagnostic only: never invents transitions or marks missing game logic as initialized.
    public sealed class RecoveryStartupStatus : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(2);
            int missing=0, behaviours=0;
            Component manager=null, machine=null;
            foreach(var c in GetComponentsInChildren<Component>(true))
            {
                if(c==null) { missing++; continue; }
                if(c is MonoBehaviour) behaviours++;
                if(c.GetType().FullName=="Core.Managers.Common.GameManager") manager=c;
                if(c.GetType().FullName=="Core.States.MonoStateMachine") machine=c;
            }
            object state = machine?.GetType().GetProperty("CurrentState")?.GetValue(machine);
            Debug.Log("[Recovery] GameManager instantiated: behaviours="+behaviours+", missingScripts="+missing+", currentState="+(state?.GetType().FullName ?? "null"));
            if(state==null) Debug.LogError("[Recovery] BOOT BLOCKED: GameManager has no active state. Loading the prefab is not a playable game.");
            if(manager!=null)
            {
                for(var type=manager.GetType();type!=null && type!=typeof(MonoBehaviour);type=type.BaseType)
                    foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly))
                        if(method.Name=="Awake" || method.Name=="Init" || method.Name=="InitInternal")
                        {
                            var il=method.GetMethodBody()?.GetILAsByteArray();
                            Debug.Log("[Recovery] Next dependency: "+type.FullName+"."+method.Name+" IL bytes="+(il?.Length??0));
                        }
            }
        }
    }
}
