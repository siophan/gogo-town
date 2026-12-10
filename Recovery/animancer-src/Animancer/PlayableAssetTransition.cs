using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

[Serializable]
public class PlayableAssetTransition : AnimancerTransition<PlayableAssetState>, PlayableAssetState.ITransition, ITransition<PlayableAssetState>, ITransition, IHasKey, IPolymorphic, IAnimationClipCollection, ICopyable<PlayableAssetTransition>
{
	[SerializeField]
	[Tooltip("The asset to play")]
	private PlayableAsset _Asset;

	[SerializeField]
	[Tooltip("How fast the animation will play, e.g:\n• 0x = paused\n• 1x = normal speed\n• -2x = double speed backwards\n• Disabled = keep previous speed\n• Middle Click = reset to default value")]
	private float _Speed;

	[SerializeField]
	[Tooltip("• Enabled = always start at this time.\n• Disabled = continue from the current time.\n• x = Normalized, s = Seconds, f = Frame")]
	private float _NormalizedStartTime;

	[SerializeField]
	[Tooltip("The objects controlled by each of the tracks in the Asset")]
	[NonReorderable]
	private Object[] _Bindings;

	public ref PlayableAsset Asset
	{
		get
		{
			throw null;
		}
	}

	public override Object MainObject => null;

	public override object Key => null;

	public override float Speed
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public override float NormalizedStartTime
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public ref Object[] Bindings
	{
		get
		{
			throw null;
		}
	}

	public override float MaximumDuration => 0f;

	public override bool IsValid => false;

	public override PlayableAssetState CreateState()
	{
		return null;
	}

	public override void Apply(AnimancerState state)
	{
	}

	void IAnimationClipCollection.GatherAnimationClips(ICollection<AnimationClip> clips)
	{
	}

	public virtual void CopyFrom(PlayableAssetTransition copyFrom)
	{
	}
}
