using Core.Cameras;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Player;
using Core.UI;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredPlayerIndicatorCodex
    {
        const string Indicator = "VisBindPlayerIndicator";
        const EOptionsKeys Option = EOptionsKeys.show_player_indicators;
        // Native registers both m_lateUpdates and m_perCameraBegins on bind.
        const UpdateManager.UpdateType Updates = (UpdateManager.UpdateType)(2 | 32);

        [Restores(Indicator, "OnSetBindsInternal")]
        public static void Bind(VisBindPlayerIndicator self, bool freshlyCreated)
        {
            UpdateManager.Instance.Add(self, Updates);
            GameOptions.AddEventListener(Option, self.EVENT_OnOptionChanged);
            self.m_showPlayerIndicators = GameOptions.Options.GetOption(Option, 1) == 1;
            if (!self.m_materialInst)
            {
                self.m_materialInst = new Material(self.m_rendererRef.sharedMaterial);
                self.m_rendererRef.material = self.m_materialInst;
            }
            self.m_materialInst.SetColor("_TintColor", self.GetPlayerColor(self.m_actorId) * 3f);
            self.m_rendererRef.forceRenderingOff = true;
        }

        [Restores(Indicator, "OnClearBindsInternal")]
        public static void Clear(VisBindPlayerIndicator self)
        {
            UpdateManager.Instance.Remove(self, Updates);
            GameOptions.RemoveEventListener(Option, self.EVENT_OnOptionChanged);
        }

        [Restores(Indicator, "OnDestroy")]
        public static void DestroyMaterial(VisBindPlayerIndicator self)
        {
            if (self.m_materialInst) Object.Destroy(self.m_materialInst);
        }

        [Restores(Indicator, "EVENT_OnOptionChanged")]
        public static void OptionChanged(VisBindPlayerIndicator self, EOptionsKeys option)
        {
            self.m_showPlayerIndicators = GameOptions.Options.GetOption(Option, 1) == 1;
        }

        [Restores(Indicator, "OnLateUpdate")]
        public static void FaceForward(VisBindPlayerIndicator self)
        {
            Vector3 forward = self.m_playerRootTransform.forward;
            forward.y = 0;
            self.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        [Restores(Indicator, "OnPerCameraBegin")]
        public static void SetCameraVisibility(VisBindPlayerIndicator self, PlayerCamera camera)
        {
            bool visible = self.m_actorId != camera.Source.ActorId &&
                           !SingletonManager<UIManager>.Instance.m_hideCoopIndicator &&
                           self.m_showPlayerIndicators;
            self.m_rendererRef.forceRenderingOff = !visible;
        }

        [Restores(Indicator, "SetVisible")]
        public static void SetVisible(VisBindPlayerIndicator self, bool visible)
        {
            self.m_rendererRef.forceRenderingOff = !visible;
        }

        [Restores(Indicator, "GetPlayerColor")]
        public static Color PlayerColor(VisBindPlayerIndicator self, int actorId)
        {
            int index = actorId - 1;
            var colours = SingletonManager<PlayerManager>.Instance.m_playerColourData.Colours;
            return index < colours.Length ? colours[index].BaseColour : ColourUtils.GetRandomColour(index, 0f, 1f);
        }
    }
}
