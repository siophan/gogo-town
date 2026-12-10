using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public abstract class MixerState : AnimancerState
{
	public interface ITransition2D : ITransition<MixerState<Vector2>>, ITransition, IHasKey, IPolymorphic
	{
	}

	private List<AnimancerState> _SynchronizedChildren;

	private bool _ApplyAnimatorIK;

	private bool _ApplyFootIK;

	public override bool KeepChildrenConnected => true;

	public override AnimationClip Clip => null;

	public abstract IList<AnimancerState> ChildStates { get; }

	public override int ChildCount => ChildStates.Count;

	public override bool IsLooping
	{
		get
		{
			IList<AnimancerState> childStates = ChildStates;
			for (int i = childStates.Count - 1; i >= 0; i--)
			{
				AnimancerState state = childStates[i];
				if (state == null)
				{
					continue;
				}
				if (state.IsLooping)
				{
					return true;
				}
			}
			return false;
		}
	}

	protected override float RawTime
	{
		get
		{
			RecalculateWeights();
			if (!GetSynchronizedTimeDetails(out var totalWeight, out var normalizedTime, out var length))
			{
				GetTimeDetails(out totalWeight, out normalizedTime, out length);
			}
			if (totalWeight == 0f)
			{
				return base.RawTime;
			}
			totalWeight *= totalWeight;
			return normalizedTime * length / totalWeight;
		}
		set
		{
			IList<AnimancerState> states = ChildStates;
			int childCount = states.Count;
			if (value != 0f)
			{
				float length = Length;
				if (length != 0f)
				{
					value /= length;
					while (--childCount >= 0)
					{
						AnimancerState state = states[childCount];
						if (state != null)
						{
							state.NormalizedTime = value;
						}
					}
					return;
				}
			}
			while (--childCount >= 0)
			{
				AnimancerState state = states[childCount];
				if (state != null)
				{
					state.Time = 0f;
				}
			}
		}
	}

	public override float Length
	{
		get
		{
			RecalculateWeights();
			float length = 0f;
			float totalChildWeight = 0f;
			if (_SynchronizedChildren != null)
			{
				for (int i = _SynchronizedChildren.Count - 1; i >= 0; i--)
				{
					AnimancerState state = _SynchronizedChildren[i];
					float weight = state.Weight;
					if (weight == 0f)
					{
						continue;
					}
					float stateLength = state.Length;
					if (stateLength == 0f)
					{
						continue;
					}
					totalChildWeight += weight;
					length += stateLength * weight;
				}
			}
			if (totalChildWeight > 0f)
			{
				return length / totalChildWeight;
			}
			IList<AnimancerState> states = ChildStates;
			totalChildWeight = CalculateTotalWeight(states);
			if (totalChildWeight <= 0f)
			{
				return 0f;
			}
			for (int i = states.Count - 1; i >= 0; i--)
			{
				AnimancerState state = states[i];
				if (state != null)
				{
					length += state.Length * state.Weight;
				}
			}
			return length / totalChildWeight;
		}
	}

	public bool WeightsAreDirty { get; set; }

	public static bool AutoSynchronizeChildren { get; set; } = true;

	public static float MinimumSynchronizeChildrenWeight { get; set; } = 0.01f;

	public AnimancerState[] SynchronizedChildren
	{
		get
		{
			return SynchronizedChildCount > 0 ? _SynchronizedChildren.ToArray() : Array.Empty<AnimancerState>();
		}
		set
		{
			if (_SynchronizedChildren == null)
			{
				_SynchronizedChildren = new List<AnimancerState>();
			}
			else
			{
				_SynchronizedChildren.Clear();
			}
			for (int i = 0; i < value.Length; i++)
			{
				Synchronize(value[i]);
			}
		}
	}

	public int SynchronizedChildCount => _SynchronizedChildren != null ? _SynchronizedChildren.Count : 0;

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

	public override Vector3 AverageVelocity
	{
		get
		{
			Vector3 velocity = default;
			RecalculateWeights();
			IList<AnimancerState> childStates = ChildStates;
			for (int i = childStates.Count - 1; i >= 0; i--)
			{
				AnimancerState state = childStates[i];
				if (state == null)
				{
					continue;
				}
				velocity += state.AverageVelocity * state.Weight;
			}
			return velocity;
		}
	}

	protected virtual int ParameterCount => 0;

	public override AnimancerState GetChild(int index)
	{
		return ChildStates[index];
	}

	public override FastEnumerator<AnimancerState> GetEnumerator()
	{
		return new FastEnumerator<AnimancerState>(ChildStates);
	}

	protected override void OnSetIsPlaying()
	{
		IList<AnimancerState> childStates = ChildStates;
		for (int i = childStates.Count - 1; i >= 0; i--)
		{
			AnimancerState state = childStates[i];
			if (state == null)
			{
				continue;
			}
			state.IsPlaying = IsPlaying;
		}
	}

	public override void MoveTime(float time, bool normalized)
	{
		base.MoveTime(time, normalized);
		IList<AnimancerState> states = ChildStates;
		int childCount = states.Count;
		for (int i = 0; i < childCount; i++)
		{
			states[i].MoveTime(time, normalized);
		}
	}

	private bool GetSynchronizedTimeDetails(out float totalWeight, out float normalizedTime, out float length)
	{
		totalWeight = 0f;
		normalizedTime = 0f;
		length = 0f;
		if (_SynchronizedChildren != null)
		{
			for (int i = _SynchronizedChildren.Count - 1; i >= 0; i--)
			{
				AnimancerState state = _SynchronizedChildren[i];
				float weight = state.Weight;
				if (weight == 0f)
				{
					continue;
				}
				float stateLength = state.Length;
				if (stateLength == 0f)
				{
					continue;
				}
				totalWeight += weight;
				normalizedTime += state.Time / stateLength * weight;
				length += stateLength * weight;
			}
		}
		return totalWeight > MinimumSynchronizeChildrenWeight;
	}

	private void GetTimeDetails(out float totalWeight, out float normalizedTime, out float length)
	{
		totalWeight = 0f;
		normalizedTime = 0f;
		length = 0f;
		IList<AnimancerState> states = ChildStates;
		for (int i = states.Count - 1; i >= 0; i--)
		{
			AnimancerState state = states[i];
			if (state == null)
			{
				continue;
			}
			float weight = state.Weight;
			if (weight == 0f)
			{
				continue;
			}
			float stateLength = state.Length;
			if (stateLength == 0f)
			{
				continue;
			}
			totalWeight += weight;
			normalizedTime += state.Time / stateLength * weight;
			length += stateLength * weight;
		}
	}

	protected override void CreatePlayable(out Playable playable)
	{
		playable = AnimationMixerPlayable.Create(Root._Graph, ChildStates.Count);
		RecalculateWeights();
	}

	public ClipState CreateChild(int index, AnimationClip clip)
	{
		ClipState state = new ClipState(clip);
		state.SetParent(this, index);
		state.IsPlaying = IsPlaying;
		return state;
	}

	public AnimancerState CreateChild(int index, ITransition transition)
	{
		AnimancerState state = transition.CreateStateAndApply(Root);
		state.SetParent(this, index);
		state.IsPlaying = IsPlaying;
		return state;
	}

	public AnimancerState CreateChild(int index, Object state)
	{
		if (state is AnimationClip clip)
		{
			return CreateChild(index, clip);
		}
		if (state is ITransition transition)
		{
			return CreateChild(index, transition);
		}
		return null;
	}

	public void SetChild(int index, AnimancerState state)
	{
		state.SetParent(this, index);
	}

	protected internal override void OnAddChild(AnimancerState state)
	{
		OnAddChild(ChildStates, state);
		if (AutoSynchronizeChildren)
		{
			Synchronize(state);
		}
	}

	protected internal override void OnRemoveChild(AnimancerState state)
	{
		if (_SynchronizedChildren != null)
		{
			_SynchronizedChildren.Remove(state);
		}
		IList<AnimancerState> states = ChildStates;
		states[state.Index] = null;
		if (Root != null)
		{
			Root._Graph.Disconnect(_Playable, state.Index);
		}
	}

	public override void Destroy()
	{
		DestroyChildren();
		base.Destroy();
	}

	public void DestroyChildren()
	{
		IList<AnimancerState> states = ChildStates;
		for (int i = states.Count - 1; i >= 0; i--)
		{
			AnimancerState state = states[i];
			if (state != null)
			{
				state.Destroy();
			}
		}
	}

	public AnimationScriptPlayable CreatePlayable<T>(AnimancerPlayable root, T job, bool processInputs = false) where T : struct, IAnimationJob
	{
		SetRoot(null);
		Root = root;
		root.States.Register(this);
		AnimationScriptPlayable playable = AnimationScriptPlayable.Create(root._Graph, job, ChildCount);
		if (!processInputs)
		{
			playable.SetProcessInputs(false);
		}
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			GetChild(i)?.SetRoot(root);
		}
		return playable;
	}

	protected void CreatePlayable<T>(out Playable playable, T job, bool processInputs = false) where T : struct, IAnimationJob
	{
		AnimationScriptPlayable scriptPlayable = AnimationScriptPlayable.Create(Root._Graph, job, ChildCount);
		if (!processInputs)
		{
			scriptPlayable.SetProcessInputs(false);
		}
		playable = scriptPlayable;
	}

	public T GetJobData<T>() where T : struct, IAnimationJob
	{
		return ((AnimationScriptPlayable)_Playable).GetJobData<T>();
	}

	public void SetJobData<T>(T value) where T : struct, IAnimationJob
	{
		((AnimationScriptPlayable)_Playable).SetJobData(value);
	}

	protected internal override void Update(out bool needsMoreUpdates)
	{
		base.Update(out needsMoreUpdates);
		if (RecalculateWeights())
		{
			IList<AnimancerState> childStates = ChildStates;
			for (int i = childStates.Count - 1; i >= 0; i--)
			{
				AnimancerState state = childStates[i];
				if (state == null)
				{
					continue;
				}
				state.ApplyWeight();
			}
		}
		ApplySynchronizeChildren(ref needsMoreUpdates);
	}

	public bool RecalculateWeights()
	{
		if (WeightsAreDirty)
		{
			ForceRecalculateWeights();
			return true;
		}
		return false;
	}

	protected virtual void ForceRecalculateWeights()
	{
	}

	public bool IsSynchronized(AnimancerState state)
	{
		MixerState synchronizer = GetParentMixer();
		return synchronizer._SynchronizedChildren != null && synchronizer._SynchronizedChildren.Contains(state);
	}

	public void Synchronize(AnimancerState state)
	{
		if (state == null)
		{
			return;
		}
		MixerState synchronizer = GetParentMixer();
		synchronizer.SynchronizeDirect(state);
	}

	private void SynchronizeDirect(AnimancerState state)
	{
		if (state == null)
		{
			return;
		}
		if (state is MixerState mixer)
		{
			for (int i = 0; i < mixer._SynchronizedChildren.Count; i++)
			{
				Synchronize(mixer._SynchronizedChildren[i]);
			}
			mixer._SynchronizedChildren.Clear();
			return;
		}
		if (_SynchronizedChildren == null)
		{
			_SynchronizedChildren = new List<AnimancerState>();
		}
		_SynchronizedChildren.Add(state);
		RequireUpdate();
	}

	public void DontSynchronize(AnimancerState state)
	{
		MixerState synchronizer = GetParentMixer();
		if (synchronizer._SynchronizedChildren != null && synchronizer._SynchronizedChildren.Remove(state) && state._Playable.IsValid())
		{
			state._Playable.SetSpeed(state.Speed);
		}
	}

	public void DontSynchronizeChildren()
	{
		MixerState synchronizer = GetParentMixer();
		List<AnimancerState> synchronizedChildren = synchronizer._SynchronizedChildren;
		if (synchronizedChildren == null)
		{
			return;
		}
		if (synchronizer == this)
		{
			for (int i = synchronizedChildren.Count - 1; i >= 0; i--)
			{
				AnimancerState state = synchronizedChildren[i];
				if (state._Playable.IsValid())
				{
					state._Playable.SetSpeed(state.Speed);
				}
			}
			synchronizedChildren.Clear();
			return;
		}
		for (int i = synchronizedChildren.Count - 1; i >= 0; i--)
		{
			AnimancerState state = synchronizedChildren[i];
			if (IsChildOf(state, this))
			{
				if (state._Playable.IsValid())
				{
					state._Playable.SetSpeed(state.Speed);
				}
				synchronizedChildren.RemoveAt(i);
			}
		}
	}

	public void InitializeSynchronizedChildren(params bool[] synchronizeChildren)
	{
		int flagCount;
		if (synchronizeChildren != null)
		{
			flagCount = synchronizeChildren.Length;
			for (int i = 0; i < flagCount; i++)
			{
				if (synchronizeChildren[i])
				{
					SynchronizeDirect(GetChild(i));
				}
			}
		}
		else
		{
			flagCount = 0;
		}
		for (int i = flagCount; i < ChildCount; i++)
		{
			SynchronizeDirect(GetChild(i));
		}
	}

	public MixerState GetParentMixer()
	{
		MixerState mixer = this;
		IPlayableWrapper parent = Parent;
		while (parent != null)
		{
			if (parent is MixerState parentMixer)
			{
				mixer = parentMixer;
			}
			parent = parent.Parent;
		}
		return mixer;
	}

	public static MixerState GetParentMixer(IPlayableWrapper node)
	{
		MixerState mixer = null;
		while (node != null)
		{
			if (node is MixerState parentMixer)
			{
				mixer = parentMixer;
			}
			node = node.Parent;
		}
		return mixer;
	}

	public static bool IsChildOf(IPlayableWrapper child, IPlayableWrapper parent)
	{
		while (true)
		{
			child = child.Parent;
			if (child == parent)
			{
				return true;
			}
			if (child == null)
			{
				return false;
			}
		}
	}

	protected void ApplySynchronizeChildren(ref bool needsMoreUpdates)
	{
		if (_SynchronizedChildren == null || _SynchronizedChildren.Count <= 1)
		{
			return;
		}
		needsMoreUpdates = true;
		float deltaTime = AnimancerPlayable.DeltaTime * CalculateRealEffectiveSpeed();
		if (deltaTime == 0f)
		{
			return;
		}
		int count = _SynchronizedChildren.Count;
		float totalWeight = 0f;
		float weightedNormalizedTime = 0f;
		float weightedNormalizedSpeed = 0f;
		for (int i = 0; i < count; i++)
		{
			AnimancerState state = _SynchronizedChildren[i];
			float weight = state.Weight;
			if (weight == 0f)
			{
				continue;
			}
			float length = state.Length;
			if (length == 0f)
			{
				continue;
			}
			totalWeight += weight;
			weight /= length;
			weightedNormalizedTime += state.Time * weight;
			weightedNormalizedSpeed += state.Speed * weight;
		}
		if (totalWeight < MinimumSynchronizeChildrenWeight)
		{
			weightedNormalizedTime = 0f;
			weightedNormalizedSpeed = 0f;
			int nonZeroCount = 0;
			for (int i = 0; i < count; i++)
			{
				AnimancerState state = _SynchronizedChildren[i];
				float length = state.Length;
				if (length == 0f)
				{
					continue;
				}
				length = 1f / length;
				weightedNormalizedTime += state.Time * length;
				weightedNormalizedSpeed += state.Speed * length;
				nonZeroCount++;
			}
			totalWeight = nonZeroCount;
		}
		weightedNormalizedTime += deltaTime * weightedNormalizedSpeed;
		weightedNormalizedTime /= totalWeight;
		float inverseDeltaTime = 1f / deltaTime;
		for (int i = 0; i < count; i++)
		{
			AnimancerState state = _SynchronizedChildren[i];
			float length = state.Length;
			if (length == 0f)
			{
				continue;
			}
			float normalizedTime = state.Time / length;
			float speed = (weightedNormalizedTime - normalizedTime) * length * inverseDeltaTime;
			state._Playable.SetSpeed(speed);
		}
	}

	public float CalculateRealEffectiveSpeed()
	{
		double speed = _Playable.GetSpeed();
		IPlayableWrapper parent = Parent;
		while (parent != null)
		{
			speed *= parent.Playable.GetSpeed();
			parent = parent.Parent;
		}
		return (float)speed;
	}

	public float CalculateTotalWeight(IList<AnimancerState> states)
	{
		float total = 0f;
		for (int i = states.Count - 1; i >= 0; i--)
		{
			AnimancerState state = states[i];
			if (state != null)
			{
				total += state.Weight;
			}
		}
		return total;
	}

	public void SetChildrenTime(float value, bool normalized = false)
	{
		IList<AnimancerState> states = ChildStates;
		for (int i = states.Count - 1; i >= 0; i--)
		{
			AnimancerState state = states[i];
			if (state == null)
			{
				continue;
			}
			if (normalized)
			{
				state.NormalizedTime = value;
			}
			else
			{
				state.Time = value;
			}
		}
	}

	protected void DisableRemainingStates(int previousIndex)
	{
		IList<AnimancerState> states = ChildStates;
		int childCount = states.Count;
		while (++previousIndex < childCount)
		{
			AnimancerState state = states[previousIndex];
			if (state == null)
			{
				continue;
			}
			state.Weight = 0f;
		}
	}

	protected AnimancerState GetNextState(ref int index)
	{
		IList<AnimancerState> states = ChildStates;
		int childCount = states.Count;
		while (index < childCount)
		{
			AnimancerState state = states[index];
			if (state != null)
			{
				return state;
			}
			index++;
		}
		return null;
	}

	public void NormalizeWeights(float totalWeight)
	{
		if (totalWeight == 1f)
		{
			return;
		}
		totalWeight = 1f / totalWeight;
		IList<AnimancerState> states = ChildStates;
		for (int i = states.Count - 1; i >= 0; i--)
		{
			AnimancerState state = states[i];
			if (state == null)
			{
				continue;
			}
			state.Weight *= totalWeight;
		}
	}

	public virtual string GetDisplayKey(AnimancerState state)
	{
		return $"[{state.Index}]";
	}

	public void NormalizeDurations()
	{
		IList<AnimancerState> childStates = ChildStates;
		int divideBy = 0;
		float totalDuration = 0f;
		int childCount = childStates.Count;
		for (int i = 0; i < childCount; i++)
		{
			AnimancerState state = childStates[i];
			if (state == null)
			{
				continue;
			}
			divideBy++;
			totalDuration += state.Duration;
		}
		totalDuration /= divideBy;
		for (int i = 0; i < childCount; i++)
		{
			AnimancerState state = childStates[i];
			if (state == null)
			{
				continue;
			}
			state.Duration = totalDuration;
		}
	}

	public override string ToString()
	{
		List<string> names = ObjectPool.AcquireList<string>();
		bool allSimple = true;
		IList<AnimancerState> childStates = ChildStates;
		int count = childStates.Count;
		for (int i = 0; i < count; i++)
		{
			AnimancerState state = childStates[i];
			if (state == null)
			{
				continue;
			}
			if (state.MainObject != null)
			{
				names.Add(state.MainObject.name);
			}
			else
			{
				names.Add(state.ToString());
				allSimple = false;
			}
		}
		int prefixLength = 0;
		count = names.Count;
		if (count <= 1 || !allSimple)
		{
			prefixLength = 0;
		}
		else
		{
			string firstName = names[0];
			int shortest = firstName.Length;
			prefixLength = shortest;
			for (int iName = 0; iName < count; iName++)
			{
				string childName = names[iName];
				if (shortest > childName.Length)
				{
					shortest = childName.Length;
					prefixLength = shortest;
				}
				for (int iCharacter = 0; iCharacter < prefixLength; iCharacter++)
				{
					if (childName[iCharacter] != firstName[iCharacter])
					{
						prefixLength = iCharacter;
						break;
					}
				}
			}
			if (prefixLength < 3 || prefixLength >= shortest)
			{
				prefixLength = 0;
			}
		}
		StringBuilder mixerName = ObjectPool.AcquireStringBuilder();
		if (count > 0)
		{
			if (prefixLength > 0)
			{
				mixerName.Append(names[0], 0, prefixLength).Append('[');
			}
			for (int i = 0; i < count; i++)
			{
				if (i > 0)
				{
					mixerName.Append(", ");
				}
				string childName = names[i];
				mixerName.Append(childName, prefixLength, childName.Length - prefixLength);
			}
			mixerName.Append(prefixLength > 0 ? "] (" : " (");
		}
		ObjectPool.Release(names);
		string type = GetType().FullName;
		if (type.EndsWith("State"))
		{
			mixerName.Append(type, 0, type.Length - 5);
		}
		else
		{
			mixerName.Append(type);
		}
		if (count > 0)
		{
			mixerName.Append(')');
		}
		return mixerName.ReleaseToString();
	}

	protected override void AppendDetails(StringBuilder text, string separator)
	{
		base.AppendDetails(text, separator);
		text.Append(separator).Append("SynchronizedChildren: ");
		if (SynchronizedChildCount == 0)
		{
			text.Append("0");
			return;
		}
		text.Append(_SynchronizedChildren.Count);
		separator += "    ";
		for (int i = 0; i < _SynchronizedChildren.Count; i++)
		{
			text.Append(separator).Append(_SynchronizedChildren[i]);
		}
	}

	public override void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		clips.GatherFromSource(ChildStates);
	}

	protected virtual string GetParameterName(int index)
	{
		throw new NotSupportedException();
	}

	protected virtual AnimatorControllerParameterType GetParameterType(int index)
	{
		throw new NotSupportedException();
	}

	protected virtual object GetParameterValue(int index)
	{
		throw new NotSupportedException();
	}

	protected virtual void SetParameterValue(int index, object value)
	{
		throw new NotSupportedException();
	}
}
public abstract class MixerState<TParameter> : ManualMixerState
{
	private TParameter[] _Thresholds = Array.Empty<TParameter>();

	private TParameter _Parameter;

	public TParameter Parameter
	{
		get
		{
			return _Parameter;
		}
		set
		{
			_Parameter = value;
			WeightsAreDirty = true;
			RequireUpdate();
		}
	}

	public bool HasThresholds => _Thresholds.Length >= ChildCount;

	public abstract string GetParameterError(TParameter parameter);

	public TParameter GetThreshold(int index)
	{
		return _Thresholds[index];
	}

	public void SetThreshold(int index, TParameter threshold)
	{
		_Thresholds[index] = threshold;
		OnThresholdsChanged();
	}

	public void SetThresholds(params TParameter[] thresholds)
	{
		if (thresholds.Length != ChildCount)
		{
			throw new ArgumentOutOfRangeException("thresholds", string.Format("Threshold count ({0}) doesn't match child count ({1}).", thresholds.Length, ChildCount));
		}
		_Thresholds = thresholds;
		OnThresholdsChanged();
	}

	public bool ValidateThresholdCount()
	{
		int count = ChildCount;
		if (_Thresholds.Length != count)
		{
			_Thresholds = new TParameter[count];
			return true;
		}
		return false;
	}

	public virtual void OnThresholdsChanged()
	{
		WeightsAreDirty = true;
		RequireUpdate();
	}

	public void CalculateThresholds(Func<AnimancerState, TParameter> calculate)
	{
		ValidateThresholdCount();
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			AnimancerState state = GetChild(i);
			if (state == null)
			{
				continue;
			}
			_Thresholds[i] = calculate(state);
		}
		OnThresholdsChanged();
	}

	public override void RecreatePlayable()
	{
		base.RecreatePlayable();
		WeightsAreDirty = true;
		RequireUpdate();
	}

	public override void Initialize(int portCount)
	{
		base.Initialize(portCount);
		_Thresholds = new TParameter[portCount];
		OnThresholdsChanged();
	}

	public void Initialize(AnimationClip[] clips, TParameter[] thresholds)
	{
		Initialize(clips);
		_Thresholds = thresholds;
		OnThresholdsChanged();
	}

	public void Initialize(AnimationClip[] clips, Func<AnimancerState, TParameter> calculateThreshold)
	{
		Initialize(clips);
		CalculateThresholds(calculateThreshold);
	}

	public ClipState CreateChild(int index, AnimationClip clip, TParameter threshold)
	{
		SetThreshold(index, threshold);
		return CreateChild(index, clip);
	}

	public AnimancerState CreateChild(int index, Animancer.ITransition transition, TParameter threshold)
	{
		SetThreshold(index, threshold);
		return CreateChild(index, transition);
	}

	public void SetChild(int index, AnimancerState state, TParameter threshold)
	{
		SetChild(index, state);
		SetThreshold(index, threshold);
	}

	public override string GetDisplayKey(AnimancerState state)
	{
		return $"[{state.Index}] {_Thresholds[state.Index]}";
	}

	protected override void AppendDetails(StringBuilder text, string separator)
	{
		text.Append(separator);
		text.Append("Parameter: ");
		AppendParameter(text, Parameter);
		text.Append(separator).Append("Thresholds: ");
		for (int i = 0; i < _Thresholds.Length; i++)
		{
			if (i > 0)
			{
				text.Append(", ");
			}
			AppendParameter(text, _Thresholds[i]);
		}
		base.AppendDetails(text, separator);
	}

	public virtual void AppendParameter(StringBuilder description, TParameter parameter)
	{
		description.Append(parameter);
	}
}
