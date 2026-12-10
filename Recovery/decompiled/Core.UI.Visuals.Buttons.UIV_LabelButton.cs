using System;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Cpp2ILInjected;
using TMPro;
using UnityEngine;

namespace Core.UI.Visuals.Buttons;

public class UIV_LabelButton : UIV_ButtonWrapper
{
	protected TextMeshProUGUI m_label;

	private UIV_LabelButton a_prefabRef;

	public string CurrentText
	{
		get
		{
			//IL_0031: Expected I, but got Obj
			TextMeshProUGUI label = m_label;
			if ((object)m_label != null)
			{
				nint num = (nint)label;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: [v12 @ rdx_v1 (Il2CppClass<TMPro.TextMeshProUGUI>)+548] (should have been resolved before IL gen)");
			}
			return (string)(object)new NullReferenceException();
		}
	}

	public void SetLabel(string a_text)
	{
		//IL_0074: Expected I, but got Obj
		//IL_0084: Expected Obj, but got I
		//IL_0094: Expected Obj, but got I
		LocalizedTextComponent component = m_label.GetComponent<LocalizedTextComponent>();
		while (true)
		{
			if ((object)component != null && ((UnityEngine.Object)component).m_CachedPtr != (IntPtr)0)
			{
				component.enabled = false;
			}
			TextMeshProUGUI label = m_label;
			nint num = (nint)label;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v224 @ r8_v3 (Il2CppClass<TMPro.TextMeshProUGUI>)+558]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v224 @ r8_v3 (Il2CppClass<TMPro.TextMeshProUGUI>)+560]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v122 @ rax_v10 (should have been resolved before IL gen)");
		}
	}

	public unsafe void SetLabel(LocalizedString a_text)
	{
		//IL_00a8: Expected I4, but got I8
		//IL_00a8: Expected Ref, but got VT
		//IL_00b9: Expected I, but got Obj
		//IL_00c9: Expected Obj, but got I
		//IL_00d9: Expected Obj, but got I
		//IL_0117: Expected I4, but got I8
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Expected VT, but got Unknown
		//IL_0078: Expected VT, but got Ref
		//IL_0078: Expected Ref, but got VT
		LocalizedTextComponent component = m_label.GetComponent<LocalizedTextComponent>();
		while ((object)component == null || ((UnityEngine.Object)component).m_CachedPtr == (IntPtr)0)
		{
			TextMeshProUGUI label = m_label;
			string translation = ((LocalizedString*)a_text)->GetTranslation(ELocalPlayerId.None);
			nint num = (nint)label;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v281 @ r8_v3 (Il2CppClass<TMPro.TextMeshProUGUI>)+558]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v281 @ r8_v3 (Il2CppClass<TMPro.TextMeshProUGUI>)+560]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v116 @ r9_v1 (should have been resolved before IL gen)");
		}
		component.enabled = true;
		component.m_ownerIdentifier = ELocalPlayerId.None;
		LocalizedString localizedString = (LocalizedString)(component + 32);
		object obj3 = default;
		((LocalizedString*)localizedString)->Set((LocalizedString)(&obj3));
		component.RefreshText();
	}

	public void SetPrefab(UIV_LabelButton a_prefabIn)
	{
		a_prefabRef = a_prefabIn;
	}

	public UIV_LabelButton GetPrefab()
	{
		return a_prefabRef;
	}
}
