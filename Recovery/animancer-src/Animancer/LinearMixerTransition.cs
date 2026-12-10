using System;
using UnityEngine;

namespace Animancer;

[Serializable]
public class LinearMixerTransition : MixerTransition<LinearMixerState, float>, LinearMixerState.ITransition, ITransition<LinearMixerState>, ITransition, IHasKey, IPolymorphic, ICopyable<LinearMixerTransition>
{
	[SerializeField]
	[Tooltip("Should setting the Parameter above the highest threshold increase the Speed of the mixer proportionally?")]
	private bool _ExtrapolateSpeed = true;

	public ref bool ExtrapolateSpeed
	{
		get
		{
			return ref _ExtrapolateSpeed;
		}
	}

	public override bool IsValid
	{
		get
		{
			if (!base.IsValid)
			{
				return false;
			}
			float previous = float.NegativeInfinity;
			float[] thresholds = Thresholds;
			for (int i = 0; i < thresholds.Length; i++)
			{
				float threshold = thresholds[i];
				if (threshold < previous)
				{
					return false;
				}
				previous = threshold;
			}
			return true;
		}
	}

	public override LinearMixerState CreateState()
	{
		State = new LinearMixerState();
		InitializeState();
		return State;
	}

	public override void Apply(AnimancerState state)
	{
		State.ExtrapolateSpeed = _ExtrapolateSpeed;
		base.Apply(state);
	}

	public void SortByThresholds()
	{
		int thresholdCount = Thresholds.Length;
		if (thresholdCount <= 1)
		{
			return;
		}
		int speedCount = Speeds.Length;
		int syncCount = SynchronizeChildren.Length;
		float previousThreshold = Thresholds[0];
		for (int i = 1; i < thresholdCount; i++)
		{
			float threshold = Thresholds[i];
			if (threshold >= previousThreshold)
			{
				previousThreshold = threshold;
				continue;
			}
			Thresholds.Swap(i, i - 1);
			Animations.Swap(i, i - 1);
			if (i < speedCount)
			{
				Speeds.Swap(i, i - 1);
			}
			if (i == syncCount && !SynchronizeChildren[i - 1])
			{
				bool[] sync = SynchronizeChildren;
				Array.Resize(ref sync, ++syncCount);
				sync[i - 1] = true;
				sync[i] = false;
				SynchronizeChildren = sync;
			}
			else if (i < syncCount)
			{
				SynchronizeChildren.Swap(i, i - 1);
			}
			if (i == 1)
			{
				i = 0;
				previousThreshold = float.NegativeInfinity;
			}
			else
			{
				i -= 2;
				previousThreshold = Thresholds[i];
			}
		}
	}

	public virtual void CopyFrom(LinearMixerTransition copyFrom)
	{
		CopyFrom((MixerTransition<LinearMixerState, float>)copyFrom);
		if (copyFrom == null)
		{
			_ExtrapolateSpeed = true;
			return;
		}
		_ExtrapolateSpeed = copyFrom._ExtrapolateSpeed;
	}
}
