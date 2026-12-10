using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Cameras;
using Core.Debugging;
using Core.Enviro;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Options;
using Core.Serialization;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using Core.Visuals;
using Cpp2ILInjected;
using Unity.Collections;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Bindings;

namespace Core.Audio;

public class AudioManager : SingletonManager<AudioManager>
{
	public class AudioObject
	{
		public AudioSource m_audioSource;

		public Transform m_transform;

		public AudioObject(AudioSource audioSourceRef)
		{
			m_audioSource = audioSourceRef;
			Transform transform = m_audioSource.transform;
			m_transform = transform;
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 118 Invalid \"Jump target not found in method: 0x180CEA630\"");
			throw new NullReferenceException();
		}

		public void Reset()
		{
			//IL_00af->IL0053: Incompatible stack heights: 1 vs 0
			//IL_00ff->IL0053: Incompatible stack heights: 2 vs 0
			AudioSource audioSource = m_audioSource;
			if ((object)m_audioSource != null)
			{
				bool flag = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
				AudioSource.Stop_Injected(((UnityEngine.Object)audioSource).m_CachedPtr, true);
				AudioSource audioSource2 = m_audioSource;
				if ((object)m_audioSource != null)
				{
					bool flag2 = ((UnityEngine.Object)audioSource2).m_CachedPtr == (IntPtr)0;
					AudioSource.set_resource_Injected(((UnityEngine.Object)audioSource2).m_CachedPtr, (IntPtr)0);
					if ((object)m_audioSource != null)
					{
						m_audioSource.enabled = false;
						return;
					}
				}
			}
			throw new NullReferenceException();
		}

		public void Stop()
		{
			AudioSource audioSource = m_audioSource;
			bool flag = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: Type: Il2CppMethodInfo (should have been resolved before IL gen)");
			Cpp2ILHelpers.NoteDecompilerIssue("Warning: Branch target not in ISIL to IL map: 43 ConditionalJump @-1, v51 @ ZF_v5 (System.Boolean) --- -1 Nop");
			/*Error: End of method reached without returning.*/;
		}
	}

	public abstract class AudioEvent
	{
		public AudioObject m_assignedAudioObject;

		protected bool m_IsAutoDuckingMusic;

		protected float m_fadeSpeed;

		protected bool m_IsFadeDirUp;

		protected AudioClip m_clip;

		protected float m_baseVolume;

		protected float m_modVolume;

		protected float m_basePitch;

		protected float m_modPitch;

		protected AudioMixerGroup m_outputAudioMixerGroup;

		protected bool m_pauseState;

		protected bool m_IsLooping;

		protected bool m_isVolumeAudible;

		protected float m_bestListenerPrevDist;

		protected Transform m_bestListener;

		protected bool m_preventDupes;

		public bool IsVolumeAudible => m_isVolumeAudible;

		public Transform BestListener => m_bestListener;

		public bool IsLooping()
		{
			return m_IsLooping;
		}

		public bool IsPaused()
		{
			return m_pauseState;
		}

		public bool IsPreventingDuplicates()
		{
			if (!m_preventDupes)
			{
				return false;
			}
			return !m_IsLooping;
		}

		public AudioClip GetClip()
		{
			return m_clip;
		}

		public virtual bool IsActivelyPlaying()
		{
			//IL_010d: Expected I4, but got Obj
			if (m_assignedAudioObject != null)
			{
				AudioObject assignedAudioObject = m_assignedAudioObject;
				if ((object)assignedAudioObject.m_audioSource != null)
				{
					if (!assignedAudioObject.m_audioSource.isActiveAndEnabled)
					{
						goto IL_00f9;
					}
					AudioObject assignedAudioObject2 = m_assignedAudioObject;
					if (m_assignedAudioObject != null && (object)assignedAudioObject2.m_audioSource != null)
					{
						if (assignedAudioObject2.m_audioSource.isPlaying)
						{
							return true;
						}
						return m_pauseState;
					}
				}
				NullReferenceException ex = new NullReferenceException();
				return (byte)(int)ex != 0;
			}
			goto IL_00f9;
			IL_00f9:
			return false;
		}

		public AudioEvent()
		{
			//IL_0005: Expected I, but got Obj
			//IL_004c: Expected Obj, but got I
			//IL_005c: Expected Obj, but got I
			nint num = (nint)this;
			m_fadeSpeed = -1f;
			m_baseVolume = 1f;
			m_modVolume = 1f;
			m_basePitch = 1f;
			m_modPitch = 1f;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Audio.AudioManager+AudioEvent>)+188]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Audio.AudioManager+AudioEvent>)+190]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
			/*Error: End of method reached without returning.*/;
		}

		protected virtual void Init()
		{
			m_bestListener = null;
		}

		public unsafe virtual void TickInternal(ref float a_autoDuckVol, float a_timeDelta, bool a_timeIsPaused, float a_mixPitch)
		{
			//IL_0020: Invalid comparison between F4 and I4
			//IL_0300: Invalid comparison between I4 and F4
			//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ce: Expected Obj, but got Unknown
			//IL_01d6: Invalid comparison between F4 and Obj
			//IL_034b: Expected F4, but got I4
			//IL_008c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Expected Obj, but got Unknown
			//IL_0099: Invalid comparison between F4 and Obj
			//IL_03fd: Expected Ref, but got F4
			//IL_0210: Invalid comparison between F4 and I4
			//IL_013c: Expected F4, but got I4
			//IL_00d3: Invalid comparison between F4 and I4
			float listenerDuckAttenuation = GetListenerDuckAttenuation();
			m_bestListenerPrevDist = 1f / 0f;
			if (m_fadeSpeed > 0f)
			{
				float num = a_timeDelta * m_fadeSpeed;
				if (!m_IsFadeDirUp)
				{
					float num2 = 0f - m_modVolume;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj = num2 & 0;
					float num5;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)num) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
					{
						float num3 = 0f - m_modVolume;
						if (!(num3 < 0f))
						{
							float num4 = 1f * num;
							num5 = num4 + m_modVolume;
						}
						else
						{
							float num6 = -1f * num;
							num5 = num6 + m_modVolume;
						}
					}
					else
					{
						num5 = 0f;
					}
					bool flag = m_assignedAudioObject == null;
					m_modVolume = num5;
					if (!flag)
					{
						AudioObject assignedAudioObject = m_assignedAudioObject;
						float volume = num5 * m_baseVolume;
						assignedAudioObject.m_audioSource.volume = volume;
					}
					if (!(0.0001f < m_modVolume))
					{
						m_isVolumeAudible = false;
						return;
					}
				}
				else
				{
					float num7 = 1f - m_modVolume;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj2 = num7 & 0;
					float num10;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)num) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj2))
					{
						float num8 = 1f - m_modVolume;
						if (!(num8 < 0f))
						{
							float num9 = 1f * num;
							num10 = num9 + m_modVolume;
						}
						else
						{
							float num11 = -1f * num;
							num10 = num11 + m_modVolume;
						}
					}
					else
					{
						num10 = 1f;
					}
					bool flag2 = m_assignedAudioObject == null;
					m_modVolume = num10;
					if (!flag2)
					{
						AudioObject assignedAudioObject2 = m_assignedAudioObject;
						float volume2 = num10 * m_baseVolume;
						assignedAudioObject2.m_audioSource.volume = volume2;
					}
					if (!(m_modVolume < 0.9999f))
					{
						m_fadeSpeed = -1f;
					}
				}
			}
			if (m_IsAutoDuckingMusic)
			{
				float num12 = m_modVolume * m_baseVolume;
				if (!(0f > num12))
				{
					if (num12 > 1f)
					{
						num12 = 1f;
					}
				}
				else
				{
					num12 = 0f;
				}
				object obj3 = default;
				float num13 = num12 * (float)obj3;
				float num14 = 1f - num13;
				float num15 = num14 * a_autoDuckVol;
				ref float reference = ref *(float*)num15;
			}
			m_isVolumeAudible = true;
		}

		public virtual void BindAudioObject(AudioObject a_audioObjectIn)
		{
			//IL_00c9: Expected I8, but got I4
			m_assignedAudioObject = a_audioObjectIn;
			AudioObject assignedAudioObject = m_assignedAudioObject;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18370AC40");
			assignedAudioObject.m_audioSource.time = 0f;
			float volume = m_modVolume * m_baseVolume;
			assignedAudioObject.m_audioSource.volume = volume;
			float pitch = m_modPitch * m_basePitch;
			assignedAudioObject.m_audioSource.pitch = pitch;
			assignedAudioObject.m_audioSource.spatialBlend = s_defaultSpatialBlend;
			assignedAudioObject.m_audioSource.dopplerLevel = 0f;
			assignedAudioObject.m_audioSource.maxDistance = s_defaultMaxDist;
			assignedAudioObject.m_audioSource.loop = m_IsLooping;
			assignedAudioObject.m_audioSource.enabled = true;
			AudioSource.PlayHelper(assignedAudioObject.m_audioSource, 0uL);
		}

		public abstract void CheckBestVirtualListener(int a_playerId, Vector3 a_lPos, Transform a_lTransform);

		public abstract bool CulledByListener();

		protected abstract bool IsWithinListenerRange();

		public abstract bool IsConsumed();

		public virtual void UpdateAssignedAudioObject()
		{
		}

		public void SetClip(AudioClip a_clip, float a_baseVolume)
		{
			m_clip = a_clip;
			m_baseVolume = a_baseVolume;
		}

		public void SetModVolumeImmediate(float a_volume)
		{
			bool flag = m_assignedAudioObject == null;
			m_modVolume = a_volume;
			if (!flag)
			{
				AudioObject assignedAudioObject = m_assignedAudioObject;
				float volume = a_volume * m_baseVolume;
				assignedAudioObject.m_audioSource.volume = volume;
			}
		}

		public void SetPitch(float a_pitch)
		{
			m_basePitch = a_pitch;
		}

		public void SetPitchImmediate(float a_pitch)
		{
			bool flag = m_assignedAudioObject == null;
			m_basePitch = a_pitch;
			if (!flag)
			{
				AudioObject assignedAudioObject = m_assignedAudioObject;
				float pitch = a_pitch * m_modPitch;
				assignedAudioObject.m_audioSource.pitch = pitch;
			}
		}

		public void FadeDownAndRemove(float fadeTime)
		{
			float fadeSpeed = 1f / fadeTime;
			m_IsFadeDirUp = false;
			m_fadeSpeed = fadeSpeed;
		}

		public void Remove(bool a_forceSoundObjectReset)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			AudioManager audioManager = default;
			audioManager.TerminateEvent(this);
		}

		public void FadeUp(float fadeTime)
		{
			float fadeSpeed = 1f / fadeTime;
			m_IsFadeDirUp = true;
			m_fadeSpeed = fadeSpeed;
		}

		public bool IsFadeDownPendingRemove()
		{
			//IL_000b: Invalid comparison between F4 and I4
			if (!(m_fadeSpeed > 0f))
			{
				return false;
			}
			return !m_IsFadeDirUp;
		}

		public bool IsVolumeSilent()
		{
			float num = m_modVolume * m_baseVolume;
			bool flag = 0.0001f < num;
			return !flag;
		}

		public void SetAutoDuck(bool a_set)
		{
			m_IsAutoDuckingMusic = a_set;
		}

		protected unsafe void ApplyAutoduck(ref float a_autoDuckVol, float a_listenerAtten)
		{
			//IL_003b: Invalid comparison between I4 and F4
			//IL_00b5: Expected F4, but got I4
			//IL_00f6: Expected Ref, but got F4
			//IL_00ab: Expected Ref, but got F4
			if (!m_IsAutoDuckingMusic)
			{
				return;
			}
			float num = m_modVolume * m_baseVolume;
			ref float reference;
			if (!(0f > num))
			{
				if (num > 1f)
				{
					float num2 = 1f * a_listenerAtten;
					float num3 = 1f - num2;
					float num4 = num3 * a_autoDuckVol;
					reference = ref *(float*)num4;
					return;
				}
			}
			else
			{
				num = 0f;
			}
			float num5 = num * a_listenerAtten;
			float num6 = 1f - num5;
			float num7 = num6 * a_autoDuckVol;
			reference = ref *(float*)num7;
		}

		protected virtual float GetListenerDuckAttenuation()
		{
			return 1f;
		}

		public void SetLooping(bool a_islooping)
		{
			m_IsLooping = a_islooping;
		}

		public void SetPreventDuplicates(bool a_set)
		{
			m_preventDupes = a_set;
		}
	}

	public class AudioEvent_Global : AudioEvent
	{
		public override void BindAudioObject(AudioObject a_audioObjectIn)
		{
			base.BindAudioObject(a_audioObjectIn);
			AudioObject assignedAudioObject = m_assignedAudioObject;
			assignedAudioObject.m_audioSource.spatialBlend = 0f;
			assignedAudioObject.m_audioSource.priority = s_audioPriorityGlobal;
		}

		public override bool IsConsumed()
		{
			//IL_0092: Invalid comparison between F4 and I4
			//IL_004b: Invalid comparison between F4 and I4
			if (!m_IsLooping)
			{
				if (!base.IsActivelyPlaying())
				{
					return true;
				}
				if (!(m_fadeSpeed > 0f) || m_IsFadeDirUp)
				{
					goto IL_0081;
				}
			}
			else if (!(m_fadeSpeed > 0f) || m_IsFadeDirUp)
			{
				goto IL_0081;
			}
			float num = m_modVolume * m_baseVolume;
			bool flag = 0.0001f < num;
			return !flag;
			IL_0081:
			return false;
		}

		public override void CheckBestVirtualListener(int a_playerId, Vector3 a_lPos, Transform a_lTransform)
		{
		}

		public override bool CulledByListener()
		{
			return !m_isVolumeAudible;
		}

		protected override bool IsWithinListenerRange()
		{
			return true;
		}

		public AudioEvent_Global()
		{
			//IL_0005: Expected I, but got Obj
			//IL_004c: Expected Obj, but got I
			//IL_005c: Expected Obj, but got I
			nint num = (nint)this;
			m_fadeSpeed = -1f;
			m_baseVolume = 1f;
			m_modVolume = 1f;
			m_basePitch = 1f;
			m_modPitch = 1f;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Audio.AudioManager+AudioEvent_Global>)+188]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Audio.AudioManager+AudioEvent_Global>)+190]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
			/*Error: End of method reached without returning.*/;
		}
	}

	public class AudioEvent_Positional : AudioEvent
	{
		private Transform m_followTransform;

		private Vector3 m_position;

		private float m_dopplerLevel;

		private float m_phaseOffset;

		private float m_distanceMul;

		public override bool IsActivelyPlaying()
		{
			//IL_010d: Expected I4, but got Obj
			if (m_assignedAudioObject != null)
			{
				AudioObject assignedAudioObject = m_assignedAudioObject;
				if ((object)assignedAudioObject.m_audioSource != null)
				{
					if (!assignedAudioObject.m_audioSource.isActiveAndEnabled)
					{
						goto IL_00f9;
					}
					AudioObject assignedAudioObject2 = m_assignedAudioObject;
					if (m_assignedAudioObject != null && (object)assignedAudioObject2.m_audioSource != null)
					{
						if (assignedAudioObject2.m_audioSource.isPlaying)
						{
							return true;
						}
						return m_pauseState;
					}
				}
				NullReferenceException ex = new NullReferenceException();
				return (byte)(int)ex != 0;
			}
			goto IL_00f9;
			IL_00f9:
			return false;
		}

		public override void BindAudioObject(AudioObject a_audioObjectIn)
		{
			base.BindAudioObject(a_audioObjectIn);
			AudioObject assignedAudioObject = m_assignedAudioObject;
			assignedAudioObject.m_audioSource.time = m_phaseOffset;
			assignedAudioObject.m_audioSource.dopplerLevel = m_dopplerLevel;
			float maxDistance = s_defaultMaxDist * m_distanceMul;
			assignedAudioObject.m_audioSource.maxDistance = maxDistance;
			int priority = ((!m_IsLooping) ? s_audioPriorityPositional : s_audioPriorityPositionalLooping);
			assignedAudioObject.m_audioSource.priority = priority;
		}

		public override void UpdateAssignedAudioObject()
		{
			//IL_0140: Expected I, but got Obj
			AudioObject assignedAudioObject = m_assignedAudioObject;
			if (m_assignedAudioObject != null)
			{
				Transform bestListener = m_bestListener;
				AudioObject transform = (AudioObject)(object)assignedAudioObject.m_transform;
				if ((object)m_bestListener != null)
				{
					bool flag = ((UnityEngine.Object)bestListener).m_CachedPtr == (IntPtr)0;
					Vector3 position = default;
					Transform.InverseTransformPoint_Injected(((UnityEngine.Object)bestListener).m_CachedPtr, ref position, out Vector3 _);
					bool flag2 = (object)assignedAudioObject.m_transform == null;
					bool flag3 = (object)transform.m_audioSource == null;
					Vector3 value = default;
					Transform.set_position_Injected((IntPtr)transform.m_audioSource, ref value);
					AudioObject assignedAudioObject2 = m_assignedAudioObject;
					bool flag4 = m_assignedAudioObject == null;
					bool flag5 = (object)assignedAudioObject2.m_audioSource == null;
					float pitch = m_modPitch * m_basePitch;
					assignedAudioObject2.m_audioSource.pitch = pitch;
					return;
				}
			}
			throw new NullReferenceException();
		}

		private unsafe Vector3 GetPosActual()
		{
			//IL_000f: Expected F4, but got VT
			//IL_000a: Expected native int or pointer, but got VT
			//IL_0024: Expected F4, but got I
			//IL_001f: Expected native int or pointer, but got VT
			Vector3 vector = default;
			((Vector3*)(nint)vector)->x = (float)m_position;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Audio.AudioManager+AudioEvent_Positional)+70]");
			((Vector3*)(nint)vector)->z = 0f;
			return vector;
		}

		public override void CheckBestVirtualListener(int a_playerId, Vector3 a_lPos, Transform a_lTransform)
		{
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Expected Obj, but got Unknown
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Expected Obj, but got Unknown
			float num = (float)m_position - a_lPos.x;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager+AudioEvent_Positional)+70]");
			object obj = 0 - a_lPos.z;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager+AudioEvent_Positional)+6C]");
			object obj3 = default;
			object obj2 = 0 - obj3;
			object obj4 = obj2 * obj2;
			float num2 = num * num;
			object obj5 = obj * obj;
			float num3 = (float)obj4 + num2;
			float num4 = num3 + (float)obj5;
			if (m_bestListenerPrevDist > num4)
			{
				m_bestListenerPrevDist = num4;
				m_bestListener = a_lTransform;
			}
		}

		public override bool CulledByListener()
		{
			if (m_isVolumeAudible)
			{
				Transform bestListener = m_bestListener;
				if ((object)m_bestListener != null && ((UnityEngine.Object)bestListener).m_CachedPtr != (IntPtr)0)
				{
					bool flag = IsWithinListenerRange();
					return !flag;
				}
			}
			return true;
		}

		protected override bool IsWithinListenerRange()
		{
			//IL_0050: Invalid comparison between F4 and I4
			float num = m_distanceMul * s_defaultMaxDist;
			float num2 = num * num;
			bool flag = num2 < m_bestListenerPrevDist;
			float num3 = num2 - m_bestListenerPrevDist;
			bool flag2 = num3 == 0f;
			bool flag3 = !flag;
			bool flag4 = !flag2;
			return flag4 & flag3;
		}

		protected override float GetListenerDuckAttenuation()
		{
			//IL_010c: Expected F4, but got I4
			//IL_015f: Invalid comparison between I4 and F4
			//IL_0046: Invalid comparison between I4 and F4
			//IL_00a3: Invalid comparison between I4 and F4
			//IL_006d: Expected F4, but got I4
			//IL_00fe: Expected F4, but got I4
			Transform bestListener = m_bestListener;
			if ((object)m_bestListener != null && ((UnityEngine.Object)bestListener).m_CachedPtr != (IntPtr)0)
			{
				float num = s_defaultMaxDist * m_distanceMul;
				if (0f < num)
				{
					float num2;
					if (!(0f > m_bestListenerPrevDist))
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"sqrtss xmm0,xmm1\"");
						num2 = 0f;
					}
					else
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180574CF0");
						num2 = m_bestListenerPrevDist;
					}
					float num3 = num2 / num;
					if (!(0f > num3))
					{
						if (num3 > 1f)
						{
							return 1f - 1f;
						}
					}
					else
					{
						num3 = 0f;
					}
					return 1f - num3;
				}
			}
			return 0f;
		}

		protected override void Init()
		{
			m_bestListener = null;
			m_dopplerLevel = 0f;
			m_distanceMul = 1f;
		}

		public void SetDoppler(float a_level)
		{
			m_dopplerLevel = a_level;
		}

		public void SetPhaseOffset(float a_timeInSeconds)
		{
			m_phaseOffset = a_timeInSeconds;
		}

		public void SetPos(Vector3 a_pos)
		{
			//IL_000f: Expected VT, but got F4
			m_position = (Vector3)a_pos.x;
			_ = a_pos.z;
		}

		public void SetDistance(float a_distanceMul)
		{
			m_distanceMul = a_distanceMul;
		}

		public void SetTransformFollow(Transform a_followTransform)
		{
			m_followTransform = a_followTransform;
		}

		public override void TickInternal(ref float a_autoDuckVol, float a_timeDelta, bool a_timeIsPaused, float a_mixPitch)
		{
			//IL_0201->IL0194: Incompatible stack heights: 1 vs 0
			float a_mixPitch2 = default;
			base.TickInternal(ref a_autoDuckVol, a_timeDelta, a_timeIsPaused, a_mixPitch2);
			if (!m_isVolumeAudible)
			{
				return;
			}
			Transform followTransform = m_followTransform;
			if ((object)m_followTransform != null && ((UnityEngine.Object)followTransform).m_CachedPtr != (IntPtr)0)
			{
				Transform followTransform2 = m_followTransform;
				if ((object)m_followTransform == null)
				{
					goto IL_0133;
				}
				bool flag = ((UnityEngine.Object)followTransform2).m_CachedPtr == (IntPtr)0;
				Transform.get_position_Injected(((UnityEngine.Object)followTransform2).m_CachedPtr, out Vector3 ret);
				m_position = ret;
				_ = 0;
			}
			float modPitch = default;
			m_modPitch = modPitch;
			if (m_pauseState != a_timeIsPaused)
			{
				bool flag2 = m_assignedAudioObject == null;
				m_pauseState = a_timeIsPaused;
				if (!flag2)
				{
					AudioObject assignedAudioObject = m_assignedAudioObject;
					if (!a_timeIsPaused)
					{
						if ((object)assignedAudioObject.m_audioSource != null)
						{
							assignedAudioObject.m_audioSource.UnPause();
							goto IL_00ee;
						}
					}
					else if ((object)assignedAudioObject.m_audioSource != null)
					{
						assignedAudioObject.m_audioSource.Pause();
						goto IL_00ee;
					}
					goto IL_0133;
				}
			}
			goto IL_00ee;
			IL_0133:
			throw new NullReferenceException();
			IL_00ee:
			m_isVolumeAudible = true;
		}

		public override bool IsConsumed()
		{
			//IL_0092: Invalid comparison between F4 and I4
			//IL_004b: Invalid comparison between F4 and I4
			if (!m_IsLooping)
			{
				if (!IsActivelyPlaying())
				{
					return true;
				}
				if (!(m_fadeSpeed > 0f) || m_IsFadeDirUp)
				{
					goto IL_0081;
				}
			}
			else if (!(m_fadeSpeed > 0f) || m_IsFadeDirUp)
			{
				goto IL_0081;
			}
			float num = m_modVolume * m_baseVolume;
			bool flag = 0.0001f < num;
			return !flag;
			IL_0081:
			return false;
		}

		public AudioEvent_Positional()
		{
			//IL_0005: Expected I, but got Obj
			//IL_004c: Expected Obj, but got I
			//IL_005c: Expected Obj, but got I
			nint num = (nint)this;
			m_fadeSpeed = -1f;
			m_baseVolume = 1f;
			m_modVolume = 1f;
			m_basePitch = 1f;
			m_modPitch = 1f;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Audio.AudioManager+AudioEvent_Positional>)+188]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Audio.AudioManager+AudioEvent_Positional>)+190]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
			/*Error: End of method reached without returning.*/;
		}
	}

	public class AmbienceData
	{
		public float m_currentWeight;

		public float m_targetWeight;

		public float m_temporalSumWeight;

		public float m_prevTemporalSumWeight;

		public float m_subPrevTemporalSumWeight;

		public bool m_isPriority;

		public AudioSource m_boundAudioSource;

		public float m_spiceTick;

		public static readonly float s_ambienceFadeSpeed = 2f / 3f;

		public bool Tick(float a_timeDelta, float a_skipAlpha)
		{
			//IL_0177: Invalid comparison between I4 and F4
			//IL_0044: Expected F4, but got I4
			//IL_00a7: Expected F4, but got I4
			//IL_0208: Unknown result type (might be due to invalid IL or missing references)
			//IL_020d: Expected Obj, but got Unknown
			//IL_0215: Invalid comparison between F4 and Obj
			//IL_0052: Invalid comparison between I4 and F4
			//IL_00c6: Invalid comparison between F4 and I4
			float spiceTick = m_spiceTick - a_timeDelta;
			m_spiceTick = spiceTick;
			float num;
			if (!(0f > a_skipAlpha))
			{
				bool flag = !(a_skipAlpha > 1f);
				num = a_skipAlpha;
				if (!flag)
				{
					num = 1f;
				}
			}
			else
			{
				num = 0f;
			}
			bool flag2 = !m_isPriority;
			float num2 = m_prevTemporalSumWeight - m_subPrevTemporalSumWeight;
			float num3 = num2 * num;
			float num4 = (m_targetWeight = num3 + m_subPrevTemporalSumWeight);
			float num5;
			if (flag2 || 0f > num4)
			{
				num5 = 0f;
			}
			else
			{
				num5 = ((num4 > 1f) ? 1f : num4);
			}
			float num6 = num5 - m_currentWeight;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
			object obj = num6 & 0;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)a_timeDelta) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
			{
				float num7 = num5 - m_currentWeight;
				bool flag3 = !(num7 < 0f);
				float num8 = 1f;
				if (!flag3)
				{
					num8 = -1f;
				}
				float num9 = a_timeDelta * s_ambienceFadeSpeed;
				float num10 = num9 * num8;
				float num11 = (m_currentWeight = num10 + m_currentWeight);
				if (!m_isPriority && !(1E-45f < num11))
				{
					DetachBoundSource();
				}
				return false;
			}
			bool flag4 = 1E-45f < num4;
			m_currentWeight = num5;
			return !flag4;
		}

		public bool HasSource()
		{
			AudioSource boundAudioSource = m_boundAudioSource;
			if ((object)m_boundAudioSource != null)
			{
				bool flag = ((UnityEngine.Object)boundAudioSource).m_CachedPtr == (IntPtr)0;
				return !flag;
			}
			return false;
		}

		public void TryBindSource()
		{
			//IL_0138: Expected Obj, but got I
			//IL_0053: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rax_v2+E0]");
			Stack<object> stack = (Stack<object>)0;
			object boundAudioSource;
			if (stack._size <= 0)
			{
				boundAudioSource = null;
			}
			else
			{
				object obj = stack.Pop();
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rax_v2+E8]");
				List<object> list = (List<object>)0;
				int version = list._version + 1;
				list._version = version;
				object[] items = list._items;
				if (list._size >= items.Length)
				{
					list.AddWithResize(obj);
					boundAudioSource = obj;
				}
				else
				{
					int size = list._size + 1;
					list._size = size;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
					boundAudioSource = obj;
				}
			}
			m_currentWeight = 0f;
			m_boundAudioSource = (AudioSource)boundAudioSource;
		}

		private void BindSource(AudioSource a_audioSourceIn)
		{
			m_currentWeight = 0f;
			m_boundAudioSource = a_audioSourceIn;
		}

		public void DetachBoundSource()
		{
			//IL_003a: Expected Obj, but got I
			//IL_00ae: Expected Obj, but got I
			//IL_00b3->IL00b3: Incompatible stack heights: 1 vs 0
			if (HasSource())
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
				object boundAudioSource = m_boundAudioSource;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rax_v11+E8]");
				if (!((List<object>)0).Remove(m_boundAudioSource))
				{
					string name = ((UnityEngine.Object)m_boundAudioSource).GetName();
					string a_message = "Attempting to return Non active ambient source: " + name;
					Log.Error(a_message);
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ rbx_v3 (System.Object)+10]");
				bool flag = (nint)0 == 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ rbx_v3 (System.Object)+10]");
				AudioSource.Stop_Injected((IntPtr)0, true);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rax_v11+E0]");
				((Stack<object>)0).Push(m_boundAudioSource);
			}
			m_boundAudioSource = null;
		}

		public void UpdateBoundSource(SoundData_Ambience a_soundDataRef, float a_normalizeFactor)
		{
			//IL_00c8: Invalid comparison between I4 and F4
			//IL_0084: Expected I8, but got I4
			AudioSource boundAudioSource = m_boundAudioSource;
			if ((object)m_boundAudioSource != null && ((UnityEngine.Object)boundAudioSource).m_CachedPtr != (IntPtr)0)
			{
				AudioClip clip = a_soundDataRef.GetClip();
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18370AC40");
				if (!m_boundAudioSource.isPlaying)
				{
					AudioSource.PlayHelper(m_boundAudioSource, 0uL);
				}
				float num = a_soundDataRef.baseVolume * m_currentWeight;
				float volume = num * a_normalizeFactor;
				m_boundAudioSource.volume = volume;
				if (!(0f < m_spiceTick))
				{
					PlayNewSpice(a_soundDataRef);
				}
			}
		}

		private unsafe void PlayNewSpice(SoundData_Ambience a_soundDataRef)
		{
			//IL_0062: Expected I, but got Obj
			//IL_008e: Expected Obj, but got I
			//IL_01ca: Expected Obj, but got F4
			//IL_01fe: Expected Obj, but got F4
			//IL_020f: Invalid comparison between I and F4
			//IL_022f: Expected Obj, but got F4
			//IL_01dd: Expected Obj, but got F4
			//IL_0130: Expected I4, but got F4
			//IL_0130: Expected VT, but got Ref
			//IL_015b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0160: Expected F4, but got Unknown
			SoundData_Random randomSpiceClips = a_soundDataRef.randomSpiceClips;
			if ((object)a_soundDataRef.randomSpiceClips != null && ((UnityEngine.Object)randomSpiceClips).m_CachedPtr != (IntPtr)0)
			{
				SoundData_Random randomSpiceClips2 = a_soundDataRef.randomSpiceClips;
				nint num = (nint)randomSpiceClips2;
				AudioClip clip = randomSpiceClips2.GetClip();
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v134 @ rax_v24+88]");
				object obj = 0;
				object obj2 = UnityEngine.Random.value;
				float num2;
				do
				{
					object obj3 = UnityEngine.Random.value;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rcx_v22+6C]");
					num2 = ((!(0f > 0.5f)) ? (-1f) : 1f);
					object obj4 = UnityEngine.Random.value;
					object obj5 = UnityEngine.Random.value;
				}
				while (!(num2 > 0.5f));
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
				float volume = a_soundDataRef.randomSpiceClips.GetVolume();
				float pitch = a_soundDataRef.randomSpiceClips.GetPitch();
				float distMul = a_soundDataRef.randomSpiceClips.GetDistMul();
				float num3 = m_currentWeight * num2;
				AudioManager audioManager = default;
				float num4 = default;
				float volume2 = default;
				float pitch2 = default;
				float distMul2 = default;
				bool bPreventDuplicates = default;
				AudioEvent_Positional audioEvent_Positional = audioManager.PlaySoundPositional((Vector3)(&num4), null, clip, volume2, pitch2, distMul2, bPreventDuplicates, (byte)(int)num3 != 0);
				float length = clip.length;
				float spiceTimeBeforeClipEnds = a_soundDataRef.spiceTimeBeforeClipEnds;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [1848093D0]");
				float minInclusive = spiceTimeBeforeClipEnds ^ 0;
				float num5 = UnityEngine.Random.Range(minInclusive, a_soundDataRef.spiceTimeAfterClipEnds);
				float spiceTick = num5 + length;
				m_spiceTick = spiceTick;
			}
		}
	}

	private sealed class <DoPreloadInternal>d__0(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public AudioManager <>4__this;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private unsafe bool MoveNext()
		{
			//IL_003b: Expected I4, but got I8
			//IL_00fb: Expected I4, but got I8
			//IL_01af: Expected I4, but got Obj
			AudioManager audioManager = <>4__this;
			if (<>1__state == 0)
			{
				<>1__state = -1;
				if ((object)<>4__this != null && audioManager.m_radio != null)
				{
					SerializationManager instance = Singleton<SerializationManager>.Instance;
					Action action = audioManager.m_radio.CALLBACK_OnFailed;
					Action<byte[]> action2 = audioManager.m_radio.CALLBACK_OnLoadSuccess;
					action2..ctor((object)audioManager.m_radio, (IntPtr)(nint)__ldftn(Radio.CALLBACK_OnLoadSuccess));
					if (instance != null)
					{
						if (instance.m_saveLoad != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180017C10");
						}
						goto IL_011a;
					}
				}
			}
			else
			{
				if (<>1__state != 1)
				{
					goto IL_0193;
				}
				<>1__state = -1;
				if ((object)<>4__this != null)
				{
					goto IL_011a;
				}
			}
			goto IL_01a1;
			IL_01a1:
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
			IL_0193:
			return false;
			IL_011a:
			Radio radio = audioManager.m_radio;
			if (audioManager.m_radio != null)
			{
				if (!radio.<Loaded>k__BackingField)
				{
					<>2__current = null;
					<>1__state = 1;
					return true;
				}
				goto IL_0193;
			}
			goto IL_01a1;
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

	private sealed class <WaitForMusicFadeComplete>d__101(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public AudioManager <>4__this;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_003b: Expected I4, but got I8
			//IL_00b6: Expected I4, but got I8
			//IL_01bd: Expected I4, but got Obj
			//IL_0112: Invalid comparison between F4 and I4
			AudioManager audioManager = <>4__this;
			if (<>1__state == 0)
			{
				<>1__state = -1;
				if ((object)<>4__this != null)
				{
					if (audioManager.m_radio == null)
					{
						goto IL_007f;
					}
					goto IL_00d5;
				}
			}
			else
			{
				if (<>1__state != 1)
				{
					goto IL_007f;
				}
				<>1__state = -1;
				if ((object)<>4__this != null)
				{
					goto IL_00d5;
				}
			}
			goto IL_01af;
			IL_00d5:
			Radio radio = audioManager.m_radio;
			if (audioManager.m_radio != null)
			{
				if (radio.m_fadeSpeed > 0f || radio.m_pendingFadeIn || radio.m_hasPendingStationSwitch || radio.m_hasPendingCustomStationSwap)
				{
					<>2__current = null;
					<>1__state = 1;
					return true;
				}
				goto IL_007f;
			}
			goto IL_01af;
			IL_007f:
			return false;
			IL_01af:
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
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

	public AudioMixerGroup gameSoundMixerGroup;

	public AudioMixerGroup musicMixerGroup;

	public TimeWindow m_nightAudioWindow;

	public GameObject listenerPrefab;

	public GameObject m_audioPoolPrefabPrefab;

	public RadioStationBase[] m_radioStationsData;

	public SoundData_Item m_genericItemAudio;

	public RadioStationBase FrontEndStation;

	public RadioStationBase CustomisationStation;

	private float m_musicFadeInTime = 1f;

	private float m_musicFadeOutTime = 1f;

	private float m_musicCrossfadeOutTime = 1.5f;

	private float m_musicCrossfadeInTime = 2f;

	public NotificationStyleSO Notification;

	private Radio m_radio;

	private List<AudioEvent> m_activeEvents;

	private List<AudioObject> m_pooledAO;

	private List<AudioObject> m_activeAO;

	private AudioListenerPosition m_masterListener;

	private AudioSource m_musicAudioSource;

	private Stack<AudioSource> m_availableAmbientSources;

	private List<AudioSource> m_activeAmbientSources;

	private static readonly float s_defaultSpatialBlend = 1f;

	private static readonly float s_defaultMaxDist = 16f;

	private static readonly float s_duplicateSoundThreshold = 0.04f;

	private static readonly int s_audioPriorityPositional = 128;

	private static readonly int s_audioPriorityPositionalLooping = 130;

	private static readonly int s_audioPriorityGlobal = 140;

	private static readonly float s_musicVolumeOffset = 0.333f;

	private static readonly int s_audioPoolNum = 128;

	private NetworkCallback<int, Vector3, SoundData> TriggerActor;

	private NetworkCallback<Vector3, SoundData, bool, bool> TriggerPositional;

	private NetworkCallback<SoundData, bool, bool> TriggerGlobal;

	public Callback<MusicData> OnMusicChanged;

	public Callback OnQueueChanged;

	private static readonly ProfilerMarker s_ambientUpdate;

	private static readonly int s_ambientSkipStride;

	private static readonly float s_rcpAmbientSkipStride;

	private int m_ambientSkipIndex;

	private int[] m_ambientUpdateCells;

	private bool bMusicDisabled;

	private float cachedSoundVolume;

	private float cachedMusicVolume;

	private float musicAutoDuckVolume;

	private int maxAmbienceSources;

	private Dictionary<SoundData_Ambience, AmbienceData> ambienceStack;

	private List<SoundData_Ambience> ambienceKeyList;

	public float MusicFadeInTime => m_musicFadeInTime;

	public float MusicFadeOutTime => m_musicFadeOutTime;

	public float MusicCrossfadeOutTime => m_musicCrossfadeOutTime;

	public float MusicCrossfadeInTime => m_musicCrossfadeInTime;

	public bool IsMusicFading
	{
		get
		{
			//IL_0040: Invalid comparison between F4 and I4
			if (m_radio == null)
			{
				return false;
			}
			Radio radio = m_radio;
			if (!(radio.m_fadeSpeed > 0f) && !radio.m_pendingFadeIn && !radio.m_hasPendingStationSwitch)
			{
				return radio.m_hasPendingCustomStationSwap;
			}
			return true;
		}
	}

	protected override IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__0 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	protected override void InitInternal()
	{
		//IL_005d: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		AudioManager instance = default;
		SingletonManager<AudioManager>.Instance = instance;
		CreateSources();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
		Action a_listener = PostCameraUpdate;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rax_v12+A0]");
		((CallbackBase<Action>)0).AddListener(a_listener);
	}

	public override void OnGameExitInternal()
	{
		m_radio.Save();
		ReleaseAllSources();
	}

	public Radio GetRadio()
	{
		return m_radio;
	}

	public List<AudioEvent> GetDebugActiveEvents()
	{
		return m_activeEvents;
	}

	public List<AudioObject> GetDebugAOPooled()
	{
		return m_pooledAO;
	}

	public List<AudioObject> GetDebugAOActive()
	{
		return m_activeAO;
	}

	public override void OnGameStart(bool a_isNewGame)
	{
		base.OnGameStart(a_isNewGame);
		if (m_radio != null)
		{
			m_radio.ForceRadioRebuild();
		}
	}

	protected override void PostInitInternal()
	{
		//IL_00cc: Expected Obj, but got I
		//IL_0114: Expected Obj, but got I
		//IL_015e: Expected Obj, but got I
		Action<EOptionsKeys> a_callback = OnVolumeChange;
		GameOptions.AddEventListener(EOptionsKeys.master_volume, a_callback);
		Action<EOptionsKeys> a_callback2 = OnVolumeChange;
		GameOptions.AddEventListener(EOptionsKeys.music_volume, a_callback2);
		Action<EOptionsKeys> a_callback3 = OnVolumeChange;
		GameOptions.AddEventListener(EOptionsKeys.sfx_volume, a_callback3);
		Action<EOptionsKeys> a_callback4 = RebuildRadio;
		GameOptions.AddEventListener(EOptionsKeys.streamer_mode, a_callback4);
		NetworkCallbackBase triggerActor = TriggerActor;
		Action<int, Vector3, SoundData> a_listener = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18004DF30");
		((NetworkCallbackBase)TriggerActor).TryRegister();
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v5 (Core.Utils.NetworkCallbackBase)+20]");
		((CallbackBase<Action<int, Vector3, SoundData>>)0).AddListener(a_listener);
		NetworkCallbackBase triggerPositional = TriggerPositional;
		Action<Vector3, SoundData, bool, bool> action = null;
		((CallbackBase<Action<int, Vector3, SoundData>>)(object)action).AddListener((Action<int, Vector3, SoundData>)(object)this);
		((NetworkCallbackBase)TriggerPositional).TryRegister();
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ rbx_v7 (Core.Utils.NetworkCallbackBase)+20]");
		((CallbackBase<Action<Vector3, SoundData, bool, bool>>)0).AddListener(action);
		NetworkCallbackBase triggerGlobal = TriggerGlobal;
		Action<SoundData, bool, bool> a_listener2 = new Action<object, bool, bool>(EVENT_OnTriggerGlobal);
		((NetworkCallbackBase)TriggerGlobal).TryRegister();
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ rbx_v8 (Core.Utils.NetworkCallbackBase)+20]");
		((CallbackBase<Action<SoundData, bool, bool>>)0).AddListener(a_listener2);
		SetVolumes();
	}

	protected override void DisposeInternal()
	{
		//IL_00d6: Expected Obj, but got I
		//IL_0152: Expected Obj, but got I
		//IL_0116: Expected Obj, but got I
		//IL_01ca: Expected Obj, but got I
		//IL_0191: Expected Obj, but got I
		//IL_024e: Expected Obj, but got I
		//IL_029e: Expected Obj, but got I
		SingletonManager<AudioManager>.Instance = null;
		Action<EOptionsKeys> a_callback = OnVolumeChange;
		GameOptions.RemoveEventListener(EOptionsKeys.master_volume, a_callback);
		Action<EOptionsKeys> a_callback2 = OnVolumeChange;
		GameOptions.RemoveEventListener(EOptionsKeys.music_volume, a_callback2);
		Action<EOptionsKeys> a_callback3 = OnVolumeChange;
		GameOptions.RemoveEventListener(EOptionsKeys.sfx_volume, a_callback3);
		Action<EOptionsKeys> a_callback4 = RebuildRadio;
		GameOptions.RemoveEventListener(EOptionsKeys.streamer_mode, a_callback4);
		NetworkCallback<int, Vector3, SoundData> triggerActor = TriggerActor;
		Action<int, Vector3, SoundData> action = null;
		bool flag = ((List<Action<int, Vector3, SoundData>>)(object)action).Remove((Action<int, Vector3, SoundData>)(object)this);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ rbx_v6 (Core.Utils.NetworkCallback`3<System.Int32, UnityEngine.Vector3, Core.Audio.SoundData>)+20]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rcx_v20+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rcx_v20+10]");
			bool flag2 = ((List<object>)0).Remove(action);
		}
		NetworkCallback<Vector3, SoundData, bool, bool> triggerPositional = TriggerPositional;
		Action<Vector3, SoundData, bool, bool> action2 = null;
		bool flag3 = ((List<Action<int, Vector3, SoundData>>)(object)action2).Remove((Action<int, Vector3, SoundData>)(object)this);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rbx_v7 (Core.Utils.NetworkCallback`4<UnityEngine.Vector3, Core.Audio.SoundData, System.Boolean, System.Boolean>)+20]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rcx_v24+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rcx_v24+10]");
			bool flag4 = ((List<object>)0).Remove(action2);
		}
		NetworkCallback<SoundData, bool, bool> triggerGlobal = TriggerGlobal;
		Action<SoundData, bool, bool> action3 = new Action<object, bool, bool>(EVENT_OnTriggerGlobal);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ rbx_v8 (Core.Utils.NetworkCallback`3<Core.Audio.SoundData, System.Boolean, System.Boolean>)+20]");
		List<object> list = (List<object>)0;
		bool flag5 = list._items == null;
		object item = this;
		if (!flag5)
		{
			list = (List<object>)(object)list._items;
			bool flag6 = ((List<object>)(object)list._items).Remove((object)action3);
			item = action3;
		}
		bool flag7 = ((List<Action<SoundData, bool, bool>>)(object)list).Remove((Action<SoundData, bool, bool>)item);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ rax_v28 (System.Boolean)+A0]");
		object obj3 = 0;
		Action item2 = PostCameraUpdate;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rbx_v9+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rbx_v9+10]");
			bool flag8 = ((List<object>)0).Remove(item2);
		}
	}

	private void RebuildRadio(EOptionsKeys a_obj)
	{
		if (m_radio != null)
		{
			m_radio.ForceRadioRebuild();
		}
	}

	private void OnVolumeChange(EOptionsKeys a_obj)
	{
		SetVolumes();
	}

	private unsafe void CreateSources()
	{
		//IL_0050: Expected VT, but got Ref
		//IL_0050: Expected VT, but got Ref
		//IL_03e8: Expected I, but got Obj
		//IL_01b4: Expected VT, but got Ref
		//IL_084e: Expected F4, but got I
		//IL_0858: Expected I, but got Obj
		//IL_0235: Expected Obj, but got I
		//IL_08ab: Expected F4, but got I
		//IL_08b5: Expected I, but got Obj
		//IL_034f: Expected Obj, but got I4
		//IL_045b: Expected I, but got Obj
		//IL_049f: Expected VT, but got Ref
		//IL_09de: Expected F4, but got I
		//IL_09f3: Expected F4, but got I
		//IL_0a23: Expected F4, but got I4
		//IL_0a2d: Expected I, but got Obj
		//IL_00ce->IL0642: Incompatible stack heights: 1 vs 0
		//IL_010a->IL0642: Incompatible stack heights: 1 vs 0
		//IL_0134->IL0642: Incompatible stack heights: 1 vs 0
		//IL_0397->IL0642: Incompatible stack heights: 1 vs 0
		//IL_0176->IL0642: Incompatible stack heights: 1 vs 0
		//IL_0815->IL0642: Incompatible stack heights: 3 vs 0
		//IL_075e->IL0642: Incompatible stack heights: 3 vs 0
		//IL_0402->IL0642: Incompatible stack heights: 3 vs 0
		//IL_0222->IL0642: Incompatible stack heights: 3 vs 0
		//IL_0872->IL0642: Incompatible stack heights: 4 vs 0
		//IL_027e->IL0642: Incompatible stack heights: 3 vs 0
		//IL_08d9->IL0642: Incompatible stack heights: 5 vs 0
		//IL_02cd->IL0642: Incompatible stack heights: 3 vs 0
		//IL_0363->IL0768: Incompatible stack heights: 3 vs 1
		//IL_0318->IL0768: Incompatible stack heights: 3 vs 1
		//IL_0a65->IL0642: Incompatible stack heights: 6 vs 0
		//IL_04ed->IL0642: Incompatible stack heights: 6 vs 0
		//IL_09ab->IL0642: Incompatible stack heights: 8 vs 0
		//IL_053d->IL0642: Incompatible stack heights: 8 vs 0
		//IL_0b5b->IL0642: Incompatible stack heights: 13 vs 0
		//IL_05cb->IL0a37: Incompatible stack heights: 13 vs 6
		//IL_05d0->IL05d0: Incompatible stack heights: 13 vs 6
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v107 @ rbx_v1 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Vector3 vector = default;
		Quaternion quaternion = default;
		UnityEngine.Object obj = UnityEngine.Object.Instantiate((UnityEngine.Object)listenerPrefab, (Vector3)(&vector), (Quaternion)(&quaternion));
		if ((object)obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			UnityEngine.Object obj2 = default;
			bool flag = (object)obj2 == null;
			obj2.SetName("MasterAudioListener");
			UnityEngine.Object.DontDestroyOnLoad(obj2);
			AudioListenerPosition component = ((GameObject)obj2).GetComponent<AudioListenerPosition>();
			m_masterListener = component;
			if ((object)m_masterListener != null)
			{
				m_masterListener.Init();
				GameObject gameObject = UnityEngine.Object.Instantiate(m_audioPoolPrefabPrefab);
				if ((object)gameObject != null)
				{
					AudioSource component2 = gameObject.GetComponent<AudioSource>();
					if ((object)component2 != null)
					{
						component2.dopplerLevel = 0f;
						component2.spatialBlend = s_defaultSpatialBlend;
						component2.outputAudioMixerGroup = gameSoundMixerGroup;
						int num2 = 0;
						object[] array = null;
						while (true)
						{
							if (num2 < s_audioPoolNum)
							{
								GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject);
								if ((object)gameObject2 == null)
								{
									break;
								}
								bool flag2 = ((UnityEngine.Object)gameObject2).m_CachedPtr == (IntPtr)0;
								IntPtr gcHandlePtr = GameObject.get_transform_Injected(((UnityEngine.Object)gameObject2).m_CachedPtr);
								Transform transform = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager)+10]");
								bool flag3 = (nint)0 == 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager)+10]");
								IntPtr gcHandlePtr2 = Component.get_transform_Injected((IntPtr)0);
								Transform parent = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr2);
								if ((object)transform == null)
								{
									break;
								}
								transform.SetParent(parent, worldPositionStays: true);
								string text = System.Number.FormatInt32(num2, (ReadOnlySpan<char>)(&quaternion), null);
								string text2 = "AudioPool_" + text;
								((UnityEngine.Object)gameObject2).SetName(text2);
								AudioSource component3 = gameObject2.GetComponent<AudioSource>();
								AudioObject audioObject = null;
								audioObject.m_audioSource = component3;
								if (((UnityEngine.Object)(object)audioObject).m_CachedPtr == (IntPtr)0)
								{
									break;
								}
								Transform transform2 = ((Component)(nint)((UnityEngine.Object)(object)audioObject).m_CachedPtr).transform;
								audioObject.Reset();
								audioObject.Reset();
								List<object> pooledAO = (List<object>)(object)m_pooledAO;
								if (m_pooledAO == null)
								{
									break;
								}
								int version = pooledAO._version + 1;
								pooledAO._version = version;
								array = pooledAO._items;
								if (pooledAO._items == null)
								{
									break;
								}
								if (pooledAO._size >= array.Length)
								{
									((List<object>)(object)m_pooledAO).AddWithResize((object)audioObject);
									num2++;
									continue;
								}
								int size = pooledAO._size + 1;
								pooledAO._size = size;
								((List<AudioObject>)(object)pooledAO._items).AddWithResize((AudioObject)pooledAO._size);
								num2++;
								continue;
							}
							GameObject gameObject3 = new GameObject();
							GameObject.Internal_CreateGameObject(gameObject3, "MusicPlayer");
							if ((object)gameObject3 == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1161 @ rax_v91 (UnityEngine.GameObject)+10]");
							bool flag4 = (nint)0 == 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1161 @ rax_v91 (UnityEngine.GameObject)+10]");
							IntPtr gcHandlePtr3 = GameObject.get_transform_Injected((IntPtr)0);
							Transform transform3 = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr3);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager)+10]");
							bool flag5 = (nint)0 == 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager)+10]");
							IntPtr gcHandlePtr4 = Component.get_transform_Injected((IntPtr)0);
							Transform parent2 = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr4);
							if ((object)transform3 == null)
							{
								break;
							}
							transform3.SetParent(parent2, worldPositionStays: true);
							AudioSource musicAudioSource = gameObject3.AddComponent<AudioSource>();
							m_musicAudioSource = musicAudioSource;
							nint num3 = (nint)m_musicAudioSource;
							if ((object)m_musicAudioSource == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v312 @ rbx_v31 (Il2CppClass<UnityEngine.GameObject>)+10]");
							bool flag6 = (nint)0 == 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v312 @ rbx_v31 (Il2CppClass<UnityEngine.GameObject>)+10]");
							AudioSource.set_spatialBlend_Injected((IntPtr)0, 0f);
							nint num4 = (nint)m_musicAudioSource;
							if ((object)m_musicAudioSource == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ rbx_v32 (Il2CppClass<UnityEngine.GameObject>)+10]");
							bool flag7 = (nint)0 == 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ rbx_v32 (Il2CppClass<UnityEngine.GameObject>)+10]");
							AudioSource.set_spread_Injected((IntPtr)0, 0f);
							nint num5 = (nint)m_musicAudioSource;
							UnityEngine.Object obj3 = musicMixerGroup;
							if ((object)m_musicAudioSource == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ rbx_v33 (Il2CppClass<UnityEngine.GameObject>)+10]");
							bool flag8 = (nint)0 == 0;
							IntPtr value = (((object)musicMixerGroup == null) ? ((IntPtr)null) : obj3.m_CachedPtr);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ rbx_v33 (Il2CppClass<UnityEngine.GameObject>)+10]");
							AudioSource.set_outputAudioMixerGroup_Injected((IntPtr)0, value);
							Stack<AudioSource> availableAmbientSources = new Stack<AudioSource>(maxAmbienceSources);
							m_availableAmbientSources = availableAmbientSources;
							bool flag9 = maxAmbienceSources <= 0;
							int num6 = 0;
							if (!flag9)
							{
								while (true)
								{
									string text3 = System.Number.FormatInt32(num6, (ReadOnlySpan<char>)(&quaternion), null);
									string text4 = "AmbienceSource_" + text3;
									GameObject gameObject4 = new GameObject();
									GameObject.Internal_CreateGameObject(gameObject4, text4);
									if ((object)gameObject4 == null)
									{
										break;
									}
									bool flag10 = ((UnityEngine.Object)gameObject4).m_CachedPtr == (IntPtr)0;
									IntPtr gcHandlePtr5 = GameObject.get_transform_Injected(((UnityEngine.Object)gameObject4).m_CachedPtr);
									Transform transform4 = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr5);
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager)+10]");
									bool flag11 = (nint)0 == 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Audio.AudioManager)+10]");
									IntPtr gcHandlePtr6 = Component.get_transform_Injected((IntPtr)0);
									Transform parent3 = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr6);
									if ((object)transform4 == null)
									{
										break;
									}
									transform4.SetParent(parent3, worldPositionStays: true);
									AudioSource audioSource = gameObject4.AddComponent<AudioSource>();
									if ((object)audioSource == null)
									{
										break;
									}
									bool flag12 = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
									AudioSource.set_spatialBlend_Injected(((UnityEngine.Object)audioSource).m_CachedPtr, 0f);
									bool flag13 = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
									AudioSource.set_spread_Injected(((UnityEngine.Object)audioSource).m_CachedPtr, 0f);
									bool flag14 = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
									AudioSource.set_loop_Injected(((UnityEngine.Object)audioSource).m_CachedPtr, true);
									bool flag15 = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
									AudioSource.set_volume_Injected(((UnityEngine.Object)audioSource).m_CachedPtr, 1f);
									nint value2 = (nint)gameSoundMixerGroup;
									bool flag16 = ((UnityEngine.Object)audioSource).m_CachedPtr == (IntPtr)0;
									if ((object)gameSoundMixerGroup != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v315 @ rbx_v45 (Il2CppClass<UnityEngine.GameObject>)+10]");
										value2 = 0;
									}
									AudioSource.set_outputAudioMixerGroup_Injected(((UnityEngine.Object)audioSource).m_CachedPtr, (IntPtr)value2);
									if (m_availableAmbientSources == null)
									{
										break;
									}
									((Stack<object>)(object)m_availableAmbientSources).Push((object)audioSource);
									num6++;
									if (num6 < maxAmbienceSources)
									{
										continue;
									}
									goto IL_05da;
								}
								break;
							}
							goto IL_05da;
							IL_05da:
							UnityEngine.Object.Destroy(gameObject, 0f);
							Radio radio = new Radio();
							m_radio = radio;
							Radio radio2 = m_radio;
							if (m_radio == null)
							{
								break;
							}
							radio2.m_radioStationsData = m_radioStationsData;
							radio2.m_musicSource = m_musicAudioSource;
							radio2.m_currentLocalVolume = 1f;
							radio2.m_currentGlobalVolume = 1f;
							m_radio.BuildNewRadioQueue();
							return;
						}
					}
				}
			}
		}
		throw new NullReferenceException();
	}

	private void ReleaseAllSources()
	{
		//IL_0018: Expected Obj, but got I4
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected Obj, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Expected Obj, but got Unknown
		//IL_0094: Expected Obj, but got I
		//IL_00b0: Expected Obj, but got I
		//IL_0197: Expected Obj, but got I
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Expected Obj, but got Unknown
		//IL_00d0: Expected Obj, but got I
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected Obj, but got Unknown
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Expected Obj, but got Unknown
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Expected Obj, but got Unknown
		List<AudioObject> activeAO = m_activeAO;
		bool flag = (nint)m_activeAO < 0;
		object obj = activeAO._size - 1;
		if (!flag)
		{
			object obj2 = obj * 8;
			object obj3 = obj2 + 32;
			do
			{
				List<AudioObject> activeAO2 = m_activeAO;
				if ((nint)obj < activeAO2._size)
				{
					AudioObject[] items = activeAO2._items;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v112 @ r14_v15+v137 @ rcx_v36 (AudioObject[])]");
					((AudioObject)0).Reset();
					List<AudioObject> activeAO3 = m_activeAO;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v112 @ r14_v15+v137 @ rcx_v36 (AudioObject[])]");
					bool flag2 = ((List<object>)(object)activeAO3).Remove((object)0);
					List<AudioObject> pooledAO = m_pooledAO;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v112 @ r14_v15+v137 @ rcx_v36 (AudioObject[])]");
					bool flag3 = pooledAO.Remove((AudioObject)0);
					obj--;
					obj3 -= 8;
					continue;
				}
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				throw new NullReferenceException();
			}
			while ((nint)m_pooledAO >= 0);
		}
		Dictionary<SoundData_Ambience, AmbienceData>.ValueCollection values = ambienceStack.Values;
		object obj4 = default;
		object obj5 = default;
		object obj7 = default;
		AmbienceData ambienceData = default;
		while (obj4 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ stack_-38_v13+2C]");
			if (obj5 == null)
			{
				object obj6 = obj7;
				object obj10;
				bool flag4;
				do
				{
					object obj8 = obj6;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ stack_-38_v13+20]");
					if ((nint)obj8 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ stack_-38_v13+18]");
						object obj9 = 0;
						obj10 = obj6 + 1;
						object obj11 = obj6 * 2;
						object obj12 = obj6 + obj11;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v299 @ r9_v18+20+v904 @ rcx_v26*8]");
						flag4 = (nint)0 < (nint)0;
						obj6 = obj10;
						continue;
					}
					ambienceStack.Clear();
					List<SoundData_Ambience> list = ambienceKeyList;
					int version = list._version + 1;
					list._version = version;
					list._size = 0;
					if (list._size > 0)
					{
						Array.Clear(list._items, 0, list._size);
					}
					List<AudioEvent> activeEvents = m_activeEvents;
					int version2 = activeEvents._version + 1;
					activeEvents._version = version2;
					activeEvents._size = 0;
					if (activeEvents._size > 0)
					{
						Array.Clear(activeEvents._items, 0, activeEvents._size);
					}
					return;
				}
				while (flag4);
				bool flag5 = ambienceData.HasSource();
				bool flag6 = !flag5;
				obj7 = obj10;
				if (!flag6)
				{
					ambienceData.DetachBoundSource();
					obj7 = obj10;
				}
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			Dictionary<SoundData_Ambience, AmbienceData> dictionary = null;
			break;
		}
		throw new NullReferenceException();
	}

	public override void DoUnscaledUpdate(float a_deltaTime, float a_unscaledDeltaTime)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rax_v2+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011790");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rax_v11+88]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
					TimeManager timeManager = default;
					if (!timeManager.AppTime_Paused)
					{
						return;
					}
				}
			}
		}
		AudioUpdateTick();
	}

	private void PostCameraUpdate()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v2+81]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			if (gameManager.CanPauseTime)
			{
				return;
			}
		}
		AudioUpdateTick();
	}

	private unsafe void AudioUpdateTick()
	{
		//IL_00c7: Expected F4, but got I
		//IL_00d8: Invalid comparison between F4 and I
		//IL_013b: Expected Obj, but got I4
		//IL_0144: Expected Obj, but got I4
		//IL_0e04: Invalid comparison between VT and I4
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Expected Obj, but got Unknown
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Expected Obj, but got Unknown
		//IL_0e22: Expected I, but got VT
		//IL_0e2b: Expected Obj, but got VT
		//IL_01d8: Expected Obj, but got I
		//IL_02bd: Expected Obj, but got I4
		//IL_0205: Expected I, but got Obj
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Expected Obj, but got Unknown
		//IL_0231: Expected Obj, but got I
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Expected Obj, but got Unknown
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Expected Obj, but got Unknown
		//IL_0763: Expected Obj, but got I4
		//IL_02f3: Expected Obj, but got I
		//IL_0ad3: Expected VT, but got I4
		//IL_0325: Expected Obj, but got I
		//IL_10ec: Expected Obj, but got VT
		//IL_0780: Unknown result type (might be due to invalid IL or missing references)
		//IL_0785: Expected Obj, but got Unknown
		//IL_078e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0793: Expected Obj, but got Unknown
		//IL_0ca3: Expected F4, but got I
		//IL_038d: Invalid comparison between VT and I4
		//IL_0d08: Expected F4, but got I
		//IL_06b3: Expected Obj, but got I4
		//IL_0808: Expected Obj, but got I
		//IL_1007: Unknown result type (might be due to invalid IL or missing references)
		//IL_100c: Expected Obj, but got Unknown
		//IL_0c8c: Expected VT, but got Ref
		//IL_081e: Expected Obj, but got I
		//IL_0b4f: Expected Obj, but got I4
		//IL_0b60: Expected Obj, but got I
		//IL_0b91: Expected Obj, but got I
		//IL_094d: Expected I, but got Obj
		//IL_096e: Expected Obj, but got I
		//IL_06e6: Expected I4, but got Obj
		//IL_06ea: Expected Obj, but got I4
		//IL_041e: Expected Obj, but got I
		//IL_0a71: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a76: Expected Obj, but got Unknown
		//IL_0a7f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a84: Expected Obj, but got Unknown
		//IL_0a90: Expected Obj, but got I4
		//IL_0940: Expected I, but got Obj
		//IL_0886: Expected Obj, but got I
		//IL_089a: Expected I, but got Obj
		//IL_071c: Expected VT, but got I
		//IL_0735: Expected I, but got Obj
		//IL_0863: Expected Obj, but got I
		//IL_08b8: Expected I, but got Obj
		//IL_08dd: Expected Obj, but got I
		//IL_08ee: Expected Obj, but got I
		//IL_08f3: Expected I, but got Obj
		//IL_0a49: Expected Obj, but got I
		//IL_0be7: Expected F4, but got I
		//IL_049a: Expected Obj, but got I
		//IL_1155: Invalid comparison between I4 and F4
		//IL_04e8: Expected Obj, but got I
		//IL_0c59: Expected F4, but got I4
		//IL_0510: Expected Obj, but got I4
		//IL_1179: Expected Obj, but got I
		//IL_0f05: Expected I4, but got Obj
		//IL_0f05: Expected Obj, but got Ref
		//IL_0f1c: Expected Obj, but got I4
		//IL_0c74: Expected Obj, but got I
		//IL_0c79: Expected I, but got Obj
		//IL_0597: Expected Obj, but got I
		//IL_05f9: Expected Obj, but got I
		//IL_0609: Expected Obj, but got I
		//IL_0693: Expected Obj, but got I
		//IL_0fd0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fd5: Expected Obj, but got Unknown
		//IL_0fda: Expected I, but got Obj
		//IL_064e: Expected Obj, but got I
		//IL_01c3->IL0d09: Incompatible stack heights: 1 vs 0
		//IL_01f8->IL0d09: Incompatible stack heights: 1 vs 0
		//IL_0271->IL0dd1: Incompatible stack heights: 1 vs 0
		//IL_0276->IL0276: Incompatible stack heights: 1 vs 0
		//IL_07f3->IL0d09: Incompatible stack heights: 1 vs 0
		//IL_1024->IL0e30: Incompatible stack heights: 4 vs 0
		//IL_0444->IL0e30: Incompatible stack heights: 5 vs 0
		//IL_0ab1->IL10b2: Incompatible stack heights: 1 vs 0
		//IL_0742->IL0ffe: Incompatible stack heights: 6 vs 4
		//IL_0ab6->IL0ab6: Incompatible stack heights: 1 vs 0
		//IL_0a2d->IL0d09: Incompatible stack heights: 1 vs 0
		//IL_1147->IL119a: Incompatible stack heights: 1 vs 0
		//IL_10ad->IL0d09: Incompatible stack heights: 1 vs 0
		//IL_09d6->IL0d09: Incompatible stack heights: 1 vs 0
		//IL_0c7e->IL119a: Incompatible stack heights: 2 vs 0
		//IL_06a6->IL0e56: Incompatible stack heights: 10 vs 3
		//IL_0fdf->IL0fdf: Incompatible stack heights: 16 vs 10
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		object obj = default;
		ref GridManager.Grid reference = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
			object obj2 = default;
			if (obj2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ rax_v79+81]");
				if ((nint)0 == 0)
				{
					bool flag = false;
					GameManager gameManager = (GameManager)(object)this;
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
					GameManager gameManager2 = default;
					if ((object)gameManager2 == null)
					{
						goto IL_0d09;
					}
					bool canPauseTime = gameManager2.CanPauseTime;
					bool flag = canPauseTime;
					GameManager gameManager = gameManager2;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
				object obj3 = default;
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v492 @ rax_v82+6C]");
					float num = 0f;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v492 @ rax_v82+6C]");
					if (!(0.2f > 0f))
					{
						if (num > 1f)
						{
							num = 1f;
						}
					}
					else
					{
						num = 0.2f;
					}
					musicAutoDuckVolume = 1f;
					PrepAmbienceData();
					List<AudioEvent> activeEvents = m_activeEvents;
					bool flag2 = (nint)m_activeEvents < 0;
					if (m_activeEvents != null)
					{
						AudioObject audioObject = (AudioObject)(activeEvents._size - 1);
						object obj4 = 0;
						AudioManager audioManager = this;
						if (flag2)
						{
							goto IL_0dfa;
						}
						object obj5 = audioObject * 8;
						object obj6 = obj5 + 32;
						while (true)
						{
							List<AudioEvent> activeEvents2 = m_activeEvents;
							if (m_activeEvents == null)
							{
								break;
							}
							bool flag3 = (nint)audioObject >= activeEvents2._size;
							AudioEvent[] items = activeEvents2._items;
							if (activeEvents2._items == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v286 @ rcx_v145 (AudioEvent[])+v220 @ r14_v51]");
							audioManager = (AudioManager)0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v286 @ rcx_v145 (AudioEvent[])+v220 @ r14_v51]");
							if ((nint)0 == 0)
							{
								break;
							}
							nint num2 = (nint)audioManager;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2188 @ rax_v227 (Il2CppClass<Core.Audio.AudioManager>)+198]");
							reference = ref *(GridManager.Grid*)null;
							obj4 = this + 308;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v286 @ rcx_v145 (AudioEvent[])+v220 @ r14_v51]");
							((MonoManager)0).Init();
							audioObject = (AudioObject)(audioObject - 1);
							obj6 -= 8;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v286 @ rcx_v145 (AudioEvent[])+v220 @ r14_v51]");
							if ((nint)0 >= (nint)0)
							{
								continue;
							}
							goto IL_0dfa;
						}
					}
				}
			}
		}
		goto IL_0d09;
		IL_0dfa:
		if (s_ambientUpdate != (ProfilerMarker)(object)0)
		{
			ProfilerUnsafeUtility.BeginSample((IntPtr)s_ambientUpdate);
			AudioManager audioManager = (AudioManager)s_ambientUpdate;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1211 @ rax_v87+C0]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1211 @ rax_v87+C0]");
		nint num4 = 0;
		object value = null;
		List<PlayerWrapper_Local>.Enumerator enumerator = default;
		NativeParallelHashMap<int, int> nativeParallelHashMap = default;
		object obj13 = default;
		while (enumerator.MoveNext())
		{
			object obj7 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ r15_v40+70]");
			if ((nint)0 == 0)
			{
				continue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ r15_v40+70]");
			PlayerCamera playerCamera = (PlayerCamera)0;
			bool flag4 = (object)m_masterListener == null;
			AudioListenerPosition masterListener = m_masterListener;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ r15_v40+70]");
			Transform transform = masterListener.UpdateVirtualListenerTransform((PlayerCamera)0);
			bool flag5 = (object)transform == null;
			Vector3 position = transform.position;
			CameraGridCull cameraGridCull = playerCamera.m_cameraGridCull;
			bool flag6 = playerCamera.m_cameraGridCull == null;
			bool flag7 = cameraGridCull.m_visibleCells == (NativeParallelHashMap<int, int>)(object)0;
			reference = ref *(GridManager.Grid*)null;
			Transform transform2 = transform;
			if (!flag7)
			{
				bool isEmpty = nativeParallelHashMap.IsEmpty;
				reference = ref *(GridManager.Grid*)null;
				transform2 = transform;
				if (!isEmpty)
				{
					bool isEmpty2 = nativeParallelHashMap.IsEmpty;
					bool flag8 = !isEmpty2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v3085 @ rax_v185 (System.Boolean)+60]");
					bool flag9 = (nint)0 == 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v3085 @ rax_v185 (System.Boolean)+60]");
					nint num5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ r15_v40+DC]");
					bool flag10 = ((Dictionary<System.Int32Enum, object>)num5).TryGetValue((System.Int32Enum)0, out value);
					bool flag11 = !flag10;
					num3 = 0;
					reference = ref *(GridManager.Grid*)(&value);
					if (flag11)
					{
						continue;
					}
					Type typeFromHandle = typeof(GridHelper);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ r15_v40+DC]");
					bool flag12 = ((Dictionary<ELocalPlayerId, GridManager.Grid>)(object)typeFromHandle).TryGetValue(ELocalPlayerId.Primary, out *(GridManager.Grid*)(&value));
					bool flag13 = !flag12;
					bool flag14 = value == null;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2847 @ rax_v190 (System.Boolean)+70]");
					bool flag15 = (nint)0 == 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2847 @ rax_v190 (System.Boolean)+70]");
					nint num6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ stack_-1E8_v34 (System.Object)+10]");
					bool flag16 = ((Dictionary<ELocalPlayerId, GridManager.Grid>)num6).TryGetValue(ELocalPlayerId.Primary, out var value2);
					bool flag17 = !flag16;
					float num7 = position.x - (float)value2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2847 @ rax_v190 (System.Boolean)+70]");
					nint num8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ stack_-1E8_v34 (System.Object)+10]");
					bool flag18 = ((Dictionary<ELocalPlayerId, GridManager.Grid>)num8).TryGetValue(ELocalPlayerId.Primary, out value2);
					bool flag19 = !flag18;
					bool flag20 = ((CalendarManager)flag18).IsInTimeWindow(m_nightAudioWindow);
					num3 = s_ambientSkipStride;
					bool flag21 = ((Dictionary<ELocalPlayerId, GridManager.Grid>)(&num4)).TryGetValue((ELocalPlayerId)m_ambientUpdateCells, out *(GridManager.Grid*)m_ambientSkipIndex);
					reference = ref *(GridManager.Grid*)m_ambientSkipIndex;
					object obj8 = 0;
					while ((nint)obj8 < (flag21 ? 1 : 0))
					{
						Exception ambientUpdateCells = (Exception)(object)m_ambientUpdateCells;
						bool flag22 = m_ambientUpdateCells == null;
						object obj9 = obj8;
						string message = ambientUpdateCells._message;
						bool flag23 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj9) >= System.Runtime.CompilerServices.Unsafe.As<string, UIntPtr>(ref message);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v897 @ rcx_v127 (System.Exception)+20+v883 @ rdi_v59*4]");
						reference = ref *(GridManager.Grid*)null;
						bool flag24 = value == null;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ stack_-1E8_v34 (System.Object)+28]");
						object obj10 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ stack_-1E8_v34 (System.Object)+28]");
						bool flag25 = (nint)0 == 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v897 @ rcx_v127 (System.Exception)+20+v883 @ rdi_v59*4]");
						nint num9 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1013 @ rdx_v88+18]");
						bool flag26 = num9 >= 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v897 @ rcx_v127 (System.Exception)+20+v883 @ rdi_v59*4]");
						object obj11 = (nint)0 * (nint)88;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4402 @ rcx_v128+40+v1013 @ rdx_v88]");
						object obj12 = 0;
						float num10 = (float)obj13 - position.z;
						float num11 = (float)obj13 - num7;
						float num12 = num11 * num11;
						float num13 = num10 * num10;
						float num14 = num12 + num13;
						float num15 = num14 + num14;
						float num16 = num15 + 1f;
						float a_weight = 1f / num16;
						bool flag28;
						SoundData_Ambience a_ambience;
						if (flag20)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4402 @ rcx_v128+40+v1013 @ rdx_v88]");
							bool flag27 = (nint)0 == 0;
							flag28 = flag27;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1128 @ xmm6_v42+B0]");
							a_ambience = (SoundData_Ambience)0;
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4402 @ rcx_v128+40+v1013 @ rdx_v88]");
							bool flag29 = (nint)0 == 0;
							flag28 = flag29;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1128 @ xmm6_v42+A8]");
							a_ambience = (SoundData_Ambience)0;
						}
						SetAmbienceData(a_ambience, a_weight);
						obj8++;
						num3 = unchecked((nint)null);
					}
					transform2 = transform;
				}
			}
			int ambientSkipIndex = ++m_ambientSkipIndex % s_ambientSkipStride;
			m_ambientSkipIndex = ambientSkipIndex;
			List<AudioEvent> activeEvents3 = m_activeEvents;
			bool flag30 = m_activeEvents == null;
			AudioObject audioObject2 = (AudioObject)activeEvents3._size;
			while (true)
			{
				audioObject2 = (AudioObject)(audioObject2 - 1);
				if ((nint)audioObject2 < 0)
				{
					break;
				}
				bool flag31 = m_activeEvents == null;
				Dictionary<ELocalPlayerId, GridManager.Grid> dictionary = (Dictionary<ELocalPlayerId, GridManager.Grid>)((Dictionary<ELocalPlayerId, GridManager.Grid>)(object)m_activeEvents).TryGetValue((ELocalPlayerId)audioObject2, out reference);
				bool flag32 = dictionary == null;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ r15_v40+38]");
				bool flag33 = ((Dictionary<TKey, TValue>)(object)dictionary).ContainsKey((TKey)0);
				float x = position.x;
				num3 = (nint)transform2;
				reference = ref *(GridManager.Grid*)(&x);
			}
		}
		AudioManager audioManager2 = default;
		((ProfilerMarker.AutoScope*)(&audioManager2))->Dispose();
		List<AudioEvent> activeEvents4 = m_activeEvents;
		bool flag34 = (nint)m_activeEvents < 0;
		nint num17;
		if (m_activeEvents != null)
		{
			object obj14 = activeEvents4._size - 1;
			num17 = 0;
			if (flag34)
			{
				goto IL_0ab6;
			}
			object obj15 = obj14 * 8;
			object obj16 = obj15 + 32;
			nint num18 = num3;
			ref GridManager.Grid reference2 = ref reference;
			while (true)
			{
				List<AudioEvent> activeEvents5 = m_activeEvents;
				if (m_activeEvents == null)
				{
					break;
				}
				bool flag35 = (nint)obj14 >= activeEvents5._size;
				AudioEvent[] items2 = activeEvents5._items;
				if (activeEvents5._items == null)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
				AudioEvent audioEvent = (AudioEvent)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
				nint num19;
				if (!((AudioEvent)0).CulledByListener())
				{
					if (audioEvent.m_assignedAudioObject != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
						((AudioEvent)0).UpdateAssignedAudioObject();
						num19 = (nint)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2);
					}
					else
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
						bool audioObject3 = GetAudioObject((AudioEvent)0, out var a_objectOut);
						bool flag36 = !audioObject3;
						num18 = unchecked((nint)null);
						num19 = (nint)(&a_objectOut);
						if (!flag36)
						{
							nint num20 = (nint)audioEvent;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4052 @ r8_v61 (Il2CppClass<Core.Audio.AudioManager+AudioEvent>)+1B0]");
							num19 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
							((AudioEvent)0).BindAudioObject(a_objectOut);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
							((AudioEvent)0).UpdateAssignedAudioObject();
							num18 = unchecked((nint)null);
						}
					}
				}
				else
				{
					bool flag37 = audioEvent.m_assignedAudioObject == null;
					num19 = (nint)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2);
					if (!flag37)
					{
						ReturnToPool(audioEvent.m_assignedAudioObject);
						audioEvent.m_assignedAudioObject = null;
						num19 = unchecked((nint)null);
					}
				}
				nint num21 = (nint)audioEvent;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v3997 @ rdx_v56 (Il2CppClass<Core.Audio.AudioManager+AudioEvent>)+1F0]");
				num17 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
				bool flag38 = ((AudioEvent)0).IsConsumed();
				bool flag39 = (flag38 ? 1 : 0) < (false ? 1 : 0);
				if (flag38)
				{
					if (audioEvent.m_assignedAudioObject != null)
					{
						audioEvent.m_assignedAudioObject.Reset();
						if (m_activeAO == null)
						{
							break;
						}
						bool flag40 = ((List<object>)(object)m_activeAO).Remove((object)audioEvent.m_assignedAudioObject);
						if (m_pooledAO == null)
						{
							break;
						}
						bool flag41 = m_pooledAO.Remove(audioEvent.m_assignedAudioObject);
						audioEvent.m_assignedAudioObject = null;
					}
					flag39 = (nint)m_activeEvents < 0;
					if (m_activeEvents == null)
					{
						break;
					}
					List<AudioEvent> activeEvents6 = m_activeEvents;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
					bool flag42 = ((List<object>)(object)activeEvents6).Remove((object)0);
					num19 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v263 @ rbx_v52 (AudioEvent[])+v144 @ r12_v38]");
					num17 = 0;
				}
				obj14--;
				obj16 -= 8;
				object obj17 = !flag39;
				num3 = num18;
				reference = ref *(GridManager.Grid*)num19;
				reference2 = ref *(GridManager.Grid*)num19;
				if (obj17 != null)
				{
					continue;
				}
				goto IL_0ab6;
			}
		}
		goto IL_0d09;
		IL_0d09:
		throw new NullReferenceException();
		IL_0ab6:
		bool flag43 = WeatherDataSO.IsAnyPlayerOnWeatherLevel();
		bool flag44 = !flag43;
		List<EnviroManager.WeatherState>.Enumerator enumerator2 = (List<EnviroManager.WeatherState>.Enumerator)0;
		if (!flag44)
		{
			if (((Dictionary<ELocalPlayerId, GridManager.Grid>)null).TryGetValue((ELocalPlayerId)num17, out reference))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v499 @ rax_v110 (System.Boolean)+60]");
				num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v499 @ rax_v110 (System.Boolean)+60]");
				if ((nint)0 != 0)
				{
					List<EnviroManager.WeatherState>.Enumerator enumerator3 = default;
					while (enumerator3.MoveNext())
					{
						object obj18 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1601 @ rbx_v50+20]");
						object obj19 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1601 @ rbx_v50+20]");
						bool flag45 = (nint)0 == 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2014 @ rax_v117+38]");
						AudioObject audioObject4 = (AudioObject)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2014 @ rax_v117+38]");
						bool flag47;
						if ((nint)0 != 0)
						{
							bool flag46 = (object)audioObject4.m_audioSource == null;
							flag47 = !flag46;
						}
						else
						{
							flag47 = false;
						}
						if (!flag47)
						{
							continue;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1601 @ rbx_v50+28]");
						float num22 = 0f;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1601 @ rbx_v50+28]");
						if ((nint)0 > (nint)0)
						{
							num22 ^= -0f;
						}
						if (!(0f > num22))
						{
							if (num22 > 1f)
							{
								num22 = 1f;
							}
						}
						else
						{
							num22 = 0f;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1601 @ rbx_v50+20]");
						object obj20 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1601 @ rbx_v50+20]");
						bool flag48 = (nint)0 == 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1598 @ rdx_v48+38]");
						SetAmbienceData((SoundData_Ambience)0, num22);
						num3 = unchecked((nint)null);
					}
					num17 = 0;
					enumerator2 = (List<EnviroManager.WeatherState>.Enumerator)(&enumerator3);
					goto IL_10db;
				}
			}
			goto IL_0d09;
		}
		goto IL_10db;
		IL_10db:
		if (((Dictionary<ELocalPlayerId, GridManager.Grid>)enumerator2).TryGetValue((ELocalPlayerId)num17, out reference))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v500 @ rax_v98 (System.Boolean)+68]");
			UpdateRadio(0f);
			if (m_radio != null)
			{
				Radio radio = m_radio;
				float num23 = (radio.m_currentGlobalVolume = s_musicVolumeOffset * musicAutoDuckVolume);
				if ((object)radio.m_musicSource == null)
				{
					goto IL_0d09;
				}
				float num24 = num23 * radio.m_currentLocalVolume;
				float volume = num24 * radio.m_currentFadeVolume;
				radio.m_musicSource.volume = volume;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v4+70]");
			UpdateAmbience(0f);
			return;
		}
		goto IL_0d09;
	}

	private void ValidateForAudioObject(AudioEvent a_eventIn)
	{
		if (!a_eventIn.CulledByListener())
		{
			if (a_eventIn.m_assignedAudioObject == null)
			{
				if (!GetAudioObject(a_eventIn, out var a_objectOut))
				{
					return;
				}
				a_eventIn.BindAudioObject(a_objectOut);
			}
			a_eventIn.UpdateAssignedAudioObject();
		}
		else if (a_eventIn.m_assignedAudioObject != null)
		{
			ReturnToPool(a_eventIn.m_assignedAudioObject);
			a_eventIn.m_assignedAudioObject = null;
		}
	}

	public void TerminateEvent(AudioEvent a_event)
	{
		if (a_event.m_assignedAudioObject != null)
		{
			ReturnToPool(a_event.m_assignedAudioObject);
			a_event.m_assignedAudioObject = null;
		}
		bool flag = ((List<object>)(object)m_activeEvents).Remove((object)a_event);
	}

	private void ReturnToPool(AudioObject a_obj)
	{
		a_obj.Reset();
		bool flag = ((List<object>)(object)m_activeAO).Remove((object)a_obj);
		bool flag2 = m_pooledAO.Remove(a_obj);
	}

	private unsafe bool GetAudioObject(AudioEvent a_eventIn, out AudioObject a_objectOut)
	{
		//IL_007f: Expected Obj, but got I4
		//IL_0088: Expected Obj, but got I4
		//IL_0091: Expected Obj, but got I4
		//IL_013f: Expected Obj, but got I
		//IL_0171: Expected Obj, but got I
		//IL_0717: Expected Obj, but got I4
		//IL_04b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bd: Expected Obj, but got Unknown
		//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cb: Expected Obj, but got Unknown
		//IL_0219: Expected Obj, but got I
		//IL_02b3: Expected Obj, but got I
		//IL_0342: Expected Obj, but got I
		//IL_0769: Expected Obj, but got I4
		//IL_0783: Expected Obj, but got I4
		//IL_049c: Expected Obj, but got I
		//IL_062a->IL06e0: Incompatible stack heights: 1 vs 0
		//IL_0659->IL06e0: Incompatible stack heights: 1 vs 0
		//IL_0685->IL06e0: Incompatible stack heights: 1 vs 0
		//IL_015f->IL06e0: Incompatible stack heights: 1 vs 0
		//IL_06b8->IL07ed: Incompatible stack heights: 1 vs 0
		//IL_018e->IL06e0: Incompatible stack heights: 1 vs 0
		//IL_04e5->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_01b7->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_04f7->IL07c9: Incompatible stack heights: 2 vs 0
		//IL_01de->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0203->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0251->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0278->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_029d->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_02e0->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0307->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_032c->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_043a->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0461->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0402->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0486->IL06e0: Incompatible stack heights: 2 vs 0
		//IL_0505->IL0505: Incompatible stack heights: 2 vs 0
		ref AudioObject reference;
		if (a_eventIn != null)
		{
			if (a_eventIn.m_preventDupes && !a_eventIn.m_IsLooping)
			{
				List<AudioObject> activeAO = m_activeAO;
				if (m_activeAO == null)
				{
					goto IL_06e0;
				}
				object obj = 32;
				object obj2 = 0;
				object obj3 = 0;
				object obj5 = default;
				object obj6 = default;
				object obj7 = default;
				object obj11 = default;
				while ((nint)obj3 < activeAO._size)
				{
					List<AudioObject> activeAO2 = m_activeAO;
					if (m_activeAO != null)
					{
						if ((nint)obj2 >= activeAO2._size)
						{
							goto IL_06b8;
						}
						AudioObject[] items = activeAO2._items;
						if (activeAO2._items != null)
						{
							bool flag = (nint)obj2 >= items.Length;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v158 @ rcx_v28 (AudioObject[])+v121 @ r15_v11]");
							AudioClip audioClip = (AudioClip)0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v158 @ rcx_v28 (AudioObject[])+v121 @ r15_v11]");
							if ((nint)0 != 0)
							{
								AudioClip audioClip2 = (AudioClip)(nint)((UnityEngine.Object)audioClip).m_CachedPtr;
								if (((UnityEngine.Object)audioClip).m_CachedPtr != (IntPtr)0)
								{
									bool flag2 = ((UnityEngine.Object)audioClip2).m_CachedPtr == (IntPtr)0;
									object obj4 = Behaviour.get_isActiveAndEnabled_Injected(((UnityEngine.Object)audioClip2).m_CachedPtr);
									if (obj4 == null)
									{
										goto IL_04a5;
									}
									if (m_activeAO != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
										if (obj5 != null)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rax_v43+10]");
											if ((nint)0 != 0)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rax_v43+10]");
												if (!((AudioSource)0).isPlaying)
												{
													goto IL_04a5;
												}
												if (m_activeAO != null)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
													if (obj6 != null)
													{
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v144 @ rax_v45+10]");
														if ((nint)0 != 0)
														{
															Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v144 @ rax_v45+10]");
															if (((AudioSource)0).loop)
															{
																goto IL_04a5;
															}
															if (m_activeAO != null)
															{
																Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
																if (obj7 != null)
																{
																	Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rax_v47+10]");
																	if ((nint)0 != 0)
																	{
																		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rax_v47+10]");
																		AudioClip clip = ((AudioSource)0).clip;
																		AudioClip clip2 = a_eventIn.m_clip;
																		bool flag3 = (object)a_eventIn.m_clip == null;
																		bool flag4 = (object)clip == null;
																		object obj8 = flag4 & flag3;
																		bool flag5 = obj8 == null;
																		object obj9 = !flag5;
																		if (obj9 == null)
																		{
																			bool flag6;
																			if ((object)a_eventIn.m_clip != null)
																			{
																				if ((object)clip != null)
																				{
																					object obj10 = (object)clip - (object)a_eventIn.m_clip;
																					flag6 = obj10 == null;
																				}
																				else
																				{
																					flag6 = ((UnityEngine.Object)clip2).m_CachedPtr == (IntPtr)0;
																				}
																			}
																			else
																			{
																				if ((object)clip == null)
																				{
																					goto IL_06e0;
																				}
																				flag6 = ((UnityEngine.Object)clip).m_CachedPtr == (IntPtr)0;
																			}
																			if (!flag6)
																			{
																				goto IL_04a5;
																			}
																		}
																		if (m_activeAO != null)
																		{
																			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
																			if (obj11 != null)
																			{
																				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rax_v55+10]");
																				if ((nint)0 != 0)
																				{
																					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rax_v55+10]");
																					float time = ((AudioSource)0).time;
																					if (!(s_duplicateSoundThreshold > time))
																					{
																						goto IL_04a5;
																					}
																					goto IL_04f7;
																				}
																			}
																		}
																	}
																}
															}
														}
													}
												}
											}
										}
									}
								}
							}
						}
					}
					goto IL_06e0;
					IL_04a5:
					activeAO = m_activeAO;
					obj2++;
					obj += 8;
					if (m_activeAO != null)
					{
						obj3 = obj2;
						continue;
					}
					goto IL_06e0;
				}
			}
			List<AudioObject> pooledAO = m_pooledAO;
			if (m_pooledAO != null)
			{
				if (pooledAO._size <= 0)
				{
					Log.Error("Audio pool - unable to get a sound emitter; consider increasing pool size.");
					reference = ref *(AudioObject*)null;
					goto IL_0505;
				}
				if (m_pooledAO != null)
				{
					if (pooledAO._size <= 0)
					{
						goto IL_06b8;
					}
					AudioClip items2 = (AudioClip)(object)pooledAO._items;
					if (pooledAO._items != null)
					{
						bool flag7 = (nint)items2.m_PCMReaderCallback <= 0;
						if (m_pooledAO != null)
						{
							m_pooledAO.RemoveAt(0);
							if (m_activeAO != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18004E0F0");
								if (items2.m_PCMSetPositionCallback != null)
								{
									((AudioObject)(object)items2.m_PCMSetPositionCallback).Reset();
									reference = ref *(AudioObject*)items2.m_PCMSetPositionCallback;
									return true;
								}
							}
						}
					}
				}
			}
		}
		goto IL_06e0;
		IL_06e0:
		throw new NullReferenceException();
		IL_0505:
		return false;
		IL_06b8:
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		goto IL_06e0;
		IL_04f7:
		reference = ref *(AudioObject*)null;
		goto IL_0505;
	}

	public bool IsMusicDisabled()
	{
		return bMusicDisabled;
	}

	public void ToggleMusicDisabled()
	{
		bool flag = !bMusicDisabled;
		bMusicDisabled = flag;
		SetVolumes(cachedSoundVolume, cachedMusicVolume);
	}

	private void ImmediateUpdateMusicVolume()
	{
		if (m_radio != null)
		{
			Radio radio = m_radio;
			float num = (radio.m_currentGlobalVolume = s_musicVolumeOffset * musicAutoDuckVolume) * radio.m_currentLocalVolume;
			float volume = num * radio.m_currentFadeVolume;
			radio.m_musicSource.volume = volume;
		}
	}

	public void SetVolumes()
	{
		PlatformOptions options = GameOptions.Options;
		float option = options.GetOption(EOptionsKeys.master_volume, 1f);
		PlatformOptions options2 = GameOptions.Options;
		float option2 = options2.GetOption(EOptionsKeys.music_volume, 1f);
		PlatformOptions options3 = GameOptions.Options;
		float option3 = options3.GetOption(EOptionsKeys.sfx_volume, 1f);
		SetVolumes(option3, option2, option);
	}

	public void SetVolumes(float soundVolume, float musicVolume, float masterVolume = 1f)
	{
		//IL_00b8: Expected F4, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A1AE]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		float num = soundVolume * masterVolume;
		float num2 = musicVolume * masterVolume;
		cachedSoundVolume = num;
		cachedMusicVolume = num2;
		AudioMixer audioMixer = gameSoundMixerGroup.audioMixer;
		bool flag = !(0.001f < cachedSoundVolume);
		float num3 = 0.001f;
		if (!flag)
		{
			num3 = cachedSoundVolume;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180572460");
		float value = num3 * 20f;
		bool flag2 = audioMixer.SetFloat("SoundMasterVolume", value);
		AudioMixer audioMixer2 = musicMixerGroup.audioMixer;
		float num4 = ((!bMusicDisabled) ? cachedMusicVolume : 0f);
		bool flag3 = !(0.001f < num4);
		float num5 = 0.001f;
		if (!flag3)
		{
			num5 = num4;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180572460");
		float value2 = num5 * 20f;
		bool flag4 = audioMixer2.SetFloat("MusicMasterVolume", value2);
	}

	private void EVENT_OnTriggerGlobal(SoundData a_soundData, bool a_preventDuplicates, bool a_looping)
	{
		AudioEvent_Global audioEvent_Global = PlaySoundGlobal(a_soundData, a_preventDuplicates, a_looping);
	}

	private unsafe void EVENT_OnTriggerPositional(Vector3 a_position, SoundData a_soundData, bool a_preventDuplicates, bool a_looping)
	{
		//IL_0016: Expected VT, but got Ref
		object obj = default;
		bool bLooping = default;
		AudioEvent_Positional audioEvent_Positional = PlaySoundPositional((Vector3)(&obj), a_soundData, a_preventDuplicates, bLooping);
	}

	private unsafe void EVENT_OnTriggerActor(int a_actor, Vector3 a_localOffset, SoundData a_soundData)
	{
		//IL_0012: Expected VT, but got Ref
		object obj = default;
		PlaySoundActor(a_actor, (Vector3)(&obj), a_soundData);
	}

	public unsafe void TriggerSoundActor(int a_actorId, Vector3 a_localOffset, SoundData a_soundData)
	{
		//IL_0033: Expected VT, but got Ref
		//IL_0033: Expected Obj, but got I
		//IL_004a: Expected VT, but got Ref
		NetworkCallbackBase triggerActor = TriggerActor;
		((NetworkCallbackBase)TriggerActor).TryRegister();
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rbx_v2 (Core.Utils.NetworkCallbackBase)+20]");
		float num = default;
		((Callback<int, Vector3, object>)0).Invoke(a_actorId, (Vector3)(&num), a_soundData);
		((NetworkCallback<int, Vector3, object>)(object)TriggerActor).InvokeNetwork(a_actorId, (Vector3)(&num), (object)a_soundData);
	}

	public unsafe void PlaySoundActor(int a_actorId, Vector3 a_localOffset, SoundData a_soundData)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0130: Invalid comparison between VT and I4
		//IL_0152: Expected VT, but got Ref
		//IL_016c: Expected Obj, but got I
		//IL_0186: Expected Obj, but got VT
		//IL_01b1: Expected Obj, but got VT
		//IL_01c8: Expected VT, but got Ref
		//IL_01d1: Expected Ref, but got VT
		//IL_01de: Invalid comparison between VT and I4
		//IL_025a: Expected VT, but got Ref
		//IL_0203: Expected VT, but got Ref
		//IL_0213: Expected Obj, but got VT
		//IL_02f1->IL026f: Incompatible stack heights: 1 vs 0
		//IL_0352->IL026f: Incompatible stack heights: 2 vs 0
		//IL_0379->IL0379: Incompatible stack heights: 2 vs 0
		//IL_0218->IL0357: Incompatible stack heights: 0 vs 2
		object obj2 = default;
		object obj = (object)(&obj2);
		if (a_actorId <= 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18001AB70");
		MonoManager monoManager = default;
		bool bPreventDuplicates;
		Vector3 position;
		SoundData soundData;
		AudioManager audioManager;
		if ((object)monoManager != null)
		{
			if (!monoManager.TryGetModule<ActorVisuals>(out var a_module))
			{
				return;
			}
			if ((object)a_module != null)
			{
				Vector3 ret = default;
				if (!a_module.TryGetVisualForActor(a_actorId, out var a_visual))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180698050");
					ComponentCollection<PositionModule.Component> componentCollection = default;
					if (componentCollection != null)
					{
						PositionModule.Component component = componentCollection.Get(a_actorId);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-68]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-70]");
						_ = 0;
						PositionModule.Component component2 = componentCollection.Get(a_actorId);
						if (component2 != (PositionModule.Component)(object)0)
						{
							PositionModule.Component.LevelPosition levelPosition = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 32));
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-7C]");
							obj = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-6C]");
							_ = 0;
							if (!((CameraManager)component2).PositionVisible(levelPosition))
							{
								return;
							}
							PositionModule.Component component3 = ((ComponentCollection<PositionModule.Component>)levelPosition).Get(0);
							PositionModule.Component component4 = (PositionModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 96));
							Vector3 unityWorldPosition = ((PositionModule.Component*)component4)->UnityWorldPosition;
							if (component3 != (PositionModule.Component)(object)0)
							{
								bPreventDuplicates = true;
								position = (Vector3)(&ret);
								soundData = a_soundData;
								audioManager = (AudioManager)component3;
								goto IL_0357;
							}
						}
					}
				}
				else if ((object)a_visual != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v252 @ stack_-E0_v9 (Core.Visuals.Types.ActorVisual)+10]");
					bool flag = (nint)0 == 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v252 @ stack_-E0_v9 (Core.Visuals.Types.ActorVisual)+10]");
					IntPtr gcHandlePtr = Component.get_transform_Injected((IntPtr)0);
					Transform transform = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Transform>(gcHandlePtr);
					if ((object)transform != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rax_v25 (UnityEngine.Transform)+10]");
						bool flag2 = (nint)0 == 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v276 @ rax_v25 (UnityEngine.Transform)+10]");
						float position2 = default;
						Transform.TransformPoint_Injected((IntPtr)0, ref *(Vector3*)(&position2), out ret);
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
						AudioManager audioManager2 = default;
						if ((object)audioManager2 != null)
						{
							bPreventDuplicates = true;
							position = (Vector3)(&position2);
							soundData = a_soundData;
							audioManager = audioManager2;
							goto IL_0357;
						}
					}
				}
			}
		}
		throw new NullReferenceException();
		IL_0357:
		bool bLooping = default;
		AudioEvent_Positional audioEvent_Positional = audioManager.PlaySoundPositional(position, soundData, bPreventDuplicates, bLooping);
	}

	public unsafe void TriggerSoundPositional(Vector3 a_position, SoundData a_soundData, bool a_preventDuplicates = true, bool a_looping = false)
	{
		//IL_0037: Expected VT, but got Ref
		//IL_0037: Expected Obj, but got I
		//IL_0053: Expected VT, but got Ref
		NetworkCallbackBase triggerPositional = TriggerPositional;
		((NetworkCallbackBase)TriggerPositional).TryRegister();
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rdi_v2 (Core.Utils.NetworkCallbackBase)+20]");
		float num = default;
		bool a_ = default;
		((Callback<Vector3, object, bool, bool>)0).Invoke((Vector3)(&num), a_soundData, a_preventDuplicates, a_);
		((NetworkCallback<Vector3, object, bool, bool>)(object)TriggerPositional).InvokeNetwork((Vector3)(&num), (object)a_soundData, a_preventDuplicates, a_);
	}

	public unsafe AudioEvent_Positional PlaySoundPositional(Vector3 position, SoundData soundData, bool bPreventDuplicates = true, bool bLooping = false)
	{
		//IL_0092: Expected VT, but got Ref
		if ((object)soundData != null)
		{
			AudioClip clip = soundData.GetClip();
			float volume = soundData.GetVolume();
			float pitch = soundData.GetPitch();
			float distMul = soundData.GetDistMul();
			object obj = default;
			float volume2 = default;
			float pitch2 = default;
			float distMul2 = default;
			bool bPreventDuplicates2 = default;
			bool bLooping2 = default;
			return PlaySoundPositional((Vector3)(&obj), null, clip, volume2, pitch2, distMul2, bPreventDuplicates2, bLooping2);
		}
		return (AudioEvent_Positional)(object)new NullReferenceException();
	}

	public unsafe AudioEvent_Positional PlaySoundPositional(Transform positionTransform, SoundData soundData, bool bPreventDuplicates = true, bool bLooping = false)
	{
		//IL_0064: Expected VT, but got Ref
		bool flag = ((UnityEngine.Object)positionTransform).m_CachedPtr == (IntPtr)0;
		Transform.get_position_Injected(((UnityEngine.Object)positionTransform).m_CachedPtr, out Vector3 _);
		AudioClip clip = soundData.GetClip();
		float volume = soundData.GetVolume();
		float pitch = soundData.GetPitch();
		float distMul = soundData.GetDistMul();
		object obj = default;
		float volume2 = default;
		float pitch2 = default;
		float distMul2 = default;
		bool bPreventDuplicates2 = default;
		bool bLooping2 = default;
		return PlaySoundPositional((Vector3)(&obj), positionTransform, clip, volume2, pitch2, distMul2, bPreventDuplicates2, bLooping2);
	}

	public AudioEvent_Positional PlaySoundPositional(Vector3 position, Transform positionTransform, AudioClip clip, float volume, float pitch, float distMul, bool bPreventDuplicates = true, bool bLooping = false)
	{
		//IL_017a: Expected F4, but got I
		//IL_00cf: Expected VT, but got F4
		AudioEvent_Positional audioEvent_Positional;
		if ((object)clip != null && ((UnityEngine.Object)clip).m_CachedPtr != (IntPtr)0)
		{
			audioEvent_Positional = new AudioEvent_Positional();
			((AudioEvent)audioEvent_Positional).m_fadeSpeed = -1f;
			((AudioEvent)audioEvent_Positional).m_baseVolume = 1f;
			((AudioEvent)audioEvent_Positional).m_modVolume = 1f;
			((AudioEvent)audioEvent_Positional).m_basePitch = 1f;
			((AudioEvent)audioEvent_Positional).m_modPitch = 1f;
			audioEvent_Positional.Init();
			if (audioEvent_Positional != null)
			{
				((AudioEvent)audioEvent_Positional).m_clip = clip;
				IntPtr intPtr = default;
				((AudioEvent)audioEvent_Positional).m_baseVolume = (nint)intPtr;
				float basePitch = default;
				((AudioEvent)audioEvent_Positional).m_basePitch = basePitch;
				Transform followTransform = default;
				audioEvent_Positional.m_followTransform = followTransform;
				audioEvent_Positional.m_position = (Vector3)position.x;
				bool isLooping = default;
				((AudioEvent)audioEvent_Positional).m_IsLooping = isLooping;
				float distanceMul = default;
				audioEvent_Positional.m_distanceMul = distanceMul;
				bool preventDupes = default;
				((AudioEvent)audioEvent_Positional).m_preventDupes = preventDupes;
				_ = position.z;
				if (m_activeEvents != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18004E270");
					goto IL_0199;
				}
			}
			return (AudioEvent_Positional)(object)new NullReferenceException();
		}
		audioEvent_Positional = null;
		goto IL_0199;
		IL_0199:
		return audioEvent_Positional;
	}

	public AudioEvent_Global PlaySoundUI(SoundData soundData, float a_pitchMod)
	{
		if ((object)soundData != null)
		{
			AudioClip clip = soundData.GetClip();
			float volume = soundData.GetVolume();
			float pitch = soundData.GetPitch();
			float num = default;
			float pitch2 = num + a_pitchMod;
			bool bPreventDuplicates = default;
			bool bLooping = default;
			return PlaySoundGlobal(clip, num, pitch2, bPreventDuplicates, bLooping);
		}
		return (AudioEvent_Global)(object)new NullReferenceException();
	}

	public void TriggerSoundGlobal(SoundData a_soundData, bool a_preventDuplicates = true, bool a_looping = false)
	{
		//IL_0032: Expected Obj, but got I
		NetworkCallbackBase triggerGlobal = TriggerGlobal;
		((NetworkCallbackBase)TriggerGlobal).TryRegister();
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rbx_v2 (Core.Utils.NetworkCallbackBase)+20]");
		((Callback<object, bool, bool>)0).Invoke(a_soundData, a_preventDuplicates, a_looping);
		((NetworkCallback<object, bool, bool>)(object)TriggerGlobal).InvokeNetwork((object)a_soundData, a_preventDuplicates, a_looping);
	}

	public AudioEvent_Global PlaySoundGlobal(SoundData soundData, bool bPreventDuplicates = true, bool bLooping = false)
	{
		if ((object)soundData != null)
		{
			AudioClip clip = soundData.GetClip();
			float volume = soundData.GetVolume();
			float pitch = soundData.GetPitch();
			float num = default;
			bool bPreventDuplicates2 = default;
			bool bLooping2 = default;
			return PlaySoundGlobal(clip, num, num, bPreventDuplicates2, bLooping2);
		}
		return (AudioEvent_Global)(object)new NullReferenceException();
	}

	public AudioEvent_Global PlaySoundGlobal(AudioClip clip, float volume, float pitch, bool bPreventDuplicates = true, bool bLooping = false)
	{
		AudioEvent_Global audioEvent_Global;
		if ((object)clip != null && ((UnityEngine.Object)clip).m_CachedPtr != (IntPtr)0)
		{
			audioEvent_Global = new AudioEvent_Global();
			((AudioEvent)audioEvent_Global).m_fadeSpeed = -1f;
			((AudioEvent)audioEvent_Global).m_baseVolume = 1f;
			((AudioEvent)audioEvent_Global).m_modVolume = 1f;
			((AudioEvent)audioEvent_Global).m_basePitch = 1f;
			((AudioEvent)audioEvent_Global).m_modPitch = 1f;
			((AudioEvent)audioEvent_Global).Init();
			if (audioEvent_Global != null)
			{
				((AudioEvent)audioEvent_Global).m_clip = clip;
				bool isLooping = default;
				((AudioEvent)audioEvent_Global).m_IsLooping = isLooping;
				bool preventDupes = default;
				((AudioEvent)audioEvent_Global).m_preventDupes = preventDupes;
				((AudioEvent)audioEvent_Global).m_baseVolume = volume;
				((AudioEvent)audioEvent_Global).m_basePitch = pitch;
				if (m_activeEvents != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18004E270");
					goto IL_015e;
				}
			}
			return (AudioEvent_Global)(object)new NullReferenceException();
		}
		audioEvent_Global = null;
		goto IL_015e;
		IL_015e:
		return audioEvent_Global;
	}

	private void UpdateRadio(float a_deltaTime)
	{
		//IL_001d: Invalid comparison between I4 and F4
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Expected Obj, but got Unknown
		//IL_008b: Invalid comparison between F4 and Obj
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Expected Obj, but got Unknown
		//IL_016d: Invalid comparison between F4 and Obj
		//IL_00cc: Invalid comparison between F4 and I4
		Radio radio = m_radio;
		if (0f < radio.m_fadeSpeed)
		{
			float num = radio.m_fadeTargetVolume;
			float num2 = a_deltaTime * radio.m_fadeSpeed;
			float num3 = radio.m_fadeTargetVolume - radio.m_currentFadeVolume;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
			object obj = num3 & 0;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)num2) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
			{
				float num4 = radio.m_fadeTargetVolume - radio.m_currentFadeVolume;
				float num5 = ((num4 < 0f) ? (-1f) : 1f);
				float num6 = num5 * num2;
				num = num6 + radio.m_currentFadeVolume;
			}
			radio.m_currentFadeVolume = num;
			float num7 = radio.m_currentGlobalVolume * radio.m_currentLocalVolume;
			float volume = num7 * num;
			radio.m_musicSource.volume = volume;
			float num8 = radio.m_currentFadeVolume - radio.m_fadeTargetVolume;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
			object obj2 = num8 & 0;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.0001f) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj2))
			{
				radio.m_currentFadeVolume = radio.m_fadeTargetVolume;
				radio.m_fadeSpeed = -1f;
				radio.OnFadeComplete();
			}
		}
		if (!radio.m_isRadioPaused && radio.m_isRadioPlaying && !radio.m_stationIsEmpty && !radio.m_musicSource.isPlaying)
		{
			ref int a_index = default;
			bool flag = radio.m_activeRadioData.TrySkip(radio, 1, out RadioSound a_sound, out a_index);
			if (!flag)
			{
				radio.m_stationIsEmpty = true;
				radio.m_pendingFadeIn = flag;
			}
			else
			{
				radio.PlaySoundData(a_sound, true);
			}
		}
	}

	public void FadeOutMusic(float a_fadeTime)
	{
		if (m_radio != null)
		{
			m_radio.FadeOutAndStop(a_fadeTime);
		}
	}

	public void FadeInMusic(float a_fadeTime)
	{
		if (m_radio != null)
		{
			m_radio.FadeIn(a_fadeTime);
		}
	}

	public void SetMusicStation(int a_stationIndex, MusicData a_startingTrack = null)
	{
		if (m_radio != null)
		{
			m_radio.SetStation(a_stationIndex, a_startingTrack);
		}
	}

	public void CrossfadeMusicToStation(int a_stationIndex, MusicData a_startingTrack, float a_fadeOutTime, float a_fadeInTime)
	{
		if (m_radio != null)
		{
			m_radio.CrossfadeToStation(a_stationIndex, a_startingTrack, a_fadeOutTime, a_fadeInTime);
		}
	}

	public IEnumerator WaitForMusicFadeComplete()
	{
		<WaitForMusicFadeComplete>d__101 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	public Dictionary<SoundData_Ambience, AmbienceData> GetAmbienceStack()
	{
		return ambienceStack;
	}

	public void PrepAmbienceData()
	{
		//IL_0023: Expected Obj, but got I4
		//IL_002c: Expected Obj, but got I4
		Dictionary<object, object>.Enumerator enumerator = default;
		if (m_ambientSkipIndex == 0 && enumerator.MoveNext())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
			object obj = 0;
			object obj2 = 0;
			throw new NullReferenceException();
		}
	}

	public unsafe float CrossNormalizeAmbienceData()
	{
		//IL_0039: Expected VT, but got Ref
		float num = 1f;
		Dictionary<object, object>.Enumerator enumerator = default;
		object obj = default;
		while (enumerator.MoveNext())
		{
			bool flag = obj == null;
			Dictionary<object, object>.Enumerator enumerator2 = (Dictionary<object, object>.Enumerator)(&enumerator);
			if (!flag)
			{
				float num2 = num;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v231 @ stack_-40+10]");
				num = num2 + 0f;
				continue;
			}
			throw new NullReferenceException();
		}
		return 1f / num;
	}

	public void SetAmbienceData(SoundData_Ambience a_ambience, float a_weight)
	{
		if ((object)a_ambience != null && ((UnityEngine.Object)a_ambience).m_CachedPtr != (IntPtr)0)
		{
			if (!ambienceStack.TryGetValue(a_ambience, out var value))
			{
				AmbienceData ambienceData = new AmbienceData();
				ambienceData.m_prevTemporalSumWeight = a_weight;
				ambienceData.m_subPrevTemporalSumWeight = a_weight;
				ambienceData.m_temporalSumWeight = a_weight;
				ambienceData.m_currentWeight = 0f;
				ambienceData.m_isPriority = true;
				bool flag = ((Dictionary<object, object>)(object)ambienceStack).TryInsert((object)a_ambience, (object)ambienceData, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
			}
			else
			{
				float temporalSumWeight = a_weight + value.m_temporalSumWeight;
				value.m_temporalSumWeight = temporalSumWeight;
			}
		}
	}

	private AudioSource GetAmbientSource()
	{
		Stack<object> availableAmbientSources = (Stack<object>)(object)m_availableAmbientSources;
		if (m_availableAmbientSources != null)
		{
			if (availableAmbientSources._size <= 0)
			{
				return null;
			}
			object obj = ((Stack<object>)(object)m_availableAmbientSources).Pop();
			List<object> activeAmbientSources = (List<object>)(object)m_activeAmbientSources;
			if (m_activeAmbientSources != null)
			{
				int version = activeAmbientSources._version + 1;
				activeAmbientSources._version = version;
				object[] items = activeAmbientSources._items;
				if (activeAmbientSources._items != null)
				{
					if (activeAmbientSources._size >= items.Length)
					{
						((List<object>)(object)m_activeAmbientSources).AddWithResize(obj);
						return (AudioSource)obj;
					}
					int size = activeAmbientSources._size + 1;
					activeAmbientSources._size = size;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
					return (AudioSource)obj;
				}
			}
		}
		return (AudioSource)(object)new NullReferenceException();
	}

	public void ReturnAmbientSource(AudioSource a_source)
	{
		if (!((List<object>)(object)m_activeAmbientSources).Remove((object)a_source))
		{
			string text = ((UnityEngine.Object)a_source).GetName();
			string a_message = "Attempting to return Non active ambient source: " + text;
			Log.Error(a_message);
		}
		bool flag = ((UnityEngine.Object)a_source).m_CachedPtr == (IntPtr)0;
		AudioSource.Stop_Injected(((UnityEngine.Object)a_source).m_CachedPtr, true);
		((Stack<object>)(object)m_availableAmbientSources).Push((object)a_source);
	}

	private unsafe void UpdateAmbience(float a_timeDelta)
	{
		//IL_06b4: Expected Obj, but got I4
		//IL_00e6: Expected VT, but got Ref
		//IL_03a7: Expected Obj, but got I4
		//IL_0846: Expected Obj, but got I4
		//IL_0468: Expected VT, but got Ref
		//IL_04be: Expected VT, but got Ref
		//IL_05ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b0: Expected Obj, but got Unknown
		List<SoundData_Ambience> list = ambienceKeyList;
		int version = list._version + 1;
		list._version = version;
		list._size = 0;
		if (list._size > 0)
		{
			Array.Clear(list._items, 0, list._size);
		}
		object obj = m_ambientSkipIndex + 1;
		float num = (float)obj * s_rcpAmbientSkipStride;
		int num2 = 0;
		Dictionary<object, object>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
			AmbienceData ambienceData = null;
			Dictionary<object, object>.Enumerator enumerator2 = (Dictionary<object, object>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		List<SoundData_Ambience>.Enumerator enumerator3 = default;
		while (enumerator3.MoveNext())
		{
			bool flag = ambienceStack == null;
			AmbienceData ambienceData2 = (AmbienceData)(object)ambienceStack;
			if (!flag)
			{
				if (ambienceStack.TryGetValue(null, out var value))
				{
					bool flag2 = value == null;
					ambienceData2 = value;
					if (flag2)
					{
						throw new NullReferenceException();
					}
					value.DetachBoundSource();
				}
				bool flag3 = ambienceStack == null;
				ambienceData2 = (AmbienceData)(object)ambienceStack;
				if (!flag3)
				{
					bool flag4 = ambienceStack.Remove(null);
					continue;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		Dictionary<SoundData_Ambience, AmbienceData> dictionary = ambienceStack;
		object obj2 = dictionary._count - dictionary._freeCount;
		if ((nint)obj2 < maxAmbienceSources)
		{
			float num3 = CrossNormalizeAmbienceData();
			if (enumerator.MoveNext())
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
				AmbienceData ambienceData2 = null;
				throw new NullReferenceException();
			}
			return;
		}
		object obj3 = maxAmbienceSources - num2;
		AmbienceData ambienceData3 = default;
		while (enumerator.MoveNext())
		{
			bool flag5 = ambienceData3 == null;
			Dictionary<object, object>.Enumerator enumerator4 = (Dictionary<object, object>.Enumerator)(&enumerator);
			if (!flag5)
			{
				ambienceData3.m_isPriority = false;
				continue;
			}
			throw new NullReferenceException();
		}
		int num4 = 0;
		float num5 = 1f / 0f;
		object key = null;
		while (num4 < maxAmbienceSources)
		{
			float num6 = -1f / 0f;
			while (enumerator.MoveNext())
			{
				bool flag6 = ambienceData3 == null;
				Dictionary<object, object>.Enumerator enumerator4 = (Dictionary<object, object>.Enumerator)(&enumerator);
				if (!flag6)
				{
					if (ambienceData3.m_targetWeight > num6 && num5 > ambienceData3.m_targetWeight)
					{
						num6 = ambienceData3.m_targetWeight;
						key = null;
					}
					continue;
				}
				throw new NullReferenceException();
			}
			object obj4 = ((Dictionary<object, object>)(object)ambienceStack).get_Item(key);
			_ = 1;
			if ((nint)obj3 > 0)
			{
				object obj5 = ((Dictionary<object, object>)(object)ambienceStack).get_Item(key);
				if (!((AmbienceData)obj5).HasSource())
				{
					obj3--;
					object obj6 = ((Dictionary<object, object>)(object)ambienceStack).get_Item(key);
					((AmbienceData)obj6).TryBindSource();
				}
			}
			num4++;
			num5 = num6;
		}
		float a_normalizeFactor = CrossNormalizeAmbienceData();
		while (true)
		{
			if (enumerator.MoveNext())
			{
				if (ambienceData3 == null)
				{
					break;
				}
				ambienceData3.UpdateBoundSource(null, a_normalizeFactor);
				continue;
			}
			return;
		}
		throw new NullReferenceException();
	}

	public AudioManager()
	{
		List<AudioEvent> activeEvents = new List<AudioEvent>();
		m_activeEvents = activeEvents;
		m_pooledAO = new List<AudioObject>();
		m_activeAO = new List<AudioObject>();
		m_availableAmbientSources = new Stack<AudioSource>();
		m_activeAmbientSources = new List<AudioSource>();
		NetworkValue_SO<SoundData> networkValue_SO = null;
		INetworkSerializer<SoundData> a_s = default;
		TriggerActor = new NetworkCallback<int, Vector3, SoundData>(NetworkMessage.MessageType.AUDIO_ACTOR, NetworkSerializers.<Int>k__BackingField, NetworkSerializers.<Vec3>k__BackingField, a_s);
		NetworkValue_SO<SoundData> a_s2 = null;
		INetworkSerializer<bool> a_s3 = default;
		NetworkCallback<Vector3, SoundData, bool, bool> triggerPositional = new NetworkCallback<Vector3, SoundData, bool, bool>(NetworkMessage.MessageType.AUDIO_POSITIIONAL, NetworkSerializers.<Vec3>k__BackingField, a_s2, (INetworkSerializer<bool>)a_s, a_s3);
		TriggerPositional = triggerPositional;
		TriggerGlobal = new NetworkCallback<SoundData, bool, bool>(NetworkMessage.MessageType.AUDIO_GLOBAL, null, NetworkSerializers.<Bool>k__BackingField, (INetworkSerializer<bool>)a_s);
		OnMusicChanged = null;
		OnQueueChanged = new Callback();
		int[] ambientUpdateCells = new int[s_ambientSkipStride];
		m_ambientUpdateCells = ambientUpdateCells;
		cachedSoundVolume = 1f;
		cachedMusicVolume = 1f;
		maxAmbienceSources = 5;
		ambienceStack = new Dictionary<SoundData_Ambience, AmbienceData>();
		ambienceKeyList = new List<SoundData_Ambience>();
		base..ctor();
	}

	static AudioManager()
	{
		//IL_007b: Expected VT, but got I
		IntPtr intPtr = ProfilerUnsafeUtility.CreateMarker("AudioUpdateTick Ambience Update", 1, MarkerFlags.Default, 0);
		s_ambientUpdate = (ProfilerMarker)(nint)intPtr;
		s_ambientSkipStride = 33;
		float num = 1f / (float)s_ambientSkipStride;
		s_rcpAmbientSkipStride = num;
	}
}
