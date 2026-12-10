using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Animancer;

[Serializable]
public abstract class AnimancerTransition<TState> : ITransition<TState>, ITransition, IHasKey, IPolymorphic, ITransitionDetailed, ITransitionWithEvents, IHasEvents, ICopyable<AnimancerTransition<TState>> where TState : AnimancerState
{
	[SerializeField]
	[Tooltip("The amount of time the transition will take, e.g:\n• 0s = Instant\n• 0.25s = quarter of a second (Default)\n• 0.25x = quarter of the animation length\n• x = Normalized, s = Seconds, f = Frame\n• Middle Click = reset to default value")]
	private float _FadeDuration = AnimancerPlayable.DefaultFadeDuration;

	[SerializeField]
	[Tooltip("Events which will be triggered as the animation plays")]
	private AnimancerEvent.Sequence.Serializable _Events;

	private TState _State;

	public float FadeDuration
	{
		get
		{
			return _FadeDuration;
		}
		set
		{
			if (value < 0f)
			{
				throw new ArgumentOutOfRangeException("value", "FadeDuration must not be negative");
			}
			_FadeDuration = value;
		}
	}

	public virtual bool IsLooping => false;

	public virtual float NormalizedStartTime
	{
		get
		{
			return float.NaN;
		}
		set
		{
		}
	}

	public virtual float Speed
	{
		get
		{
			return 1f;
		}
		set
		{
		}
	}

	public abstract float MaximumDuration { get; }

	public AnimancerEvent.Sequence Events => _Events.Events;

	public ref AnimancerEvent.Sequence.Serializable SerializedEvents
	{
		get
		{
			return ref _Events;
		}
	}

	public AnimancerState BaseState { get; private set; }

	public TState State
	{
		get
		{
			if (_State == null)
			{
				_State = (TState)BaseState;
			}
			return _State;
		}
		protected set
		{
			_State = value;
			BaseState = value;
		}
	}

	public virtual bool IsValid => true;

	public virtual object Key => this;

	public virtual FadeMode FadeMode => FadeMode.FixedSpeed;

	public virtual Object MainObject { get; }

	public virtual string Name
	{
		get
		{
			Object mainObject = MainObject;
			return (mainObject != null) ? mainObject.name : null;
		}
	}

	public abstract TState CreateState();

	AnimancerState ITransition.CreateState()
	{
		return CreateState();
	}

	public virtual void Apply(AnimancerState state)
	{
		// The Serializable -> Sequence conversion is serializable?.GetEventsOptional().
		state.Events = _Events;
		BaseState = state;
		if (_State != state)
		{
			_State = null;
		}
	}

	public override string ToString()
	{
		string type = GetType().FullName;
		string name = Name;
		if (name != null)
		{
			return name + " (" + type + ")";
		}
		return type;
	}

	public virtual void CopyFrom(AnimancerTransition<TState> copyFrom)
	{
		if (copyFrom == null)
		{
			_FadeDuration = AnimancerPlayable.DefaultFadeDuration;
			_Events = null;
			return;
		}
		_FadeDuration = copyFrom._FadeDuration;
		_Events = copyFrom._Events.Clone();
	}

	public static void ApplyDetails(AnimancerState state, float speed, float normalizedStartTime)
	{
		if (!float.IsNaN(speed))
		{
			state.Speed = speed;
		}
		if (!float.IsNaN(normalizedStartTime))
		{
			state.NormalizedTime = normalizedStartTime;
		}
		else if (state.Weight == 0f)
		{
			state.NormalizedTime = AnimancerEvent.Sequence.GetDefaultNormalizedStartTime(speed);
		}
	}
}
