using System;
using System.Collections.Generic;
using Core.Audio;
using Core.Common;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Player;
using Core.Pooling;
using Core.UI.PlayerModules;
using Core.UISelection;
using Cpp2ILInjected;
using Thunderlib.Pooling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core.UI;

public class UIMenuController : UIVisualBase
{
	public enum EType
	{
		InstancedMenu,
		UniqueMenu,
		Layer
	}

	public delegate void Delegate(UIMenuController a_controller);

	private UILayerDef m_layer;

	private EType m_type;

	private RectTransform m_layerContainer;

	private bool m_hasMouseInteraction;

	private OverrideValue<SoundData> m_backAudioOverride;

	private UIStack m_stack;

	private HashSet<UIBehaviour> m_children;

	private EState m_focus;

	private PlayerWrapper_Local m_ownerPlayer;

	private int m_openFrame;

	private bool <IsOpen>k__BackingField;

	public bool HasFocus
	{
		get
		{
			//IL_0010: Expected Obj, but got I4
			object obj = m_focus - 2;
			return obj == null;
		}
	}

	public UILayerDef Layer => m_layer;

	public EType Type => m_type;

	public RectTransform LayerContainer => m_layerContainer;

	public override ELocalPlayerId OwnerPlayerId
	{
		get
		{
			//IL_0041: Expected I4, but got Obj
			UIStack stack = m_stack;
			if (m_stack != null)
			{
				return stack.m_ownerId;
			}
			NullReferenceException ex = new NullReferenceException();
			return (ELocalPlayerId)ex;
		}
	}

	public bool JustActivated
	{
		get
		{
			//IL_000e: Expected Obj, but got I4
			//IL_001e: Expected Obj, but got I4
			object obj = Time.frameCount;
			object obj2 = m_openFrame + 10;
			object obj3 = obj - obj2;
			object obj4 = obj ^ obj2;
			object obj5 = obj ^ obj3;
			object obj6 = obj4 & obj5;
			bool flag = (nint)obj6 < 0;
			bool flag2 = (nint)obj3 < 0;
			return flag2 != flag;
		}
	}

	public override PlayerWrapper_Local OwnerPlayer
	{
		get
		{
			//IL_00c0: Expected I, but got Obj
			//IL_007f: Expected Obj, but got I
			//IL_0036: Expected I, but got Obj
			PlayerWrapper_Local ownerPlayer = m_ownerPlayer;
			bool flag = (object)m_ownerPlayer == null;
			nint num = (nint)typeof(UnityEngine.Object);
			if (!flag)
			{
				bool flag2 = ((UnityEngine.Object)ownerPlayer).m_CachedPtr == (IntPtr)0;
				num = (nint)typeof(UnityEngine.Object);
				if (!flag2)
				{
					return m_ownerPlayer;
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			object obj = default;
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v144 @ rax_v7+88]");
				return (PlayerWrapper_Local)0;
			}
			return (PlayerWrapper_Local)(object)new NullReferenceException();
		}
	}

	public bool IsOpen
	{
		get
		{
			return <IsOpen>k__BackingField;
		}
		private set
		{
			<IsOpen>k__BackingField = value;
		}
	}

	public virtual bool CanPause
	{
		get
		{
			//IL_0050: Expected I4, but got Obj
			UILayerDef layer = m_layer;
			if ((object)m_layer != null)
			{
				return !layer.HideOtherLayersWhenActive;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public virtual bool AddCancelAction => false;

	public bool HasMouseInteraction => m_hasMouseInteraction;

	public override UIStack Stack => m_stack;

	public virtual bool CallOnGameExitOnChildren => false;

	public int ChildCount
	{
		get
		{
			//IL_001d: Expected I4, but got Obj
			HashSet<UIBehaviour> children = m_children;
			if (m_children != null)
			{
				return children._count;
			}
			NullReferenceException ex = new NullReferenceException();
			return (int)ex;
		}
	}

	protected override void OnGameExitInternal()
	{
		//IL_0013: Expected Obj, but got I4
		HashSet<UIBehaviour>.Enumerator enumerator = default;
		if (CallOnGameExitOnChildren && enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public void OnMenuCreated(UIStack a_stack, UIMenuController a_parent)
	{
		//IL_0058: Expected Obj, but got I
		//IL_00d5: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v42 @ rax_v2+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ rax_v24+88]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ rax_v24+88]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v131 @ rdi_v6+10]");
					if ((nint)0 != 0)
					{
						PlayerWrapper_Local ownerPlayer;
						if (a_stack.m_ownerId == ELocalPlayerId.None)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v384 @ rax_v41+88]");
							ownerPlayer = (PlayerWrapper_Local)0;
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
							PlayerManager playerManager = default;
							ownerPlayer = playerManager.GetLocalWrapper(a_stack.m_ownerId);
						}
						m_ownerPlayer = ownerPlayer;
						goto IL_011f;
					}
				}
			}
		}
		m_ownerPlayer = null;
		goto IL_011f;
		IL_011f:
		m_stack = a_stack;
		Create(a_parent);
	}

	protected override void RegisterEventsInternal()
	{
		//IL_0058: Expected I, but got Obj
		if (AddCancelAction)
		{
			PlayerWrapper_Local ownerPlayer = OwnerPlayer;
			PlayerInputActions actions = ownerPlayer.m_actions;
			DWC_Input dWC_Input = actions.<InputActions>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v278 @ r8_v4 (Il2CppClass<Core.UI.UIMenuController>)+4A0]");
			PlayerInputActions.InputDelegate a_callback = new PlayerInputActions.InputDelegate(this, (IntPtr)0);
			nint num = (nint)this;
			PlayerWrapper_Local ownerPlayer2 = OwnerPlayer;
			bool a_enableIfRequired = default;
			bool flag = ownerPlayer2.m_actions.AddEventListener(dWC_Input.m_UI_Cancel, a_callback, PlayerInputActions.EEventType.PERFORMED, a_enableIfRequired);
		}
	}

	public static void AddListener(UIMenuController a_controller, InputAction a_action, PlayerInputActions.InputDelegate a_delegate, bool a_enableIfRequired = true)
	{
		PlayerWrapper_Local ownerPlayer = a_controller.OwnerPlayer;
		bool a_enableIfRequired2 = default;
		bool flag = ownerPlayer.m_actions.AddEventListener(a_action, a_delegate, PlayerInputActions.EEventType.PERFORMED, a_enableIfRequired2);
	}

	protected override void DeregisterEventsInternal()
	{
		//IL_0058: Expected I, but got Obj
		if (AddCancelAction)
		{
			PlayerWrapper_Local ownerPlayer = OwnerPlayer;
			PlayerInputActions actions = ownerPlayer.m_actions;
			DWC_Input dWC_Input = actions.<InputActions>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v278 @ r8_v4 (Il2CppClass<Core.UI.UIMenuController>)+4A0]");
			PlayerInputActions.InputDelegate a_callback = new PlayerInputActions.InputDelegate(this, (IntPtr)0);
			nint num = (nint)this;
			PlayerWrapper_Local ownerPlayer2 = OwnerPlayer;
			bool a_disableIfEmpty = default;
			ownerPlayer2.m_actions.RemoveEventListener(dWC_Input.m_UI_Cancel, a_callback, PlayerInputActions.EEventType.PERFORMED, a_disableIfEmpty);
		}
	}

	public static void RemoveListener(UIMenuController a_controller, InputAction a_action, PlayerInputActions.InputDelegate a_delegate, bool a_disableIfEmpty = true)
	{
		PlayerWrapper_Local ownerPlayer = a_controller.OwnerPlayer;
		bool a_disableIfEmpty2 = default;
		ownerPlayer.m_actions.RemoveEventListener(a_action, a_delegate, PlayerInputActions.EEventType.PERFORMED, a_disableIfEmpty2);
	}

	public virtual void OnHideForScreenshot(bool a_isHidden)
	{
	}

	protected virtual bool INPUT_OnCancel(InputAction.CallbackContext a_obj)
	{
		return TryClose();
	}

	protected bool TryClose()
	{
		//IL_0204: Expected I4, but got Obj
		//IL_00aa: Expected I, but got Obj
		//IL_0214: Expected Obj, but got I
		//IL_021f: Invalid comparison between VT and I4
		//IL_00cf: Expected I, but got Obj
		//IL_00df: Expected Obj, but got I
		//IL_011b: Expected Obj, but got I
		//IL_0247: Expected Obj, but got VT
		UIMenuController a_menu;
		if (m_focus == EState.True)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
			object obj = default;
			if (obj != null && (object)m_layer != null)
			{
				if (m_layer.IsOnlyGlobal)
				{
					IUIStack.ClosePrimary(this);
					a_menu = this;
					goto IL_0171;
				}
				PlayerWrapper_Local ownerPlayer = OwnerPlayer;
				if ((object)ownerPlayer != null)
				{
					UIStackPlayerModule_Local uIStack = (UIStackPlayerModule_Local)ownerPlayer.UIStack;
					nint num = (nint)typeof(UIStackPlayerModule_Local);
					if (uIStack != null)
					{
						nint num2 = (nint)uIStack;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ r8_v5 (Il2CppClass<Core.UI.PlayerModules.UIStackPlayerModule_Local>)+130]");
						object obj2 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v150 @ r9_v3 (Il2CppClass<Core.UI.PlayerModules.UIStackPlayerModule_Local>)+130]");
						nint num3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ r8_v5 (Il2CppClass<Core.UI.PlayerModules.UIStackPlayerModule_Local>)+130]");
						if (num3 >= 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v150 @ r9_v3 (Il2CppClass<Core.UI.PlayerModules.UIStackPlayerModule_Local>)+C8]");
							object obj3 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v269 @ rax_v26+FFFFFFF8+v255 @ rax_v23*8]");
							if (0 == (nint)typeof(UIStackPlayerModule_Local))
							{
								uIStack.Close(this);
								a_menu = (UIMenuController)(object)uIStack;
								goto IL_0171;
							}
						}
						throw new InvalidCastException();
					}
				}
			}
			goto IL_01f6;
		}
		return false;
		IL_0171:
		IUIStack.ClosePrimary(a_menu);
		IUIStack.ClosePrimary(a_menu);
		object obj4 = default;
		if (obj4 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v161 @ rax_v9+A0]");
			SoundData a_audio = (SoundData)0;
			if (m_backAudioOverride != (OverrideValue<SoundData>)(object)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
				a_audio = (SoundData)m_backAudioOverride;
			}
			UIManager uIManager = default;
			if ((object)uIManager != null)
			{
				uIManager.PlaySound(a_audio);
				return true;
			}
		}
		goto IL_01f6;
		IL_01f6:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	protected unsafe override void CreateInternal()
	{
		//IL_0201: Expected Obj, but got Ref
		//IL_027d: Expected Obj, but got I4
		//IL_0297: Expected Obj, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		GameObject gameObject = base.gameObject;
		if ((object)gameObject != null)
		{
			List<UIBehaviour> list = default;
			gameObject.GetComponentsInChildren(includeInactive: true, list);
			if (list != null)
			{
				int num = list._size;
				List<UIBehaviour> results = list;
				object obj5 = default;
				while (true)
				{
					num--;
					if (num >= 0)
					{
						if (list == null)
						{
							break;
						}
						if (num < list._size)
						{
							UIBehaviour[] items = list._items;
							object obj = items[num];
							bool flag = (object)items[num] == null;
							bool flag2 = (object)this == null;
							object obj2 = flag2 & flag;
							bool flag3 = obj2 == null;
							object obj3 = !flag3;
							if (obj3 != null)
							{
								continue;
							}
							bool flag4;
							if ((object)this != null)
							{
								if ((object)items[num] != null)
								{
									object obj4 = (object)items[num] - (object)this;
									flag4 = obj4 == null;
								}
								else
								{
									flag4 = ((UnityEngine.Object)this).m_CachedPtr == (IntPtr)0;
								}
							}
							else
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v231 @ rbx_v14 (System.Object)+10]");
								flag4 = (nint)0 == 0;
							}
							if (!flag4)
							{
								bool flag5 = ((HashSet<object>)(object)m_children).AddIfNotPresent((object)items[num]);
								items[num].Create(this);
								results = null;
							}
							continue;
						}
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						Component component = null;
						break;
					}
					base.CreateInternal();
					((GameObject)(&obj5)).GetComponentsInChildren(includeInactive: false, results);
					return;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	protected unsafe override void OnOpenMenuInternal()
	{
		//IL_0171: Expected Obj, but got Ref
		<IsOpen>k__BackingField = true;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<object> list = default;
		bool flag = list == null;
		list.InsertRange(list._size, m_children);
		bool flag2 = list == null;
		int num = list._size;
		List<object> list2 = list;
		List<object> list3 = list;
		while (true)
		{
			num--;
			if (num >= 0)
			{
				if (num < list2._size)
				{
					object[] items = list2._items;
					list3 = (List<object>)items[num];
					bool flag3 = ((List<T>)(object)list3).System.Collections.ICollection.IsSynchronized;
					list2 = list;
					continue;
				}
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				throw new NullReferenceException();
			}
			break;
		}
		int frameCount = Time.frameCount;
		m_openFrame = frameCount;
		Activate();
		object obj = default;
		((List<UIBehaviour>)(&obj)).InsertRange(1, null);
	}

	protected unsafe override void OnActivateInternal(bool a_saveDesiredState)
	{
		//IL_02e4: Expected I, but got Obj
		//IL_0256: Expected I4, but got Obj
		//IL_0256: Expected Obj, but got Ref
		//IL_011b: Expected Obj, but got I
		//IL_0148: Expected I, but got Obj
		//IL_0158: Expected Obj, but got I
		//IL_0194: Expected Obj, but got I
		//IL_01c3: Expected Obj, but got I
		//IL_01fa: Expected Obj, but got I
		//IL_021d: Expected Obj, but got I
		//IL_022d: Expected Obj, but got I
		if (a_saveDesiredState)
		{
			base.m_desiredActiveState = EState.True;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<object> list = default;
		bool flag = list == null;
		List<object> list2 = list;
		if (!flag)
		{
			list.InsertRange(list._size, m_children);
			bool flag2 = list == null;
			list2 = list;
			if (!flag2)
			{
				int num = list._size;
				nint num2 = 0;
				List<object> list3 = list;
				list2 = list;
				object obj2 = default;
				object obj3 = default;
				while (true)
				{
					nint num3 = (nint)typeof(UIVisualBase);
					while (true)
					{
						num--;
						if (num >= 0)
						{
							if (list3 != null)
							{
								if (num < list3._size)
								{
									list2 = (List<object>)(object)list3._items;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v8 (System.Collections.Generic.List`1<System.Object>)+20+v340 @ rbx_v6 (System.Int32)*8]");
									UIBehaviour uIBehaviour = (UIBehaviour)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v8 (System.Collections.Generic.List`1<System.Object>)+20+v340 @ rbx_v6 (System.Int32)*8]");
									if ((nint)0 == 0)
									{
										continue;
									}
									num2 = (nint)uIBehaviour;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ r8_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
									List<object> list4 = (List<object>)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ r9_v6 (Il2CppMethodInfo)+130]");
									nint num4 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ r8_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
									if (num4 >= 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ r9_v6 (Il2CppMethodInfo)+C8]");
										object obj = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ rax_v31+FFFFFFF8+v293 @ rax_v30 (System.Collections.Generic.List`1<System.Object>)*8]");
										bool flag3 = 0 != (nint)typeof(UIVisualBase);
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ r8_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
										list2 = (List<object>)0;
										if (!flag3)
										{
											break;
										}
									}
									continue;
								}
								System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
								list2 = null;
							}
							throw new NullReferenceException();
						}
						((List<UIBehaviour>)(&obj2)).InsertRange((int)list3, (IEnumerable<UIBehaviour>)typeof(UIVisualBase));
						return;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v203 @ r9_v6 (Il2CppMethodInfo)+438] (should have been resolved before IL gen)");
					bool flag4 = obj3 == null;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v8 (System.Collections.Generic.List`1<System.Object>)+20+v340 @ rbx_v6 (System.Int32)*8]");
					list2 = (List<object>)0;
					if (!flag4)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v8 (System.Collections.Generic.List`1<System.Object>)+20+v340 @ rbx_v6 (System.Int32)*8]");
						((UIBehaviour)0).Activate(a_saveDesiredState);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v8 (System.Collections.Generic.List`1<System.Object>)+20+v340 @ rbx_v6 (System.Int32)*8]");
						list2 = (List<object>)0;
					}
					list3 = list;
				}
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	protected override void AlreadyActive(bool a_saveDesiredState)
	{
		//IL_00b8: Expected I, but got Obj
		//IL_00d3: Expected Obj, but got I
		//IL_00e3: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A411]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		if (!((UIBehaviour)this).m_eventRegistration)
		{
			((UIBehaviour)this).m_eventRegistration = true;
			RegisterEventsInternal();
		}
		if (m_stack.HasFocus(this) && (m_focus == EState.False || m_focus == EState.None))
		{
			nint num = (nint)this;
			m_focus = EState.True;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rdx_v3 (Il2CppClass<Core.UI.UIMenuController>)+4A8]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rdx_v3 (Il2CppClass<Core.UI.UIMenuController>)+4B0]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v113 @ rax_v7 (should have been resolved before IL gen)");
		}
	}

	protected override void OnActivateComplete()
	{
		//IL_00b8: Expected I, but got Obj
		//IL_00d3: Expected Obj, but got I
		//IL_00e3: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A3D1]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		((UIBehaviour)this).m_active = UIBehaviour.ETransitioningState.True;
		if (!((UIBehaviour)this).m_eventRegistration)
		{
			((UIBehaviour)this).m_eventRegistration = true;
			RegisterEventsInternal();
		}
		if (m_stack.HasFocus(this) && (m_focus == EState.False || m_focus == EState.None))
		{
			nint num = (nint)this;
			m_focus = EState.True;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rdx_v3 (Il2CppClass<Core.UI.UIMenuController>)+4A8]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rdx_v3 (Il2CppClass<Core.UI.UIMenuController>)+4B0]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v113 @ rax_v7 (should have been resolved before IL gen)");
		}
	}

	protected unsafe override void OnDeactivateInternal(bool a_saveDesiredState)
	{
		//IL_02e8: Expected I, but got Obj
		//IL_024c: Expected Obj, but got Ref
		//IL_0140: Expected I4, but got Obj
		//IL_0182: Expected Obj, but got I
		//IL_01ce: Expected Obj, but got I
		//IL_0220: Expected Obj, but got I
		if (m_focus == EState.True)
		{
			m_focus = EState.False;
			OnFocusClearedInternal();
		}
		if (a_saveDesiredState && base.m_desiredActiveState != EState.None)
		{
			base.m_desiredActiveState = EState.False;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<object> list = default;
		bool flag = list == null;
		List<object> list2 = list;
		if (!flag)
		{
			int index = list._size;
			list.InsertRange(list._size, m_children);
			bool flag2 = list == null;
			list2 = list;
			if (!flag2)
			{
				int num = list._size;
				nint num2 = 0;
				list2 = list;
				object obj3 = default;
				while (true)
				{
					nint num3 = (nint)typeof(UIVisualBase);
					while (true)
					{
						num--;
						if (num >= 0)
						{
							if (list2 != null)
							{
								if (num < list2._size)
								{
									index = (int)list2._items;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v303 @ rdx_v8 (System.Int32)+20+v372 @ rbx_v6 (System.Int32)*8]");
									num2 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v303 @ rdx_v8 (System.Int32)+20+v372 @ rbx_v6 (System.Int32)*8]");
									if ((nint)0 == 0)
									{
										continue;
									}
									object obj = num2;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v244 @ r8_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
									int num4 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ r10_v5+130]");
									nint num5 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v244 @ r8_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
									if (num5 >= 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ r10_v5+C8]");
										object obj2 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v339 @ rax_v32+FFFFFFF8+v338 @ rax_v31 (System.Int32)*8]");
										bool flag3 = 0 != (nint)typeof(UIVisualBase);
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v244 @ r8_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
										index = 0;
										if (!flag3)
										{
											break;
										}
									}
									continue;
								}
								System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
								list2 = null;
							}
							throw new NullReferenceException();
						}
						((List<UIBehaviour>)(&obj3)).InsertRange(index, (IEnumerable<UIBehaviour>)typeof(UIVisualBase));
						return;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v303 @ rdx_v8 (System.Int32)+20+v372 @ rbx_v6 (System.Int32)*8]");
					((UIBehaviour)0).Deactivate(a_saveDesiredState);
					index = (a_saveDesiredState ? 1 : 0);
					list2 = list;
				}
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	protected unsafe override void OnCloseMenuInternal()
	{
		//IL_015d: Expected Obj, but got Ref
		//IL_0120: Expected I, but got Obj
		<IsOpen>k__BackingField = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<object> list = default;
		bool flag = list == null;
		List<object> list2 = list;
		if (!flag)
		{
			int index = list._size;
			list.InsertRange(list._size, m_children);
			bool flag2 = list == null;
			list2 = list;
			if (!flag2)
			{
				int num = list._size;
				List<object> list3 = list;
				list2 = list;
				object obj = default;
				while (true)
				{
					num--;
					if (num >= 0)
					{
						if (list3 == null)
						{
							break;
						}
						if (num < list3._size)
						{
							object[] items = list3._items;
							list2 = (List<object>)items[num];
							nint num2 = (nint)list2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v344 @ rdx_v7 (Il2CppClass<System.Collections.Generic.List`1<System.Object>>)+360]");
							index = 0;
							int count = ((List<T>)(object)list2).Count;
							list3 = list;
							continue;
						}
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						list2 = null;
						break;
					}
					((List<UIBehaviour>)(&obj)).InsertRange(index, m_children);
					return;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public void SetFocus(bool a_isFocused)
	{
		//IL_00a4: Expected Obj, but got I4
		//IL_0030: Expected Obj, but got I4
		//IL_0100: Expected Obj, but got I4
		//IL_011a: Expected Obj, but got I4
		//IL_00c5: Expected Obj, but got I4
		//IL_006f: Expected I, but got Obj
		if (m_focus != EState.True)
		{
			goto IL_0087;
		}
		object obj = (a_isFocused ? 1 : 0) ^ 1;
		goto IL_00d5;
		IL_0087:
		bool flag = m_focus != EState.False;
		obj = 0;
		if (flag)
		{
			goto IL_00d5;
		}
		bool flag2 = (byte)m_focus != 0;
		obj = 0;
		goto IL_00f3;
		IL_00d5:
		bool flag3 = m_focus == EState.None;
		flag2 = flag3;
		goto IL_00f3;
		IL_00f3:
		object obj2 = flag2 & a_isFocused;
		bool flag4 = obj2 == null;
		object obj3 = !flag4;
		if (obj3 != null || obj != null)
		{
			EState focus = (EState)((a_isFocused ? 1 : 0) + 1);
			m_focus = focus;
			nint num = (nint)this;
			if (!a_isFocused)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: [v96 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+4B8] (should have been resolved before IL gen)");
				goto IL_0087;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: [v96 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+4A8] (should have been resolved before IL gen)");
		}
	}

	protected virtual void OnFocusSetInternal()
	{
	}

	protected virtual void OnFocusClearedInternal()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011910");
		ELocalPlayerId ownerPlayerId = OwnerPlayerId;
		SelectionManager selectionManager = default;
		selectionManager.ClearSelection(ownerPlayerId);
	}

	protected unsafe override void DoUpdateInternal(float a_deltaTime)
	{
		//IL_028e: Expected Obj, but got Ref
		//IL_0185: Expected Obj, but got I
		//IL_035a: Expected Obj, but got I4
		//IL_0374: Expected Obj, but got I4
		//IL_0259: Expected I, but got Obj
		//IL_0269: Expected Obj, but got I
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<object> list = default;
		if (list != null)
		{
			IEnumerable<object> collection = m_children;
			list.InsertRange(list._size, m_children);
			if (list != null)
			{
				int num = list._size;
				object obj5 = default;
				while (true)
				{
					num--;
					if (num >= 0)
					{
						if (list == null)
						{
							break;
						}
						List<object> typeFromHandle;
						if (num < list._size)
						{
							object[] items = list._items;
							List<object> list2 = (List<object>)items[num];
							typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
							if (items[num] == null)
							{
								continue;
							}
							bool flag = list2._items == null;
							typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
							if (flag)
							{
								continue;
							}
							bool flag2 = (nint)list2._syncRoot != 4;
							typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
							if (flag2)
							{
								continue;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
							object obj = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
							bool flag3 = (nint)0 == 0;
							bool flag4 = (object)this == null;
							object obj2 = flag4 & flag3;
							bool flag5 = obj2 == null;
							object obj3 = !flag5;
							if (obj3 == null)
							{
								bool flag6;
								if ((object)this != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
									if ((nint)0 != 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
										object obj4 = 0 - this;
										flag6 = obj4 == null;
									}
									else
									{
										flag6 = ((UnityEngine.Object)this).m_CachedPtr == (IntPtr)0;
										typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
									}
								}
								else
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v220 @ rbx_v10+10]");
									flag6 = (nint)0 == 0;
									typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
								}
								if (!flag6)
								{
									continue;
								}
							}
							nint num2 = (nint)list2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ r8_v7 (Il2CppClass<System.Collections.Generic.List`1<System.Object>>)+410]");
							collection = (IEnumerable<object>)0;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v635 @ r8_v7 (Il2CppClass<System.Collections.Generic.List`1<System.Object>>)+408] (should have been resolved before IL gen)");
							continue;
						}
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						typeFromHandle = null;
						break;
					}
					((List<UIBehaviour>)(&obj5)).InsertRange(list._size, (IEnumerable<UIBehaviour>)collection);
					return;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	protected unsafe override void DoLateUpdateInternal(float a_deltaTime)
	{
		//IL_028e: Expected Obj, but got Ref
		//IL_0185: Expected Obj, but got I
		//IL_035a: Expected Obj, but got I4
		//IL_0374: Expected Obj, but got I4
		//IL_0259: Expected I, but got Obj
		//IL_0269: Expected Obj, but got I
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<object> list = default;
		if (list != null)
		{
			IEnumerable<object> collection = m_children;
			list.InsertRange(list._size, m_children);
			if (list != null)
			{
				int num = list._size;
				object obj5 = default;
				while (true)
				{
					num--;
					if (num >= 0)
					{
						if (list == null)
						{
							break;
						}
						List<object> typeFromHandle;
						if (num < list._size)
						{
							object[] items = list._items;
							List<object> list2 = (List<object>)items[num];
							typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
							if (items[num] == null)
							{
								continue;
							}
							bool flag = list2._items == null;
							typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
							if (flag)
							{
								continue;
							}
							bool flag2 = (nint)list2._syncRoot != 4;
							typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
							if (flag2)
							{
								continue;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
							object obj = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
							bool flag3 = (nint)0 == 0;
							bool flag4 = (object)this == null;
							object obj2 = flag4 & flag3;
							bool flag5 = obj2 == null;
							object obj3 = !flag5;
							if (obj3 == null)
							{
								bool flag6;
								if ((object)this != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
									if ((nint)0 != 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v222 @ rsi_v9 (System.Collections.Generic.List`1<System.Object>)+28]");
										object obj4 = 0 - this;
										flag6 = obj4 == null;
									}
									else
									{
										flag6 = ((UnityEngine.Object)this).m_CachedPtr == (IntPtr)0;
										typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
									}
								}
								else
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v220 @ rbx_v10+10]");
									flag6 = (nint)0 == 0;
									typeFromHandle = (List<object>)(object)typeof(UnityEngine.Object);
								}
								if (!flag6)
								{
									continue;
								}
							}
							nint num2 = (nint)list2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ r8_v7 (Il2CppClass<System.Collections.Generic.List`1<System.Object>>)+420]");
							collection = (IEnumerable<object>)0;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v635 @ r8_v7 (Il2CppClass<System.Collections.Generic.List`1<System.Object>>)+418] (should have been resolved before IL gen)");
							continue;
						}
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						typeFromHandle = null;
						break;
					}
					((List<UIBehaviour>)(&obj5)).InsertRange(list._size, (IEnumerable<UIBehaviour>)collection);
					return;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public T CreatePooledChild<T>(T a_prefab, List<T> a_localCache, RectTransform a_parent) where T : UIBehaviour
	{
		//IL_0069: Expected Obj, but got I
		//IL_00f5: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ stack_28+38]");
		if ((nint)0 == 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
		}
		if (a_localCache._size <= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ stack_28+38]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1814116B0");
			T result = default;
			return result;
		}
		if (a_localCache._size > 0)
		{
			T[] items = a_localCache._items;
			CreateNewChild(items[0], a_progressChildren: true);
			((UIBehaviour)items[0]).OnTakenFromPoolInternal();
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ stack_28+38]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1819EDB70");
			return items[0];
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		T result2 = default;
		return result2;
	}

	public void ReturnPooledChild<T>(T a_item, List<T> a_localCache) where T : UIBehaviour
	{
		//IL_00b2: Expected I, but got Obj
		//IL_00c2: Expected Obj, but got I
		//IL_00d2: Expected Obj, but got I
		T[] items = a_localCache._items;
		int version = a_localCache._version + 1;
		a_localCache._version = version;
		if (a_localCache._size >= items.Length)
		{
			((List<object>)(object)a_localCache).AddWithResize((object)a_item);
		}
		else
		{
			int size = a_localCache._size + 1;
			a_localCache._size = size;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		}
		ReturnChild(a_item);
		nint num = (nint)a_item;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdx_v5 (Il2CppClass<T>)+308]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdx_v5 (Il2CppClass<T>)+310]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v114 @ rax_v7 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	public T CreatePooledChild<T>(T a_prefab, Transform a_parent) where T : UIBehaviour
	{
		//IL_0033: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		bool flag = (nint)0 != 0;
		UIMenuController uIMenuController = this;
		if (!flag)
		{
			uIMenuController = (UIMenuController)0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180083F50");
		PoolManager poolManager = default;
		if ((object)poolManager != null)
		{
			PrefabPool<T> poolForPrefab = poolManager.GetPoolForPrefab(a_prefab);
			if (poolForPrefab != null)
			{
				UIBehaviour uIBehaviour = poolForPrefab.Get(a_parent);
				CreateNewChild(uIBehaviour, a_progressChildren: true);
				return (T)uIBehaviour;
			}
		}
		return (T)(object)new NullReferenceException();
	}

	public T CreatePooledChild<T>(TrackedPrefabPool<T> a_customPool) where T : UIBehaviour
	{
		if (a_customPool != null)
		{
			UIBehaviour uIBehaviour = a_customPool.Get((Transform)(object)a_customPool.m_onReturnAction);
			CreateNewChild(uIBehaviour, a_progressChildren: true);
			return (T)uIBehaviour;
		}
		return (T)(object)new NullReferenceException();
	}

	public void ReturnPooledChild<T>(T a_item, TrackedPrefabPool<T> a_customPool) where T : UIBehaviour
	{
		ReturnChild(a_item);
		a_customPool.Return(a_item);
	}

	public void CreateNewChild(UIBehaviour a_child, bool a_progressChildren)
	{
		//IL_046c: Expected Obj, but got I4
		//IL_0486: Expected Obj, but got I4
		//IL_0181: Expected Obj, but got I4
		//IL_03c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cc: Expected Obj, but got Unknown
		//IL_0524: Expected Obj, but got I4
		//IL_053e: Expected Obj, but got I4
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Expected Obj, but got Unknown
		UIMenuController parent = a_child.m_parent;
		bool flag = (object)a_child.m_parent == null;
		bool flag2 = (object)this == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		bool a_alreadyAdded;
		if (obj2 == null)
		{
			bool flag4;
			if ((object)a_child.m_parent != null)
			{
				if ((object)this != null)
				{
					object obj3 = (object)this - (object)a_child.m_parent;
					flag4 = obj3 == null;
				}
				else
				{
					flag4 = ((UnityEngine.Object)parent).m_CachedPtr == (IntPtr)0;
				}
			}
			else
			{
				flag4 = ((UnityEngine.Object)this).m_CachedPtr == (IntPtr)0;
			}
			a_alreadyAdded = flag4;
			if (!flag4)
			{
				bool flag5 = ((HashSet<object>)(object)m_children).AddIfNotPresent((object)a_child);
				a_child.Create(this);
				a_alreadyAdded = flag4;
			}
		}
		else
		{
			a_alreadyAdded = true;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		List<UIBehaviour> a_children = default;
		if (a_progressChildren)
		{
			GameObject gameObject = a_child.gameObject;
			if ((object)gameObject == null)
			{
				throw new NullReferenceException();
			}
			UIBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<UIBehaviour>(includeInactive: true);
			bool flag6 = componentsInChildren == null;
			object obj4 = 0;
			nint num = 0;
			if (flag6)
			{
				throw new NullReferenceException();
			}
			while ((nint)obj4 < componentsInChildren.Length)
			{
				object obj5 = componentsInChildren[obj4];
				bool flag7;
				if ((object)componentsInChildren[obj4] != null)
				{
					object obj6 = (object)componentsInChildren[obj4] - (object)a_child;
					flag7 = obj6 == null;
				}
				else
				{
					flag7 = ((UnityEngine.Object)a_child).m_CachedPtr == (IntPtr)0;
				}
				if (!flag7)
				{
					if ((object)componentsInChildren[obj4] == null)
					{
						throw new NullReferenceException();
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ rsi_v12 (System.Object)+28]");
					num = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ rsi_v12 (System.Object)+28]");
					bool flag8 = (nint)0 == 0;
					bool flag9 = (object)this == null;
					object obj7 = flag9 & flag8;
					bool flag10 = obj7 == null;
					object obj8 = !flag10;
					if (obj8 == null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ rsi_v12 (System.Object)+28]");
						bool flag11;
						if ((nint)0 != 0)
						{
							if ((object)this != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ rsi_v12 (System.Object)+28]");
								object obj9 = this - 0;
								flag11 = obj9 == null;
							}
							else
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v609 @ rdi_v14 (Il2CppMethodInfo)+10]");
								flag11 = (nint)0 == 0;
							}
						}
						else
						{
							bool flag12 = (object)this == null;
							Component typeFromHandle = (Component)(object)typeof(UnityEngine.Object);
							if (flag12)
							{
								throw new NullReferenceException();
							}
							flag11 = ((UnityEngine.Object)this).m_CachedPtr == (IntPtr)0;
						}
						if (!flag11)
						{
							if (m_children == null)
							{
								throw new NullReferenceException();
							}
							bool flag13 = ((HashSet<object>)(object)m_children).AddIfNotPresent((object)componentsInChildren[obj4]);
							componentsInChildren[obj4].Create(this);
							if (a_children == null)
							{
								throw new NullReferenceException();
							}
							((List<object>)(object)a_children).Add((object)componentsInChildren[obj4]);
						}
					}
				}
				obj4++;
			}
		}
		ActivateNewChild(a_child, a_alreadyAdded, ref a_children);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180D39440");
	}

	private void ActivateNewChild(UIBehaviour a_child, bool a_alreadyAdded, ref List<UIBehaviour> a_children)
	{
		//IL_0023: Expected Obj, but got I4
		//IL_005e: Expected I4, but got Obj
		//IL_006c: Expected I, but got Obj
		//IL_007c: Expected Obj, but got I
		//IL_00b8: Expected Obj, but got I
		bool flag;
		if (((UIBehaviour)this).m_active == UIBehaviour.ETransitioningState.FalseToTrue)
		{
			flag = true;
		}
		else
		{
			object obj = ((UIBehaviour)this).m_active - 4;
			bool flag2 = obj == null;
			flag = flag2;
		}
		if (!flag)
		{
			return;
		}
		if (!a_alreadyAdded)
		{
			a_child.OnOpenMenuInternal();
			bool flag3 = (byte)(int)a_child != 0;
			nint num = (nint)typeof(UIVisualBase);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rdx_v15 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ r8_v12 (System.Boolean)+130]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rdx_v15 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
			if (num2 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ r8_v12 (System.Boolean)+C8]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v187 @ rax_v31+FFFFFFF8+v186 @ rax_v30*8]");
				if (0 == (nint)typeof(UIVisualBase))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v179 @ r8_v12 (System.Boolean)+438] (should have been resolved before IL gen)");
					object obj4 = default;
					if (obj4 != null)
					{
						a_child.Activate();
					}
				}
			}
		}
		List<UIBehaviour>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			UIBehaviour uIBehaviour = null;
			throw new NullReferenceException();
		}
	}

	public void ReturnPooledChild<T>(T a_prefab, T a_component) where T : UIBehaviour
	{
		//IL_0033: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		bool flag = (nint)0 != 0;
		UIMenuController uIMenuController = this;
		if (!flag)
		{
			uIMenuController = (UIMenuController)0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180083F50");
		PoolManager poolManager = default;
		PrefabPool<T> poolForPrefab = poolManager.GetPoolForPrefab(a_prefab);
		poolForPrefab.Return(a_component);
		ReturnChild(a_component);
	}

	public void ReturnPooledChild<T>(T a_component) where T : UIBehaviour
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180004FE0");
		ReturnChild(a_component);
	}

	public unsafe void ReturnChild<T>(T a_component) where T : UIBehaviour
	{
		//IL_001b: Expected I, but got Obj
		//IL_0041: Expected I, but got Obj
		//IL_0049: Expected I, but got Obj
		//IL_0059: Expected Obj, but got I
		//IL_0095: Expected Obj, but got I
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Expected Obj, but got Unknown
		//IL_011c: Expected Obj, but got I4
		//IL_0127: Expected Obj, but got I4
		//IL_0331: Expected VT, but got Ref
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Expected Obj, but got Unknown
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e6: Expected Obj, but got Unknown
		//IL_01c8: Expected I, but got Obj
		//IL_01ee: Expected I, but got Obj
		//IL_01f6: Expected I, but got Obj
		//IL_0206: Expected Obj, but got I
		//IL_0242: Expected Obj, but got I
		a_component.Deactivate(a_saveDesiredState: false);
		nint num = (nint)a_component;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v186 @ rdx_v4 (Il2CppClass<T>)+358] (should have been resolved before IL gen)");
		a_component.ClearParent();
		nint num2 = (nint)typeof(UIVisualBase);
		nint num3 = (nint)a_component;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ rdx_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ r8_v4 (Il2CppClass<T>)+130]");
		nint num4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ rdx_v7 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
		if (num4 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ r8_v4 (Il2CppClass<T>)+C8]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v250 @ rax_v50+FFFFFFF8+v197 @ rax_v10*8]");
			if (0 == (nint)typeof(UIVisualBase))
			{
				_ = 0;
			}
		}
		nint num5 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ rbx_v3 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
		}
		GameObject gameObject = a_component.gameObject;
		UIBehaviour[] componentsInChildren = gameObject.GetComponentsInChildren<UIBehaviour>(includeInactive: true);
		object obj3 = componentsInChildren + 32;
		object obj4 = 0;
		object obj5 = 0;
		while ((nint)obj5 < componentsInChildren.Length)
		{
			object obj6 = obj3;
			bool flag;
			if (obj3 != null)
			{
				object obj7 = obj3 - (object)a_component;
				flag = obj7 == null;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_component @ rdx (T)+10]");
				flag = (nint)0 == 0;
			}
			if (!flag && ((HashSet<object>)(object)m_children).Contains(obj3))
			{
				((UIBehaviour)obj3).Deactivate(false);
				nint num6 = (nint)obj6;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v629 @ rdx_v19 (Il2CppClass<System.Object>)+358] (should have been resolved before IL gen)");
				((UIBehaviour)obj3).ClearParent();
				nint num7 = (nint)typeof(UIVisualBase);
				nint num8 = (nint)obj6;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rdx_v22 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
				object obj8 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r8_v16 (Il2CppClass<System.Object>)+130]");
				nint num9 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rdx_v22 (Il2CppClass<Core.UI.UIVisualBase>)+130]");
				if (num9 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r8_v16 (Il2CppClass<System.Object>)+C8]");
					object obj9 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v650 @ rax_v42+FFFFFFF8+v636 @ rax_v35*8]");
					if (0 == (nint)typeof(UIVisualBase))
					{
						_ = 0;
					}
				}
				if (!((HashSet<object>)(object)m_children).Remove(obj3))
				{
					string a_message = $"Unable to find child {obj3} on {this} when removing {a_component}";
					Log.Error(a_message);
				}
			}
			obj4++;
			obj3 += 8;
			obj5 = obj4;
		}
		if (!((HashSet<object>)(object)m_children).Remove((object)a_component))
		{
			System.ParamsArray paramsArray = new System.ParamsArray(a_component, this);
			object obj10 = default;
			string a_message2 = string.FormatHelper((IFormatProvider)null, "Unable to find child {0} on {1}", (System.ParamsArray)(&obj10));
			Log.Error(a_message2);
		}
	}

	public void ReturnAllChildren<T>(T a_prefab, ref List<T> a_list) where T : UIBehaviour
	{
		//IL_0005: Expected I, but got Obj
		//IL_00d6: Expected Obj, but got I
		//IL_0106: Expected I, but got Obj
		//IL_003d: Expected Obj, but got I
		//IL_00b4: Expected Obj, but got I
		nint num = (nint)this;
		if (a_list != null)
		{
			object obj2 = default;
			while (true)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v114 @ stack_20_v3+38]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18277B500");
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v114 @ stack_20_v3+38]");
					object obj3 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181412130");
					continue;
				}
				break;
			}
			num = (nint)a_list;
			if (a_list != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rcx_v2 (Il2CppMethodInfo)+1C]");
				_ = (nint)0 + (nint)1;
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rcx_v2 (Il2CppMethodInfo)+18]");
				if ((nint)0 > (nint)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rcx_v2 (Il2CppMethodInfo)+10]");
					nint num2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rcx_v2 (Il2CppMethodInfo)+18]");
					Array.Clear((Array)num2, 0, 0);
				}
				return;
			}
		}
		throw new NullReferenceException();
	}

	public void ReturnAllChildren<T>(TrackedPrefabPool<T> a_pool) where T : UIBehaviour
	{
		//IL_0037: Expected Obj, but got I
		//IL_0055: Expected Obj, but got I
		//IL_00d2: Expected Obj, but got I
		//IL_006f: Expected Obj, but got I
		//IL_0089: Expected Obj, but got I
		//IL_0099: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_pool @ rdx (Thunderlib.Pooling.TrackedPrefabPool`1<T>)+30]");
		IEnumerable<object> enumerable = (IEnumerable<object>)0;
		List<object> list = default;
		int size = list._size;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_pool @ rdx (Thunderlib.Pooling.TrackedPrefabPool`1<T>)+30]");
		list.InsertRange(size, (IEnumerable<object>)0);
		object obj2 = default;
		while (true)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v249 @ stack_18_v3+38]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18277B500");
			if (obj2 == null)
			{
				break;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v249 @ stack_18_v3+38]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181CA6FF0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v249 @ stack_18_v3+38]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v357 @ r8_v11+80]");
			enumerable = (IEnumerable<object>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181411C80");
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1811881E0");
	}

	public UIMenuController()
	{
		HashSet<UIBehaviour> children = (HashSet<UIBehaviour>)(object)new HashSet<object>();
		m_children = children;
		base..ctor();
	}
}
