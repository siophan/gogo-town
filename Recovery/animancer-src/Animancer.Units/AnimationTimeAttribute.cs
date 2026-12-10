using System.Diagnostics;

namespace Animancer.Units;

[Conditional("UNITY_EDITOR")]
public sealed class AnimationTimeAttribute : UnitsAttribute
{
	public enum Units
	{
		Normalized,
		Seconds,
		Frames
	}

	public const string Tooltip = "x = Normalized, s = Seconds, f = Frame";

	public AnimationTimeAttribute(Units units)
	{
	}
}
