using System;
using Core.Localization.Components;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.UI;

namespace Core.UI.Menus.Splash;

public class UISplashScreen : UIMenuController
{
	private enum ESequenceStep
	{
		Init,
		ScreenTransIn,
		ScreenTransOut,
		Complete,
		SplashEnded_WaitForComplete,
		FadeIn,
		Hold,
		FadeOut,
		Pause,
		WaitForLocalization
	}

	private enum EPhase
	{
		Image,
		Text
	}

	private UILoadSpinner m_loadSpinner;

	private EPhase m_phase;

	private Image m_transitionImage;

	public Color m_transCol;

	private LocalizedTextComponent m_label;

	private Image m_image;

	private GameObject m_splashSubObject;

	private CanvasGroup m_canvasGroup;

	private AspectRatioFitter m_ratioFitter;

	private SplashScreenData m_data;

	private float m_sequenceTimer;

	private ESequenceStep m_sequenceStep;

	private int m_screenIndex;

	public Callback OnCompleteEvent;

	public Image Image => m_image;

	public LocalizedTextComponent Label => m_label;

	public AspectRatioFitter RatioFitter => m_ratioFitter;

	private int CurrentMemberLength
	{
		get
		{
			//IL_00ed: Expected I4, but got Obj
			SplashScreenData.SplashMember[] array;
			if (m_phase == EPhase.Image)
			{
				SplashScreenData data = m_data;
				if ((object)m_data == null)
				{
					goto IL_00df;
				}
				array = data.SplashMembers;
			}
			else
			{
				if (m_phase != EPhase.Text)
				{
					ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
					throw ex;
				}
				SplashScreenData data2 = m_data;
				if ((object)m_data == null)
				{
					goto IL_00df;
				}
				array = (SplashScreenData.SplashMember[])(object)data2.TextMembers;
			}
			if (array != null)
			{
				return array.Length;
			}
			goto IL_00df;
			IL_00df:
			NullReferenceException ex2 = new NullReferenceException();
			return (int)ex2;
		}
	}

	private SplashScreenData.ISplashMember CurrentMember
	{
		get
		{
			SplashScreenData.TextMember textMember = default;
			if (m_phase == EPhase.Image)
			{
				SplashScreenData data = m_data;
				if ((object)m_data != null && data.SplashMembers != null)
				{
					return (SplashScreenData.SplashMember)textMember;
				}
			}
			else
			{
				if (m_phase != EPhase.Text)
				{
					ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
					throw ex;
				}
				SplashScreenData data2 = m_data;
				if ((object)m_data != null && data2.TextMembers != null)
				{
					return textMember;
				}
			}
			return (SplashScreenData.ISplashMember)new NullReferenceException();
		}
	}

	public unsafe static UISplashScreen Create(SplashScreenData a_data)
	{
		//IL_0016: Expected Obj, but got I
		//IL_0747: Expected I, but got Obj
		//IL_01e0: Expected I, but got Obj
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Expected Obj, but got Unknown
		//IL_0272: Expected I, but got Obj
		//IL_07a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ac: Expected Ref, but got Unknown
		//IL_055e: Expected VT, but got I
		//IL_0570: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v2+60]");
		Transform parent = ((Component)0).transform;
		GameObject gameObject = new GameObject();
		GameObject.Internal_CreateGameObject(gameObject, "Splash");
		Transform transform = gameObject.transform;
		transform.SetParent(parent, worldPositionStays: false);
		Canvas canvas = gameObject.AddComponent<Canvas>();
		Transform transform2 = gameObject.transform;
		bool flag = (object)transform2 == null;
		RectTransform rectTransform = null;
		if (!flag)
		{
			bool flag2 = (object)transform2.GetType() != typeof(RectTransform);
			rectTransform = null;
			if (!flag2)
			{
				rectTransform = (RectTransform)transform2;
			}
		}
		Vector2 vector = default;
		rectTransform.anchorMin = vector;
		rectTransform.anchorMax = vector;
		rectTransform.pivot = vector;
		GameObject gameObject2 = new GameObject();
		GameObject.Internal_CreateGameObject(gameObject2, "BG");
		Transform transform3 = gameObject2.transform;
		Transform parent2 = gameObject.transform;
		transform3.SetParent(parent2, worldPositionStays: false);
		Image image = gameObject2.AddComponent<Image>();
		Transform transform4 = gameObject2.transform;
		bool flag3 = (object)transform4 == null;
		RectTransform rectTransform2 = null;
		if (!flag3)
		{
			bool flag4 = (object)transform4.GetType() != typeof(RectTransform);
			rectTransform2 = null;
			if (!flag4)
			{
				rectTransform2 = (RectTransform)transform4;
			}
		}
		rectTransform2.anchorMin = vector;
		rectTransform2.anchorMax = vector;
		nint num = (nint)typeof(Vector2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1084 @ rax_v44 (Il2CppClass<UnityEngine.Vector2>)+B8]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1085 @ rdx_v21 (Il2CppStaticFields<UnityEngine.Vector2>)+C]");
		float num3 = 0f * 0.5f;
		rectTransform2.pivot = vector;
		SplashScreenData splashScreenData = default;
		image.sprite = splashScreenData.SplashscreenBackgroundSprite;
		nint num4 = (nint)image;
		image.material = splashScreenData.SplashscreenBackgroundMaterial;
		Type[] array = new Type[1];
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Transform transform6 = default;
		Transform transform5 = transform6;
		if ((object)transform5 != null)
		{
			nint num5 = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj3 = default;
			if (obj3 == null)
			{
				ArrayTypeMismatchException ex = new ArrayTypeMismatchException();
				throw ex;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		GameObject gameObject3 = new GameObject("LogoParent", array);
		Transform transform7 = gameObject3.transform;
		transform7.SetParent(rectTransform, worldPositionStays: false);
		Transform transform8 = gameObject3.transform;
		bool flag5 = (object)transform8.GetType() != typeof(RectTransform);
		Transform transform9 = null;
		if (!flag5)
		{
			transform9 = transform8;
		}
		Vector2 sizeDelta = ((RectTransform)transform9).sizeDelta;
		Vector2 parentSize = ((RectTransform)transform9).GetParentSize();
		Vector2 anchorMax = ((RectTransform)transform9).anchorMax;
		Vector2 anchorMin = ((RectTransform)transform9).anchorMin;
		((RectTransform)transform9).sizeDelta = vector;
		Vector2 sizeDelta2 = ((RectTransform)transform9).sizeDelta;
		Vector2 parentSize2 = ((RectTransform)transform9).GetParentSize();
		Vector2 anchorMax2 = ((RectTransform)transform9).anchorMax;
		Vector2 anchorMin2 = ((RectTransform)transform9).anchorMin;
		((RectTransform)transform9).sizeDelta = vector;
		GameObject gameObject4 = new GameObject();
		GameObject.Internal_CreateGameObject(gameObject4, "ImageChild");
		Transform transform10 = gameObject4.transform;
		transform10.SetParent(transform9, worldPositionStays: false);
		Image a_image = gameObject4.AddComponent<Image>();
		CanvasGroup canvasGroup = gameObject4.AddComponent<CanvasGroup>();
		AspectRatioFitter aspectRatioFitter = gameObject4.AddComponent<AspectRatioFitter>();
		if (UnityEngine.UI.SetPropertyUtility.SetStruct(ref *(System.Int32Enum*)(aspectRatioFitter + 32), (System.Int32Enum)3))
		{
			aspectRatioFitter.UpdateRect();
		}
		UISplashScreen uISplashScreen = gameObject.AddComponent<UISplashScreen>();
		GameObject gameObject5 = new GameObject();
		GameObject.Internal_CreateGameObject(gameObject5, "TransitionFader");
		Transform transform11 = gameObject5.transform;
		Transform parent3 = gameObject.transform;
		transform11.SetParent(parent3, worldPositionStays: false);
		Image image2 = gameObject5.AddComponent<Image>();
		Transform transform12 = gameObject5.transform;
		bool flag6 = (object)transform12 == null;
		RectTransform rectTransform3 = null;
		if (!flag6)
		{
			bool flag7 = (object)transform12.GetType() != typeof(RectTransform);
			rectTransform3 = null;
			if (!flag7)
			{
				rectTransform3 = (RectTransform)transform12;
			}
		}
		rectTransform3.anchorMin = vector;
		rectTransform3.anchorMax = vector;
		rectTransform3.pivot = vector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184808D10]");
		uISplashScreen.m_transCol = (Color)0;
		Vector2 vector2 = default;
		image2.color = (Color)(&vector2);
		image2.material = splashScreenData.TransitionMaterial;
		CanvasGroup a_canvasGroup = default;
		AspectRatioFitter a_ratioFitter = default;
		uISplashScreen.Setup(splashScreenData, a_image, image2, a_canvasGroup, a_ratioFitter);
		RectTransform rectTransform4 = uISplashScreen.RectTransform;
		UILoadSpinner loadSpinner = UnityEngine.Object.Instantiate(splashScreenData.LoadSpinner, rectTransform4);
		uISplashScreen.m_loadSpinner = loadSpinner;
		GameObject gameObject6 = uISplashScreen.m_loadSpinner.gameObject;
		gameObject6.SetActive(value: false);
		Transform transform13 = uISplashScreen.m_loadSpinner.transform;
		if ((object)transform13.GetType() == typeof(RectTransform))
		{
		}
		bool flag8 = (object)transform13.GetType() != typeof(RectTransform);
		Transform transform14 = null;
		if (!flag8)
		{
			transform14 = transform13;
		}
		((RectTransform)transform14).anchoredPosition = vector;
		Transform parent4 = uISplashScreen.m_canvasGroup.transform;
		LocalizedTextComponent label = UnityEngine.Object.Instantiate(splashScreenData.SplashLabelPrefab, parent4);
		uISplashScreen.m_label = label;
		GameObject gameObject7 = uISplashScreen.m_label.gameObject;
		gameObject7.SetActive(value: false);
		return uISplashScreen;
	}

	private void AddLoadSpinner(UILoadSpinner a_dataLoadSpinner)
	{
		RectTransform rectTransform = RectTransform;
		UILoadSpinner loadSpinner = UnityEngine.Object.Instantiate(a_dataLoadSpinner, rectTransform);
		m_loadSpinner = loadSpinner;
		GameObject gameObject = m_loadSpinner.gameObject;
		gameObject.SetActive(value: false);
		Transform transform = m_loadSpinner.transform;
		if ((object)transform.GetType() == typeof(RectTransform))
		{
		}
		bool flag = (object)transform.GetType() != typeof(RectTransform);
		RectTransform rectTransform2 = null;
		if (!flag)
		{
			rectTransform2 = (RectTransform)transform;
		}
		Vector2 anchoredPosition = default;
		rectTransform2.anchoredPosition = anchoredPosition;
	}

	private void AddSplashLabel(LocalizedTextComponent a_prefab)
	{
		Transform parent = m_canvasGroup.transform;
		LocalizedTextComponent label = UnityEngine.Object.Instantiate(a_prefab, parent);
		m_label = label;
		GameObject gameObject = m_label.gameObject;
		gameObject.SetActive(value: false);
	}

	private void Setup(SplashScreenData a_data, Image a_image, Image a_transitionImage, CanvasGroup a_canvasGroup, AspectRatioFitter a_ratioFitter)
	{
		//IL_002e: Expected I4, but got I8
		m_data = a_data;
		m_image = a_image;
		m_transitionImage = a_transitionImage;
		CanvasGroup canvasGroup = default;
		m_canvasGroup = canvasGroup;
		AspectRatioFitter ratioFitter = default;
		m_ratioFitter = ratioFitter;
		m_canvasGroup.alpha = 0f;
		m_screenIndex = -1;
		m_sequenceTimer = 0f;
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 257 Invalid \"Jump target not found in method: 0x180699F50\"");
		throw new NullReferenceException();
	}

	private void NextSequenceStep()
	{
		m_sequenceTimer = 0f;
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 39 Invalid \"Jump target not found in method: 0x18069A153\"");
	}

	public void TrySkip()
	{
		if (m_sequenceStep == ESequenceStep.Hold)
		{
			SplashScreenData.ISplashMember currentMember = CurrentMember;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj = default;
			if (obj != null)
			{
				float targetTime = GetTargetTime();
				m_sequenceTimer = targetTime;
			}
		}
	}

	private void Set<T>(T a_splashMember) where T : SplashScreenData.ISplashMember
	{
		//IL_0099: Expected I, but got VT
		//IL_012a: Expected Obj, but got VT
		//IL_00d1: Expected Obj, but got I
		//IL_00da: Expected Obj, but got I4
		//IL_01f4: Expected Obj, but got I
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Expected Obj, but got Unknown
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_021d: Expected Obj, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Obj, but got Unknown
		GameObject splashSubObject = m_splashSubObject;
		if ((object)m_splashSubObject != null && ((UnityEngine.Object)splashSubObject).m_CachedPtr != (IntPtr)0)
		{
			UnityEngine.Object.Destroy(m_splashSubObject, 0f);
		}
		m_image.enabled = false;
		GameObject gameObject = m_label.gameObject;
		gameObject.SetActive(value: false);
		nint num = (nint)a_splashMember;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ r10_v2 (Il2CppClass<T>)+12E]");
		if ((nint)0 >= (nint)0)
		{
			goto IL_0111;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ r10_v2 (Il2CppClass<T>)+B0]");
		object obj = 0;
		object obj2 = 0;
		while (true)
		{
			object obj3 = obj2 + obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v391 @ r8_v20+v394 @ rax_v33*8]");
			if (0 == (nint)typeof(SplashScreenData.ISplashMember))
			{
				break;
			}
			obj2++;
			object obj4 = obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ r10_v2 (Il2CppClass<T>)+12E]");
			if ((nint)obj4 < 0)
			{
				continue;
			}
			goto IL_0111;
		}
		object obj5 = obj2 + obj2;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v391 @ r8_v20+8+v452 @ rcx_v31*8]");
		object obj6 = (nint)0 + (nint)7;
		object obj7 = obj6 << 4;
		object obj8 = obj7 + 312;
		object obj9 = obj8 + num;
		goto IL_0120;
		IL_0111:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
		goto IL_0120;
		IL_0120:
		((SplashScreenData.ISplashMember)a_splashMember).Set(this);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		object obj10 = default;
		if (obj10 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			Transform parent = m_image.transform;
			GameObject original = default;
			GameObject splashSubObject2 = UnityEngine.Object.Instantiate(original, parent);
			m_splashSubObject = splashSubObject2;
			m_image.enabled = false;
			GameObject gameObject2 = m_label.gameObject;
			gameObject2.SetActive(value: false);
		}
	}

	private void OnComplete()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rax_v2+98]");
		if ((nint)0 != 0)
		{
			m_sequenceStep = ESequenceStep.Complete;
			if (OnCompleteEvent != null)
			{
				OnCompleteEvent.Invoke();
			}
		}
		else
		{
			m_sequenceStep = ESequenceStep.SplashEnded_WaitForComplete;
			GameObject gameObject = m_loadSpinner.gameObject;
			gameObject.SetActive(value: true);
		}
	}

	private float GetTargetTime()
	{
		//IL_0065: Expected Obj, but got I4
		//IL_0012: Expected Obj, but got I8
		//IL_002c: Expected Obj, but got I8
		object obj = m_sequenceStep - 1;
		if ((nint)obj <= 7)
		{
			object obj2 = 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rdx_v3+69A5DC+v31 @ rax_v3*4]");
			object obj3 = 0 + 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v48 @ rcx_v8 (should have been resolved before IL gen)");
		}
		ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
		throw ex;
	}

	private unsafe void Update()
	{
		//IL_0582: Expected Obj, but got F4
		//IL_059e: Expected Obj, but got I
		//IL_000f: Expected Obj, but got I
		//IL_0024: Expected Obj, but got I
		//IL_0116: Invalid comparison between I4 and F4
		//IL_0161: Expected F4, but got I4
		//IL_0179: Invalid comparison between I4 and F4
		//IL_032f: Invalid comparison between I4 and F4
		//IL_020d: Invalid comparison between I4 and F4
		//IL_01ce: Expected F4, but got I4
		//IL_037a: Expected F4, but got I4
		//IL_0262: Expected F4, but got I4
		//IL_038e: Expected VT, but got Ref
		//IL_02d6: Invalid comparison between I4 and F4
		//IL_0321: Expected F4, but got I4
		UISplashScreen uISplashScreen = this;
		object obj = Time.unscaledDeltaTime;
		bool flag = m_sequenceStep != ESequenceStep.WaitForLocalization;
		IntPtr intPtr = default;
		SplashScreenData.ISplashMember a_splashMember = (SplashScreenData.ISplashMember)(nint)intPtr;
		if (!flag)
		{
			Set((SplashScreenData.ISplashMember)(nint)intPtr);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ rax_v22+90]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ rax_v22+90]");
			if ((nint)0 == 0)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rbx_v7+10]");
			if ((nint)0 == 0)
			{
				return;
			}
			m_sequenceStep = ESequenceStep.FadeIn;
			m_sequenceTimer = 0f;
			SplashScreenData.ISplashMember currentMember = CurrentMember;
			Set(currentMember);
			a_splashMember = currentMember;
			uISplashScreen = this;
		}
		float targetTime;
		float num;
		if (m_sequenceStep != ESequenceStep.SplashEnded_WaitForComplete)
		{
			if (m_sequenceStep == ESequenceStep.Complete)
			{
				return;
			}
			object obj3 = default;
			float sequenceTimer = (float)obj3 + m_sequenceTimer;
			m_sequenceTimer = sequenceTimer;
			targetTime = GetTargetTime();
			num = m_sequenceTimer / targetTime;
			if (!(0f > num))
			{
				if (num > 1f)
				{
					num = 1f;
				}
			}
			else
			{
				num = 0f;
			}
			CanvasGroup canvasGroup;
			float alpha;
			if (m_sequenceStep == ESequenceStep.FadeIn)
			{
				canvasGroup = m_canvasGroup;
				if (0f > num)
				{
					alpha = 0f;
				}
				else
				{
					alpha = ((num > 1f) ? 1f : num);
				}
			}
			else
			{
				if (m_sequenceStep != ESequenceStep.FadeOut)
				{
					goto IL_028c;
				}
				canvasGroup = m_canvasGroup;
				float num2;
				if (0f > num)
				{
					num2 = 0f;
				}
				else
				{
					num2 = ((num > 1f) ? 1f : num);
				}
				float num3 = num2 * -1f;
				alpha = num3 + 1f;
			}
			canvasGroup.alpha = alpha;
			goto IL_028c;
		}
		uISplashScreen.Set(a_splashMember);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v226 @ rax_v9+98]");
		if ((nint)0 != 0)
		{
			m_sequenceStep = ESequenceStep.Complete;
			if (OnCompleteEvent != null)
			{
				OnCompleteEvent.Invoke();
			}
		}
		return;
		IL_028c:
		if (m_sequenceStep != ESequenceStep.ScreenTransIn)
		{
			if (m_sequenceStep == ESequenceStep.ScreenTransOut)
			{
				if (!(0f > num))
				{
					if (num > 1f)
					{
						num = 1f;
					}
				}
				else
				{
					num = 0f;
				}
			}
		}
		else
		{
			if (!(0f > num))
			{
				if (num > 1f)
				{
					num = 1f;
				}
			}
			else
			{
				num = 0f;
			}
			float num4 = num * -1f;
			num = num4 + 1f;
		}
		object obj4 = default;
		m_transitionImage.color = (Color)(&obj4);
		if (m_sequenceTimer < targetTime)
		{
			return;
		}
		if (m_screenIndex >= 0)
		{
			int currentMemberLength = CurrentMemberLength;
			if (m_screenIndex < currentMemberLength)
			{
				SplashScreenData.ISplashMember currentMember2 = CurrentMember;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				object obj5 = default;
				if (obj5 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rax_v21+98]");
					if ((nint)0 == 0)
					{
						return;
					}
				}
			}
		}
		NextSequenceStep();
	}

	private unsafe void UpdateAlpha(float a_progress)
	{
		//IL_0035: Invalid comparison between I4 and F4
		//IL_01ef: Invalid comparison between I4 and F4
		//IL_00c7: Invalid comparison between I4 and F4
		//IL_0088: Expected F4, but got I4
		//IL_0242: Expected F4, but got I4
		//IL_011a: Expected F4, but got I4
		//IL_0256: Expected VT, but got Ref
		//IL_018e: Invalid comparison between I4 and F4
		//IL_01e1: Expected F4, but got I4
		CanvasGroup canvasGroup;
		float alpha;
		if (m_sequenceStep == ESequenceStep.FadeIn)
		{
			canvasGroup = m_canvasGroup;
			if (!(0f > a_progress))
			{
				bool flag = !(a_progress > 1f);
				alpha = a_progress;
				if (!flag)
				{
					alpha = 1f;
				}
			}
			else
			{
				alpha = 0f;
			}
		}
		else
		{
			if (m_sequenceStep != ESequenceStep.FadeOut)
			{
				goto IL_0144;
			}
			canvasGroup = m_canvasGroup;
			float num;
			if (!(0f > a_progress))
			{
				bool flag2 = !(a_progress > 1f);
				num = a_progress;
				if (!flag2)
				{
					num = 1f;
				}
			}
			else
			{
				num = 0f;
			}
			float num2 = num * -1f;
			alpha = num2 + 1f;
		}
		canvasGroup.alpha = alpha;
		goto IL_0144;
		IL_0144:
		if (m_sequenceStep != ESequenceStep.ScreenTransIn)
		{
			if (m_sequenceStep == ESequenceStep.ScreenTransOut)
			{
				if (!(0f > a_progress))
				{
					bool flag3 = !(a_progress > 1f);
					float num3 = a_progress;
					if (!flag3)
					{
						num3 = 1f;
					}
				}
				else
				{
					float num3 = 0f;
				}
			}
		}
		else
		{
			float num4;
			if (!(0f > a_progress))
			{
				bool flag4 = !(a_progress > 1f);
				num4 = a_progress;
				if (!flag4)
				{
					num4 = 1f;
				}
			}
			else
			{
				num4 = 0f;
			}
			float num5 = num4 * -1f;
			float num3 = num5 + 1f;
		}
		object obj = default;
		m_transitionImage.color = (Color)(&obj);
	}

	public UISplashScreen()
	{
		Callback onCompleteEvent = new Callback();
		OnCompleteEvent = onCompleteEvent;
		base..ctor();
	}
}
