using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Calendar;
using Core.Common;
using Core.Serialization;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Managers.Common;

public class TimeManager : SingletonManager<TimeManager>
{
	public class LocalTimeTicker : IChildSerializer
	{
		private CalendarTime m_calendarTime = (CalendarTime)0;

		public unsafe CalendarTime CalendarTime
		{
			get
			{
				//IL_000f: Expected F8, but got VT
				//IL_000a: Expected native int or pointer, but got VT
				//IL_0024: Expected F4, but got I
				//IL_001f: Expected native int or pointer, but got VT
				//IL_0034: Expected native int or pointer, but got VT
				//IL_0049: Expected native int or pointer, but got VT
				//IL_0063: Expected Obj, but got I
				//IL_005e: Expected native int or pointer, but got VT
				CalendarTime calendarTime = default;
				((CalendarTime*)(nint)calendarTime)->TotalTimeInSeconds = (double)m_calendarTime;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Managers.Common.TimeManager+LocalTimeTicker)+20]");
				((CalendarTime*)(nint)calendarTime)->TimeOfDayInSeconds = 0f;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Managers.Common.TimeManager+LocalTimeTicker)+30]");
				((CalendarTime*)(nint)calendarTime)->MonthCount = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Managers.Common.TimeManager+LocalTimeTicker)+40]");
				((CalendarTime*)(nint)calendarTime)->Second = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Managers.Common.TimeManager+LocalTimeTicker)+50]");
				System.Runtime.CompilerServices.Unsafe.Write(&((CalendarTime*)(nint)calendarTime)->CalendarSeason, (SeasonData)0);
				return calendarTime;
			}
		}

		public float GameTimeDelta
		{
			get
			{
				//IL_0023: Expected F4, but got I4
				//IL_0041: Expected F4, but got I
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Managers.Common.TimeManager+LocalTimeTicker)+1C]");
				bool flag = (nint)0 >= (nint)0;
				float result = 0f;
				if (!flag)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Managers.Common.TimeManager+LocalTimeTicker)+1C]");
					result = 0f;
				}
				return result;
			}
		}

		public double GameTimeD
		{
			get
			{
				//IL_0016: Expected F8, but got VT
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BB30");
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"divsd xmm0,xmm1\"");
				return (double)m_calendarTime;
			}
		}

		public void Serialize(Serializer a_serializer)
		{
			SerializationExtensions.SerializeClass(a_serializer, this);
		}

		public void SerializeChild(Serializer a_serializer)
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Expected Obj, but got Unknown
			object obj = this + 16;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18003D8B0");
		}

		public void SetDefaultValues()
		{
		}

		public LocalTimeTicker()
		{
			//IL_000b: Expected VT, but got I4
			_ = 0;
			_ = 0;
			_ = 0;
			_ = 0;
		}

		public unsafe void UpdateTime()
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Expected VT, but got Unknown
			//IL_0025: Expected Obj, but got I
			//IL_0044: Expected F8, but got I
			//IL_003f: Expected native int or pointer, but got VT
			//IL_0059: Expected Obj, but got I4
			//IL_00a0: Expected native int or pointer, but got VT
			//IL_0070: Expected native int or pointer, but got VT
			//IL_007e: Expected F4, but got I4
			//IL_00fe: Expected Obj, but got I4
			//IL_0110: Expected Ref, but got VT
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BB30");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BB30");
			object obj = default;
			bool flag = obj == null;
			CalendarTime calendarTime = (CalendarTime)(this + 16);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ rax_v6+60]");
			CalendarData calendarData = (CalendarData)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"ucomisd xmm1,xmm0\"");
			CalendarTime calendarTime2 = calendarTime;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v2+80]");
			((CalendarTime*)(nint)calendarTime2)->TotalTimeInSeconds = 0.0;
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180B2E8CAh\"");
			object obj2 = !flag;
			if (obj2 == null)
			{
				((CalendarTime*)(nint)calendarTime)->LastDeltaSeconds = 0f;
				float num = 0f;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"subsd xmm6,xmm1\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"cvtsd2ss xmm0,xmm6\"");
				((CalendarTime*)(nint)calendarTime)->LastDeltaSeconds = 0f;
				float num = calendarTime.LastDeltaSeconds / (float)calendarData.SecondsPerMinute;
			}
			object obj3 = 12;
			((CalendarTime*)calendarTime)->Refresh(calendarData);
		}

		private unsafe void UpdateTime(double a_calendarTimeInSeconds)
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Expected VT, but got Unknown
			//IL_0020: Expected Obj, but got I
			//IL_0032: Expected native int or pointer, but got VT
			//IL_004c: Expected Obj, but got I4
			//IL_0093: Expected native int or pointer, but got VT
			//IL_0063: Expected native int or pointer, but got VT
			//IL_0071: Expected F4, but got I4
			//IL_00e2: Expected Obj, but got I4
			//IL_00f4: Expected Ref, but got VT
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BB30");
			object obj = default;
			bool flag = obj == null;
			CalendarTime calendarTime = (CalendarTime)(this + 16);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rax_v2+60]");
			CalendarData calendarData = (CalendarData)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"ucomisd xmm1,xmm0\"");
			((CalendarTime*)(nint)calendarTime)->TotalTimeInSeconds = a_calendarTimeInSeconds;
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180B2E984h\"");
			object obj2 = !flag;
			if (obj2 == null)
			{
				((CalendarTime*)(nint)calendarTime)->LastDeltaSeconds = 0f;
				float num = 0f;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"subsd xmm6,xmm1\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"cvtsd2ss xmm0,xmm6\"");
				((CalendarTime*)(nint)calendarTime)->LastDeltaSeconds = 0f;
				float num = calendarTime.LastDeltaSeconds / (float)calendarData.SecondsPerMinute;
			}
			object obj3 = 12;
			((CalendarTime*)calendarTime)->Refresh(calendarData);
		}
	}

	private StateHandler<bool> m_timePauseOverrides;

	private StateHandler<float> m_timeScaleOverrides;

	private float <AppTime_UnscaledSinceStart>k__BackingField;

	private float <AppTime_Last>k__BackingField;

	private float <AppTime_LastUnscaledDelta>k__BackingField;

	private float <AppTime_CurrentScale>k__BackingField = 1f;

	private float <AppTime_LastDelta>k__BackingField;

	private float <AppTime_SinceStart>k__BackingField;

	private float <AppTime_LastSmoothDelta>k__BackingField;

	private int <AppTime_CurrentTick>k__BackingField;

	private bool m_prevPausedState;

	private bool m_appTime_Paused;

	public StateHandler<bool> TimePauseOverrides => m_timePauseOverrides;

	public StateHandler<float> TimeScaleOverrides => m_timeScaleOverrides;

	public float AppTime_UnscaledSinceStart
	{
		get
		{
			return <AppTime_UnscaledSinceStart>k__BackingField;
		}
		private set
		{
			<AppTime_UnscaledSinceStart>k__BackingField = value;
		}
	}

	public float AppTime_Last
	{
		get
		{
			return <AppTime_Last>k__BackingField;
		}
		private set
		{
			<AppTime_Last>k__BackingField = value;
		}
	}

	public float AppTime_LastUnscaledDelta
	{
		get
		{
			return <AppTime_LastUnscaledDelta>k__BackingField;
		}
		private set
		{
			<AppTime_LastUnscaledDelta>k__BackingField = value;
		}
	}

	public float AppTime_CurrentScale
	{
		get
		{
			return <AppTime_CurrentScale>k__BackingField;
		}
		private set
		{
			<AppTime_CurrentScale>k__BackingField = value;
		}
	}

	public float AppTime_LastDelta
	{
		get
		{
			return <AppTime_LastDelta>k__BackingField;
		}
		private set
		{
			<AppTime_LastDelta>k__BackingField = value;
		}
	}

	public float AppTime_SinceStart
	{
		get
		{
			return <AppTime_SinceStart>k__BackingField;
		}
		private set
		{
			<AppTime_SinceStart>k__BackingField = value;
		}
	}

	public float AppTime_LastSmoothDelta
	{
		get
		{
			return <AppTime_LastSmoothDelta>k__BackingField;
		}
		private set
		{
			<AppTime_LastSmoothDelta>k__BackingField = value;
		}
	}

	public int AppTime_CurrentTick
	{
		get
		{
			return <AppTime_CurrentTick>k__BackingField;
		}
		private set
		{
			<AppTime_CurrentTick>k__BackingField = value;
		}
	}

	public bool AppTime_Paused
	{
		get
		{
			//IL_0052: Expected I4, but got Obj
			if (!m_appTime_Paused)
			{
				return false;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			if ((object)gameManager != null)
			{
				return gameManager.CanPauseTime;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public override void OnGameExitInternal()
	{
	}

	protected override void InitInternal()
	{
		//IL_0071: Expected Obj, but got I
		//IL_0071: Expected I4, but got Obj
		//IL_0090: Expected Obj, but got I
		//IL_00e8: Expected Obj, but got I
		//IL_0107: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		TimeManager instance = default;
		SingletonManager<TimeManager>.Instance = instance;
		Func<List<bool>, bool> a_getValue = GetTimePauseValue;
		StateHandler<bool> timePauseOverrides = new StateHandler<bool>(a_defaultValue: false, a_getValue);
		m_timePauseOverrides = timePauseOverrides;
		StateHandler<bool> timePauseOverrides2 = m_timePauseOverrides;
		Action<bool> a_listener = (Action<bool>)(object)new StateHandler<bool>((byte)(int)this != 0, (Func<List<bool>, bool>)0);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rax_v16 (Core.Common.StateHandler`1<System.Boolean>)+28]");
		((CallbackBase<Action<bool>>)0).AddListener(a_listener);
		Func<List<float>, float> a_getValue2 = new Func<object, float>(GetTimeScaleValue);
		StateHandler<float> timeScaleOverrides = new StateHandler<float>(1f, a_getValue2);
		m_timeScaleOverrides = timeScaleOverrides;
		StateHandler<float> timeScaleOverrides2 = m_timeScaleOverrides;
		Action<float> a_listener2 = (Action<float>)(object)new StateHandler<float>(1f, (Func<List<float>, float>)0);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rax_v25 (Core.Common.StateHandler`1<System.Single>)+28]");
		((CallbackBase<Action<float>>)0).AddListener(a_listener2);
	}

	protected override void DisposeInternal()
	{
		//IL_003e: Expected Obj, but got I
		//IL_004d: Expected I4, but got Obj
		//IL_00ce: Expected Obj, but got I
		//IL_008c: Expected Obj, but got I
		//IL_011f: Expected Obj, but got I
		SingletonManager<TimeManager>.Instance = null;
		if (m_timePauseOverrides != null)
		{
			StateHandler<bool> timePauseOverrides = m_timePauseOverrides;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ rax_v12 (Core.Common.StateHandler`1<System.Boolean>)+28]");
			object obj = 0;
			Action<bool> action = null;
			((TimeManager)(object)action).OnTimePauseChanged((byte)(int)this != 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rdi_v6+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rdi_v6+10]");
				bool flag = ((List<object>)0).Remove(action);
			}
		}
		if (m_timeScaleOverrides != null)
		{
			StateHandler<float> timeScaleOverrides = m_timeScaleOverrides;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rax_v8 (Core.Common.StateHandler`1<System.Single>)+28]");
			object obj2 = 0;
			Action<float> action2 = null;
			float a_obj = default;
			((TimeManager)(object)action2).OnTimeScaleChanged(a_obj);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdi_v5+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdi_v5+10]");
				bool flag2 = ((List<object>)0).Remove(action2);
			}
		}
	}

	public override void DoUpdate(float a_deltaTime)
	{
		//IL_0154: Expected Obj, but got F4
		//IL_021d: Expected Obj, but got F4
		//IL_003d: Expected Obj, but got I4
		//IL_0184: Expected Obj, but got F4
		//IL_007f: Expected Obj, but got I4
		//IL_022b: Expected Obj, but got F4
		//IL_01c8: Expected Obj, but got F4
		//IL_0265: Expected Obj, but got F4
		//IL_00be: Expected Obj, but got I4
		//IL_00f3: Expected Obj, but got I4
		object obj = Time.deltaTime;
		object obj2 = Time.fixedTime;
		GameManager gameManager;
		bool flag;
		if (!m_appTime_Paused)
		{
			gameManager = (GameManager)(object)this;
			flag = false;
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager2 = default;
			flag = gameManager2.CanPauseTime;
			object obj3 = 0;
			gameManager = gameManager2;
		}
		bool flag2 = m_prevPausedState == flag;
		TimeManager timeManager = (TimeManager)(object)gameManager;
		if (!flag2)
		{
			RefreshTimeScale();
			object obj3 = 0;
			timeManager = this;
		}
		object obj4 = Time.unscaledDeltaTime;
		float num = default;
		<AppTime_LastUnscaledDelta>k__BackingField = num;
		object obj5 = Time.realtimeSinceStartup;
		<AppTime_UnscaledSinceStart>k__BackingField = num;
		bool flag3 = !m_appTime_Paused;
		GameManager gameManager3 = (GameManager)(object)timeManager;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager4 = default;
			bool canPauseTime = gameManager4.CanPauseTime;
			bool flag4 = !canPauseTime;
			object obj3 = 0;
			gameManager3 = gameManager4;
			if (!flag4)
			{
				<AppTime_LastDelta>k__BackingField = 0f;
				<AppTime_LastSmoothDelta>k__BackingField = 0f;
				obj3 = 0;
				gameManager3 = gameManager4;
				goto IL_023a;
			}
		}
		object obj6 = Time.time;
		<AppTime_Last>k__BackingField = num;
		<AppTime_LastDelta>k__BackingField = num;
		float num2 = num + <AppTime_SinceStart>k__BackingField;
		<AppTime_SinceStart>k__BackingField = num2;
		object obj7 = Time.smoothDeltaTime;
		num *= <AppTime_CurrentScale>k__BackingField;
		<AppTime_LastSmoothDelta>k__BackingField = num;
		int frameCount = Time.frameCount;
		<AppTime_CurrentTick>k__BackingField = frameCount;
		goto IL_023a;
		IL_023a:
		bool prevPausedState;
		if (!m_appTime_Paused)
		{
			prevPausedState = false;
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager5 = default;
			prevPausedState = gameManager5.CanPauseTime;
		}
		m_prevPausedState = prevPausedState;
		base.DoUpdate(<AppTime_LastDelta>k__BackingField);
	}

	public void ResetTime()
	{
		//IL_0015: Expected Obj, but got I
		//IL_005f: Expected Obj, but got I
		//IL_00b0: Expected Obj, but got I
		StateHandler<bool> timePauseOverrides = m_timePauseOverrides;
		<AppTime_CurrentScale>k__BackingField = 1f;
		<AppTime_UnscaledSinceStart>k__BackingField = 0f;
		<AppTime_SinceStart>k__BackingField = 0f;
		<AppTime_LastUnscaledDelta>k__BackingField = 0f;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rcx_v2 (Core.Common.StateHandler`1<System.Boolean>)+10]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rdx_v2+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rcx_v2 (Core.Common.StateHandler`1<System.Boolean>)+18]");
		_ = 0;
		StateHandler<float> timeScaleOverrides = m_timeScaleOverrides;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ r8_v2 (Core.Common.StateHandler`1<System.Single>)+10]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rdx_v3+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ r8_v2 (Core.Common.StateHandler`1<System.Single>)+18]");
		_ = 0;
		m_appTime_Paused = false;
		RefreshTimeScale();
		StateHandler<float> timeScaleOverrides2 = m_timeScaleOverrides;
		<AppTime_CurrentScale>k__BackingField = 1f;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rcx_v6 (Core.Common.StateHandler`1<System.Single>)+10]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rdx_v5+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rcx_v6 (Core.Common.StateHandler`1<System.Single>)+18]");
		_ = 0;
		RefreshTimeScale();
	}

	private void OnTimeScaleChanged(float a_obj)
	{
		RefreshTimeScale();
	}

	private float GetTimeScaleValue(List<float> a_arg)
	{
		//IL_01a9: Expected F4, but got Obj
		//IL_01ce: Expected F4, but got Obj
		//IL_0132: Expected F4, but got Obj
		//IL_0086: Expected Obj, but got I
		//IL_014f: Expected I, but got Obj
		//IL_017c: Expected F4, but got Obj
		//IL_00e2: Expected Obj, but got I
		float num = 1f;
		List<float> list = a_arg;
		IntPtr intPtr = default;
		nint num2 = intPtr;
		object obj = default;
		object obj2 = default;
		float num3;
		while (true)
		{
			bool flag = obj == null;
			num3 = (float)list;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ stack_-38_v7+1C]");
				if (obj2 == null)
				{
					nint num4 = num2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ stack_-38_v7+18]");
					if (num4 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ stack_-38_v7+10]");
						object obj3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ stack_-38_v7+10]");
						if ((nint)0 != 0)
						{
							nint num5 = num2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v144 @ rdx_v8+18]");
							if (num5 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v144 @ rdx_v8+20+v312 @ rcx_v4 (Il2CppClass<System.Collections.Generic.List`1<System.Single>+Enumerator<System.Single>>)*4]");
								list = (List<float>)0;
								num2++;
								float num6 = num;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v144 @ rdx_v8+20+v312 @ rcx_v4 (Il2CppClass<System.Collections.Generic.List`1<System.Single>+Enumerator<System.Single>>)*4]");
								num = num6 * 0f;
								continue;
							}
							throw new IndexOutOfRangeException();
						}
						num3 = (float)list;
						throw new NullReferenceException();
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag2 = obj == null;
		num3 = (float)list;
		num2 = 0;
		if (!flag2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ stack_-38_v7+1C]");
			bool flag3 = obj2 != null;
			num3 = (float)list;
			if (!flag3)
			{
				return num;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			num2 = unchecked((nint)null);
		}
		throw new NullReferenceException();
	}

	private void OnTimePauseChanged(bool a_obj)
	{
		m_appTime_Paused = a_obj;
		RefreshTimeScale();
	}

	private bool GetTimePauseValue(List<bool> a_arg)
	{
		//IL_0075: Expected Obj, but got I
		//IL_00f8: Expected Obj, but got I4
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected Obj, but got Unknown
		object obj2 = default;
		object obj = obj2;
		object obj3 = default;
		object obj4 = default;
		while (true)
		{
			if (obj3 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v7+1C]");
				if (obj4 == null)
				{
					object obj5 = obj;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v7+18]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v7+10]");
						object obj6 = 0;
						obj++;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ rdx_v8+20+v146 @ rax_v26]");
						if ((nint)0 != 0)
						{
							return true;
						}
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		if (obj3 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v7+1C]");
			if (obj4 == null)
			{
				return false;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			object obj7 = 0;
		}
		throw new NullReferenceException();
	}

	private void RefreshTimeScale()
	{
		GameManager gameManager = default;
		while (true)
		{
			if (m_appTime_Paused)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				if (gameManager.CanPauseTime)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: Type: Il2CppMethodInfo (should have been resolved before IL gen)");
					goto IL_006c;
				}
			}
			float value = m_timeScaleOverrides.GetValue();
			<AppTime_CurrentScale>k__BackingField = value;
			goto IL_006c;
			IL_006c:
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: Type: Il2CppMethodInfo (should have been resolved before IL gen)");
		}
	}

	public void ResetTimeScale()
	{
		//IL_0015: Expected Obj, but got I
		StateHandler<float> timeScaleOverrides = m_timeScaleOverrides;
		<AppTime_CurrentScale>k__BackingField = 1f;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Core.Common.StateHandler`1<System.Single>)+10]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rcx_v3+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Core.Common.StateHandler`1<System.Single>)+18]");
		_ = 0;
		RefreshTimeScale();
	}
}
