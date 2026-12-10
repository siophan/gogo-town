using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Animancer;

[AddComponentMenu("Animancer/Animancer Component")]
[HelpURL("https://kybernetik.com.au/animancer/api/Animancer/AnimancerComponent")]
[DefaultExecutionOrder(-5000)]
public class AnimancerComponent : MonoBehaviour, IAnimancerComponent, IEnumerator, IAnimationClipSource, IAnimationClipCollection
{
	public enum DisableAction
	{
		Stop,
		Pause,
		Continue,
		Reset,
		Destroy
	}

	public const int DefaultExecutionOrder = -5000;

	[SerializeField]
	[Tooltip("The Animator component which this script controls")]
	private Animator _Animator;

	private AnimancerPlayable _Playable;

	[SerializeField]
	[Tooltip("Determines what happens when this component is disabled or its GameObject becomes inactive (i.e. in OnDisable):\n• Stop all animations\n• Pause all animations\n• Continue playing\n• Reset to the original values\n• Destroy all layers and states")]
	private DisableAction _ActionOnDisable;

	private bool bCreateGraphWhileDisabledWhitelisted;

	public Animator Animator
	{
		get
		{
			return _Animator;
		}
		set
		{
			_Animator = value;
			if (IsPlayableInitialized)
			{
				_Playable.DestroyOutput();
				_Playable.CreateOutput(value, this);
			}
		}
	}

	public AnimancerPlayable Playable
	{
		get
		{
			InitializePlayable();
			return _Playable;
		}
	}

	public bool IsPlayableInitialized => _Playable != null && _Playable.IsValid;

	public AnimancerPlayable.StateDictionary States => Playable.States;

	public AnimancerPlayable.LayerList Layers => Playable.Layers;

	public ref DisableAction ActionOnDisable
	{
		get
		{
			return ref _ActionOnDisable;
		}
	}

	bool IAnimancerComponent.ResetOnDisable => _ActionOnDisable == DisableAction.Reset;

	public AnimatorUpdateMode UpdateMode
	{
		get
		{
			return _Animator.updateMode;
		}
		set
		{
			_Animator.updateMode = value;
			if (!IsPlayableInitialized)
			{
				return;
			}
			_Playable.UpdateMode = ((value == AnimatorUpdateMode.UnscaledTime) ? DirectorUpdateMode.UnscaledGameTime : DirectorUpdateMode.GameTime);
		}
	}

	object IEnumerator.Current => null;

	bool IAnimancerComponent.enabled => base.enabled;

	GameObject IAnimancerComponent.gameObject => base.gameObject;

	public static implicit operator AnimancerPlayable(AnimancerComponent animancer)
	{
		return animancer.Playable;
	}

	public static implicit operator AnimancerLayer(AnimancerComponent animancer)
	{
		return animancer.Playable.Layers[0];
	}

	protected virtual void OnEnable()
	{
		if (IsPlayableInitialized)
		{
			_Playable.UnpauseGraph();
		}
	}

	protected virtual void OnDisable()
	{
		if (!IsPlayableInitialized)
		{
			return;
		}
		switch (_ActionOnDisable)
		{
		case DisableAction.Stop:
			Stop();
			_Playable.PauseGraph();
			break;
		case DisableAction.Pause:
			_Playable.PauseGraph();
			break;
		case DisableAction.Continue:
			break;
		case DisableAction.Reset:
			Stop();
			_Animator.Rebind();
			_Playable.PauseGraph();
			break;
		case DisableAction.Destroy:
			_Playable.DestroyGraph();
			_Playable = null;
			break;
		default:
			throw new ArgumentOutOfRangeException("ActionOnDisable");
		}
	}

	public void InitializePlayable()
	{
		if (!IsPlayableInitialized)
		{
			if (_Animator == null)
			{
				_Animator = GetComponent<Animator>();
			}
			_Playable = AnimancerPlayable.Create();
			_Playable.CreateOutput(_Animator, this);
		}
	}

	public void InitializePlayable(PlayableGraph graph)
	{
		if (IsPlayableInitialized)
		{
			throw new InvalidOperationException("The AnimancerPlayable is already initialized. Either call this method before anything else uses it or call animancerComponent.Playable.DestroyGraph before re-initializing it.");
		}
		if (_Animator == null)
		{
			_Animator = GetComponent<Animator>();
		}
		_Playable = AnimancerPlayable.Create(graph);
		_Playable.CreateOutput(_Animator, this);
	}

	public void SetCreateGraphWhileDisabledWhitelisted()
	{
		bCreateGraphWhileDisabledWhitelisted = true;
	}

	private bool CreateGraphWhileDisabledWhitelisted()
	{
		return bCreateGraphWhileDisabledWhitelisted;
	}

	protected virtual void OnDestroy()
	{
		if (IsPlayableInitialized)
		{
			_Playable.DestroyGraph();
			_Playable = null;
		}
	}

	public virtual object GetKey(AnimationClip clip)
	{
		return clip;
	}

	public AnimancerState Play(AnimationClip clip)
	{
		return Playable.Play(States.GetOrCreate(clip));
	}

	public AnimancerState Play(AnimancerState state)
	{
		return Playable.Play(state);
	}

	public AnimancerState Play(AnimationClip clip, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return Playable.Play(States.GetOrCreate(clip), fadeDuration, mode);
	}

	public AnimancerState Play(AnimancerState state, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return Playable.Play(state, fadeDuration, mode);
	}

	public AnimancerState Play(ITransition transition)
	{
		return Playable.Play(transition);
	}

	public AnimancerState Play(ITransition transition, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return Playable.Play(transition, fadeDuration, mode);
	}

	public AnimancerState TryPlay(object key)
	{
		return Playable.TryPlay(key);
	}

	public AnimancerState TryPlay(object key, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return Playable.TryPlay(key, fadeDuration, mode);
	}

	public AnimancerState Stop(AnimationClip clip)
	{
		return Stop(GetKey(clip));
	}

	public AnimancerState Stop(IHasKey hasKey)
	{
		if (_Playable == null)
		{
			return null;
		}
		return _Playable.Stop(hasKey);
	}

	public AnimancerState Stop(object key)
	{
		if (_Playable == null)
		{
			return null;
		}
		return _Playable.Stop(key);
	}

	public void Stop()
	{
		if (_Playable != null)
		{
			_Playable.Stop();
		}
	}

	public bool IsPlaying(AnimationClip clip)
	{
		return IsPlaying(GetKey(clip));
	}

	public bool IsPlaying(IHasKey hasKey)
	{
		if (_Playable == null)
		{
			return false;
		}
		return _Playable.IsPlaying(hasKey);
	}

	public bool IsPlaying(object key)
	{
		if (_Playable == null)
		{
			return false;
		}
		return _Playable.IsPlaying(key);
	}

	public bool IsPlaying()
	{
		if (_Playable == null)
		{
			return false;
		}
		return _Playable.IsPlaying();
	}

	public bool IsPlayingClip(AnimationClip clip)
	{
		if (_Playable == null)
		{
			return false;
		}
		return _Playable.IsPlayingClip(clip);
	}

	public void Evaluate()
	{
		Playable.Evaluate();
	}

	public void Evaluate(float deltaTime)
	{
		Playable.Evaluate(deltaTime);
	}

	bool IEnumerator.MoveNext()
	{
		if (!IsPlayableInitialized)
		{
			return false;
		}
		return ((IEnumerator)_Playable).MoveNext();
	}

	void IEnumerator.Reset()
	{
	}

	public void GetAnimationClips(List<AnimationClip> clips)
	{
		HashSet<AnimationClip> set = ObjectPool.AcquireSet<AnimationClip>();
		set.UnionWith(clips);
		GatherAnimationClips(set);
		clips.Clear();
		clips.AddRange(set);
		ObjectPool.Release(set);
	}

	public virtual void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		if (IsPlayableInitialized)
		{
			_Playable.GatherAnimationClips(clips);
		}
	}
}
