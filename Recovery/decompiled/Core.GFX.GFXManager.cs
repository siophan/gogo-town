using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Cameras;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Core.GFX;

public class GFXManager : SingletonManager<GFXManager>
{
	public class GFXSyncTimer
	{
		public long m_globalFrame;

		private readonly Dictionary<int, int> m_frameSync;

		private readonly List<int> m_keys;

		public void TickTimer()
		{
			//IL_000e: Expected Obj, but got I4
			//IL_0017: Expected Obj, but got I4
			//IL_0020: Expected Obj, but got I4
			//IL_0085: Expected Obj, but got I
			//IL_0260: Expected Obj, but got I
			//IL_0121: Expected Obj, but got I
			//IL_0159: Expected Obj, but got I4
			//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
			//IL_02b8: Expected Obj, but got Unknown
			//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_02c6: Expected Obj, but got Unknown
			long globalFrame = m_globalFrame + 1;
			m_globalFrame = globalFrame;
			List<int> keys = m_keys;
			if (m_keys != null)
			{
				object obj = 0;
				object obj2 = 32;
				object obj3 = 0;
				object key = default;
				while (true)
				{
					object obj4 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rax_v13 (System.Collections.Generic.List`1<System.Int32>)+18]");
					if ((nint)obj4 < 0)
					{
						List<int> keys2 = m_keys;
						if (m_keys == null)
						{
							break;
						}
						object obj5 = obj;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ rax_v14 (System.Collections.Generic.List`1<System.Int32>)+18]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ rax_v14 (System.Collections.Generic.List`1<System.Int32>)+10]");
							object obj6 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ rax_v14 (System.Collections.Generic.List`1<System.Int32>)+10]");
							if ((nint)0 == 0)
							{
								break;
							}
							Dictionary<int, int> frameSync = m_frameSync;
							if (m_frameSync == null)
							{
								break;
							}
							Dictionary<int, int> frameSync2 = m_frameSync;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ r15_v6+v97 @ rcx_v13]");
							int num = frameSync2.FindEntry(0);
							bool flag = num < 0;
							nint num2 = 0;
							if (!flag)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rdi_v7 (System.Collections.Generic.Dictionary`2<System.Int32, System.Int32>)+18]");
								object obj7 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rdi_v7 (System.Collections.Generic.Dictionary`2<System.Int32, System.Int32>)+18]");
								bool flag2 = (nint)0 == 0;
								num2 = 0;
								if (flag2)
								{
									break;
								}
								object obj8 = num + num;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ rcx_v15+2C+v93 @ rax_v18*8]");
								int num3 = (int)((nint)0 + (nint)1);
								bool flag3 = m_frameSync == null;
								num2 = 0;
								if (flag3)
								{
									break;
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ r15_v6+v97 @ rcx_v13]");
								bool flag4 = (nint)num3 == 0;
								int num4 = 0;
								if (!flag4)
								{
									num4 = num3;
								}
								Dictionary<int, int> frameSync3 = m_frameSync;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ r15_v6+v97 @ rcx_v13]");
								bool flag5 = frameSync3.TryInsert(0, num4, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
								keys = m_keys;
								obj++;
								obj2 += 4;
								bool flag6 = m_keys == null;
								System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.OverwriteExisting;
								num2 = num4;
								if (flag6)
								{
									break;
								}
								insertionBehavior = System.Collections.Generic.InsertionBehavior.OverwriteExisting;
								num2 = num4;
								obj3 = obj;
								continue;
							}
							int num5 = ((Dictionary<int, int>)0).FindEntry(14);
							Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
							System.ThrowHelper.ThrowKeyNotFoundException(key);
							throw new IndexOutOfRangeException();
						}
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						return;
					}
					return;
				}
			}
			throw new NullReferenceException();
		}

		private int EnsureIndex(int hz)
		{
			//IL_009a: Expected I4, but got I8
			//IL_0045: Expected Obj, but got I
			//IL_00ed: Expected Obj, but got I
			//IL_01a1: Expected I4, but got Obj
			//IL_0146: Expected Obj, but got I
			//IL_007e: Expected Obj, but got I4
			Dictionary<int, int> frameSync = m_frameSync;
			int num = m_frameSync.FindEntry(hz);
			if (num >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v37 @ rdi_v1 (System.Collections.Generic.Dictionary`2<System.Int32, System.Int32>)+18]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ rcx_v8+18]");
				if ((nint)num < (nint)0)
				{
					object obj2 = num + num;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ rcx_v8+2C+v199 @ rax_v19*8]");
					return 0;
				}
			}
			else
			{
				int num2 = (int)(m_globalFrame % hz);
				bool flag = m_frameSync.TryInsert(hz, num2, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
				List<int> keys = m_keys;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+1C]");
				_ = (nint)0 + (nint)1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r8_v8+18]");
				if (num3 >= 0)
				{
					keys.AddWithResize(hz);
					return num2;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
				object obj4 = (nint)0 + (nint)1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r8_v8+18]");
				if (num4 < 0)
				{
					return num2;
				}
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (int)ex;
		}

		public bool IsModulusCycle(string name, int hz)
		{
			int num = EnsureIndex(hz);
			return num == 0;
		}

		public bool IsAlignedIndexToCycle(string name, int hz, int idx)
		{
			//IL_001b: Expected Obj, but got I4
			int num = EnsureIndex(hz);
			object obj = num - idx;
			return obj == null;
		}

		public bool IsModulusCycleOffset(string name, int hz, int offset)
		{
			//IL_00a2: Expected Obj, but got I8
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00af: Expected I4, but got Unknown
			//IL_0045: Expected Obj, but got I
			//IL_0102: Expected Obj, but got I
			//IL_01c6: Expected I4, but got Obj
			//IL_0163: Expected Obj, but got I
			//IL_007e: Expected Obj, but got I4
			Dictionary<int, int> frameSync = m_frameSync;
			int num = m_frameSync.FindEntry(hz);
			int num2;
			if (num >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, System.Int32>)+18]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rcx_v9+18]");
				if ((nint)num >= (nint)0)
				{
					goto IL_01b8;
				}
				object obj2 = num + num;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rcx_v9+2C+v203 @ rax_v20*8]");
				num2 = 0;
			}
			else
			{
				object obj3 = m_globalFrame + offset;
				int num3 = obj3 % hz;
				bool flag = m_frameSync.TryInsert(hz, num3, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
				List<int> keys = m_keys;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+1C]");
				_ = (nint)0 + (nint)1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+10]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ r8_v9+18]");
				if (num4 >= 0)
				{
					keys.AddWithResize(hz);
					num2 = num3;
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+18]");
					object obj5 = (nint)0 + (nint)1;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+18]");
					nint num5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ r8_v9+18]");
					if (num5 >= 0)
					{
						goto IL_01b8;
					}
					num2 = num3;
				}
			}
			return num2 == 0;
			IL_01b8:
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (byte)(int)ex != 0;
		}

		private int SeedForFrequency(int hz, int offset = 0)
		{
			//IL_000f: Expected Obj, but got I8
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Expected I4, but got Unknown
			object obj = m_globalFrame + offset;
			return obj % hz;
		}

		public int GetCurrentIndex(int hz)
		{
			//IL_009a: Expected I4, but got I8
			//IL_0045: Expected Obj, but got I
			//IL_00ed: Expected Obj, but got I
			//IL_01a1: Expected I4, but got Obj
			//IL_0146: Expected Obj, but got I
			//IL_007e: Expected Obj, but got I4
			Dictionary<int, int> frameSync = m_frameSync;
			int num = m_frameSync.FindEntry(hz);
			if (num >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v37 @ rdi_v1 (System.Collections.Generic.Dictionary`2<System.Int32, System.Int32>)+18]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ rcx_v8+18]");
				if ((nint)num < (nint)0)
				{
					object obj2 = num + num;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ rcx_v8+2C+v199 @ rax_v19*8]");
					return 0;
				}
			}
			else
			{
				int num2 = (int)(m_globalFrame % hz);
				bool flag = m_frameSync.TryInsert(hz, num2, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
				List<int> keys = m_keys;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+1C]");
				_ = (nint)0 + (nint)1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r8_v8+18]");
				if (num3 >= 0)
				{
					keys.AddWithResize(hz);
					return num2;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
				object obj4 = (nint)0 + (nint)1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r8_v8+18]");
				if (num4 < 0)
				{
					return num2;
				}
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (int)ex;
		}

		public GFXSyncTimer()
		{
			//IL_004d: Expected I, but got Obj
			Dictionary<int, int> dictionary = null;
			int num = dictionary.Initialize(16);
			EqualityComparer<int> equalityComparer = EqualityComparer<int>.Default;
			if (equalityComparer != null)
			{
				_ = 0;
			}
			m_frameSync = dictionary;
			List<int> keys = null;
			nint num2 = unchecked((nint)null);
			m_keys = keys;
		}
	}

	public enum EScreenMode
	{
		FULL_SCREEN,
		WINDOWED,
		FULL_SCREEN_WINDOW
	}

	public enum EShadowQuality
	{
		OFF,
		LOW,
		MEDIUM,
		HIGH,
		ULTRA
	}

	public enum ELODQuality
	{
		LOW,
		MEDIUM,
		HIGH,
		ULTRA
	}

	public enum ELightingQuality
	{
		LOW,
		MEDIUM,
		HIGH,
		ULTRA
	}

	public enum EAAMode
	{
		OFF,
		LOW,
		MEDIUM,
		HIGH
	}

	public enum ESSBNMode
	{
		OFF,
		DS_LOW,
		DS_HIGH,
		FR_HIGH,
		FR_ULTRA
	}

	public enum EFrameRateMode
	{
		UNCAPPED,
		DISPLAY_LIMITED,
		VSYNC
	}

	public enum EWildlife
	{
		DISABLED,
		MIN,
		NORMAL,
		MORE1,
		MORE2,
		MORE3
	}

	public enum EThoughtBubbles
	{
		DISABLED,
		NEGATIVES,
		POSITIVES,
		ALL
	}

	public class SSBNOptions
	{
		public bool bEnabled;

		public bool bDownsampled;

		public SSBNSettings.AOSampleOption sampleType;

		public float radiiScaler = 0.5f;
	}

	private sealed class <DoPreloadInternal>d__11(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public GFXManager <>4__this;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_0014: Expected I4, but got I8
			//IL_0353: Expected I4, but got I8
			//IL_021e: Expected Obj, but got I4
			//IL_0388: Expected F4, but got Obj
			//IL_03b7: Expected Obj, but got I4
			//IL_0415: Expected Obj, but got I4
			if (<>1__state == 0)
			{
				<>1__state = -1;
				Action<EOptionsKeys> a_callback = <>4__this.OnResolutionChange;
				GameOptions.AddEventListener(EOptionsKeys.resolution, a_callback);
				Action<EOptionsKeys> a_callback2 = <>4__this.OnResolutionChange;
				GameOptions.AddEventListener(EOptionsKeys.screen_mode, a_callback2);
				Action<EOptionsKeys> a_callback3 = <>4__this.OnFrameRateChange;
				GameOptions.AddEventListener(EOptionsKeys.vsync_mode, a_callback3);
				Action<EOptionsKeys> a_callback4 = <>4__this.OnAAChange;
				GameOptions.AddEventListener(EOptionsKeys.antialiasing, a_callback4);
				Action<EOptionsKeys> a_callback5 = <>4__this.OnLODChange;
				GameOptions.AddEventListener(EOptionsKeys.lodquality, a_callback5);
				Action<EOptionsKeys> a_callback6 = <>4__this.OnShadowChange;
				GameOptions.AddEventListener(EOptionsKeys.shadowquality, a_callback6);
				Action<EOptionsKeys> a_callback7 = <>4__this.OnLightingChange;
				GameOptions.AddEventListener(EOptionsKeys.lightingquality, a_callback7);
				Action<EOptionsKeys> a_callback8 = <>4__this.OnSSBNChange;
				GameOptions.AddEventListener(EOptionsKeys.SSBNquality, a_callback8);
				bool flag = (object)<>4__this == null;
				<>4__this.OnResolutionChange(EOptionsKeys.resolution);
				<>4__this.OnFrameRateChange(EOptionsKeys.vsync_mode);
				PlatformOptions options = GameOptions.Options;
				bool flag2 = options == null;
				int option = options.GetOption(EOptionsKeys.lodquality, 2);
				bool flag3 = option == 0;
				float num;
				if (!flag3)
				{
					object obj = option - 1;
					if (!flag3)
					{
						if ((nint)obj != 1)
						{
							QualitySettings.lodBias = (float)options;
							num = 4f;
							goto IL_0278;
						}
						num = 1f;
					}
					else
					{
						num = 0.5f;
					}
				}
				else
				{
					num = 0.2f;
				}
				QualitySettings.lodBias = num;
				goto IL_0278;
			}
			if (<>1__state == 1)
			{
				<>1__state = -1;
			}
			return false;
			IL_0278:
			<>4__this.OnShadowChange(EOptionsKeys.shadowquality);
			<>4__this.OnLightingChange(EOptionsKeys.lightingquality);
			PlatformOptions options2 = GameOptions.Options;
			bool flag4 = options2 == null;
			int option2 = options2.GetOption(EOptionsKeys.antialiasing, 3);
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
			CameraManager cameraManager = default;
			bool flag5 = (object)cameraManager == null;
			cameraManager.UpdateAAMode();
			object obj2 = option2 - 2;
			bool value = obj2 == null;
			GlobalKeyword keyword = default;
			Shader.SetKeywordFast_Injected(ref keyword, value);
			object obj3 = option2 - 3;
			bool value2 = obj3 == null;
			GlobalKeyword keyword2 = default;
			Shader.SetKeywordFast_Injected(ref keyword2, value2);
			<>4__this.OnSSBNChange(EOptionsKeys.SSBNquality);
			<>2__current = null;
			<>1__state = 1;
			return true;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}
	}

	private readonly Dictionary<Type, ScriptableRendererFeature> m_featureCache;

	private GFXSyncTimer m_gfxSyncTimer;

	private static Vector2Int[] m_cachedResolutionArray;

	private static readonly int MIN_RES_WIDTH = 1024;

	private static readonly int MIN_RES_HEIGHT = 720;

	private static GlobalKeyword s_lightQualityLowKW;

	private static GlobalKeyword s_lightQualityMediumKW;

	private static GlobalKeyword s_lightQualityHighKW;

	private static GlobalKeyword s_lightQualityUltraKW;

	private static GlobalKeyword s_AAQualityMediumKW;

	private static GlobalKeyword s_AAQualityHighKW;

	private SSBNOptions m_ssbnOptions;

	public GFXSyncTimer SyncTimer => m_gfxSyncTimer;

	public Dictionary<Type, ScriptableRendererFeature> AllRenderFeatures => m_featureCache;

	public override void OnGameExitInternal()
	{
	}

	protected override void InitInternal()
	{
		//IL_0154: Expected VT, but got I4
		//IL_008f: Expected VT, but got I4
		//IL_00bb: Expected VT, but got I4
		//IL_00e7: Expected VT, but got I4
		//IL_0113: Expected VT, but got I4
		//IL_013f: Expected VT, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		GFXManager instance = default;
		SingletonManager<GFXManager>.Instance = instance;
		m_featureCache.Clear();
		GFXSyncTimer gfxSyncTimer = new GFXSyncTimer();
		m_gfxSyncTimer = gfxSyncTimer;
		GlobalKeyword.CreateGlobalKeyword("AAQUALITY_MEDIUM");
		GlobalKeyword globalKeyword = new GlobalKeyword("AAQUALITY_MEDIUM");
		s_AAQualityMediumKW = (GlobalKeyword)0;
		GlobalKeyword.CreateGlobalKeyword("AAQUALITY_HIGH");
		globalKeyword = new GlobalKeyword("AAQUALITY_HIGH");
		s_AAQualityHighKW = (GlobalKeyword)0;
		GlobalKeyword.CreateGlobalKeyword("LIGHTQUALITY_LOW");
		globalKeyword = new GlobalKeyword("LIGHTQUALITY_LOW");
		s_lightQualityLowKW = (GlobalKeyword)0;
		GlobalKeyword.CreateGlobalKeyword("LIGHTQUALITY_MEDIUM");
		globalKeyword = new GlobalKeyword("LIGHTQUALITY_MEDIUM");
		s_lightQualityMediumKW = (GlobalKeyword)0;
		GlobalKeyword.CreateGlobalKeyword("LIGHTQUALITY_HIGH");
		globalKeyword = new GlobalKeyword("LIGHTQUALITY_HIGH");
		s_lightQualityHighKW = (GlobalKeyword)0;
		GlobalKeyword.CreateGlobalKeyword("LIGHTQUALITY_ULTRA");
		globalKeyword = new GlobalKeyword("LIGHTQUALITY_ULTRA");
		s_lightQualityUltraKW = (GlobalKeyword)0;
	}

	private void EnsureRenderPipeline(Camera a_camera)
	{
		//IL_001c: Expected Obj, but got I4
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected Obj, but got Unknown
		//IL_0118: Expected I, but got Obj
		//IL_0130: Expected Obj, but got I
		//IL_01a7: Expected I, but got Obj
		//IL_03eb: Expected I, but got Obj
		//IL_016d: Expected Obj, but got I
		//IL_01c2: Expected Obj, but got I4
		//IL_01c9: Expected I, but got Obj
		//IL_0205: Expected Obj, but got I
		//IL_021a: Expected Obj, but got I
		//IL_035f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Expected Obj, but got Unknown
		//IL_0261: Expected Obj, but got I
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Expected Obj, but got Unknown
		//IL_02ec: Expected I, but got Obj
		//IL_0334: Expected Obj, but got I
		Dictionary<Type, ScriptableRendererFeature> featureCache = m_featureCache;
		object obj = featureCache._count - featureCache._freeCount;
		if ((nint)obj > 0)
		{
			return;
		}
		UniversalAdditionalCameraData universalAdditionalCameraData = CameraExtensions.GetUniversalAdditionalCameraData(a_camera);
		ScriptableRenderer scriptableRenderer = universalAdditionalCameraData.scriptableRenderer;
		IntPtr intPtr = default;
		nint num3;
		if (scriptableRenderer != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
			object obj3 = default;
			object obj2 = obj3 + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			if ("rendererFeatures" == null)
			{
				goto IL_03c4;
			}
			object obj5 = default;
			object obj4 = obj5;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v536 @ rcx_v24+818] (should have been resolved before IL gen)");
			object obj7 = default;
			object obj6 = obj7;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v538 @ r9_v8+2E8] (should have been resolved before IL gen)");
			if (intPtr != (IntPtr)0)
			{
				nint num = (nint)typeof(List<ScriptableRendererFeature>);
				System.Collections.Generic.InsertionBehavior insertionBehavior = (System.Collections.Generic.InsertionBehavior)(nint)intPtr;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v555 @ r8_v13 (Il2CppClass<System.Collections.Generic.List`1<UnityEngine.Rendering.Universal.ScriptableRendererFeature>>)+130]");
				ScriptableRenderer scriptableRenderer2 = (ScriptableRenderer)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v654 @ r9_v13 (System.Collections.Generic.InsertionBehavior)+130]");
				nint num2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v555 @ r8_v13 (Il2CppClass<System.Collections.Generic.List`1<UnityEngine.Rendering.Universal.ScriptableRendererFeature>>)+130]");
				if (num2 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v654 @ r9_v13 (System.Collections.Generic.InsertionBehavior)+C8]");
					object obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v601 @ rcx_v49+FFFFFFF8+v557 @ rcx_v31 (UnityEngine.Rendering.Universal.ScriptableRenderer)*8]");
					bool flag = 0 == (nint)typeof(List<ScriptableRendererFeature>);
					num3 = 1;
					if (flag)
					{
						goto IL_03d7;
					}
				}
				num3 = unchecked((nint)null);
				goto IL_03d7;
			}
			goto IL_036e;
		}
		UnityEngine.Object a_context = null;
		object a_message = "ERROR: Could not retrieve ScriptableRenderer from primary camera";
		goto IL_0455;
		IL_03c4:
		ArgumentNullException ex = new ArgumentNullException("name");
		ex..ctor("name");
		throw ex;
		IL_0455:
		Log.Error(a_message, a_context);
		return;
		IL_036e:
		a_context = null;
		a_message = "ERROR: Could not retrieve render features list";
		goto IL_0455;
		IL_03d7:
		bool flag2 = num3 == 0;
		nint num4 = unchecked((nint)null);
		if (!flag2)
		{
			num4 = intPtr;
		}
		if (num4 != 0)
		{
			object obj9 = 32;
			nint num5 = unchecked((nint)null);
			object obj13 = default;
			object obj14 = default;
			while (true)
			{
				nint intPtr2 = num5;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rbp_v10 (Il2CppMethodInfo)+18]");
				if (intPtr2 >= 0)
				{
					return;
				}
				nint intPtr3 = num5;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rbp_v10 (Il2CppMethodInfo)+18]");
				if (intPtr3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rbp_v10 (Il2CppMethodInfo)+10]");
				object obj10 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rax_v36+v76 @ r14_v8]");
				UnityEngine.Object obj11 = (UnityEngine.Object)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rax_v36+v76 @ r14_v8]");
				if ((nint)0 != 0 && obj11.m_CachedPtr != (IntPtr)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rax_v36+v76 @ r14_v8]");
					string text = ((UnityEngine.Object)0).GetName();
					if (text != null && text._stringLength > 0)
					{
						object obj12 = obj11 + 32;
						Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
						if (obj13 != null)
						{
							nint num6 = (nint)obj13;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v845 @ rdx_v21 (Il2CppClass<System.Object>)+2F8] (should have been resolved before IL gen)");
							if (obj14 != null)
							{
								Dictionary<Type, ScriptableRendererFeature> featureCache2 = m_featureCache;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rax_v36+v76 @ r14_v8]");
								bool flag3 = ((Dictionary<object, object>)(object)featureCache2).TryInsert(obj13, (object)0, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
								System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.OverwriteExisting;
							}
						}
					}
				}
				num5++;
				obj9 += 8;
			}
			System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
			goto IL_03c4;
		}
		goto IL_036e;
	}

	public unsafe bool TryGetRendererFeature<T>(out T feature) where T : ScriptableRendererFeature
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected Obj, but got Unknown
		//IL_00af: Expected Obj, but got I
		//IL_00c6: Expected I, but got Obj
		//IL_00d1: Expected Obj, but got I
		//IL_0111: Expected Obj, but got I
		//IL_048a: Expected I4, but got Obj
		//IL_029b: Expected Obj, but got I
		//IL_0144: Expected Obj, but got I
		//IL_015e: Expected Obj, but got I4
		//IL_02a8: Expected I, but got Obj
		//IL_02b3: Expected Obj, but got I
		//IL_01ee: Expected Obj, but got I
		//IL_02db: Expected Obj, but got I
		//IL_022c: Expected Obj, but got I
		//IL_030e: Expected Obj, but got I
		//IL_0328: Expected Obj, but got I4
		//IL_03b8: Expected Obj, but got I
		//IL_03f6: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type key = default;
		ref T reference;
		if (!m_featureCache.TryGetValue(key, out var value))
		{
			reference = ref *(T*)null;
			return false;
		}
		Type type = (Type)0;
		ScriptableRendererFeature scriptableRendererFeature;
		if ((object)value == null)
		{
			scriptableRendererFeature = null;
		}
		else
		{
			nint num = (nint)value;
			if (!RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)(object)value))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v339 @ r15_v6 (Il2CppClass<UnityEngine.Rendering.Universal.ScriptableRendererFeature>)+136]");
				object obj3 = (nint)0 & (nint)0x10;
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rbx_v8 (System.Type)+118]");
					object obj4 = (nint)0 & (nint)0x20;
					bool flag = obj4 == null;
					object obj5 = !flag;
					if (obj5 == null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rbx_v8 (System.Type)+2A]");
						if ((nint)0 != 19)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rbx_v8 (System.Type)+2A]");
							if ((nint)0 != 30)
							{
								goto IL_0256;
							}
						}
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rbx_v8 (System.Type)+70]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rbx_v8 (System.Type)+70]");
						object obj6 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v570 @ rax_v35+28]");
						if ((nint)0 != 0)
						{
							ScriptableRendererFeature scriptableRendererFeature2 = value;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v570 @ rax_v35+28]");
							if (((Dictionary<Type, ScriptableRendererFeature>)(object)scriptableRendererFeature2).TryGetValue((Type)0, out value))
							{
								scriptableRendererFeature = value;
								goto IL_028d;
							}
						}
					}
					goto IL_0256;
				}
				goto IL_047c;
			}
			scriptableRendererFeature = value;
		}
		goto IL_028d;
		IL_04c4:
		throw new InvalidCastException();
		IL_028d:
		reference = ref *(T*)scriptableRendererFeature;
		Type type2 = (Type)0;
		if ((object)value != null)
		{
			nint num2 = (nint)value;
			if (!RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)(object)value))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ rbp_v7 (Il2CppClass<UnityEngine.Rendering.Universal.ScriptableRendererFeature>)+136]");
				object obj7 = (nint)0 & (nint)0x10;
				if (obj7 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rbx_v10 (System.Type)+118]");
					object obj8 = (nint)0 & (nint)0x20;
					bool flag2 = obj8 == null;
					object obj9 = !flag2;
					if (obj9 == null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rbx_v10 (System.Type)+2A]");
						if ((nint)0 != 19)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rbx_v10 (System.Type)+2A]");
							if ((nint)0 != 30)
							{
								goto IL_0408;
							}
						}
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rbx_v10 (System.Type)+70]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rbx_v10 (System.Type)+70]");
						object obj10 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v658 @ rax_v27+28]");
						if ((nint)0 != 0)
						{
							ScriptableRendererFeature scriptableRendererFeature3 = value;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v658 @ rax_v27+28]");
							if (((Dictionary<Type, ScriptableRendererFeature>)(object)scriptableRendererFeature3).TryGetValue((Type)0, out value))
							{
								goto IL_0444;
							}
						}
					}
					goto IL_0408;
				}
				goto IL_04c4;
			}
		}
		goto IL_0444;
		IL_0256:
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag3 = num3 != 0;
		scriptableRendererFeature = null;
		if (!flag3)
		{
			scriptableRendererFeature = value;
		}
		if ((object)scriptableRendererFeature != null)
		{
			goto IL_028d;
		}
		goto IL_047c;
		IL_0444:
		return true;
		IL_047c:
		InvalidCastException ex = new InvalidCastException();
		return (byte)(int)ex != 0;
		IL_0408:
		nint num4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag4 = num4 != 0;
		ScriptableRendererFeature scriptableRendererFeature4 = null;
		if (!flag4)
		{
			scriptableRendererFeature4 = value;
		}
		if ((object)scriptableRendererFeature4 != null)
		{
			goto IL_0444;
		}
		goto IL_04c4;
	}

	protected override IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__11 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	public void NotifyCameraCreated(Camera a_camera, PlayerCamera a_playerCamera)
	{
		EnsureRenderPipeline(a_camera);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
		CameraManager cameraManager = default;
		cameraManager.UpdateAAMode(a_camera);
	}

	public override void DoUpdate(float a_deltaTime)
	{
		base.DoUpdate(a_deltaTime);
		m_gfxSyncTimer.TickTimer();
	}

	protected override void PostInitInternal()
	{
		ApplyFrameRateMode(EFrameRateMode.UNCAPPED);
		OnFrameRateChange(EOptionsKeys.vsync_mode);
	}

	private void OnLODChange(EOptionsKeys obj)
	{
		//IL_0055: Expected Obj, but got I4
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.lodquality, 2);
		bool flag = option == 0;
		if (!flag)
		{
			object obj2 = option - 1;
			if (!flag)
			{
				if ((nint)obj2 != 1)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: Type: Il2CppMethodInfo (should have been resolved before IL gen)");
					/*Error: End of method reached without returning.*/;
				}
				QualitySettings.lodBias = 1f;
			}
			else
			{
				QualitySettings.lodBias = 0.5f;
			}
		}
		else
		{
			QualitySettings.lodBias = 0.2f;
		}
	}

	private void OnShadowChange(EOptionsKeys obj)
	{
		//IL_0046: Expected I, but got Obj
		//IL_019e: Expected F4, but got I4
		//IL_01ac: Expected I, but got Obj
		//IL_0079: Expected I, but got Obj
		//IL_0089: Expected Obj, but got I
		//IL_012d: Expected Obj, but got I4
		//IL_00c5: Expected Obj, but got I
		//IL_00f4: Expected Obj, but got I
		//IL_023f: Expected I, but got Obj
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Expected Obj, but got Unknown
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.shadowquality, 4);
		RenderPipelineAsset defaultRenderPipeline = GraphicsSettings.defaultRenderPipeline;
		nint num = (nint)typeof(UniversalRenderPipelineAsset);
		bool flag = (object)defaultRenderPipeline == null;
		nint num2 = 4;
		UniversalRenderPipelineAsset universalRenderPipelineAsset = null;
		if (!flag)
		{
			num2 = (nint)defaultRenderPipeline;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdx_v4 (Il2CppClass<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>)+130]");
			UniversalRenderPipelineAsset universalRenderPipelineAsset2 = (UniversalRenderPipelineAsset)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ r8_v5 (Il2CppClass<UnityEngine.Rendering.RenderPipelineAsset>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdx_v4 (Il2CppClass<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ r8_v5 (Il2CppClass<UnityEngine.Rendering.RenderPipelineAsset>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v189 @ rax_v29+FFFFFFF8+v188 @ rax_v28 (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)*8]");
				bool flag2 = 0 != (nint)typeof(UniversalRenderPipelineAsset);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdx_v4 (Il2CppClass<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>)+130]");
				universalRenderPipelineAsset = (UniversalRenderPipelineAsset)0;
				if (!flag2)
				{
					goto IL_0102;
				}
			}
			throw new InvalidCastException();
		}
		goto IL_0102;
		IL_0102:
		bool flag3 = option == 0;
		if (!flag3)
		{
			object obj3 = option - 1;
			if (!flag3)
			{
				object obj4 = obj3 - 1;
				if (!flag3)
				{
					if ((nint)obj4 != 1)
					{
						_ = 4096;
					}
					else
					{
						_ = 2048;
					}
					goto IL_0223;
				}
			}
			_ = 1024;
			goto IL_0223;
		}
		float num4 = 0f;
		nint num5 = (nint)typeof(UniversalRenderPipelineAsset);
		goto IL_020f;
		IL_020f:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800104B0");
		object obj5 = default;
		if (obj5 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v334 @ rax_v13+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800104B0");
				TimeOfDayManager timeOfDayManager = default;
				timeOfDayManager.UpdateShadowQuality();
			}
		}
		return;
		IL_0223:
		((UniversalRenderPipelineAsset)defaultRenderPipeline).shadowCascadeCount = 1;
		num4 = 25f;
		num2 = unchecked((nint)null);
		num5 = 1;
		universalRenderPipelineAsset = (UniversalRenderPipelineAsset)defaultRenderPipeline;
		goto IL_020f;
	}

	private void OnLightingChange(EOptionsKeys obj)
	{
		//IL_00a0: Expected Obj, but got I4
		//IL_0063: Expected Obj, but got I4
		//IL_00cf: Expected Obj, but got I4
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.lightingquality, 3);
		bool value = option == 0;
		GlobalKeyword keyword = default;
		Shader.SetKeywordFast_Injected(ref keyword, value);
		object obj2 = option - 1;
		bool value2 = obj2 == null;
		GlobalKeyword keyword2 = default;
		Shader.SetKeywordFast_Injected(ref keyword2, value2);
		object obj3 = option - 2;
		bool value3 = obj3 == null;
		Shader.SetKeywordFast_Injected(ref keyword, value3);
		object obj4 = option - 3;
		bool value4 = obj4 == null;
		Shader.SetKeywordFast_Injected(ref keyword2, value4);
	}

	public SSBNOptions GetSSBNOptions()
	{
		return m_ssbnOptions;
	}

	private void OnSSBNChange(EOptionsKeys obj)
	{
		//IL_0055: Expected Obj, but got I4
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Expected Obj, but got Unknown
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Expected Obj, but got Unknown
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.SSBNquality, 3);
		bool flag = option == 0;
		if (!flag)
		{
			object obj2 = option - 1;
			if (!flag)
			{
				object obj3 = obj2 - 1;
				if (!flag)
				{
					object obj4 = obj3 - 1;
					if (!flag)
					{
						if ((nint)obj4 == 1)
						{
							SSBNOptions ssbnOptions = m_ssbnOptions;
							ssbnOptions.bEnabled = true;
							SSBNOptions ssbnOptions2 = m_ssbnOptions;
							ssbnOptions2.bDownsampled = false;
							SSBNOptions ssbnOptions3 = m_ssbnOptions;
							ssbnOptions3.sampleType = SSBNSettings.AOSampleOption.High;
							SSBNOptions ssbnOptions4 = m_ssbnOptions;
							ssbnOptions4.radiiScaler = 1f;
						}
						return;
					}
					SSBNOptions ssbnOptions5 = m_ssbnOptions;
					ssbnOptions5.bEnabled = true;
					SSBNOptions ssbnOptions6 = m_ssbnOptions;
					ssbnOptions6.bDownsampled = false;
					SSBNOptions ssbnOptions7 = m_ssbnOptions;
					ssbnOptions7.sampleType = SSBNSettings.AOSampleOption.High;
				}
				else
				{
					SSBNOptions ssbnOptions8 = m_ssbnOptions;
					ssbnOptions8.bEnabled = true;
					SSBNOptions ssbnOptions9 = m_ssbnOptions;
					ssbnOptions9.bDownsampled = true;
					SSBNOptions ssbnOptions10 = m_ssbnOptions;
					ssbnOptions10.sampleType = SSBNSettings.AOSampleOption.High;
				}
				goto IL_0275;
			}
			SSBNOptions ssbnOptions11 = m_ssbnOptions;
			ssbnOptions11.bEnabled = true;
		}
		else
		{
			SSBNOptions ssbnOptions12 = m_ssbnOptions;
			ssbnOptions12.bEnabled = false;
		}
		SSBNOptions ssbnOptions13 = m_ssbnOptions;
		ssbnOptions13.bDownsampled = true;
		SSBNOptions ssbnOptions14 = m_ssbnOptions;
		ssbnOptions14.sampleType = SSBNSettings.AOSampleOption.Low;
		goto IL_0275;
		IL_0275:
		SSBNOptions ssbnOptions15 = m_ssbnOptions;
		ssbnOptions15.radiiScaler = 0.5f;
	}

	private void OnAAChange(EOptionsKeys obj)
	{
		//IL_005a: Expected Obj, but got I4
		//IL_0097: Expected Obj, but got I4
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.antialiasing, 3);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
		CameraManager cameraManager = default;
		cameraManager.UpdateAAMode();
		object obj2 = option - 2;
		bool value = obj2 == null;
		GlobalKeyword keyword = default;
		Shader.SetKeywordFast_Injected(ref keyword, value);
		object obj3 = option - 3;
		bool value2 = obj3 == null;
		GlobalKeyword keyword2 = default;
		Shader.SetKeywordFast_Injected(ref keyword2, value2);
	}

	private void OnFrameRateChange(EOptionsKeys obj)
	{
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.vsync_mode, 2);
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 58 Invalid \"Jump target not found in method: 0x180B35170\"");
		throw new NullReferenceException();
	}

	private void ApplyFrameRateMode(EFrameRateMode a_frameRateMode)
	{
		//IL_0013: Expected Obj, but got I4
		//IL_005c: Expected Obj, but got I
		//IL_004c: Expected Obj, but got I
		//IL_0096->IL0096: Incompatible stack heights: 1 vs 0
		QualitySettings.maxQueuedFrames = 2;
		bool flag = a_frameRateMode == EFrameRateMode.UNCAPPED;
		if (!flag)
		{
			object obj = a_frameRateMode - 1;
			if (!flag)
			{
				if ((nint)obj != 1)
				{
					return;
				}
				QualitySettings.vSyncCount = 1;
				object obj2 = 0;
				goto IL_00ab;
			}
			goto IL_00b5;
		}
		goto IL_00ce;
		IL_00ab:
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v280 @ rax_v5 (should have been resolved before IL gen)");
		goto IL_00b5;
		IL_00b5:
		QualitySettings.vSyncCount = 0;
		Screen.get_currentResolution_Injected(out Resolution _);
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"cvtsi2sd xmm6,rcx\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"cvtsi2sd xmm0,rax\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"divsd xmm6,xmm0\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180641F10");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180641F10");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v279 @ rax_v27 (should have been resolved before IL gen)");
		goto IL_00ce;
		IL_00ce:
		QualitySettings.vSyncCount = 0;
		if ((nint)0 == 0)
		{
			bool flag2 = (nint)0 == 0;
			return;
		}
		goto IL_00ab;
	}

	private unsafe void OnResolutionChange(EOptionsKeys obj)
	{
		//IL_01b0: Expected Obj, but got I4
		//IL_0190: Invalid comparison between VT and I
		//IL_0167: Expected VT, but got I4
		//IL_010d: Expected Obj, but got VT
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.resolution, 0);
		PlatformOptions options2 = GameOptions.Options;
		int option2 = options2.GetOption(EOptionsKeys.screen_mode, 0);
		Vector2Int[] resolutionArray = GetResolutionArray();
		if (option < 0 || option >= resolutionArray.Length)
		{
			return;
		}
		FullScreenMode fullScreenMode = option2 switch
		{
			1 => FullScreenMode.Windowed, 
			0 => FullScreenMode.ExclusiveFullScreen, 
			_ => FullScreenMode.FullScreenWindow, 
		};
		object obj2 = Screen.fullScreenMode;
		Screen.get_currentResolution_Injected(out Resolution ret);
		Resolution resolution = ret;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rax_v18 (UnityEngine.Vector2Int[])+20+v64 @ rax_v14 (System.Int32)*8]");
		int num = default;
		if (resolution == (Resolution)(object)0)
		{
			object obj3 = ret >> 32;
			if ((nint)obj3 == num && (nint)obj2 == (nint)fullScreenMode)
			{
				return;
			}
		}
		Screen.SetResolution((int)System.Runtime.CompilerServices.Unsafe.AsPointer(ref resolutionArray[option]), num, fullScreenMode, (RefreshRate)0);
	}

	public static Vector2Int[] GetResolutionArray()
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Expected Obj, but got Unknown
		//IL_0063: Expected I, but got Obj
		//IL_0069: Expected I, but got Obj
		//IL_02a2: Expected VT, but got I4
		//IL_02b0: Expected VT, but got I4
		//IL_02c3: Expected VT, but got I4
		//IL_02d1: Expected VT, but got I4
		//IL_033f: Expected I, but got Obj
		//IL_0362: Expected Obj, but got I
		//IL_0362: Expected Obj, but got I
		//IL_02e4: Expected VT, but got I4
		//IL_02f2: Expected VT, but got I4
		//IL_036f: Expected Obj, but got I
		//IL_0305: Expected VT, but got I4
		//IL_0115: Expected I, but got Obj
		//IL_0437: Expected Obj, but got I
		//IL_044c: Expected Obj, but got I
		//IL_0454: Unknown result type (might be due to invalid IL or missing references)
		//IL_0459: Expected Obj, but got Unknown
		//IL_04a2: Expected Obj, but got I
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Expected Obj, but got Unknown
		//IL_0127: Expected VT, but got I
		//IL_0230: Expected VT, but got I
		//IL_017c: Expected VT, but got I
		//IL_01cf: Expected I, but got Obj
		if (m_cachedResolutionArray != null)
		{
			Vector2Int[] cachedResolutionArray = m_cachedResolutionArray;
			if (cachedResolutionArray.Length != 0)
			{
				goto IL_03fe;
			}
		}
		List<Vector2Int> list = new List<Vector2Int>();
		Resolution[] resolutions = Screen.resolutions;
		object obj = resolutions + 36;
		nint num = unchecked((nint)null);
		nint num3;
		object obj7 = default;
		object obj9 = default;
		nint num4 = default;
		for (nint num2 = unchecked((nint)null); num2 < resolutions.Length; num++, obj += 16, num4 = num3, num2 = num)
		{
			if (num < resolutions.Length)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ r14_v6-4]");
				if ((nint)0 < (nint)MIN_RES_WIDTH)
				{
					if (num >= resolutions.Length)
					{
						goto IL_03b7;
					}
					bool flag = (nint)obj < MIN_RES_HEIGHT;
					num3 = num4;
					if (flag)
					{
						continue;
					}
				}
				nint num5 = 1;
				nint num6 = unchecked((nint)null);
				while (true)
				{
					nint num7 = num6;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v11 (System.Collections.Generic.List`1<UnityEngine.Vector2Int>)+18]");
					object obj2 = num7 - 0;
					nint num8 = num6;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v11 (System.Collections.Generic.List`1<UnityEngine.Vector2Int>)+18]");
					object obj3 = num8 ^ 0;
					object obj4 = num6 ^ obj2;
					object obj5 = obj3 & obj4;
					bool flag2 = (nint)obj5 < 0;
					bool flag3 = (nint)obj2 < 0;
					bool flag4 = flag3 != flag2;
					object obj6 = num5 & (flag4 ? 1 : 0);
					if (obj6 == null)
					{
						break;
					}
					list.Add((Vector2Int)num6);
					if (num < resolutions.Length)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ r14_v6-4]");
						if (obj7 != null)
						{
							goto IL_03c5;
						}
						list.Add((Vector2Int)num6);
						if (num < resolutions.Length)
						{
							object obj8 = obj9 >> 32;
							if (obj8 == obj)
							{
								num5 = unchecked((nint)null);
							}
							goto IL_03c5;
						}
					}
					goto IL_03b7;
					IL_03c5:
					num6++;
				}
				bool flag5 = num5 == 0;
				num3 = num4;
				if (flag5)
				{
					continue;
				}
				if (num < resolutions.Length)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ r14_v6-4]");
					list.Add((Vector2Int)0);
					num3 = 0;
					continue;
				}
			}
			goto IL_03b7;
			IL_03b7:
			return (Vector2Int[])(object)new IndexOutOfRangeException();
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v11 (System.Collections.Generic.List`1<UnityEngine.Vector2Int>)+18]");
		if ((nint)0 == 0)
		{
			list.Add((Vector2Int)1024);
			list.Add((Vector2Int)1280);
			list.Add((Vector2Int)1280);
			list.Add((Vector2Int)1600);
			list.Add((Vector2Int)1920);
			list.Add((Vector2Int)1920);
			list.Add((Vector2Int)2560);
			num4 = 0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v11 (System.Collections.Generic.List`1<UnityEngine.Vector2Int>)+18]");
		Array cachedResolutionArray2;
		if ((nint)0 != 0)
		{
			nint num9 = unchecked((nint)null);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v11 (System.Collections.Generic.List`1<UnityEngine.Vector2Int>)+10]");
			int length = default;
			Array.Copy((Array)0, 0, (Array)num9, 0, length);
			cachedResolutionArray2 = (Array)num9;
		}
		else
		{
			cachedResolutionArray2 = List<Vector2Int>.s_emptyArray;
		}
		m_cachedResolutionArray = (Vector2Int[])cachedResolutionArray2;
		goto IL_03fe;
		IL_03fe:
		return m_cachedResolutionArray;
	}

	public GFXManager()
	{
		Dictionary<Type, ScriptableRendererFeature> featureCache = new Dictionary<Type, ScriptableRendererFeature>();
		m_featureCache = featureCache;
		(m_ssbnOptions = new SSBNOptions()).radiiScaler = 0.5f;
		base..ctor();
	}
}
