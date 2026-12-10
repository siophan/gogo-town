using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine.Playables;

namespace Animancer;

public abstract class AnimancerNode : Key, IUpdatable, Key.IListItem, IEnumerable<AnimancerState>, IEnumerable, IEnumerator, IPlayableWrapper
{
	protected internal Playable _Playable;

	private float _Weight;

	private bool _IsWeightDirty = true;

	private float _Speed = 1f;

	Playable IPlayableWrapper.Playable => _Playable;

	public bool IsValid => _Playable.IsValid();

	public AnimancerPlayable Root { get; internal set; }

	public abstract AnimancerLayer Layer { get; }

	public abstract IPlayableWrapper Parent { get; }

	public int Index { get; internal set; } = int.MinValue;

	object IEnumerator.Current => null;

	public virtual int ChildCount => 0;

	public virtual bool KeepChildrenConnected => false;

	public float Weight
	{
		get
		{
			return _Weight;
		}
		set
		{
			SetWeight(value);
			TargetWeight = value;
			FadeSpeed = 0f;
		}
	}

	public float EffectiveWeight
	{
		get
		{
			float weight = Weight;
			for (IPlayableWrapper parent = Parent; parent != null; parent = parent.Parent)
			{
				weight *= parent.Weight;
			}
			return weight;
		}
	}

	public float TargetWeight { get; set; }

	public float FadeSpeed { get; set; }

	public static bool ApplyParentAnimatorIK { get; set; } = true;

	public static bool ApplyParentFootIK { get; set; } = true;

	public virtual bool ApplyAnimatorIK
	{
		get
		{
			for (int i = ChildCount - 1; i >= 0; i--)
			{
				AnimancerState child = GetChild(i);
				if (child != null && child.ApplyAnimatorIK)
				{
					return true;
				}
			}
			return false;
		}
		set
		{
			for (int i = ChildCount - 1; i >= 0; i--)
			{
				AnimancerState child = GetChild(i);
				if (child != null)
				{
					child.ApplyAnimatorIK = value;
				}
			}
		}
	}

	public virtual bool ApplyFootIK
	{
		get
		{
			for (int i = ChildCount - 1; i >= 0; i--)
			{
				AnimancerState child = GetChild(i);
				if (child != null && child.ApplyFootIK)
				{
					return true;
				}
			}
			return false;
		}
		set
		{
			for (int i = ChildCount - 1; i >= 0; i--)
			{
				AnimancerState child = GetChild(i);
				if (child != null)
				{
					child.ApplyFootIK = value;
				}
			}
		}
	}

	public float Speed
	{
		get
		{
			return _Speed;
		}
		set
		{
			_Speed = value;
			if (_Playable.IsValid())
			{
				_Playable.SetSpeed(value);
			}
		}
	}

	private float ParentEffectiveSpeed
	{
		get
		{
			IPlayableWrapper parent = Parent;
			if (parent == null)
			{
				return 1f;
			}
			float speed = parent.Speed;
			while ((parent = parent.Parent) != null)
			{
				speed *= parent.Speed;
			}
			return speed;
		}
	}

	public float EffectiveSpeed
	{
		get
		{
			return Speed * ParentEffectiveSpeed;
		}
		set
		{
			Speed = value / ParentEffectiveSpeed;
		}
	}

	public virtual void CreatePlayable()
	{
		CreatePlayable(out _Playable);
		if (_Speed != 1f)
		{
			_Playable.SetSpeed(_Speed);
		}
		IPlayableWrapper parent = Parent;
		if (parent != null)
		{
			ApplyConnectedState(parent);
		}
	}

	protected abstract void CreatePlayable(out Playable playable);

	public void DestroyPlayable()
	{
		if (_Playable.IsValid())
		{
			Root._Graph.DestroyPlayable(_Playable);
		}
	}

	public virtual void RecreatePlayable()
	{
		DestroyPlayable();
		CreatePlayable();
	}

	public void RecreatePlayableRecursive()
	{
		RecreatePlayable();
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			GetChild(i)?.RecreatePlayableRecursive();
		}
	}

	internal void ConnectToGraph()
	{
		IPlayableWrapper parent = Parent;
		if (parent == null)
		{
			return;
		}
		Playable parentPlayable = parent.Playable;
		Root._Graph.Connect(_Playable, 0, parentPlayable, Index);
		parentPlayable.SetInputWeight(Index, _Weight);
		_IsWeightDirty = false;
	}

	internal void DisconnectFromGraph()
	{
		IPlayableWrapper parent = Parent;
		if (parent == null)
		{
			return;
		}
		Playable parentPlayable = parent.Playable;
		if (parentPlayable.GetInput(Index).IsValid())
		{
			Root._Graph.Disconnect(parentPlayable, Index);
		}
	}

	private void ApplyConnectedState(IPlayableWrapper parent)
	{
		_IsWeightDirty = true;
		if (_Weight != 0f || parent.KeepChildrenConnected)
		{
			ConnectToGraph();
		}
		else
		{
			Root.RequirePreUpdate(this);
		}
	}

	protected void RequireUpdate()
	{
		Root?.RequirePreUpdate(this);
	}

	void IUpdatable.Update()
	{
		if (_Playable.IsValid())
		{
			Update(out var needsMoreUpdates);
			if (needsMoreUpdates)
			{
				return;
			}
		}
		Root.CancelPreUpdate(this);
	}

	protected internal virtual void Update(out bool needsMoreUpdates)
	{
		UpdateFade(out needsMoreUpdates);
		ApplyWeight();
	}

	protected internal abstract bool IsPlayingAndNotEnding();

	bool IEnumerator.MoveNext()
	{
		return IsPlayingAndNotEnding();
	}

	void IEnumerator.Reset()
	{
	}

	AnimancerNode IPlayableWrapper.GetChild(int index)
	{
		return GetChild(index);
	}

	public virtual AnimancerState GetChild(int index)
	{
		throw new NotSupportedException(this + " can't have children.");
	}

	protected internal virtual void OnAddChild(AnimancerState state)
	{
		state.ClearParent();
		throw new NotSupportedException(this + " can't have children.");
	}

	protected internal virtual void OnRemoveChild(AnimancerState state)
	{
		state.ClearParent();
		throw new NotSupportedException(this + " can't have children.");
	}

	protected void OnAddChild(IList<AnimancerState> states, AnimancerState state)
	{
		int index = state.Index;
		if (states[index] != null)
		{
			state.ClearParent();
			throw new InvalidOperationException(string.Format("Tried to add a state to an already occupied port on {0}:", this) + string.Format("\n    {0}: {1}", "Index", index) + string.Format("\n    Old State: {0} ", states[index]) + string.Format("\n    New State: {0}", state));
		}
		states[index] = state;
		if (Root != null)
		{
			state.ApplyConnectedState(this);
		}
	}

	internal void ConnectAllChildrenToGraph()
	{
		if (!Parent.Playable.GetInput(Index).IsValid())
		{
			ConnectToGraph();
		}
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			GetChild(i)?.ConnectAllChildrenToGraph();
		}
	}

	internal void DisconnectWeightlessChildrenFromGraph()
	{
		if (Weight == 0f)
		{
			DisconnectFromGraph();
		}
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			GetChild(i)?.DisconnectWeightlessChildrenFromGraph();
		}
	}

	public virtual FastEnumerator<AnimancerState> GetEnumerator()
	{
		return default;
	}

	IEnumerator<AnimancerState> IEnumerable<AnimancerState>.GetEnumerator()
	{
		return GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public void SetWeight(float value)
	{
		if (_Weight == value)
		{
			return;
		}
		_Weight = value;
		SetWeightDirty();
	}

	protected internal void SetWeightDirty()
	{
		_IsWeightDirty = true;
		RequireUpdate();
	}

	public void ApplyWeight()
	{
		if (!_IsWeightDirty)
		{
			return;
		}
		_IsWeightDirty = false;
		IPlayableWrapper parent = Parent;
		if (parent == null)
		{
			return;
		}
		Playable parentPlayable;
		if (!parent.KeepChildrenConnected)
		{
			if (_Weight == 0f)
			{
				DisconnectFromGraph();
				return;
			}
			parentPlayable = parent.Playable;
			if (!parentPlayable.GetInput(Index).IsValid())
			{
				ConnectToGraph();
			}
		}
		else
		{
			parentPlayable = parent.Playable;
		}
		parentPlayable.SetInputWeight(Index, _Weight);
	}

	public void StartFade(float targetWeight)
	{
		StartFade(targetWeight, AnimancerPlayable.DefaultFadeDuration);
	}

	public void StartFade(float targetWeight, float fadeDuration)
	{
		TargetWeight = targetWeight;
		if (targetWeight == Weight)
		{
			if (targetWeight == 0f)
			{
				Stop();
				return;
			}
			FadeSpeed = 0f;
			OnStartFade();
			return;
		}
		if (fadeDuration <= 0f)
		{
			FadeSpeed = float.PositiveInfinity;
		}
		else
		{
			FadeSpeed = Math.Abs(Weight - targetWeight) / fadeDuration;
		}
		OnStartFade();
		RequireUpdate();
	}

	protected internal abstract void OnStartFade();

	public virtual void Stop()
	{
		Weight = 0f;
	}

	private void UpdateFade(out bool needsMoreUpdates)
	{
		float fadeSpeed = FadeSpeed;
		if (fadeSpeed == 0f)
		{
			needsMoreUpdates = false;
			return;
		}
		_IsWeightDirty = true;
		fadeSpeed *= ParentEffectiveSpeed * AnimancerPlayable.DeltaTime;
		if (fadeSpeed < 0f)
		{
			fadeSpeed = 0f - fadeSpeed;
		}
		float target = TargetWeight;
		float current = _Weight;
		float delta = target - current;
		if (delta > 0f)
		{
			if (delta > fadeSpeed)
			{
				_Weight = current + fadeSpeed;
				needsMoreUpdates = true;
				return;
			}
		}
		else if (0f - delta > fadeSpeed)
		{
			_Weight = current - fadeSpeed;
			needsMoreUpdates = true;
			return;
		}
		_Weight = target;
		needsMoreUpdates = false;
		if (target == 0f)
		{
			Stop();
		}
		else
		{
			FadeSpeed = 0f;
		}
	}

	public virtual void CopyIKFlags(AnimancerNode node)
	{
		if (Root == null)
		{
			return;
		}
		if (ApplyParentAnimatorIK)
		{
			ApplyAnimatorIK = node.ApplyAnimatorIK;
			if (ApplyParentFootIK)
			{
				ApplyFootIK = node.ApplyFootIK;
			}
		}
		else if (ApplyParentFootIK)
		{
			ApplyFootIK = node.ApplyFootIK;
		}
	}

	public override string ToString()
	{
		return base.ToString();
	}

	[Conditional("UNITY_ASSERTIONS")]
	public void SetDebugName(string name)
	{
	}

	public string GetDescription(string separator = "\n")
	{
		StringBuilder text = ObjectPool.AcquireStringBuilder();
		AppendDescription(text, separator);
		return text.ReleaseToString();
	}

	public void AppendDescription(StringBuilder text, string separator = "\n")
	{
		text.Append(ToString());
		AppendDetails(text, separator);
		if (ChildCount <= 0)
		{
			return;
		}
		text.Append(separator).Append("ChildCount: ").Append(ChildCount);
		string indentedSeparator = separator + "    ";
		int i = 0;
		foreach (AnimancerState child in this)
		{
			text.Append(separator).Append('[').Append(i++)
				.Append("] ");
			child.AppendDescription(text, indentedSeparator);
		}
	}

	protected virtual void AppendDetails(StringBuilder text, string separator)
	{
		text.Append(separator).Append("Playable: ");
		if (_Playable.IsValid())
		{
			text.Append(_Playable.GetPlayableType());
		}
		else
		{
			text.Append("Invalid");
		}
		text.Append(separator).Append("Index: ").Append(Index);
		double realSpeed = (_Playable.IsValid() ? _Playable.GetSpeed() : ((double)_Speed));
		if (realSpeed == (double)_Speed)
		{
			text.Append(separator).Append("Speed: ").Append(_Speed);
		}
		else
		{
			text.Append(separator).Append("Speed (Real): ").Append(_Speed)
				.Append(" (")
				.Append(realSpeed)
				.Append(')');
		}
		text.Append(separator).Append("Weight: ").Append(Weight);
		if (Weight != TargetWeight)
		{
			text.Append(separator).Append("TargetWeight: ").Append(TargetWeight);
			text.Append(separator).Append("FadeSpeed: ").Append(FadeSpeed);
		}
		AppendIKDetails(text, separator, this);
	}

	public static void AppendIKDetails(StringBuilder text, string separator, IPlayableWrapper node)
	{
		text.Append(separator).Append("InverseKinematics: ");
		if (node.ApplyAnimatorIK)
		{
			text.Append("OnAnimatorIK");
			if (node.ApplyFootIK)
			{
				text.Append(", FootIK");
			}
		}
		else if (node.ApplyFootIK)
		{
			text.Append("FootIK");
		}
		else
		{
			text.Append("None");
		}
	}
}
