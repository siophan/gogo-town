using System;
using Core.Input;
using Core.Player;
using Core.Tools.Extensions;
using Jailbreak;
using UnityEngine.InputSystem;
using Listener = Jailbreak.JailbreakCode.Listener;
namespace GGT.Recovery.States
{
    public static class RestoredJailbreakCodeInputCodex
    {
        const string T="Jailbreak.JailbreakCode/Listener";
        [Restores(T,"get_ActiveCode")]
        public static string[] ActiveCode(Listener self)
        {
            var controller=self.Source.ControllerCode;
            return controller!=null&&controller.Length>0&&Listener.__f_m_controlType(self)==InputManager.EControlType.Controller
                ?self.Source.ControllerCode:self.Source.MKBCode;
        }
        [Restores(T,"get_ValidCount")]
        public static int ValidCount(Listener self)=>ListExtensions.TallyBool(Listener.__f_m_codeState(self));
        [Restores(T,"GetNextIndex")]
        public static int Next(Listener self)
        {
            for(int i=0;i<Listener.__f_m_codeState(self).Count;i++) if(!Listener.__f_m_codeState(self)[i])return i;
            return -1;
        }
        [Restores(T,"IsComplete")]
        public static bool Complete(Listener self)
        {
            for(int i=0;i<Listener.__f_m_codeState(self).Count;i++) if(!Listener.__f_m_codeState(self)[i])return false;
            return true;
        }
        [Restores(T,"ProcessCode")]
        public static bool ProcessCode(Listener self,InputControl button,out bool step,out bool all)
        {
            // This path also throws in the original binary; OnEvent uses ProcessSequential.
            throw new Exception("Not implemented");
        }
        [Restores(T,"ProcessSequential")]
        public static bool Sequential(Listener self,InputControl button,out bool step,out bool all)
        {
            step=false;all=false;int next=self.GetNextIndex();if(next==-1)return false;
            if(InputSystem.FindControl(self.ActiveCode[next])==button){Listener.__f_m_codeState(self)[next]=true;step=true;}
            all=self.IsComplete();return all;
        }
        [Restores(T,"ProcessSimultaneous")]
        public static bool Simultaneous(Listener self,InputControl button,out bool step,out bool all)
        {
            step=false;
            for(int i=0;i<Listener.__f_m_codeState(self).Count;i++)
            {
                bool previous=Listener.__f_m_codeState(self)[i];
                if(InputSystem.FindControl(self.ActiveCode[i])!=button)continue;
                float magnitude=button.magnitude;
                // Preserve the native inverted transition: zero marks true, >=1 clears true.
                if(previous ? magnitude>=1f : magnitude==0f){Listener.__f_m_codeState(self)[i]=!previous;step=true;}
            }
            all=step&&self.IsComplete();return all;
        }
        [Restores(T,"OnEvent")]
        public static bool OnEvent(Listener self,InputControl button,out bool step,out bool all)
        {
            if((int)Listener.__f_m_controlType(self)==0)
                Listener.__f_m_controlType(self)=PlayerManager.Instance.LocalPrimaryPlayerWrapper.ActiveControllerType;
            else if(Listener.__f_m_controlType(self)!=PlayerManager.Instance.LocalPrimaryPlayerWrapper.ActiveControllerType)
            {
                Listener.__f_m_controlType(self)=PlayerManager.Instance.LocalPrimaryPlayerWrapper.ActiveControllerType;
                Listener.__f_m_codeState(self).Clear();
            }
            if(Listener.__f_m_codeState(self).Count==0)
            {
                int length=self.ActiveCode.Length;
                for(int i=0;i<length;i++)Listener.__f_m_codeState(self).Add(false);
                Listener.__f_m_timeOut(self)=self.Source.Timeout;self.HasActiveCode=false;
            }
            bool result=self.ProcessSequential(button,out step,out all);
            if(step)self.HasActiveCode=true;
            return result;
        }
    }
}
