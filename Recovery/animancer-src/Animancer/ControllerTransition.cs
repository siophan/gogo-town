using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Animancer;

[Serializable]
public abstract class ControllerTransition<TState> : AnimancerTransition<TState>, IAnimationClipCollection, ICopyable<ControllerTransition<TState>> where TState : ControllerState
{
	[SerializeField]
	private RuntimeAnimatorController _Controller;

	[SerializeField]
	[Tooltip("Determines what each layer does when ControllerState.Stop is called.\n• If empty, all layers will reset to their default state.\n• If this array is smaller than the layer count, any additional layers will use the last value in this array.")]
	private ControllerState.ActionOnStop[] _ActionsOnStop;

	public ref RuntimeAnimatorController Controller
	{
		get
		{
			throw null;
		}
	}

	public override Object MainObject => null;

	public ref ControllerState.ActionOnStop[] ActionsOnStop
	{
		get
		{
			throw null;
		}
	}

	public override float MaximumDuration => 0f;

	public override bool IsValid => false;

	public static implicit operator RuntimeAnimatorController(ControllerTransition<TState> transition)
	{
		return null;
	}

	public override void Apply(AnimancerState state)
	{
	}

	void IAnimationClipCollection.GatherAnimationClips(ICollection<AnimationClip> clips)
	{
	}

	public virtual void CopyFrom(ControllerTransition<TState> copyFrom)
	{
	}
}
[Serializable]
public class ControllerTransition : ControllerTransition<ControllerState>, ControllerState.ITransition, ITransition<ControllerState>, ITransition, IHasKey, IPolymorphic, ICopyable<ControllerTransition>
{
	public override ControllerState CreateState()
	{
		return null;
	}

	public ControllerTransition()
	{
	}

	public ControllerTransition(RuntimeAnimatorController controller)
	{
	}

	public static implicit operator ControllerTransition(RuntimeAnimatorController controller)
	{
		return null;
	}

	public virtual void CopyFrom(ControllerTransition copyFrom)
	{
	}
}
