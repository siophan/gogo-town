using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace Animancer;

[Serializable]
public class ManualMixerTransition : ManualMixerTransition<ManualMixerState>, ManualMixerState.ITransition, ITransition<ManualMixerState>, ITransition, IHasKey, IPolymorphic, ICopyable<ManualMixerTransition>
{
	public override ManualMixerState CreateState()
	{
		State = new ManualMixerState();
		InitializeState();
		return State;
	}

	public virtual void CopyFrom(ManualMixerTransition copyFrom)
	{
		CopyFrom((ManualMixerTransition<ManualMixerState>)copyFrom);
	}
}
[Serializable]
public abstract class ManualMixerTransition<TMixer> : AnimancerTransition<TMixer>, IMotion, IAnimationClipCollection, ICopyable<ManualMixerTransition<TMixer>> where TMixer : ManualMixerState
{
	[SerializeField]
	[Tooltip("How fast the animation will play, e.g:\n• 0x = paused\n• 1x = normal speed\n• -2x = double speed backwards\n• Disabled = keep previous speed\n• Middle Click = reset to default value")]
	private float _Speed = 1f;

	[SerializeField]
	[FormerlySerializedAs("_Clips")]
	[FormerlySerializedAs("_States")]
	private Object[] _Animations;

	public const string AnimationsField = "_Animations";

	[SerializeField]
	private float[] _Speeds;

	public const string SpeedsField = "_Speeds";

	[SerializeField]
	private bool[] _SynchronizeChildren;

	public const string SynchronizeChildrenField = "_SynchronizeChildren";

	public override float Speed
	{
		get
		{
			return _Speed;
		}
		set
		{
			_Speed = value;
		}
	}

	public ref Object[] Animations
	{
		get
		{
			return ref _Animations;
		}
	}

	public ref float[] Speeds
	{
		get
		{
			return ref _Speeds;
		}
	}

	public bool HasSpeeds => _Speeds != null && _Speeds.Length >= _Animations.Length;

	public ref bool[] SynchronizeChildren
	{
		get
		{
			return ref _SynchronizeChildren;
		}
	}

	public override bool IsLooping
	{
		get
		{
			for (int i = _Animations.Length - 1; i >= 0; i--)
			{
				if (AnimancerUtilities.TryGetIsLooping(_Animations[i], out var isLooping) && isLooping)
				{
					return true;
				}
			}
			return false;
		}
	}

	public override float MaximumDuration
	{
		get
		{
			if (_Animations == null)
			{
				return 0f;
			}
			float duration = 0f;
			bool hasSpeeds = HasSpeeds;
			for (int i = _Animations.Length - 1; i >= 0; i--)
			{
				if (AnimancerUtilities.TryGetLength(_Animations[i], out var length))
				{
					if (hasSpeeds)
					{
						length *= _Speeds[i];
					}
					if (length > duration)
					{
						duration = length;
					}
				}
			}
			return duration;
		}
	}

	public virtual float AverageAngularSpeed
	{
		get
		{
			if (_Animations == null)
			{
				return 0f;
			}
			float average = 0f;
			bool hasSpeeds = HasSpeeds;
			int count = 0;
			for (int i = _Animations.Length - 1; i >= 0; i--)
			{
				if (AnimancerUtilities.TryGetAverageAngularSpeed(_Animations[i], out var speed))
				{
					if (hasSpeeds)
					{
						speed *= _Speeds[i];
					}
					average += speed;
					count++;
				}
			}
			return average / (float)count;
		}
	}

	public virtual Vector3 AverageVelocity
	{
		get
		{
			if (_Animations == null)
			{
				return default(Vector3);
			}
			Vector3 average = default(Vector3);
			bool hasSpeeds = HasSpeeds;
			int count = 0;
			for (int i = _Animations.Length - 1; i >= 0; i--)
			{
				if (AnimancerUtilities.TryGetAverageVelocity(_Animations[i], out var velocity))
				{
					if (hasSpeeds)
					{
						velocity *= _Speeds[i];
					}
					average += velocity;
					count++;
				}
			}
			return average / (float)count;
		}
	}

	public override bool IsValid
	{
		get
		{
			if (_Animations == null || _Animations.Length == 0)
			{
				return false;
			}
			for (int i = _Animations.Length - 1; i >= 0; i--)
			{
				if (_Animations[i] == null)
				{
					return false;
				}
			}
			return true;
		}
	}

	public virtual void InitializeState()
	{
		TMixer mixer = State;
		bool auto = MixerState.AutoSynchronizeChildren;
		try
		{
			MixerState.AutoSynchronizeChildren = false;
			mixer.Initialize(_Animations);
		}
		finally
		{
			MixerState.AutoSynchronizeChildren = auto;
		}
		mixer.InitializeSynchronizedChildren(_SynchronizeChildren);
		if (_Speeds != null)
		{
			IList<AnimancerState> children = mixer.ChildStates;
			int count = Math.Min(children.Count, _Speeds.Length);
			while (--count >= 0)
			{
				children[count].Speed = _Speeds[count];
			}
		}
	}

	public override void Apply(AnimancerState state)
	{
		base.Apply(state);
		if (!float.IsNaN(_Speed))
		{
			state.Speed = _Speed;
		}
		for (int i = 0; i < _Animations.Length; i++)
		{
			if (_Animations[i] is ITransition transition)
			{
				transition.Apply(state.GetChild(i));
			}
		}
	}

	void IAnimationClipCollection.GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		clips.GatherFromSource(_Animations);
	}

	public virtual void CopyFrom(ManualMixerTransition<TMixer> copyFrom)
	{
		CopyFrom((AnimancerTransition<TMixer>)copyFrom);
		if (copyFrom == null)
		{
			_Speed = 1f;
			_Animations = null;
			_Speeds = null;
			_SynchronizeChildren = null;
			return;
		}
		_Speed = copyFrom._Speed;
		AnimancerUtilities.CopyExactArray(copyFrom._Animations, ref _Animations);
		AnimancerUtilities.CopyExactArray(copyFrom._Speeds, ref _Speeds);
		AnimancerUtilities.CopyExactArray(copyFrom._SynchronizeChildren, ref _SynchronizeChildren);
	}
}
