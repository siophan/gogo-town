using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Core.Managers;
using Core.Serialization;
using Cpp2ILInjected;

namespace Core.Options.OptionTypes;

public class PlatformOptions_PlainText : PlatformOptions
{
	private Dictionary<EOptionsKeys, string> m_parsedData;

	private StringBuilder m_builder;

	protected override void WriteToDisk()
	{
		//IL_0023: Expected I4, but got Obj
		BuildOutput();
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		string data = m_builder.ToString();
		Action<bool> action = null;
		((PlatformOptions_PlainText)(object)action).OnSaveFailed((byte)(int)this != 0);
		Action action2 = OnSaveSuccess;
		Action onSuccess = default;
		instance.SaveOptionsAsync("options.txt", data, action, onSuccess);
	}

	private void OnSaveSuccess()
	{
	}

	private void OnSaveFailed(bool a_obj)
	{
	}

	protected override void ReadFromDisk()
	{
		//IL_004a: Expected I4, but got Obj
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action<bool> action = null;
		((PlatformOptions_PlainText)(object)action).OnLoadFailed((byte)(int)this != 0);
		Action<string> onSuccess = OnLoadSuccess;
		instance.LoadOptionsAsync("options.txt", action, onSuccess);
	}

	private void OnLoadFailed(bool a_obj)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28809]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		string text = "Error loading preferences : " + "";
		OnReadComplete();
	}

	private unsafe void OnLoadSuccess(string data)
	{
		//IL_08b8: Expected VT, but got Ref
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected Obj, but got Unknown
		//IL_02de: Expected VT, but got Ref
		//IL_02f5: Expected I, but got Obj
		//IL_035e: Expected Obj, but got I
		//IL_0800: Expected I, but got Obj
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0371: Expected Obj, but got Unknown
		//IL_041c: Expected Obj, but got I
		//IL_0110: Expected I4, but got Obj
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0290: Expected Obj, but got Unknown
		//IL_0299: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Expected Obj, but got Unknown
		//IL_0492: Expected Obj, but got I
		//IL_0840: Expected I, but got Obj
		//IL_04a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Expected Obj, but got Unknown
		//IL_05c1: Expected Obj, but got I
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Expected Obj, but got Unknown
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Expected Obj, but got Unknown
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0264: Expected Obj, but got Unknown
		//IL_026d: Expected I4, but got Obj
		//IL_0518: Expected VT, but got Ref
		//IL_0637: Expected Obj, but got I
		//IL_0880: Expected I, but got Obj
		//IL_0645: Unknown result type (might be due to invalid IL or missing references)
		//IL_064a: Expected Obj, but got Unknown
		//IL_0ad8: Expected VT, but got Ref
		//IL_0a62: Expected VT, but got Ref
		m_parsedData.Clear();
		System.ParamsArray paramsArray = default;
		string[] array = data.SplitInternal((ReadOnlySpan<char>)(&paramsArray), 2147483647, StringSplitOptions.None);
		object obj = array + 32;
		System.Int32Enum result = (System.Int32Enum)0;
		int num = 2147483647;
		Action action = null;
		Action action2 = null;
		Action action3 = null;
		Action action4 = null;
		int count = default;
		bool ignoreCase = default;
		object arg = default;
		object obj2 = default;
		object obj3 = default;
		object obj5 = default;
		object obj10 = default;
		object obj16 = default;
		object arg2 = default;
		while (true)
		{
			if ((nint)action4 < array.Length)
			{
				string text = (string)obj;
				if ("=" == null)
				{
					break;
				}
				if (text._stringLength >= 0)
				{
					if (text._stringLength >= 0 && text._stringLength >= text._stringLength)
					{
						int num2 = CompareInfo.Invariant.IndexOfOrdinal(text, "=", 0, count, ignoreCase);
						bool flag = num2 == -1;
						num = (int)"=";
						if (!flag)
						{
							string text2 = ((string)obj).Substring(0, num2);
							string text3 = (string)obj;
							int num3 = num2 + 1;
							int length = text3._stringLength - num3;
							string text4 = text3.Substring(num3, length);
							nint num4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v363 @ rbx_v42 (Il2CppMethodInfo)+38]");
							if ((nint)0 == 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
							}
							bool flag2 = Enum.TryParse<EOptionsKeys>(text2, ignoreCase: false, out *(EOptionsKeys*)(&result));
							bool flag3 = !flag2;
							num = (int)(&result);
							if (!flag3)
							{
								bool flag4 = ((Dictionary<System.Int32Enum, object>)(object)m_parsedData).TryInsert(result, (object)text4, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
								string text5 = "Prefs: " + text2 + "=" + text4;
								action3 = (Action)(action2 + 1);
								action = (Action)(action + 1);
								obj += 8;
								num = (int)"=";
								action2 = action3;
								action4 = action;
								continue;
							}
						}
						action = (Action)(action + 1);
						obj += 8;
						action3 = action2;
						action4 = action;
						continue;
					}
					ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
					ex..ctor("count", "Count must be positive and count must refer to a location within the string/array/collection.");
					throw ex;
				}
				ArgumentOutOfRangeException ex2 = new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
				ex2..ctor("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
				throw ex2;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			System.ParamsArray paramsArray2 = new System.ParamsArray(arg);
			string text6 = string.FormatHelper((IFormatProvider)null, "Found {0} items in prefs file", (System.ParamsArray)(&paramsArray));
			nint num5 = (nint)typeof(GameOptions);
			while (true)
			{
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-E8_v26+1C]");
					if (obj3 == null)
					{
						object obj4 = obj5;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-E8_v26+18]");
						if ((nint)obj4 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-E8_v26+10]");
							object obj6 = 0;
							object obj7 = obj5 + 1;
							Dictionary<EOptionsKeys, string> parsedData = m_parsedData;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v748 @ rdx_v76+20+v720 @ stack_-E0_v24*4]");
							bool flag5 = ((Dictionary<System.Int32Enum, object>)(object)parsedData).TryGetValue((System.Int32Enum)0, out object value);
							bool flag6 = !flag5;
							obj5 = obj7;
							if (!flag6)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v748 @ rdx_v76+20+v1640 @ rcx_v113*4]");
								LoadOption(EOptionsKeys.NONE, (string)value);
								obj5 = obj7;
							}
							continue;
						}
						break;
					}
					break;
				}
				throw new NullReferenceException();
			}
			bool flag7 = obj2 == null;
			num5 = 0;
			if (!flag7)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-E8_v26+1C]");
				if (obj3 == null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-E8_v26+18]");
					object obj8 = (nint)0 + (nint)1;
					object obj9 = obj8;
					nint num6;
					while (true)
					{
						if (obj10 != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-E8_v28+1C]");
							if (obj3 != null)
							{
								break;
							}
							object obj11 = obj9;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-E8_v28+18]");
							if ((nint)obj11 >= 0)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-E8_v28+10]");
							object obj12 = 0;
							object obj13 = obj9 + 1;
							Dictionary<EOptionsKeys, string> parsedData2 = m_parsedData;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1377 @ rdx_v67+20+v1349 @ stack_-E0_v26*4]");
							bool flag8 = ((Dictionary<System.Int32Enum, object>)(object)parsedData2).TryGetValue((System.Int32Enum)0, out object value2);
							bool flag9 = !flag8;
							obj9 = obj13;
							if (flag9)
							{
								continue;
							}
							CultureInfo invariantCulture = CultureInfo.InvariantCulture;
							NumberFormatInfo.ValidateParseStyleInteger(NumberStyles.Integer);
							if (value2 != null)
							{
								NumberFormatInfo instance = NumberFormatInfo.GetInstance(invariantCulture);
								bool flag10 = System.Number.TryParseInt32((ReadOnlySpan<char>)(&paramsArray2), NumberStyles.Integer, instance, out int result2);
								bool flag11 = !flag10;
								obj9 = obj13;
								num6 = (nint)(&paramsArray2);
								if (!flag11)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1377 @ rdx_v67+20+v2419 @ rcx_v96*4]");
									LoadOption(EOptionsKeys.NONE, result2);
									obj9 = obj13;
								}
							}
							else
							{
								obj9 = obj13;
								num6 = 7;
							}
							continue;
						}
						throw new NullReferenceException();
					}
					bool flag12 = obj10 == null;
					num6 = 0;
					if (!flag12)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-E8_v28+1C]");
						if (obj3 == null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-E8_v28+18]");
							object obj14 = (nint)0 + (nint)1;
							object obj15 = obj14;
							nint num7;
							while (true)
							{
								if (obj16 != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1845 @ stack_-E8_v30+1C]");
									if (obj3 != null)
									{
										break;
									}
									object obj17 = obj15;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1845 @ stack_-E8_v30+18]");
									if ((nint)obj17 >= 0)
									{
										break;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1845 @ stack_-E8_v30+10]");
									object obj18 = 0;
									object obj19 = obj15 + 1;
									Dictionary<EOptionsKeys, string> parsedData3 = m_parsedData;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1883 @ rdx_v58+20+v1839 @ stack_-E0_v28*4]");
									bool flag13 = ((Dictionary<System.Int32Enum, object>)(object)parsedData3).TryGetValue((System.Int32Enum)0, out object value3);
									bool flag14 = !flag13;
									obj15 = obj19;
									if (flag14)
									{
										continue;
									}
									CultureInfo invariantCulture2 = CultureInfo.InvariantCulture;
									NumberFormatInfo.ValidateParseStyleFloatingPoint(NumberStyles.Float);
									if (value3 == null)
									{
										obj15 = obj19;
										num7 = 167;
										continue;
									}
									NumberFormatInfo instance2 = NumberFormatInfo.GetInstance(invariantCulture2);
									bool flag15 = float.TryParse((ReadOnlySpan<char>)(&paramsArray2), NumberStyles.Float, instance2, out float result3);
									bool flag16 = !flag15;
									obj15 = obj19;
									num7 = (nint)(&paramsArray2);
									if (!flag16)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1883 @ rdx_v58+20+v2775 @ rcx_v82*4]");
										LoadOption(EOptionsKeys.NONE, result3);
										obj15 = obj19;
									}
									continue;
								}
								throw new NullReferenceException();
							}
							bool flag17 = obj16 == null;
							num7 = 0;
							if (!flag17)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1845 @ stack_-E8_v30+1C]");
								if (obj3 == null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
									paramsArray2 = new System.ParamsArray(arg2);
									string text7 = string.FormatHelper((IFormatProvider)null, "Resolved {0} items.", (System.ParamsArray)(&paramsArray));
									InformParamsOfLoad();
									Action onLoadComplete = base.m_onLoadComplete;
									if (base.m_onLoadComplete != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v2836.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
									}
									base.m_onLoadComplete = null;
									return;
								}
								System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
								num7 = unchecked((nint)null);
							}
							throw new NullReferenceException();
						}
						System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
						num6 = unchecked((nint)null);
					}
					throw new NullReferenceException();
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				num5 = unchecked((nint)null);
			}
			throw new NullReferenceException();
		}
		ArgumentNullException ex3 = new ArgumentNullException("value");
		ex3..ctor("value");
		throw ex3;
	}

	private void OnFailed(string msg)
	{
		string text = "Error loading preferences : " + msg;
		OnReadComplete();
	}

	private void BuildOutput()
	{
		//IL_0023: Expected Obj, but got I4
		//IL_0291: Expected VT, but got Obj
		m_builder.Length = 0;
		object obj = 0;
		Dictionary<EOptionsKeys, string>.Enumerator enumerator = default;
		while (enumerator.MoveNext())
		{
		}
		Dictionary<EOptionsKeys, int>.Enumerator enumerator2 = default;
		while (enumerator2.MoveNext())
		{
		}
		Dictionary<EOptionsKeys, float>.Enumerator enumerator3 = (Dictionary<EOptionsKeys, float>.Enumerator)m_floatValues;
		Dictionary<EOptionsKeys, float>.Enumerator enumerator4 = default;
		while (enumerator4.MoveNext())
		{
		}
	}

	public PlatformOptions_PlainText()
	{
		Dictionary<EOptionsKeys, string> parsedData = new Dictionary<EOptionsKeys, string>();
		m_parsedData = parsedData;
		m_builder = new StringBuilder();
		base..ctor();
	}
}
