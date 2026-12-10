using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Animancer;

public sealed class AnimancerLayer : AnimancerNode, IAnimationClipCollection
{
	private readonly List<AnimancerState> States = new List<AnimancerState>();

	private AnimancerState _CurrentState;

	private bool _ApplyAnimatorIK;

	private bool _ApplyFootIK;

	public override AnimancerLayer Layer => this;

	public override IPlayableWrapper Parent => Root;

	public override bool KeepChildrenConnected => Root.KeepChildrenConnected;

	public AnimancerState CurrentState
	{
		get
		{
			return _CurrentState;
		}
		private set
		{
			_CurrentState = value;
			CommandCount++;
		}
	}

	public int CommandCount { get; private set; }

	public bool IsAdditive
	{
		get
		{
			return Root.Layers.IsAdditive(Index);
		}
		set
		{
			Root.Layers.SetAdditive(Index, value);
		}
	}

	public Vector3 AverageVelocity
	{
		get
		{
			Vector3 velocity = default(Vector3);
			for (int i = States.Count - 1; i >= 0; i--)
			{
				AnimancerState state = States[i];
				velocity += state.AverageVelocity * state.Weight;
			}
			return velocity;
		}
	}

	public override int ChildCount => States.Count;

	public AnimancerState this[int index] => States[index];

	public static float WeightlessThreshold { get; set; } = 0.01f;

	public override bool ApplyAnimatorIK
	{
		get
		{
			return _ApplyAnimatorIK;
		}
		set
		{
			base.ApplyAnimatorIK = (_ApplyAnimatorIK = value);
		}
	}

	public override bool ApplyFootIK
	{
		get
		{
			return _ApplyFootIK;
		}
		set
		{
			base.ApplyFootIK = (_ApplyFootIK = value);
		}
	}

	internal AnimancerLayer(AnimancerPlayable root, int index)
	{
		Root = root;
		Index = index;
		CreatePlayable();
		if (AnimancerNode.ApplyParentAnimatorIK)
		{
			_ApplyAnimatorIK = root.ApplyAnimatorIK;
		}
		if (AnimancerNode.ApplyParentFootIK)
		{
			_ApplyFootIK = root.ApplyFootIK;
		}
	}

	protected override void CreatePlayable(out Playable playable)
	{
		playable = AnimationMixerPlayable.Create(Root._Graph);
	}

	public void SetMask(AvatarMask mask)
	{
		Root.Layers.SetMask(Index, mask);
	}

	public override AnimancerState GetChild(int index)
	{
		return States[index];
	}

	public void AddChild(AnimancerState state)
	{
		if (state.Parent != this)
		{
			state.SetRoot(Root);
			int count = States.Count;
			States.Add(null);
			_Playable.SetInputCount(count + 1);
			state.SetParent(this, count);
		}
	}

	protected internal override void OnAddChild(AnimancerState state)
	{
		OnAddChild(States, state);
	}

	protected internal override void OnRemoveChild(AnimancerState state)
	{
		int index = state.Index;
		if (_Playable.GetInput(index).IsValid())
		{
			Root._Graph.Disconnect(_Playable, index);
		}
		int last = States.Count - 1;
		if (index < last)
		{
			state = States[last];
			state.DisconnectFromGraph();
			States[index] = state;
			state.Index = index;
			if (state.Weight != 0f || Root.KeepChildrenConnected)
			{
				state.ConnectToGraph();
			}
		}
		States.RemoveAt(last);
		_Playable.SetInputCount(last);
	}

	public override FastEnumerator<AnimancerState> GetEnumerator()
	{
		return new FastEnumerator<AnimancerState>(States);
	}

	public ClipState CreateState(AnimationClip clip)
	{
		return CreateState(Root.GetKey(clip), clip);
	}

	public ClipState CreateState(object key, AnimationClip clip)
	{
		ClipState state = new ClipState(clip);
		state._Key = key;
		AddChild(state);
		return state;
	}

	public void CreateIfNew(AnimationClip clip0, AnimationClip clip1)
	{
		GetOrCreateState(clip0);
		GetOrCreateState(clip1);
	}

	public void CreateIfNew(AnimationClip clip0, AnimationClip clip1, AnimationClip clip2)
	{
		GetOrCreateState(clip0);
		GetOrCreateState(clip1);
		GetOrCreateState(clip2);
	}

	public void CreateIfNew(AnimationClip clip0, AnimationClip clip1, AnimationClip clip2, AnimationClip clip3)
	{
		GetOrCreateState(clip0);
		GetOrCreateState(clip1);
		GetOrCreateState(clip2);
		GetOrCreateState(clip3);
	}

	public void CreateIfNew(params AnimationClip[] clips)
	{
		if (clips == null)
		{
			return;
		}
		int count = clips.Length;
		for (int i = 0; i < count; i++)
		{
			AnimationClip clip = clips[i];
			if (clip != null)
			{
				GetOrCreateState(clip);
			}
		}
	}

	public AnimancerState GetOrCreateState(AnimationClip clip, bool allowSetClip = false)
	{
		return GetOrCreateState(Root.GetKey(clip), clip, allowSetClip);
	}

	public AnimancerState GetOrCreateState(ITransition transition)
	{
		AnimancerState state = Root.States.GetOrCreate(transition);
		state.LayerIndex = Index;
		return state;
	}

	public AnimancerState GetOrCreateState(object key, AnimationClip clip, bool allowSetClip = false)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (Root.States.TryGet(key, out var state))
		{
			if ((object)state.Clip != clip)
			{
				if (!allowSetClip)
				{
					throw new ArgumentException(AnimancerPlayable.StateDictionary.GetClipMismatchError(key, state.Clip, clip));
				}
				state.Clip = clip;
			}
			else
			{
				AddChild(state);
			}
		}
		else
		{
			state = CreateState(key, clip);
		}
		return state;
	}

	public void DestroyStates()
	{
		for (int i = States.Count - 1; i >= 0; i--)
		{
			States[i].Destroy();
		}
		States.Clear();
	}

	protected internal override void OnStartFade()
	{
		for (int i = States.Count - 1; i >= 0; i--)
		{
			States[i].OnStartFade();
		}
	}

	public AnimancerState Play(AnimationClip clip)
	{
		return Play(GetOrCreateState(clip));
	}

	public AnimancerState Play(AnimancerState state)
	{
		if (base.Weight == 0f && base.TargetWeight == 0f)
		{
			base.Weight = 1f;
		}
		AddChild(state);
		CurrentState = state;
		state.Play();
		for (int i = States.Count - 1; i >= 0; i--)
		{
			AnimancerState otherState = States[i];
			if (otherState != state)
			{
				otherState.Stop();
			}
		}
		return state;
	}

	public AnimancerState Play(AnimationClip clip, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return Play(Root.States.GetOrCreate(clip), fadeDuration, mode);
	}

	public AnimancerState Play(AnimancerState state, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		if (fadeDuration <= 0f || (Root.SkipFirstFade && Index == 0 && base.Weight == 0f))
		{
			if (mode == FadeMode.FromStart || mode == FadeMode.NormalizedFromStart)
			{
				state.Time = 0f;
			}
			base.Weight = 1f;
			return Play(state);
		}
		EvaluateFadeMode(mode, ref state, ref fadeDuration, out var layerFadeDuration);
		StartFade(1f, layerFadeDuration);
		if (base.Weight == 0f)
		{
			return Play(state);
		}
		AddChild(state);
		CurrentState = state;
		if (state.IsPlaying && state.TargetWeight == 1f && (state.Weight == 1f || state.FadeSpeed * fadeDuration > Math.Abs(1f - state.Weight)))
		{
			OnStartFade();
		}
		else
		{
			state.IsPlaying = true;
			state.StartFade(1f, fadeDuration);
			for (int i = States.Count - 1; i >= 0; i--)
			{
				AnimancerState otherState = States[i];
				if (otherState != state)
				{
					otherState.StartFade(0f, fadeDuration);
				}
			}
		}
		return state;
	}

	public AnimancerState Play(ITransition transition)
	{
		return Play(transition, transition.FadeDuration, transition.FadeMode);
	}

	public AnimancerState Play(ITransition transition, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		AnimancerState state = Root.States.GetOrCreate(transition);
		state = Play(state, fadeDuration, mode);
		transition.Apply(state);
		return state;
	}

	public AnimancerState TryPlay(object key)
	{
		if (!Root.States.TryGet(key, out var state))
		{
			return null;
		}
		return Play(state);
	}

	public AnimancerState TryPlay(object key, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		if (!Root.States.TryGet(key, out var state))
		{
			return null;
		}
		return Play(state, fadeDuration, mode);
	}

	private void EvaluateFadeMode(FadeMode mode, ref AnimancerState state, ref float fadeDuration, out float layerFadeDuration)
	{
		layerFadeDuration = fadeDuration;
		switch (mode)
		{
		case FadeMode.FixedSpeed:
			fadeDuration *= Math.Abs(1f - state.Weight);
			layerFadeDuration *= Math.Abs(1f - base.Weight);
			break;
		case FadeMode.FixedDuration:
			break;
		case FadeMode.FromStart:
			state = GetOrCreateWeightlessState(state);
			break;
		case FadeMode.NormalizedSpeed:
		{
			float length = state.Length;
			fadeDuration *= Math.Abs(1f - state.Weight) * length;
			layerFadeDuration *= Math.Abs(1f - base.Weight) * length;
			break;
		}
		case FadeMode.NormalizedDuration:
		{
			float length = state.Length;
			fadeDuration *= length;
			layerFadeDuration *= length;
			break;
		}
		case FadeMode.NormalizedFromStart:
		{
			state = GetOrCreateWeightlessState(state);
			float length = state.Length;
			fadeDuration *= length;
			layerFadeDuration *= length;
			break;
		}
		default:
			throw AnimancerUtilities.CreateUnsupportedArgumentException(mode);
		}
	}

	[Conditional("UNITY_ASSERTIONS")]
	public static void SetMaxStateDepth(int depth)
	{
	}

	public AnimancerState GetOrCreateWeightlessState(AnimancerState state)
	{
		if (state.Weight > WeightlessThreshold)
		{
			AnimationClip clip = state.Clip;
			if (clip == null)
			{
				throw new InvalidOperationException("GetOrCreateWeightlessState can only be used on ClipStates. State = " + state);
			}
			AnimancerState keyState = state;
			bool found = false;
			while (true)
			{
				keyState = keyState.Key as AnimancerState;
				if (keyState == null)
				{
					break;
				}
				if (keyState.Weight <= WeightlessThreshold)
				{
					state = keyState;
					found = true;
					break;
				}
			}
			if (!found)
			{
				do
				{
					state = Root.States.GetOrCreate((object)state, clip);
				}
				while (state.Weight > WeightlessThreshold);
			}
		}
		AddChild(state);
		state.Time = 0f;
		state.Weight = 0f;
		return state;
	}

	public override void Stop()
	{
		base.Stop();
		CurrentState = null;
		for (int i = States.Count - 1; i >= 0; i--)
		{
			States[i].Stop();
		}
	}

	public bool IsPlayingClip(AnimationClip clip)
	{
		for (int i = States.Count - 1; i >= 0; i--)
		{
			AnimancerState state = States[i];
			if (state.Clip == clip && state.IsPlaying)
			{
				return true;
			}
		}
		return false;
	}

	public bool IsAnyStatePlaying()
	{
		for (int i = States.Count - 1; i >= 0; i--)
		{
			if (States[i].IsPlaying)
			{
				return true;
			}
		}
		return false;
	}

	protected internal override bool IsPlayingAndNotEnding()
	{
		if (_CurrentState == null)
		{
			return false;
		}
		return _CurrentState.IsPlayingAndNotEnding();
	}

	public float GetTotalWeight()
	{
		float weight = 0f;
		for (int i = States.Count - 1; i >= 0; i--)
		{
			weight += States[i].Weight;
		}
		return weight;
	}

	public void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		clips.GatherFromSource(States);
	}

	public override string ToString()
	{
		return "Layer " + base.Index;
	}

	protected override void AppendDetails(StringBuilder text, string separator)
	{
		base.AppendDetails(text, separator);
		text.Append(separator).Append("CurrentState: ").Append(CurrentState);
		text.Append(separator).Append("CommandCount: ").Append(CommandCount);
		text.Append(separator).Append("IsAdditive: ").Append(IsAdditive);
	}
}
