using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Animancer;

[Serializable]
public class ClipTransition : AnimancerTransition<ClipState>, ClipState.ITransition, ITransition<ClipState>, ITransition, IHasKey, IPolymorphic, IMotion, IAnimationClipCollection, ICopyable<ClipTransition>
{
	[SerializeField]
	[Tooltip("The animation to play")]
	private AnimationClip _Clip;

	[SerializeField]
	[Tooltip("How fast the animation will play, e.g:\n• 0x = paused\n• 1x = normal speed\n• -2x = double speed backwards\n• Disabled = keep previous speed\n• Middle Click = reset to default value")]
	private float _Speed = 1f;

	[SerializeField]
	[Tooltip("• Enabled = always start at this time.\n• Disabled = continue from the current time.\n• x = Normalized, s = Seconds, f = Frame")]
	private float _NormalizedStartTime = float.NaN;

	public AnimationClip Clip
	{
		get
		{
			return _Clip;
		}
		set
		{
			_Clip = value;
		}
	}

	public override Object MainObject => _Clip;

	public override object Key => _Clip;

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

	public override float NormalizedStartTime
	{
		get
		{
			return _NormalizedStartTime;
		}
		set
		{
			_NormalizedStartTime = value;
		}
	}

	public override FadeMode FadeMode => float.IsNaN(_NormalizedStartTime) ? FadeMode.FixedSpeed : FadeMode.FromStart;

	public virtual float Length
	{
		get
		{
			if (!IsValid)
			{
				return 0f;
			}
			float normalizedEndTime = Events.NormalizedEndTime;
			if (float.IsNaN(normalizedEndTime))
			{
				normalizedEndTime = AnimancerEvent.Sequence.GetDefaultNormalizedEndTime(_Speed);
			}
			float normalizedStartTime = (!float.IsNaN(_NormalizedStartTime)) ? _NormalizedStartTime : AnimancerEvent.Sequence.GetDefaultNormalizedStartTime(_Speed);
			return _Clip.length * (normalizedEndTime - normalizedStartTime);
		}
	}

	public override bool IsValid => _Clip != null && !_Clip.legacy;

	public override bool IsLooping => _Clip != null && _Clip.isLooping;

	public override float MaximumDuration => (_Clip != null) ? _Clip.length : 0f;

	public virtual float AverageAngularSpeed => (_Clip != null) ? _Clip.averageAngularSpeed : 0f;

	public virtual Vector3 AverageVelocity => (_Clip != null) ? _Clip.averageSpeed : default(Vector3);

	public override ClipState CreateState()
	{
		ClipState state = new ClipState(_Clip);
		State = state;
		return state;
	}

	public override void Apply(AnimancerState state)
	{
		ApplyDetails(state, _Speed, _NormalizedStartTime);
		base.Apply(state);
	}

	public virtual void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		clips.Gather(_Clip);
	}

	public virtual void CopyFrom(ClipTransition copyFrom)
	{
		CopyFrom((AnimancerTransition<ClipState>)copyFrom);
		if (copyFrom == null)
		{
			_Clip = null;
			_Speed = 1f;
			_NormalizedStartTime = float.NaN;
			return;
		}
		_Clip = copyFrom._Clip;
		_Speed = copyFrom._Speed;
		_NormalizedStartTime = copyFrom._NormalizedStartTime;
	}
}
