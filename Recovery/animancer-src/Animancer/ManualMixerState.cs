using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public class ManualMixerState : MixerState
{
	public interface ITransition : ITransition<ManualMixerState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private AnimancerState[] _Children = Array.Empty<AnimancerState>();

	public override IList<AnimancerState> ChildStates => _Children;

	public override int ChildCount => _Children.Length;

	public override AnimancerState GetChild(int index)
	{
		return _Children[index];
	}

	public override FastEnumerator<AnimancerState> GetEnumerator()
	{
		return new FastEnumerator<AnimancerState>(_Children, _Children.Length);
	}

	public virtual void Initialize(int childCount)
	{
		for (int i = _Children.Length - 1; i >= 0; i--)
		{
			AnimancerState state = _Children[i];
			if (state == null)
			{
				continue;
			}
			state.Destroy();
		}
		_Children = new AnimancerState[childCount];
		if (_Playable.IsValid())
		{
			_Playable.SetInputCount(childCount);
		}
		else if (Root != null)
		{
			CreatePlayable();
		}
	}

	public void Initialize(params AnimationClip[] clips)
	{
		int count = clips.Length;
		Initialize(count);
		for (int i = 0; i < count; i++)
		{
			AnimationClip clip = clips[i];
			if (clip != null)
			{
				CreateChild(i, clip);
			}
		}
	}

	public void Initialize(params Object[] animations)
	{
		int count = animations.Length;
		Initialize(count);
		for (int i = 0; i < count; i++)
		{
			Object state = animations[i];
			if (state != null)
			{
				CreateChild(i, state);
			}
		}
	}
}
