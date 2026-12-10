using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public static class AnimancerUtilities
{
	public const bool IsAnimancerPro = true;

	public static float Wrap01(float value)
	{
		double valueAsDouble = value;
		value = (float)(valueAsDouble - Math.Floor(valueAsDouble));
		return (value < 1f) ? value : 0f;
	}

	public static float Wrap(float value, float length)
	{
		double valueAsDouble = value;
		double lengthAsDouble = length;
		value = (float)(valueAsDouble - Math.Floor(valueAsDouble / lengthAsDouble) * lengthAsDouble);
		return (value < length) ? value : 0f;
	}

	public static float Round(float value)
	{
		return (float)Math.Round(value);
	}

	public static float Round(float value, float multiple)
	{
		return Round(value / multiple) * multiple;
	}

	public static bool IsFinite(this float value)
	{
		return !float.IsNaN(value) && !float.IsInfinity(value);
	}

	public static bool IsFinite(this Vector2 value)
	{
		return value.x.IsFinite() && value.y.IsFinite();
	}

	public static string ToStringOrNull(object obj)
	{
		if (obj == null)
		{
			return "Null";
		}
		if (obj is Object unityObject && unityObject == null)
		{
			return $"Null ({obj.GetType()})";
		}
		return obj.ToString();
	}

	public static void CopyExactArray<T>(T[] copyFrom, ref T[] copyTo)
	{
		if (copyFrom == null)
		{
			copyTo = null;
			return;
		}
		int length = copyFrom.Length;
		SetLength(ref copyTo, length);
		Array.Copy(copyFrom, copyTo, length);
	}

	public static void Swap<T>(this T[] array, int a, int b)
	{
		T temp = array[a];
		array[a] = array[b];
		array[b] = temp;
	}

	public static bool IsNullOrEmpty<T>(this T[] array)
	{
		return array == null || array.Length == 0;
	}

	public static bool SetLength<T>(ref T[] array, int length)
	{
		if (array == null || array.Length != length)
		{
			array = new T[length];
			return true;
		}
		return false;
	}

	public static bool IsValid(this AnimancerNode node)
	{
		return node != null && node.IsValid;
	}

	public static bool IsValid(this ITransitionDetailed transition)
	{
		return transition != null && transition.IsValid;
	}

	public static AnimancerState CreateStateAndApply(this ITransition transition, AnimancerPlayable root = null)
	{
		AnimancerState state = transition.CreateState();
		state.SetRoot(root);
		transition.Apply(state);
		return state;
	}

	public static void RemovePlayable(Playable playable, bool destroy = true)
	{
		if (!playable.IsValid())
		{
			return;
		}
		Playable input = playable.GetInput(0);
		if (!input.IsValid())
		{
			if (destroy)
			{
				playable.Destroy();
			}
			return;
		}
		PlayableGraph graph = playable.GetGraph();
		Playable output = playable.GetOutput(0);
		if (output.IsValid())
		{
			if (destroy)
			{
				playable.Destroy();
			}
			else
			{
				graph.Disconnect(output, 0);
				graph.Disconnect(playable, 0);
			}
			graph.Connect(input, 0, output, 0);
		}
		else
		{
			if (destroy)
			{
				playable.Destroy();
			}
			else
			{
				graph.Disconnect(playable, 0);
			}
			graph.GetOutput(0).SetSourcePlayable(input);
		}
	}

	public static bool HasEvent(IAnimationClipCollection source, string functionName)
	{
		HashSet<AnimationClip> clips = ObjectPool.AcquireSet<AnimationClip>();
		source.GatherAnimationClips(clips);
		foreach (AnimationClip clip in clips)
		{
			if (HasEvent(clip, functionName))
			{
				ObjectPool.Release(clips);
				return true;
			}
		}
		ObjectPool.Release(clips);
		return false;
	}

	public static bool HasEvent(AnimationClip clip, string functionName)
	{
		AnimationEvent[] events = clip.events;
		for (int i = events.Length - 1; i >= 0; i--)
		{
			if (events[i].functionName == functionName)
			{
				return true;
			}
		}
		return false;
	}

	public static void CalculateThresholdsFromAverageVelocityXZ(this MixerState<Vector2> mixer)
	{
		mixer.ValidateThresholdCount();
		for (int i = mixer.ChildCount - 1; i >= 0; i--)
		{
			AnimancerState state = mixer.GetChild(i);
			if (state != null)
			{
				Vector3 averageVelocity = state.AverageVelocity;
				mixer.SetThreshold(i, new Vector2(averageVelocity.x, averageVelocity.z));
			}
		}
	}

	public static object GetParameterValue(Animator animator, AnimatorControllerParameter parameter)
	{
		switch (parameter.type)
		{
		case AnimatorControllerParameterType.Float:
			return animator.GetFloat(parameter.nameHash);
		case AnimatorControllerParameterType.Int:
			return animator.GetInteger(parameter.nameHash);
		case AnimatorControllerParameterType.Bool:
		case AnimatorControllerParameterType.Trigger:
			return animator.GetBool(parameter.nameHash);
		default:
			throw CreateUnsupportedArgumentException(parameter.type);
		}
	}

	public static object GetParameterValue(AnimatorControllerPlayable playable, AnimatorControllerParameter parameter)
	{
		switch (parameter.type)
		{
		case AnimatorControllerParameterType.Float:
			return playable.GetFloat(parameter.nameHash);
		case AnimatorControllerParameterType.Int:
			return playable.GetInteger(parameter.nameHash);
		case AnimatorControllerParameterType.Bool:
		case AnimatorControllerParameterType.Trigger:
			return playable.GetBool(parameter.nameHash);
		default:
			throw CreateUnsupportedArgumentException(parameter.type);
		}
	}

	public static void SetParameterValue(Animator animator, AnimatorControllerParameter parameter, object value)
	{
		switch (parameter.type)
		{
		case AnimatorControllerParameterType.Float:
			animator.SetFloat(parameter.nameHash, (float)value);
			break;
		case AnimatorControllerParameterType.Int:
			animator.SetInteger(parameter.nameHash, (int)value);
			break;
		case AnimatorControllerParameterType.Bool:
			animator.SetBool(parameter.nameHash, (bool)value);
			break;
		case AnimatorControllerParameterType.Trigger:
			if ((bool)value)
			{
				animator.SetTrigger(parameter.nameHash);
			}
			else
			{
				animator.ResetTrigger(parameter.nameHash);
			}
			break;
		default:
			throw CreateUnsupportedArgumentException(parameter.type);
		}
	}

	public static void SetParameterValue(AnimatorControllerPlayable playable, AnimatorControllerParameter parameter, object value)
	{
		switch (parameter.type)
		{
		case AnimatorControllerParameterType.Float:
			playable.SetFloat(parameter.nameHash, (float)value);
			break;
		case AnimatorControllerParameterType.Int:
			playable.SetInteger(parameter.nameHash, (int)value);
			break;
		case AnimatorControllerParameterType.Bool:
			playable.SetBool(parameter.nameHash, (bool)value);
			break;
		case AnimatorControllerParameterType.Trigger:
			if ((bool)value)
			{
				playable.SetTrigger(parameter.nameHash);
			}
			else
			{
				playable.ResetTrigger(parameter.nameHash);
			}
			break;
		default:
			throw CreateUnsupportedArgumentException(parameter.type);
		}
	}

	public static NativeArray<T> CreateNativeReference<T>() where T : struct
	{
		return new NativeArray<T>(1, Allocator.Persistent, NativeArrayOptions.ClearMemory);
	}

	public static string GetUnsupportedMessage<T>(T value)
	{
		return $"Unsupported {typeof(T).FullName}: {value}";
	}

	public static ArgumentException CreateUnsupportedArgumentException<T>(T value)
	{
		return new ArgumentException(GetUnsupportedMessage(value));
	}

	public static T AddAnimancerComponent<T>(this Animator animator) where T : Component, IAnimancerComponent
	{
		T animancer = animator.gameObject.AddComponent<T>();
		animancer.Animator = animator;
		return animancer;
	}

	public static T GetOrAddAnimancerComponent<T>(this Animator animator) where T : Component, IAnimancerComponent
	{
		if (animator.TryGetComponent<T>(out var component))
		{
			return component;
		}
		return animator.AddAnimancerComponent<T>();
	}

	public static T GetComponentInParentOrChildren<T>(this GameObject gameObject) where T : class
	{
		T component = gameObject.GetComponentInParent<T>();
		if (component != null)
		{
			return component;
		}
		return gameObject.GetComponentInChildren<T>();
	}

	public static bool GetComponentInParentOrChildren<T>(this GameObject gameObject, ref T component) where T : class
	{
		if (component != null && (!(component is Object obj) || obj != null))
		{
			return false;
		}
		component = gameObject.GetComponentInParentOrChildren<T>();
		return component != null;
	}

	[Conditional("UNITY_ASSERTIONS")]
	public static void Assert(bool condition, object message)
	{
	}

	[Conditional("UNITY_EDITOR")]
	public static void SetDirty(Object target)
	{
	}

	[Conditional("UNITY_EDITOR")]
	public static void EditModeSampleAnimation(this AnimationClip clip, Component component, float time = 0f)
	{
	}

	[Conditional("UNITY_EDITOR")]
	public static void EditModePlay(this AnimationClip clip, Component component)
	{
	}

	public static void Gather(this ICollection<AnimationClip> clips, AnimationClip clip)
	{
		if (clip != null && !clips.Contains(clip))
		{
			clips.Add(clip);
		}
	}

	public static void Gather(this ICollection<AnimationClip> clips, IList<AnimationClip> gatherFrom)
	{
		if (gatherFrom != null)
		{
			for (int i = gatherFrom.Count - 1; i >= 0; i--)
			{
				clips.Gather(gatherFrom[i]);
			}
		}
	}

	public static void Gather(this ICollection<AnimationClip> clips, IEnumerable<AnimationClip> gatherFrom)
	{
		if (gatherFrom == null)
		{
			return;
		}
		foreach (AnimationClip clip in gatherFrom)
		{
			clips.Gather(clip);
		}
	}

	public static void GatherFromAsset(this ICollection<AnimationClip> clips, PlayableAsset asset)
	{
		if (!(asset == null))
		{
			MethodInfo method = asset.GetType().GetMethod("GetRootTracks");
			if (method != null && typeof(IEnumerable).IsAssignableFrom(method.ReturnType) && method.GetParameters().Length == 0)
			{
				object rootTracks = method.Invoke(asset, null);
				GatherFromTracks(clips, rootTracks as IEnumerable);
			}
		}
	}

	private static void GatherFromTracks(ICollection<AnimationClip> clips, IEnumerable tracks)
	{
		if (tracks == null)
		{
			return;
		}
		foreach (object track in tracks)
		{
			if (track == null)
			{
				continue;
			}
			Type trackType = track.GetType();
			MethodInfo getClips = trackType.GetMethod("GetClips");
			if (getClips != null && typeof(IEnumerable).IsAssignableFrom(getClips.ReturnType) && getClips.GetParameters().Length == 0)
			{
				if (getClips.Invoke(track, null) is IEnumerable trackClips)
				{
					foreach (object clip in trackClips)
					{
						PropertyInfo animationClip = clip.GetType().GetProperty("animationClip");
						if (animationClip != null && animationClip.PropertyType == typeof(AnimationClip))
						{
							MethodInfo getClip = animationClip.GetGetMethod();
							clips.Gather(getClip.Invoke(clip, null) as AnimationClip);
						}
					}
				}
			}
			MethodInfo getChildTracks = trackType.GetMethod("GetChildTracks");
			if (getChildTracks != null && typeof(IEnumerable).IsAssignableFrom(getChildTracks.ReturnType) && getChildTracks.GetParameters().Length == 0)
			{
				object childTracks = getChildTracks.Invoke(track, null);
				GatherFromTracks(clips, childTracks as IEnumerable);
			}
		}
	}

	public static void GatherFromSource(this ICollection<AnimationClip> clips, IAnimationClipSource source)
	{
		if (source != null)
		{
			List<AnimationClip> list = ObjectPool.AcquireList<AnimationClip>();
			source.GetAnimationClips(list);
			clips.Gather((IList<AnimationClip>)list);
			ObjectPool.Release(list);
		}
	}

	public static void GatherFromSource(this ICollection<AnimationClip> clips, IEnumerable source)
	{
		if (source == null)
		{
			return;
		}
		foreach (object item in source)
		{
			clips.GatherFromSource(item);
		}
	}

	public static bool GatherFromSource(this ICollection<AnimationClip> clips, object source)
	{
		if (TryGetWrappedObject<AnimationClip>(source, out var clip))
		{
			clips.Gather(clip);
			return true;
		}
		if (TryGetWrappedObject<IAnimationClipCollection>(source, out var collectionSource))
		{
			collectionSource.GatherAnimationClips(clips);
			return true;
		}
		if (TryGetWrappedObject<IAnimationClipSource>(source, out var listSource))
		{
			clips.GatherFromSource(listSource);
			return true;
		}
		if (TryGetWrappedObject<IEnumerable>(source, out var enumerable))
		{
			clips.GatherFromSource(enumerable);
			return true;
		}
		return false;
	}

	public static bool TryGetFrameRate(object clipSource, out float frameRate)
	{
		using (ObjectPool.Disposable.AcquireSet<AnimationClip>(out var clips))
		{
			clips.GatherFromSource(clipSource);
			frameRate = float.NaN;
			if (clips.Count == 0)
			{
				return false;
			}
			foreach (AnimationClip clip in clips)
			{
				if (float.IsNaN(frameRate))
				{
					frameRate = clip.frameRate;
				}
				else if (frameRate != clip.frameRate)
				{
					frameRate = float.NaN;
					return false;
				}
			}
			return frameRate > 0f;
		}
	}

	public static T Clone<T>(this T original) where T : class, ICopyable<T>, new()
	{
		if (original == null)
		{
			return null;
		}
		T clone = new T();
		clone.CopyFrom(original);
		return clone;
	}

	public static bool TryGetAverageAngularSpeed(object motion, out float averageAngularSpeed)
	{
		if (motion is Motion unityMotion)
		{
			averageAngularSpeed = unityMotion.averageAngularSpeed;
			return true;
		}
		if (TryGetWrappedObject<IMotion>(motion, out var iMotion))
		{
			averageAngularSpeed = iMotion.AverageAngularSpeed;
			return true;
		}
		averageAngularSpeed = 0f;
		return false;
	}

	public static bool TryGetAverageVelocity(object motion, out Vector3 averageVelocity)
	{
		if (motion is Motion unityMotion)
		{
			averageVelocity = unityMotion.averageSpeed;
			return true;
		}
		if (TryGetWrappedObject<IMotion>(motion, out var iMotion))
		{
			averageVelocity = iMotion.AverageVelocity;
			return true;
		}
		averageVelocity = default(Vector3);
		return false;
	}

	public static bool IsValid(this ITransition transition)
	{
		if (transition == null)
		{
			return false;
		}
		if (TryGetWrappedObject<ITransitionDetailed>(transition, out var detailed))
		{
			return detailed.IsValid;
		}
		return true;
	}

	public static bool TryGetIsLooping(object motionOrTransition, out bool isLooping)
	{
		if (motionOrTransition is Motion motion)
		{
			isLooping = motion.isLooping;
			return true;
		}
		if (TryGetWrappedObject<ITransitionDetailed>(motionOrTransition, out var transition))
		{
			isLooping = transition.IsLooping;
			return true;
		}
		isLooping = false;
		return false;
	}

	public static bool TryGetLength(object motionOrTransition, out float length)
	{
		if (motionOrTransition is AnimationClip clip)
		{
			length = clip.length;
			return true;
		}
		if (TryGetWrappedObject<ITransitionDetailed>(motionOrTransition, out var transition))
		{
			length = transition.MaximumDuration;
			return true;
		}
		length = 0f;
		return false;
	}

	public static object GetWrappedObject(object wrapper)
	{
		while (wrapper is IWrapper targetWrapper)
		{
			wrapper = targetWrapper.WrappedObject;
		}
		return wrapper;
	}

	public static bool TryGetWrappedObject<T>(object wrapper, out T wrapped) where T : class
	{
		while (true)
		{
			wrapped = wrapper as T;
			if (wrapped != null)
			{
				return true;
			}
			if (wrapper is IWrapper targetWrapper)
			{
				wrapper = targetWrapper.WrappedObject;
				continue;
			}
			return false;
		}
	}
}
