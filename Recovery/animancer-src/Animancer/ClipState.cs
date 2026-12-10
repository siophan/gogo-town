using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public class ClipState : AnimancerState
{
	public interface ITransition : ITransition<ClipState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private AnimationClip _Clip;

	public override AnimationClip Clip
	{
		get
		{
			return _Clip;
		}
		set
		{
			ChangeMainObject(ref _Clip, value);
		}
	}

	public override Object MainObject
	{
		get
		{
			return _Clip;
		}
		set
		{
			Clip = (AnimationClip)value;
		}
	}

	public override float Length => _Clip.length;

	public override bool IsLooping => _Clip.isLooping;

	public override Vector3 AverageVelocity => _Clip.averageSpeed;

	public override bool ApplyAnimatorIK
	{
		get
		{
			return ((AnimationClipPlayable)_Playable).GetApplyPlayableIK();
		}
		set
		{
			((AnimationClipPlayable)_Playable).SetApplyPlayableIK(value);
		}
	}

	public override bool ApplyFootIK
	{
		get
		{
			return ((AnimationClipPlayable)_Playable).GetApplyFootIK();
		}
		set
		{
			((AnimationClipPlayable)_Playable).SetApplyFootIK(value);
		}
	}

	public ClipState(AnimationClip clip)
	{
		_Clip = clip;
	}

	protected override void CreatePlayable(out Playable playable)
	{
		AnimationClipPlayable clipPlayable = AnimationClipPlayable.Create(base.Root._Graph, _Clip);
		playable = clipPlayable;
	}

	public override void Destroy()
	{
		_Clip = null;
		base.Destroy();
	}
}
