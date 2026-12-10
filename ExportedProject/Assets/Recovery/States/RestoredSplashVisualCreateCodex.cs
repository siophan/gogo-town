using Core.Input.Wrapper;
using Core.Localization.Components;
using Core.UI;
using Core.UI.Menus.Splash;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States
{
    public static class RestoredSplashVisualCreateCodex
    {
        private const string Screen = "Core.UI.Menus.Splash.UISplashScreen";
        private const string Member = "Core.UI.Menus.Splash.SplashScreenData/SplashMember";
        private const string Text = "Core.UI.Menus.Splash.SplashScreenData/TextMember";
        private const string Interface = "Core.UI.Menus.Splash.SplashScreenData/ISplashMember";
        private const string ObjectBridge = "Core.UI.Menus.Splash.SplashScreenData.ISplashMember.get_IsObjectBased";

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * 0.5f;
        }

        [Restores(Screen, "Create")]
        public static UISplashScreen Create(SplashScreenData data)
        {
            var parent = UIManager.Instance.m_rootCanvas.transform;
            var root = new GameObject("Splash");
            root.transform.SetParent(parent, false);
            root.AddComponent<Canvas>();
            var rootRect = (RectTransform)root.transform;
            Stretch(rootRect);

            var background = new GameObject("BG");
            background.transform.SetParent(root.transform, false);
            var backgroundImage = background.AddComponent<Image>();
            Stretch((RectTransform)background.transform);
            backgroundImage.sprite = data.SplashscreenBackgroundSprite;
            backgroundImage.material = data.SplashscreenBackgroundMaterial;

            var logoParent = new GameObject("LogoParent", typeof(RectTransform));
            logoParent.transform.SetParent(rootRect, false);
            var logoRect = (RectTransform)logoParent.transform;
            logoRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 500f);
            logoRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 500f);

            var imageChild = new GameObject("ImageChild");
            imageChild.transform.SetParent(logoRect, false);
            var image = imageChild.AddComponent<Image>();
            var group = imageChild.AddComponent<CanvasGroup>();
            var ratio = imageChild.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var screen = root.AddComponent<UISplashScreen>();

            var transition = new GameObject("TransitionFader");
            transition.transform.SetParent(root.transform, false);
            var transitionImage = transition.AddComponent<Image>();
            Stretch((RectTransform)transition.transform);
            screen.m_transCol = new Color(0f, 0f, 0f, 1f);
            transitionImage.color = screen.m_transCol;
            transitionImage.material = data.TransitionMaterial;

            screen.Setup(data, image, transitionImage, group, ratio);
            screen.AddLoadSpinner(data.LoadSpinner);
            screen.AddSplashLabel(data.SplashLabelPrefab);
            return screen;
        }

        [Restores(Screen, "Setup")]
        public static void Setup(UISplashScreen self, SplashScreenData data, Image image,
            Image transitionImage, CanvasGroup canvasGroup, AspectRatioFitter ratioFitter)
        {
            self.m_data = data;
            self.m_image = image;
            self.m_transitionImage = transitionImage;
            self.m_canvasGroup = canvasGroup;
            self.m_ratioFitter = ratioFitter;
            self.m_canvasGroup.alpha = 0f;
            self.m_screenIndex = -1;
            self.m_sequenceTimer = 0f;
            self.m_sequenceStep = 0;
            self.NextSequenceStep();
        }

        [Restores(Screen, "AddLoadSpinner")]
        public static void AddSpinner(UISplashScreen self, UILoadSpinner prefab)
        {
            self.m_loadSpinner = Object.Instantiate(prefab, self.RectTransform);
            self.m_loadSpinner.gameObject.SetActive(false);
            (self.m_loadSpinner.transform as RectTransform).anchoredPosition = new Vector2(-50f, 50f);
        }

        [Restores(Screen, "AddSplashLabel")]
        public static void AddLabel(UISplashScreen self, LocalizedTextComponent prefab)
        {
            self.m_label = Object.Instantiate(prefab, self.m_canvasGroup.transform);
            self.m_label.gameObject.SetActive(false);
        }

        [Restores(Member, "Set")]
        public static void SetImage(ref SplashScreenData.SplashMember self, UISplashScreen screen)
        {
            screen.Image.enabled = true;
            screen.Image.sprite = self.SplashImage;
            screen.Image.SetNativeSize();
            screen.RatioFitter.aspectRatio = self.SplashImage.rect.width / self.SplashImage.rect.height;
        }

        [Restores(Text, "Set")]
        public static void SetText(ref SplashScreenData.TextMember self, UISplashScreen screen)
        {
            screen.Label.gameObject.SetActive(true);
            screen.Label.Set(self.m_text, (ELocalPlayerId)(-1));
        }

        [Restores(Interface, "get_IsObjectBased")]
        public static bool IsObjectBased(SplashScreenData.ISplashMember self)
        {
            return self.SplashObject;
        }

        // Compatibility-generated explicit methods, absent from the original 33,043 table.
        // Calling the original default's static helper avoids dispatching recursively to this bridge.
        [Restores(Member, ObjectBridge)]
        public static bool ImageObjectBridge(ref SplashScreenData.SplashMember self)
        {
            return IsObjectBased(self);
        }

        [Restores(Text, ObjectBridge)]
        public static bool TextObjectBridge(ref SplashScreenData.TextMember self)
        {
            return IsObjectBased(self);
        }

        [Restores(Screen, "Set")]
        public static void SetMember<T>(UISplashScreen self, T member) where T : SplashScreenData.ISplashMember
        {
            if (self.m_splashSubObject)
                Object.Destroy(self.m_splashSubObject);
            self.m_image.enabled = false;
            self.m_label.gameObject.SetActive(false);
            member.Set(self);
            if (member.IsObjectBased)
            {
                self.m_splashSubObject = Object.Instantiate(member.SplashObject, self.m_image.transform);
                self.m_image.enabled = false;
                self.m_label.gameObject.SetActive(false);
            }
        }
    }
}
