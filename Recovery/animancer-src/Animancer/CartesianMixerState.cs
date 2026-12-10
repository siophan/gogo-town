using System;
using System.Text;
using UnityEngine;

namespace Animancer;

public class CartesianMixerState : MixerState<Vector2>
{
	private Vector2[][] _BlendFactors;

	private bool _BlendFactorsDirty = true;

	public float ParameterX
	{
		get
		{
			return Parameter.x;
		}
		set
		{
			Parameter = new Vector2(value, Parameter.y);
		}
	}

	public float ParameterY
	{
		get
		{
			return Parameter.y;
		}
		set
		{
			Parameter = new Vector2(Parameter.x, value);
		}
	}

	protected override int ParameterCount => 2;

	public override string GetParameterError(Vector2 value)
	{
		return value.IsFinite() ? null : "value.x and value.y must not be NaN or Infinity";
	}

	public override void OnThresholdsChanged()
	{
		_BlendFactorsDirty = true;
		base.OnThresholdsChanged();
	}

	protected override void ForceRecalculateWeights()
	{
		WeightsAreDirty = false;
		int childCount = ChildCount;
		if (childCount == 0)
		{
			return;
		}
		if (childCount == 1)
		{
			AnimancerState onlyState = GetChild(0);
			onlyState.Weight = 1f;
			return;
		}
		CalculateBlendFactors(childCount);
		float totalWeight = 0f;
		for (int i = 0; i < childCount; i++)
		{
			AnimancerState state = GetChild(i);
			if (state == null)
			{
				continue;
			}
			Vector2[] blendFactors = _BlendFactors[i];
			Vector2 threshold = GetThreshold(i);
			Vector2 thresholdToParameter = Parameter - threshold;
			float weight = 1f;
			for (int j = 0; j < childCount; j++)
			{
				if (j == i || GetChild(j) == null)
				{
					continue;
				}
				float newWeight = 1f - Vector2.Dot(thresholdToParameter, blendFactors[j]);
				if (weight > newWeight)
				{
					weight = newWeight;
				}
			}
			if (weight < 0.01f)
			{
				weight = 0f;
			}
			state.Weight = weight;
			totalWeight += weight;
		}
		NormalizeWeights(totalWeight);
	}

	private void CalculateBlendFactors(int childCount)
	{
		if (!_BlendFactorsDirty)
		{
			return;
		}
		_BlendFactorsDirty = false;
		if (AnimancerUtilities.SetLength(ref _BlendFactors, childCount))
		{
			for (int i = 0; i < childCount; i++)
			{
				_BlendFactors[i] = new Vector2[childCount];
			}
		}
		for (int i = 0; i < childCount; i++)
		{
			Vector2[] blendFactors = _BlendFactors[i];
			Vector2 thresholdI = GetThreshold(i);
			for (int j = i + 1; j < childCount; j++)
			{
				Vector2 thresholdIToJ = GetThreshold(j) - thresholdI;
				thresholdIToJ *= 1f / thresholdIToJ.sqrMagnitude;
				blendFactors[j] = thresholdIToJ;
				_BlendFactors[j][i] = -thresholdIToJ;
			}
		}
	}

	public override void AppendParameter(StringBuilder text, Vector2 parameter)
	{
		text.Append('(').Append(parameter.x).Append(", ")
			.Append(parameter.y)
			.Append(')');
	}

	protected override string GetParameterName(int index)
	{
		switch (index)
		{
		case 0:
			return "Parameter X";
		case 1:
			return "Parameter Y";
		default:
			throw new ArgumentOutOfRangeException("index");
		}
	}

	protected override AnimatorControllerParameterType GetParameterType(int index)
	{
		return AnimatorControllerParameterType.Float;
	}

	protected override object GetParameterValue(int index)
	{
		switch (index)
		{
		case 0:
			return Parameter.x;
		case 1:
			return Parameter.y;
		default:
			throw new ArgumentOutOfRangeException("index");
		}
	}

	protected override void SetParameterValue(int index, object value)
	{
		switch (index)
		{
		case 0:
			Parameter = new Vector2((float)value, Parameter.y);
			break;
		case 1:
			Parameter = new Vector2(Parameter.x, (float)value);
			break;
		default:
			throw new ArgumentOutOfRangeException("index");
		}
	}
}
