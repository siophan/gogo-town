using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Animancer;

[AddComponentMenu("Animancer/Solo Animation")]
[DefaultExecutionOrder(-5000)]
[HelpURL("https://kybernetik.com.au/animancer/api/Animancer/SoloAnimation")]
public class SoloAnimation : MonoBehaviour, IAnimationClipSource
{
	public const int DefaultExecutionOrder = -5000;

	[SerializeField]
	[Tooltip("The Animator component which this script controls")]
	private Animator _Animator;

	[SerializeField]
	[Tooltip("The animation that will be played")]
	private AnimationClip _Clip;

	private PlayableGraph _Graph;

	private AnimationClipPlayable _Playable;

	private bool _IsPlaying;

	[SerializeField]
	[Tooltip("The speed at which the animation plays (default 1)")]
	private float _Speed;

	[SerializeField]
	[Tooltip("Determines whether Foot IK will be applied to the model (if it is Humanoid)")]
	private bool _FootIK;

	public Animator Animator
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public AnimationClip Clip
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public bool StopOnDisable
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public bool IsPlaying
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public float Speed
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public bool FootIK
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public float Time
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public float NormalizedTime
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public bool IsInitialized => false;

	public void Play()
	{
	}

	public void Play(AnimationClip clip)
	{
	}

	protected virtual void OnEnable()
	{
	}

	protected virtual void Update()
	{
	}

	protected virtual void OnDisable()
	{
	}

	protected virtual void OnDestroy()
	{
	}

	public void GetAnimationClips(List<AnimationClip> clips)
	{
	}
}
