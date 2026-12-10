using System;
using Core.Actors.InputActions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core.Options;

public class OptionsCollection : ScriptableObject
{
	public enum EFeature
	{
		Twitch
	}

	[Serializable]
	public struct Rebinds
	{
		public string Section;

		public InputActionReference[] RebindableControls;

		public InputActionBindingReference[] SpecificBinds;

		public AxisBind[] AxisBinds;
	}

	[Serializable]
	public struct AxisBind
	{
		public InputActionBindingReference Positive;

		public InputActionBindingReference Negative;
	}

	public OptionParamGroup[] Options;

	public Rebinds[] RebindList;

	public static bool AreFeaturesActive(EFeature[] a_requiredFeatures)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected Obj, but got Unknown
		//IL_0053: Expected Obj, but got I4
		//IL_00d4: Expected I4, but got Obj
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected Obj, but got Unknown
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Expected Obj, but got Unknown
		if (a_requiredFeatures != null && a_requiredFeatures.Length != 0)
		{
			object obj = a_requiredFeatures + 32;
			object obj2 = 0;
			while ((nint)obj2 < a_requiredFeatures.Length)
			{
				if ((nint)obj2 < a_requiredFeatures.Length)
				{
					if (obj == null)
					{
						obj2++;
						obj += 4;
						continue;
					}
					return false;
				}
				IndexOutOfRangeException ex = new IndexOutOfRangeException();
				return (byte)(int)ex != 0;
			}
		}
		return true;
	}

	public static bool IsFeatureActive(EFeature a_feature)
	{
		return a_feature == EFeature.Twitch;
	}
}
