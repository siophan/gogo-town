using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Animancer;

[CreateAssetMenu(menuName = "Animancer/Directional Animation Set/4 Directions", order = 420)]
[HelpURL("https://kybernetik.com.au/animancer/api/Animancer/DirectionalAnimationSet")]
public class DirectionalAnimationSet : ScriptableObject, IAnimationClipSource
{
	public enum Direction
	{
		Up,
		Right,
		Down,
		Left
	}

	[SerializeField]
	private AnimationClip _Up;

	[SerializeField]
	private AnimationClip _Right;

	[SerializeField]
	private AnimationClip _Down;

	[SerializeField]
	private AnimationClip _Left;

	public AnimationClip Up
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip Right
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip Down
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip Left
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public virtual int ClipCount => 0;

	[Conditional("UNITY_ASSERTIONS")]
	public void AllowSetClips(bool allow = true)
	{
	}

	[Conditional("UNITY_ASSERTIONS")]
	public void AssertCanSetClips()
	{
	}

	public virtual AnimationClip GetClip(Vector2 direction)
	{
		return null;
	}

	protected virtual string GetDirectionName(int direction)
	{
		return null;
	}

	public AnimationClip GetClip(Direction direction)
	{
		return null;
	}

	public virtual AnimationClip GetClip(int direction)
	{
		return null;
	}

	public void SetClip(Direction direction, AnimationClip clip)
	{
	}

	public virtual void SetClip(int direction, AnimationClip clip)
	{
	}

	public static Vector2 DirectionToVector(Direction direction)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public virtual Vector2 GetDirection(int direction)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public static Direction VectorToDirection(Vector2 vector)
	{
		return Direction.Up;
	}

	public static Vector2 SnapVectorToDirection(Vector2 vector)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public virtual Vector2 Snap(Vector2 vector)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public void AddClips(AnimationClip[] clips, int index)
	{
	}

	public void GetAnimationClips(List<AnimationClip> clips)
	{
	}

	public void AddDirections(Vector2[] directions, int index)
	{
	}

	public void AddClipsAndDirections(AnimationClip[] clips, Vector2[] directions, int index)
	{
	}
}
