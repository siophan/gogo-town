using System;
using System.Collections.Generic;
using UnityEngine;

namespace Animancer;

[Serializable]
public class ClipTransitionSequence : ClipTransition, ISerializationCallbackReceiver, ICopyable<ClipTransitionSequence>
{
	[SerializeField]
	[Tooltip("The other transitions to play in order after the first one.")]
	private ClipTransition[] _Others = Array.Empty<ClipTransition>();

	private Action _OnEnd;

	public ref ClipTransition[] Others
	{
		get
		{
			return ref _Others;
		}
	}

	public ClipTransition LastTransition => (_Others.Length != 0) ? _Others[_Others.Length - 1] : this;

	public override bool IsValid
	{
		get
		{
			if (!base.IsValid)
			{
				return false;
			}
			for (int i = 0; i < _Others.Length; i++)
			{
				if (!_Others[i].IsValid)
				{
					return false;
				}
			}
			return true;
		}
	}

	public override bool IsLooping => (_Others.Length != 0) ? _Others[_Others.Length - 1].IsLooping : base.IsLooping;

	public override float Length
	{
		get
		{
			float value = base.Length;
			for (int i = 0; i < _Others.Length; i++)
			{
				value += _Others[i].Length;
			}
			return value;
		}
	}

	public override float MaximumDuration
	{
		get
		{
			float value = base.MaximumDuration;
			for (int i = 0; i < _Others.Length; i++)
			{
				value += _Others[i].MaximumDuration;
			}
			return value;
		}
	}

	public override float AverageAngularSpeed
	{
		get
		{
			float average = base.AverageAngularSpeed;
			if (_Others.Length == 0)
			{
				return average;
			}
			float duration = base.MaximumDuration;
			average *= duration;
			for (int i = 0; i < _Others.Length; i++)
			{
				ClipTransition transition = _Others[i];
				float otherAverage = transition.AverageAngularSpeed;
				float otherDuration = transition.MaximumDuration;
				average += otherAverage * otherDuration;
				duration += otherDuration;
			}
			return average / duration;
		}
	}

	public override Vector3 AverageVelocity
	{
		get
		{
			Vector3 average = base.AverageVelocity;
			if (_Others.Length == 0)
			{
				return average;
			}
			float duration = base.MaximumDuration;
			average *= duration;
			for (int i = 0; i < _Others.Length; i++)
			{
				ClipTransition transition = _Others[i];
				Vector3 otherAverage = transition.AverageVelocity;
				float otherDuration = transition.MaximumDuration;
				average += otherAverage * otherDuration;
				duration += otherDuration;
			}
			return average / duration;
		}
	}

	public AnimancerEvent EndEvent
	{
		get
		{
			return LastTransition.Events.EndEvent;
		}
		set
		{
			LastTransition.Events.EndEvent = value;
		}
	}

	void ISerializationCallbackReceiver.OnBeforeSerialize()
	{
	}

	void ISerializationCallbackReceiver.OnAfterDeserialize()
	{
		if (_Others.Length <= 1)
		{
			return;
		}
		ClipTransition previous = _Others[0];
		for (int i = 1; i < _Others.Length; i++)
		{
			ClipTransition next = _Others[i];
			previous.Events.OnEnd = () => AnimancerEvent.CurrentState.Layer.Play(next);
			previous = next;
		}
	}

	public override void Apply(AnimancerState state)
	{
		if (_Others.Length != 0)
		{
			if (_OnEnd == null)
			{
				_OnEnd = () => AnimancerEvent.CurrentState.Layer.Play(_Others[0]);
			}
			Action onEnd = Events.OnEnd;
			if (onEnd != _OnEnd)
			{
				Events.OnEnd = _OnEnd;
				onEnd = (Action)Delegate.Remove(onEnd, _OnEnd);
				_Others[_Others.Length - 1].Events.OnEnd = onEnd;
			}
		}
		base.Apply(state);
	}

	public override void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		base.GatherAnimationClips(clips);
		for (int i = 0; i < _Others.Length; i++)
		{
			_Others[i].GatherAnimationClips(clips);
		}
	}

	public virtual void CopyFrom(ClipTransitionSequence copyFrom)
	{
		CopyFrom((ClipTransition)copyFrom);
		if (copyFrom == null)
		{
			_Others = Array.Empty<ClipTransition>();
			return;
		}
		AnimancerUtilities.CopyExactArray(copyFrom._Others, ref _Others);
	}

	public void AddEvent(float time, bool normalized, Action callback)
	{
		if (normalized)
		{
			time *= Length;
		}
		if (TryAddEvent(this, base.Length, ref time, callback))
		{
			return;
		}
		for (int i = 0; i < _Others.Length - 1; i++)
		{
			ClipTransition transition = _Others[i];
			if (TryAddEvent(transition, transition.Length, ref time, callback))
			{
				return;
			}
		}
		AddEvent(LastTransition, time, callback);
	}

	private static bool TryAddEvent(ClipTransition transition, float length, ref float time, Action callback)
	{
		if (time <= length)
		{
			AddEvent(transition, time, callback);
			return true;
		}
		time -= length;
		return false;
	}

	private static void AddEvent(ClipTransition transition, float time, Action callback)
	{
		float start = transition.NormalizedStartTime;
		if (float.IsNaN(start))
		{
			// Native passes the (NaN) start time here, not the transition's Speed, so this is always 0.
			start = AnimancerEvent.Sequence.GetDefaultNormalizedStartTime(start);
		}
		float normalizedTime = time / (transition.Clip.length * (1f - start)) + start;
		transition.Events.Add(normalizedTime, callback);
	}
}
