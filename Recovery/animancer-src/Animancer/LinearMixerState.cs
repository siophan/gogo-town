using System;
using System.Text;
using UnityEngine;
using UnityEngine.Playables;

namespace Animancer;

public class LinearMixerState : MixerState<float>
{
	public new interface ITransition : ITransition<LinearMixerState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private bool _ExtrapolateSpeed = true;

	public bool ExtrapolateSpeed
	{
		get
		{
			return _ExtrapolateSpeed;
		}
		set
		{
			if (_ExtrapolateSpeed == value)
			{
				return;
			}
			_ExtrapolateSpeed = value;
			if (!_Playable.IsValid())
			{
				return;
			}
			float speed = Speed;
			int childCount = ChildCount;
			if (value && childCount > 0)
			{
				float threshold = GetThreshold(childCount - 1);
				if (Parameter > threshold)
				{
					speed *= Parameter / threshold;
				}
			}
			_Playable.SetSpeed(speed);
		}
	}

	protected override int ParameterCount => 1;

	public override string GetParameterError(float value)
	{
		return value.IsFinite() ? null : "must not be NaN or Infinity";
	}

	public void Initialize(AnimationClip[] clips, float minThreshold = 0f, float maxThreshold = 1f)
	{
		base.Initialize(clips);
		AssignLinearThresholds(minThreshold, maxThreshold);
	}

	public void Initialize(AnimationClip clip0, AnimationClip clip1, float threshold0 = 0f, float threshold1 = 1f)
	{
		Initialize(2);
		CreateChild(0, clip0);
		CreateChild(1, clip1);
		SetThresholds(threshold0, threshold1);
	}

	public void Initialize(AnimationClip clip0, AnimationClip clip1, AnimationClip clip2, float threshold0 = -1f, float threshold1 = 0f, float threshold2 = 1f)
	{
		Initialize(3);
		CreateChild(0, clip0);
		CreateChild(1, clip1);
		CreateChild(2, clip2);
		SetThresholds(threshold0, threshold1, threshold2);
	}

	public void AssertThresholdsSorted()
	{
		if (!HasThresholds)
		{
			throw new InvalidOperationException("Thresholds have not been initialized");
		}
		float previous = float.NegativeInfinity;
		int childCount = ChildCount;
		for (int i = 0; i < childCount; i++)
		{
			AnimancerState state = GetChild(i);
			if (state == null)
			{
				continue;
			}
			float next = GetThreshold(i);
			if (next > previous)
			{
				previous = next;
				continue;
			}
			throw new ArgumentException("Thresholds are out of order. They must be sorted from lowest to highest with no equal values.");
		}
	}

	protected override void ForceRecalculateWeights()
	{
		WeightsAreDirty = false;
		int index = 0;
		AnimancerState previousState = GetNextState(ref index);
		if (previousState == null)
		{
			goto ResetExtrapolatedSpeed;
		}
		float parameter = Parameter;
		float previousThreshold = GetThreshold(index);
		if (parameter <= previousThreshold)
		{
			DisableRemainingStates(index);
			if (previousThreshold >= 0f)
			{
				previousState.Weight = 1f;
				goto ResetExtrapolatedSpeed;
			}
		}
		else
		{
			int childCount = ChildCount;
			while (++index < childCount)
			{
				AnimancerState nextState = GetNextState(ref index);
				if (nextState == null)
				{
					break;
				}
				float nextThreshold = GetThreshold(index);
				if (parameter > previousThreshold && parameter <= nextThreshold)
				{
					float t = (parameter - previousThreshold) / (nextThreshold - previousThreshold);
					previousState.Weight = 1f - t;
					nextState.Weight = t;
					DisableRemainingStates(index);
					goto ResetExtrapolatedSpeed;
				}
				previousState.Weight = 0f;
				previousState = nextState;
				previousThreshold = nextThreshold;
			}
		}
		previousState.Weight = 1f;
		if (ExtrapolateSpeed)
		{
			_Playable.SetSpeed(Speed * (parameter / previousThreshold));
		}
		return;
		ResetExtrapolatedSpeed:
		if (ExtrapolateSpeed && _Playable.IsValid())
		{
			_Playable.SetSpeed(Speed);
		}
	}

	public void AssignLinearThresholds(float min = 0f, float max = 1f)
	{
		int childCount = ChildCount;
		float[] thresholds = new float[childCount];
		float increment = (max - min) / (childCount - 1);
		for (int i = 0; i < childCount; i++)
		{
			thresholds[i] = (i < childCount - 1) ? (min + i * increment) : max;
		}
		SetThresholds(thresholds);
	}

	protected override void AppendDetails(StringBuilder text, string separator)
	{
		text.Append(separator).Append("ExtrapolateSpeed: ").Append(ExtrapolateSpeed);
		base.AppendDetails(text, separator);
	}

	protected override string GetParameterName(int index)
	{
		return "Parameter";
	}

	protected override AnimatorControllerParameterType GetParameterType(int index)
	{
		return AnimatorControllerParameterType.Float;
	}

	protected override object GetParameterValue(int index)
	{
		return Parameter;
	}

	protected override void SetParameterValue(int index, object value)
	{
		Parameter = (float)value;
	}
}
