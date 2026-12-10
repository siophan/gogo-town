using System;
using UnityEngine;

namespace Animancer;

public static class Easing
{
	public delegate float RangedDelegate(float start, float end, float value);

	public enum Function
	{
		Linear,
		QuadraticIn,
		QuadraticOut,
		QuadraticInOut,
		CubicIn,
		CubicOut,
		CubicInOut,
		QuarticIn,
		QuarticOut,
		QuarticInOut,
		QuinticIn,
		QuinticOut,
		QuinticInOut,
		SineIn,
		SineOut,
		SineInOut,
		ExponentialIn,
		ExponentialOut,
		ExponentialInOut,
		CircularIn,
		CircularOut,
		CircularInOut,
		BackIn,
		BackOut,
		BackInOut,
		BounceIn,
		BounceOut,
		BounceInOut,
		ElasticIn,
		ElasticOut,
		ElasticInOut
	}

	public static class Quadratic
	{
		public static float In(float value)
		{
			return value * value;
		}

		public static float Out(float value)
		{
			value -= 1f;
			return -value * value + 1f;
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * value * value;
			}
			value -= 2f;
			return 0.5f * (-value * value + 2f);
		}

		public static float InDerivative(float value)
		{
			return 2f * value;
		}

		public static float OutDerivative(float value)
		{
			return 2f - 2f * value;
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 2f * value;
			}
			value -= 1f;
			return 2f - 2f * value;
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Cubic
	{
		public static float In(float value)
		{
			return value * value * value;
		}

		public static float Out(float value)
		{
			value -= 1f;
			return value * value * value + 1f;
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * value * value * value;
			}
			value -= 2f;
			return 0.5f * (value * value * value + 2f);
		}

		public static float InDerivative(float value)
		{
			return 3f * value * value;
		}

		public static float OutDerivative(float value)
		{
			value -= 1f;
			return 3f * value * value;
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 3f * value * value;
			}
			value -= 2f;
			return 3f * value * value;
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Quartic
	{
		public static float In(float value)
		{
			return value * value * value * value;
		}

		public static float Out(float value)
		{
			value -= 1f;
			return -value * value * value * value + 1f;
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * value * value * value * value;
			}
			value -= 2f;
			return 0.5f * (-value * value * value * value + 2f);
		}

		public static float InDerivative(float value)
		{
			return 4f * value * value * value;
		}

		public static float OutDerivative(float value)
		{
			value -= 1f;
			return -4f * value * value * value;
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 4f * value * value * value;
			}
			value -= 2f;
			return -4f * value * value * value;
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Quintic
	{
		public static float In(float value)
		{
			return value * value * value * value * value;
		}

		public static float Out(float value)
		{
			value -= 1f;
			return value * value * value * value * value + 1f;
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * value * value * value * value * value;
			}
			value -= 2f;
			return 0.5f * (value * value * value * value * value + 2f);
		}

		public static float InDerivative(float value)
		{
			return 5f * value * value * value * value;
		}

		public static float OutDerivative(float value)
		{
			value -= 1f;
			return 5f * value * value * value * value;
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 5f * value * value * value * value;
			}
			value -= 2f;
			return 5f * value * value * value * value;
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Sine
	{
		public static float In(float value)
		{
			return -Mathf.Cos(value * ((float)Math.PI / 2f)) + 1f;
		}

		public static float Out(float value)
		{
			return Mathf.Sin(value * ((float)Math.PI / 2f));
		}

		public static float InOut(float value)
		{
			return -0.5f * (Mathf.Cos((float)Math.PI * value) - 1f);
		}

		public static float InDerivative(float value)
		{
			return (float)Math.PI / 2f * Mathf.Sin(value * ((float)Math.PI / 2f));
		}

		public static float OutDerivative(float value)
		{
			return (float)Math.PI / 2f * Mathf.Cos(value * ((float)Math.PI / 2f));
		}

		public static float InOutDerivative(float value)
		{
			return (float)Math.PI / 2f * Mathf.Sin((float)Math.PI * value);
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Exponential
	{
		public static float In(float value)
		{
			return Mathf.Pow(2f, 10f * (value - 1f));
		}

		public static float Out(float value)
		{
			return -Mathf.Pow(2f, -10f * value) + 1f;
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * Mathf.Pow(2f, 10f * (value - 1f));
			}
			value -= 1f;
			return 0.5f * (-Mathf.Pow(2f, -10f * value) + 2f);
		}

		public static float InDerivative(float value)
		{
			return 10f * Ln2 * Mathf.Pow(2f, 10f * (value - 1f));
		}

		public static float OutDerivative(float value)
		{
			return 5f * Ln2 * Mathf.Pow(2f, 1f - 10f * value);
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 10f * Ln2 * Mathf.Pow(2f, 10f * (value - 1f));
			}
			value -= 1f;
			return 5f * Ln2 * Mathf.Pow(2f, 1f - 10f * value);
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Circular
	{
		public static float In(float value)
		{
			return -(Mathf.Sqrt(1f - value * value) - 1f);
		}

		public static float Out(float value)
		{
			value -= 1f;
			return Mathf.Sqrt(1f - value * value);
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return -0.5f * (Mathf.Sqrt(1f - value * value) - 1f);
			}
			value -= 2f;
			return 0.5f * (Mathf.Sqrt(1f - value * value) + 1f);
		}

		public static float InDerivative(float value)
		{
			return value / Mathf.Sqrt(1f - value * value);
		}

		public static float OutDerivative(float value)
		{
			value -= 1f;
			return -value / Mathf.Sqrt(1f - value * value);
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return value / (2f * Mathf.Sqrt(1f - value * value));
			}
			value -= 2f;
			return -value / (2f * Mathf.Sqrt(1f - value * value));
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Back
	{
		private const float C = 1.758f;

		public static float In(float value)
		{
			return value * value * ((C + 1f) * value - C);
		}

		public static float Out(float value)
		{
			value -= 1f;
			return value * value * ((C + 1f) * value + C) + 1f;
		}

		public static float InOut(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * value * value * ((C + 1f) * value - C);
			}
			value -= 2f;
			return 0.5f * (value * value * ((C + 1f) * value + C) + 2f);
		}

		public static float InDerivative(float value)
		{
			return 3f * (C + 1f) * value * value - 2f * C * value;
		}

		public static float OutDerivative(float value)
		{
			value -= 1f;
			return (C + 1f) * value * value + 2f * value * ((C + 1f) * value + C);
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return 3f * (C + 1f) * value * value - 2f * C * value;
			}
			value -= 2f;
			return (C + 1f) * value * value + 2f * value * ((C + 1f) * value + C);
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Bounce
	{
		public static float In(float value)
		{
			return 1f - Out(1f - value);
		}

		public static float Out(float value)
		{
			if (value == 0f)
			{
				return 0f;
			}
			if (value == 1f)
			{
				return 1f;
			}
			if (value < 1f / 2.75f)
			{
				return 7.5625f * value * value;
			}
			if (value < 2f / 2.75f)
			{
				value -= 1.5f / 2.75f;
				return 7.5625f * value * value + 0.75f;
			}
			if (value < 2.5f / 2.75f)
			{
				value -= 2.25f / 2.75f;
				return 7.5625f * value * value + 0.9375f;
			}
			value -= 2.625f / 2.75f;
			return 7.5625f * value * value + 0.984375f;
		}

		public static float InOut(float value)
		{
			if (value < 0.5f)
			{
				return (1f - Out(1f - value * 2f)) * 0.5f;
			}
			return Out(value * 2f - 1f) * 0.5f + 0.5f;
		}

		public static float InDerivative(float value)
		{
			return OutDerivative(1f - value);
		}

		public static float OutDerivative(float value)
		{
			if (value < 1f / 2.75f)
			{
				return 2f * 7.5625f * value;
			}
			if (value < 2f / 2.75f)
			{
				value -= 1.5f / 2.75f;
				return 2f * 7.5625f * value;
			}
			if (value < 2.5f / 2.75f)
			{
				value -= 2.25f / 2.75f;
				return 2f * 7.5625f * value;
			}
			value -= 2.625f / 2.75f;
			return 2f * 7.5625f * value;
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return OutDerivative(1f - value);
			}
			return OutDerivative(value - 1f);
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public static class Elastic
	{
		public const float TwoThirdsPi = (float)Math.PI * 2f / 3f;

		public static float In(float value)
		{
			if (value == 0f)
			{
				return 0f;
			}
			if (value == 1f)
			{
				return 1f;
			}
			return -Mathf.Pow(2f, 10f * value - 10f) * Mathf.Sin((value * 10f - 10.75f) * TwoThirdsPi);
		}

		public static float Out(float value)
		{
			if (value == 0f)
			{
				return 0f;
			}
			if (value == 1f)
			{
				return 1f;
			}
			return Mathf.Sin((value * -10f - 0.75f) * TwoThirdsPi) * Mathf.Pow(2f, -10f * value) + 1f;
		}

		public static float InOut(float value)
		{
			if (value == 0f)
			{
				return 0f;
			}
			if (value == 0.5f)
			{
				return 0.5f;
			}
			if (value == 1f)
			{
				return 1f;
			}
			value *= 2f;
			if (value <= 1f)
			{
				return 0.5f * (-Mathf.Pow(2f, 10f * value - 10f) * Mathf.Sin((value * 10f - 10.75f) * TwoThirdsPi));
			}
			value -= 1f;
			return 0.5f + 0.5f * (Mathf.Sin((value * -10f - 0.75f) * TwoThirdsPi) * Mathf.Pow(2f, -10f * value) + 1f);
		}

		public static float InDerivative(float value)
		{
			return -((2f * (float)Math.PI * Mathf.Cos((float)Math.PI * (40f * value - 43f) / 6f) + 3f * Ln2 * Mathf.Sin((float)Math.PI * (40f * value - 43f) / 6f)) * (5f * Mathf.Pow(2f, 10f * value - 9f))) / 3f;
		}

		public static float OutDerivative(float value)
		{
			return -(30f * Ln2 * Mathf.Sin(2f * (float)Math.PI * (10f * value - 0.75f) / 3f) - 20f * (float)Math.PI * Mathf.Cos(2f * (float)Math.PI * (10f * value - 0.75f) / 3f)) / (3f * Mathf.Pow(2f, 10f * value));
		}

		public static float InOutDerivative(float value)
		{
			value *= 2f;
			if (value <= 1f)
			{
				return OutDerivative(1f - value);
			}
			value -= 1f;
			return OutDerivative(value);
		}

		public static float In(float start, float end, float value)
		{
			return Lerp(start, end, In(UnLerp(start, end, value)));
		}

		public static float Out(float start, float end, float value)
		{
			return Lerp(start, end, Out(UnLerp(start, end, value)));
		}

		public static float InOut(float start, float end, float value)
		{
			return Lerp(start, end, InOut(UnLerp(start, end, value)));
		}

		public static float InDerivative(float start, float end, float value)
		{
			return InDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float OutDerivative(float start, float end, float value)
		{
			return OutDerivative(UnLerp(start, end, value)) * (end - start);
		}

		public static float InOutDerivative(float start, float end, float value)
		{
			return InOutDerivative(UnLerp(start, end, value)) * (end - start);
		}
	}

	public const float Ln2 = 0.6931472f;

	public const int FunctionCount = 31;

	private static Func<float, float>[] _FunctionDelegates;

	private static Func<float, float>[] _DerivativeDelegates;

	private static RangedDelegate[] _RangedFunctionDelegates;

	private static RangedDelegate[] _RangedDerivativeDelegates;

	public static Func<float, float> GetDelegate(this Function function)
	{
		int i = (int)function;
		Func<float, float> del;
		if (_FunctionDelegates == null)
		{
			_FunctionDelegates = new Func<float, float>[FunctionCount];
		}
		else
		{
			del = _FunctionDelegates[i];
			if (del != null)
			{
				return del;
			}
		}
		switch (function)
		{
		case Function.Linear:
			del = Linear;
			break;
		case Function.QuadraticIn:
			del = Quadratic.In;
			break;
		case Function.QuadraticOut:
			del = Quadratic.Out;
			break;
		case Function.QuadraticInOut:
			del = Quadratic.InOut;
			break;
		case Function.CubicIn:
			del = Cubic.In;
			break;
		case Function.CubicOut:
			del = Cubic.Out;
			break;
		case Function.CubicInOut:
			del = Cubic.InOut;
			break;
		case Function.QuarticIn:
			del = Quartic.In;
			break;
		case Function.QuarticOut:
			del = Quartic.Out;
			break;
		case Function.QuarticInOut:
			del = Quartic.InOut;
			break;
		case Function.QuinticIn:
			del = Quintic.In;
			break;
		case Function.QuinticOut:
			del = Quintic.Out;
			break;
		case Function.QuinticInOut:
			del = Quintic.InOut;
			break;
		case Function.SineIn:
			del = Sine.In;
			break;
		case Function.SineOut:
			del = Sine.Out;
			break;
		case Function.SineInOut:
			del = Sine.InOut;
			break;
		case Function.ExponentialIn:
			del = Exponential.In;
			break;
		case Function.ExponentialOut:
			del = Exponential.Out;
			break;
		case Function.ExponentialInOut:
			del = Exponential.InOut;
			break;
		case Function.CircularIn:
			del = Circular.In;
			break;
		case Function.CircularOut:
			del = Circular.Out;
			break;
		case Function.CircularInOut:
			del = Circular.InOut;
			break;
		case Function.BackIn:
			del = Back.In;
			break;
		case Function.BackOut:
			del = Back.Out;
			break;
		case Function.BackInOut:
			del = Back.InOut;
			break;
		case Function.BounceIn:
			del = Bounce.In;
			break;
		case Function.BounceOut:
			del = Bounce.Out;
			break;
		case Function.BounceInOut:
			del = Bounce.InOut;
			break;
		case Function.ElasticIn:
			del = Elastic.In;
			break;
		case Function.ElasticOut:
			del = Elastic.Out;
			break;
		case Function.ElasticInOut:
			del = Elastic.InOut;
			break;
		default:
			throw new ArgumentOutOfRangeException("function");
		}
		_FunctionDelegates[i] = del;
		return del;
	}

	public static Func<float, float> GetDerivativeDelegate(this Function function)
	{
		int i = (int)function;
		Func<float, float> del;
		if (_DerivativeDelegates == null)
		{
			_DerivativeDelegates = new Func<float, float>[FunctionCount];
		}
		else
		{
			del = _DerivativeDelegates[i];
			if (del != null)
			{
				return del;
			}
		}
		switch (function)
		{
		case Function.Linear:
			del = LinearDerivative;
			break;
		case Function.QuadraticIn:
			del = Quadratic.InDerivative;
			break;
		case Function.QuadraticOut:
			del = Quadratic.OutDerivative;
			break;
		case Function.QuadraticInOut:
			del = Quadratic.InOutDerivative;
			break;
		case Function.CubicIn:
			del = Cubic.InDerivative;
			break;
		case Function.CubicOut:
			del = Cubic.OutDerivative;
			break;
		case Function.CubicInOut:
			del = Cubic.InOutDerivative;
			break;
		case Function.QuarticIn:
			del = Quartic.InDerivative;
			break;
		case Function.QuarticOut:
			del = Quartic.OutDerivative;
			break;
		case Function.QuarticInOut:
			del = Quartic.InOutDerivative;
			break;
		case Function.QuinticIn:
			del = Quintic.InDerivative;
			break;
		case Function.QuinticOut:
			del = Quintic.OutDerivative;
			break;
		case Function.QuinticInOut:
			del = Quintic.InOutDerivative;
			break;
		case Function.SineIn:
			del = Sine.InDerivative;
			break;
		case Function.SineOut:
			del = Sine.OutDerivative;
			break;
		case Function.SineInOut:
			del = Sine.InOutDerivative;
			break;
		case Function.ExponentialIn:
			del = Exponential.InDerivative;
			break;
		case Function.ExponentialOut:
			del = Exponential.OutDerivative;
			break;
		case Function.ExponentialInOut:
			del = Exponential.InOutDerivative;
			break;
		case Function.CircularIn:
			del = Circular.InDerivative;
			break;
		case Function.CircularOut:
			del = Circular.OutDerivative;
			break;
		case Function.CircularInOut:
			del = Circular.InOutDerivative;
			break;
		case Function.BackIn:
			del = Back.InDerivative;
			break;
		case Function.BackOut:
			del = Back.OutDerivative;
			break;
		case Function.BackInOut:
			del = Back.InOutDerivative;
			break;
		case Function.BounceIn:
			del = Bounce.InDerivative;
			break;
		case Function.BounceOut:
			del = Bounce.OutDerivative;
			break;
		case Function.BounceInOut:
			del = Bounce.InOutDerivative;
			break;
		case Function.ElasticIn:
			del = Elastic.InDerivative;
			break;
		case Function.ElasticOut:
			del = Elastic.OutDerivative;
			break;
		case Function.ElasticInOut:
			del = Elastic.InOutDerivative;
			break;
		default:
			throw new ArgumentOutOfRangeException("function");
		}
		_DerivativeDelegates[i] = del;
		return del;
	}

	public static RangedDelegate GetRangedDelegate(this Function function)
	{
		int i = (int)function;
		RangedDelegate del;
		if (_RangedFunctionDelegates == null)
		{
			_RangedFunctionDelegates = new RangedDelegate[FunctionCount];
		}
		else
		{
			del = _RangedFunctionDelegates[i];
			if (del != null)
			{
				return del;
			}
		}
		switch (function)
		{
		case Function.Linear:
			del = Linear;
			break;
		case Function.QuadraticIn:
			del = Quadratic.In;
			break;
		case Function.QuadraticOut:
			del = Quadratic.Out;
			break;
		case Function.QuadraticInOut:
			del = Quadratic.InOut;
			break;
		case Function.CubicIn:
			del = Cubic.In;
			break;
		case Function.CubicOut:
			del = Cubic.Out;
			break;
		case Function.CubicInOut:
			del = Cubic.InOut;
			break;
		case Function.QuarticIn:
			del = Quartic.In;
			break;
		case Function.QuarticOut:
			del = Quartic.Out;
			break;
		case Function.QuarticInOut:
			del = Quartic.InOut;
			break;
		case Function.QuinticIn:
			del = Quintic.In;
			break;
		case Function.QuinticOut:
			del = Quintic.Out;
			break;
		case Function.QuinticInOut:
			del = Quintic.InOut;
			break;
		case Function.SineIn:
			del = Sine.In;
			break;
		case Function.SineOut:
			del = Sine.Out;
			break;
		case Function.SineInOut:
			del = Sine.InOut;
			break;
		case Function.ExponentialIn:
			del = Exponential.In;
			break;
		case Function.ExponentialOut:
			del = Exponential.Out;
			break;
		case Function.ExponentialInOut:
			del = Exponential.InOut;
			break;
		case Function.CircularIn:
			del = Circular.In;
			break;
		case Function.CircularOut:
			del = Circular.Out;
			break;
		case Function.CircularInOut:
			del = Circular.InOut;
			break;
		case Function.BackIn:
			del = Back.In;
			break;
		case Function.BackOut:
			del = Back.Out;
			break;
		case Function.BackInOut:
			del = Back.InOut;
			break;
		case Function.BounceIn:
			del = Bounce.In;
			break;
		case Function.BounceOut:
			del = Bounce.Out;
			break;
		case Function.BounceInOut:
			del = Bounce.InOut;
			break;
		case Function.ElasticIn:
			del = Elastic.In;
			break;
		case Function.ElasticOut:
			del = Elastic.Out;
			break;
		case Function.ElasticInOut:
			del = Elastic.InOut;
			break;
		default:
			throw new ArgumentOutOfRangeException("function");
		}
		_RangedFunctionDelegates[i] = del;
		return del;
	}

	public static RangedDelegate GetRangedDerivativeDelegate(this Function function)
	{
		int i = (int)function;
		RangedDelegate del;
		if (_RangedDerivativeDelegates == null)
		{
			_RangedDerivativeDelegates = new RangedDelegate[FunctionCount];
		}
		else
		{
			del = _RangedDerivativeDelegates[i];
			if (del != null)
			{
				return del;
			}
		}
		switch (function)
		{
		case Function.Linear:
			del = LinearDerivative;
			break;
		case Function.QuadraticIn:
			del = Quadratic.InDerivative;
			break;
		case Function.QuadraticOut:
			del = Quadratic.OutDerivative;
			break;
		case Function.QuadraticInOut:
			del = Quadratic.InOutDerivative;
			break;
		case Function.CubicIn:
			del = Cubic.InDerivative;
			break;
		case Function.CubicOut:
			del = Cubic.OutDerivative;
			break;
		case Function.CubicInOut:
			del = Cubic.InOutDerivative;
			break;
		case Function.QuarticIn:
			del = Quartic.InDerivative;
			break;
		case Function.QuarticOut:
			del = Quartic.OutDerivative;
			break;
		case Function.QuarticInOut:
			del = Quartic.InOutDerivative;
			break;
		case Function.QuinticIn:
			del = Quintic.InDerivative;
			break;
		case Function.QuinticOut:
			del = Quintic.OutDerivative;
			break;
		case Function.QuinticInOut:
			del = Quintic.InOutDerivative;
			break;
		case Function.SineIn:
			del = Sine.InDerivative;
			break;
		case Function.SineOut:
			del = Sine.OutDerivative;
			break;
		case Function.SineInOut:
			del = Sine.InOutDerivative;
			break;
		case Function.ExponentialIn:
			del = Exponential.InDerivative;
			break;
		case Function.ExponentialOut:
			del = Exponential.OutDerivative;
			break;
		case Function.ExponentialInOut:
			del = Exponential.InOutDerivative;
			break;
		case Function.CircularIn:
			del = Circular.InDerivative;
			break;
		case Function.CircularOut:
			del = Circular.OutDerivative;
			break;
		case Function.CircularInOut:
			del = Circular.InOutDerivative;
			break;
		case Function.BackIn:
			del = Back.InDerivative;
			break;
		case Function.BackOut:
			del = Back.OutDerivative;
			break;
		case Function.BackInOut:
			del = Back.InOutDerivative;
			break;
		case Function.BounceIn:
			del = Bounce.InDerivative;
			break;
		case Function.BounceOut:
			del = Bounce.OutDerivative;
			break;
		case Function.BounceInOut:
			del = Bounce.InOutDerivative;
			break;
		case Function.ElasticIn:
			del = Elastic.InDerivative;
			break;
		case Function.ElasticOut:
			del = Elastic.OutDerivative;
			break;
		case Function.ElasticInOut:
			del = Elastic.InOutDerivative;
			break;
		default:
			throw new ArgumentOutOfRangeException("function");
		}
		_RangedDerivativeDelegates[i] = del;
		return del;
	}

	public static float Lerp(float start, float end, float value)
	{
		return start + (end - start) * value;
	}

	public static float UnLerp(float start, float end, float value)
	{
		return (start == end) ? 0f : ((value - start) / (end - start));
	}

	public static float ReScale(float start, float end, float value, Func<float, float> function)
	{
		return Lerp(start, end, function(UnLerp(start, end, value)));
	}

	public static float Linear(float value)
	{
		return value;
	}

	public static float LinearDerivative(float value)
	{
		return 1f;
	}

	public static float Linear(float start, float end, float value)
	{
		return value;
	}

	public static float LinearDerivative(float start, float end, float value)
	{
		return end - start;
	}
}
