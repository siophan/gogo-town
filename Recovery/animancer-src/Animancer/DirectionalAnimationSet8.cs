using UnityEngine;

namespace Animancer;

[CreateAssetMenu(menuName = "Animancer/Directional Animation Set/8 Directions", order = 421)]
[HelpURL("https://kybernetik.com.au/animancer/api/Animancer/DirectionalAnimationSet8")]
public class DirectionalAnimationSet8 : DirectionalAnimationSet
{
	public static class Diagonals
	{
		public const float OneOverSqrt2 = 0.70710677f;

		public static Vector2 UpRight
		{
			get
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				return default;
			}
		}

		public static Vector2 DownRight
		{
			get
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				return default;
			}
		}

		public static Vector2 DownLeft
		{
			get
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				return default;
			}
		}

		public static Vector2 UpLeft
		{
			get
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				return default;
			}
		}
	}

	public new enum Direction
	{
		Up,
		Right,
		Down,
		Left,
		UpRight,
		DownRight,
		DownLeft,
		UpLeft
	}

	[SerializeField]
	private AnimationClip _UpRight;

	[SerializeField]
	private AnimationClip _DownRight;

	[SerializeField]
	private AnimationClip _DownLeft;

	[SerializeField]
	private AnimationClip _UpLeft;

	public AnimationClip UpRight
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip DownRight
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip DownLeft
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip UpLeft
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public override int ClipCount => 0;

	public override AnimationClip GetClip(Vector2 direction)
	{
		return null;
	}

	protected override string GetDirectionName(int direction)
	{
		return null;
	}

	public AnimationClip GetClip(Direction direction)
	{
		return null;
	}

	public override AnimationClip GetClip(int direction)
	{
		return null;
	}

	public void SetClip(Direction direction, AnimationClip clip)
	{
	}

	public override void SetClip(int direction, AnimationClip clip)
	{
	}

	public static Vector2 DirectionToVector(Direction direction)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public override Vector2 GetDirection(int direction)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public new static Direction VectorToDirection(Vector2 vector)
	{
		return Direction.Up;
	}

	public new static Vector2 SnapVectorToDirection(Vector2 vector)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public override Vector2 Snap(Vector2 vector)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}
}
