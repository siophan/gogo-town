using System;
using System.Text;
using UnityEngine;

namespace Animancer;

public class DirectionalMixerState : MixerState<Vector2>
{
	private float[] _ThresholdMagnitudes;

	private Vector2[][] _BlendFactors;

	private bool _BlendFactorsDirty = true;

	private const float AngleFactor = 2f;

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
		float parameterMagnitude = Parameter.magnitude;
		float totalWeight = 0f;
		for (int i = 0; i < childCount; i++)
		{
			AnimancerState state = GetChild(i);
			if (state == null)
			{
				continue;
			}
			Vector2[] blendFactors = _BlendFactors[i];
			Vector2 thresholdI = GetThreshold(i);
			float magnitudeI = _ThresholdMagnitudes[i];
			float differenceIToParameter = parameterMagnitude - magnitudeI;
			float angleIToParameter = SignedAngle(thresholdI, Parameter) * AngleFactor;
			float weight = 1f;
			for (int j = 0; j < childCount; j++)
			{
				if (j == i || GetChild(j) == null)
				{
					continue;
				}
				float magnitudeJ = _ThresholdMagnitudes[j];
				float averageMagnitude = (magnitudeJ + magnitudeI) * 0.5f;
				Vector2 polarIToParameter = new Vector2(differenceIToParameter / averageMagnitude, angleIToParameter);
				float newWeight = 1f - Vector2.Dot(polarIToParameter, blendFactors[j]);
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
		if (_BlendFactors == null || _BlendFactors.Length != childCount)
		{
			_ThresholdMagnitudes = new float[childCount];
			_BlendFactors = new Vector2[childCount][];
			for (int i = 0; i < childCount; i++)
			{
				_BlendFactors[i] = new Vector2[childCount];
			}
		}
		for (int i = 0; i < childCount; i++)
		{
			_ThresholdMagnitudes[i] = GetThreshold(i).magnitude;
		}
		for (int i = 0; i < childCount; i++)
		{
			Vector2[] blendFactors = _BlendFactors[i];
			Vector2 thresholdI = GetThreshold(i);
			float magnitudeI = _ThresholdMagnitudes[i];
			for (int j = 0; j < childCount; j++)
			{
				if (i == j)
				{
					continue;
				}
				Vector2 thresholdJ = GetThreshold(j);
				float magnitudeJ = _ThresholdMagnitudes[j];
				float averageMagnitude = (magnitudeI + magnitudeJ) * 0.5f;
				float differenceIToJ = magnitudeJ - magnitudeI;
				float angleIToJ = SignedAngle(thresholdI, thresholdJ);
				Vector2 polarIToJ = new Vector2(differenceIToJ / averageMagnitude, angleIToJ * AngleFactor);
				polarIToJ *= 1f / polarIToJ.sqrMagnitude;
				blendFactors[j] = polarIToJ;
				_BlendFactors[j][i] = -polarIToJ;
			}
		}
	}

	private static float SignedAngle(Vector2 a, Vector2 b)
	{
		if ((a.x == 0f && a.y == 0f) || (b.x == 0f && b.y == 0f))
		{
			return 0f;
		}
		return Mathf.Atan2(a.x * b.y - a.y * b.x, a.x * b.x + a.y * b.y);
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
