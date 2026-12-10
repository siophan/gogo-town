using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public abstract class AnimancerState : AnimancerNode, IAnimationClipCollection
{
	public class DelayedPause : Key, IUpdatable, IListItem
	{
		public AnimancerPlayable Root { get; set; }

		public AnimancerState State { get; set; }

		public static void Register(AnimancerState state)
		{
			AnimancerPlayable root = state.Root;
			if (root != null)
			{
				DelayedPause pause = ObjectPool.Acquire<DelayedPause>();
				pause.Root = root;
				pause.State = state;
				root.RequirePostUpdate(pause);
			}
		}

		public void Update()
		{
			if (!State.IsPlaying)
			{
				State._Playable.Pause();
			}
			Root.CancelPostUpdate(this);
			Root = null;
			State = null;
			ObjectPool.Release(this);
		}
	}

	public class EventDispatcher : Key, IUpdatable, IListItem
	{
		private AnimancerState _State;

		private AnimancerEvent.Sequence _Events;

		private bool _GotEventsFromPool;

		private bool _IsLooping;

		private float _PreviousTime;

		private int _NextEventIndex = RecalculateEventIndex;

		private int _SequenceVersion;

		private bool _WasPlayingForwards;

		private const int RecalculateEventIndex = int.MinValue;

		private const string SequenceVersionException = "AnimancerState.Events sequence was modified while iterating through it. Events in a sequence must not modify that sequence.";

		public bool HasEvents => _Events != null;

		internal AnimancerEvent.Sequence Events
		{
			get
			{
				if (_Events == null)
				{
					ObjectPool.Acquire(out _Events);
					_GotEventsFromPool = true;
				}
				return _Events;
			}
			set
			{
				if (_GotEventsFromPool)
				{
					_Events.Clear();
					ObjectPool.Release(_Events);
					_GotEventsFromPool = false;
				}
				_Events = value;
				_NextEventIndex = RecalculateEventIndex;
			}
		}

		internal static void Acquire(AnimancerState state)
		{
			ref EventDispatcher dispatcher = ref state._EventDispatcher;
			if (dispatcher == null)
			{
				ObjectPool.Acquire(out dispatcher);
				dispatcher._IsLooping = state.IsLooping;
				dispatcher._PreviousTime = state.NormalizedTime;
				dispatcher._State = state;
				state.Root?.RequirePostUpdate(dispatcher);
			}
		}

		private void Release()
		{
			if (_State != null)
			{
				_State.Root?.CancelPostUpdate(this);
				_State._EventDispatcher = null;
				_State = null;
				Events = null;
				ObjectPool.Release(this);
			}
		}

		internal static void TryClear(EventDispatcher events)
		{
			if (events != null)
			{
				events.Events = null;
			}
		}

		void IUpdatable.Update()
		{
			if (_Events == null || _Events.IsEmpty)
			{
				Release();
				return;
			}
			float length = _State.Length;
			if (length == 0f)
			{
				UpdateZeroLength();
				return;
			}
			float currentTime = _State.Time / length;
			if (_PreviousTime == currentTime)
			{
				return;
			}
			CheckGeneralEvents(currentTime);
			if (_Events == null)
			{
				Release();
				return;
			}
			AnimancerEvent endEvent = _Events.EndEvent;
			if (endEvent.callback != null)
			{
				if (currentTime > _PreviousTime)
				{
					float eventTime = (float.IsNaN(endEvent.normalizedTime) ? 1f : endEvent.normalizedTime);
					if (currentTime > eventTime)
					{
						endEvent.Invoke(_State);
					}
				}
				else
				{
					float eventTime = (float.IsNaN(endEvent.normalizedTime) ? 0f : endEvent.normalizedTime);
					if (currentTime < eventTime)
					{
						endEvent.Invoke(_State);
					}
				}
			}
			if (_NextEventIndex != RecalculateEventIndex)
			{
				_PreviousTime = currentTime;
			}
		}

		[Conditional("UNITY_ASSERTIONS")]
		private void ValidateBeforeEndEvent()
		{
		}

		[Conditional("UNITY_ASSERTIONS")]
		private void ValidateAfterEndEvent(Action callback)
		{
		}

		internal void OnTimeChanged()
		{
			_PreviousTime = _State.NormalizedTime;
			_NextEventIndex = RecalculateEventIndex;
		}

		private void UpdateZeroLength()
		{
			float speed = _State.EffectiveSpeed;
			if (speed == 0f)
			{
				return;
			}
			if (_Events.Count > 0)
			{
				int sequenceVersion = _Events.Version;
				int playDirectionInt;
				if (speed < 0f)
				{
					playDirectionInt = -1;
					if (_NextEventIndex == RecalculateEventIndex || _SequenceVersion != sequenceVersion || _WasPlayingForwards)
					{
						_NextEventIndex = Events.Count - 1;
						_SequenceVersion = sequenceVersion;
						_WasPlayingForwards = false;
					}
				}
				else
				{
					playDirectionInt = 1;
					if (_NextEventIndex == RecalculateEventIndex || _SequenceVersion != sequenceVersion || !_WasPlayingForwards)
					{
						_NextEventIndex = 0;
						_SequenceVersion = sequenceVersion;
						_WasPlayingForwards = true;
					}
				}
				if (!InvokeAllEvents(1, playDirectionInt))
				{
					return;
				}
			}
			AnimancerEvent endEvent = _Events.EndEvent;
			if (endEvent.callback != null)
			{
				endEvent.Invoke(_State);
			}
		}

		private void CheckGeneralEvents(float currentTime)
		{
			int count = _Events.Count;
			if (count == 0)
			{
				_NextEventIndex = 0;
				return;
			}
			ValidateNextEventIndex(ref currentTime, out var playDirectionFloat, out var playDirectionInt);
			if (_IsLooping)
			{
				AnimancerEvent animancerEvent = _Events[_NextEventIndex];
				float eventTime = animancerEvent.normalizedTime * playDirectionFloat;
				int loopDelta = GetLoopDelta(_PreviousTime, currentTime, eventTime);
				if (loopDelta == 0)
				{
					return;
				}
				if (!InvokeAllEvents(loopDelta - 1, playDirectionInt))
				{
					return;
				}
				int loopStartIndex = _NextEventIndex;
				do
				{
					animancerEvent.Invoke(_State);
					if (!NextEventLooped(playDirectionInt) || _NextEventIndex == loopStartIndex)
					{
						return;
					}
					animancerEvent = _Events[_NextEventIndex];
					eventTime = animancerEvent.normalizedTime * playDirectionFloat;
				}
				while (loopDelta == GetLoopDelta(_PreviousTime, currentTime, eventTime));
				return;
			}
			while ((uint)_NextEventIndex < (uint)count)
			{
				AnimancerEvent animancerEvent = _Events[_NextEventIndex];
				float eventTime = animancerEvent.normalizedTime * playDirectionFloat;
				if (currentTime <= eventTime)
				{
					break;
				}
				animancerEvent.Invoke(_State);
				if (!NextEvent(playDirectionInt))
				{
					break;
				}
			}
		}

		private void ValidateNextEventIndex(ref float currentTime, out float playDirectionFloat, out int playDirectionInt)
		{
			int sequenceVersion = _Events.Version;
			if (currentTime < _PreviousTime)
			{
				float previousTime = _PreviousTime;
				_PreviousTime = 0f - previousTime;
				currentTime = 0f - currentTime;
				playDirectionFloat = -1f;
				playDirectionInt = -1;
				if (_NextEventIndex != RecalculateEventIndex && _SequenceVersion == sequenceVersion && !_WasPlayingForwards)
				{
					return;
				}
				_NextEventIndex = _Events.Count - 1;
				_SequenceVersion = sequenceVersion;
				_WasPlayingForwards = false;
				if (_IsLooping)
				{
					previousTime = AnimancerUtilities.Wrap01(previousTime);
				}
				while (_Events[_NextEventIndex].normalizedTime > previousTime)
				{
					_NextEventIndex--;
					if (_NextEventIndex < 0)
					{
						if (_IsLooping)
						{
							_NextEventIndex = _Events.Count - 1;
						}
						break;
					}
				}
				return;
			}
			playDirectionFloat = 1f;
			playDirectionInt = 1;
			if (_NextEventIndex == RecalculateEventIndex || _SequenceVersion != sequenceVersion || !_WasPlayingForwards)
			{
				_NextEventIndex = 0;
				_SequenceVersion = sequenceVersion;
				_WasPlayingForwards = true;
				float previousTime = _PreviousTime;
				if (_IsLooping)
				{
					previousTime = AnimancerUtilities.Wrap01(previousTime);
				}
				int max = _Events.Count - 1;
				while (_Events[_NextEventIndex].normalizedTime < previousTime)
				{
					_NextEventIndex++;
					if (_NextEventIndex > max)
					{
						if (_IsLooping)
						{
							_NextEventIndex = 0;
						}
						break;
					}
				}
			}
		}

		private static int GetLoopDelta(float previousTime, float nextTime, float eventTime)
		{
			previousTime -= eventTime;
			nextTime -= eventTime;
			int previousLoopCount = Mathf.FloorToInt(previousTime);
			int nextLoopCount = Mathf.FloorToInt(nextTime);
			int loopCount = nextLoopCount - previousLoopCount;
			if (previousTime == (float)previousLoopCount)
			{
				loopCount++;
			}
			if (nextTime == (float)nextLoopCount)
			{
				loopCount--;
			}
			return loopCount;
		}

		private bool InvokeAllEvents(int count, int playDirectionInt)
		{
			int loopStartIndex = _NextEventIndex;
			while (count-- > 0)
			{
				do
				{
					_Events[_NextEventIndex].Invoke(_State);
					if (!NextEventLooped(playDirectionInt))
					{
						return false;
					}
				}
				while (_NextEventIndex != loopStartIndex);
			}
			return true;
		}

		private bool NextEvent(int playDirectionInt)
		{
			if (_NextEventIndex == RecalculateEventIndex)
			{
				return false;
			}
			if (_Events.Version != _SequenceVersion)
			{
				throw new InvalidOperationException(SequenceVersionException);
			}
			_NextEventIndex += playDirectionInt;
			return true;
		}

		private bool NextEventLooped(int playDirectionInt)
		{
			if (!NextEvent(playDirectionInt))
			{
				return false;
			}
			int count = _Events.Count;
			if (_NextEventIndex >= count)
			{
				_NextEventIndex = 0;
			}
			else if (_NextEventIndex < 0)
			{
				_NextEventIndex = count - 1;
			}
			return true;
		}

		public override string ToString()
		{
			if (_State != null)
			{
				return string.Format("{0} ({1})", "EventDispatcher", _State);
			}
			return "EventDispatcher (No Target State)";
		}
	}

	private AnimancerNode _Parent;

	internal object _Key;

	private bool _IsPlaying;

	private bool _IsPlayingDirty = true;

	private float _Time;

	private bool _MustSetTime;

	private ulong _TimeFrameID;

	private EventDispatcher _EventDispatcher;

	public sealed override IPlayableWrapper Parent => _Parent;

	public override AnimancerLayer Layer => _Parent?.Layer;

	public int LayerIndex
	{
		get
		{
			if (_Parent == null)
			{
				return -1;
			}
			AnimancerLayer layer = _Parent.Layer;
			if (layer == null)
			{
				return -1;
			}
			return layer.Index;
		}
		set
		{
			base.Root.Layers[value].AddChild(this);
		}
	}

	public object Key
	{
		get
		{
			return _Key;
		}
		set
		{
			if (base.Root == null)
			{
				_Key = value;
				return;
			}
			base.Root.States.Unregister(this);
			_Key = value;
			base.Root.States.Register(this);
		}
	}

	public virtual AnimationClip Clip
	{
		get
		{
			return null;
		}
		set
		{
			throw new NotSupportedException(string.Format("{0} does not support setting the {1}.", GetType(), "Clip"));
		}
	}

	public virtual Object MainObject
	{
		get
		{
			return null;
		}
		set
		{
			throw new NotSupportedException(string.Format("{0} does not support setting the {1}.", GetType(), "MainObject"));
		}
	}

	public virtual Vector3 AverageVelocity => default(Vector3);

	public bool IsPlaying
	{
		get
		{
			return _IsPlaying;
		}
		set
		{
			if (_IsPlaying == value)
			{
				return;
			}
			_IsPlaying = value;
			if (_IsPlayingDirty)
			{
				_IsPlayingDirty = false;
			}
			else
			{
				_IsPlayingDirty = true;
				RequireUpdate();
			}
			OnSetIsPlaying();
		}
	}

	public bool IsActive => _IsPlaying && base.TargetWeight > 0f;

	public bool IsStopped => !_IsPlaying && base.Weight == 0f;

	public float Time
	{
		get
		{
			AnimancerPlayable root = base.Root;
			if (root == null || _MustSetTime)
			{
				return _Time;
			}
			ulong frameID = root.FrameID;
			if (_TimeFrameID != frameID)
			{
				_TimeFrameID = frameID;
				_Time = RawTime;
			}
			return _Time;
		}
		set
		{
			_Time = value;
			AnimancerPlayable root = base.Root;
			if (root == null)
			{
				_MustSetTime = true;
			}
			else
			{
				_TimeFrameID = root.FrameID;
				if (AnimancerPlayable.IsRunningPostUpdate(root))
				{
					_MustSetTime = true;
					root.RequirePreUpdate(this);
				}
				else
				{
					RawTime = value;
				}
			}
			_EventDispatcher?.OnTimeChanged();
		}
	}

	protected virtual float RawTime
	{
		get
		{
			return (float)_Playable.GetTime();
		}
		set
		{
			double time = value;
			_Playable.SetTime(time);
			_Playable.SetTime(time);
		}
	}

	public float NormalizedTime
	{
		get
		{
			// Native checks Clip for null before using Length (differs from stock Animancer 7.3).
			if (Clip != null)
			{
				float length = Length;
				if (length != 0f)
				{
					return Time / Length;
				}
			}
			return 0f;
		}
		set
		{
			Time = value * Length;
		}
	}

	public float NormalizedEndTime
	{
		get
		{
			if (_EventDispatcher != null && _EventDispatcher.Events != null)
			{
				float time = _EventDispatcher.Events.NormalizedEndTime;
				if (!float.IsNaN(time))
				{
					return time;
				}
			}
			return AnimancerEvent.Sequence.GetDefaultNormalizedEndTime(base.EffectiveSpeed);
		}
		set
		{
			Events.NormalizedEndTime = value;
		}
	}

	public float Duration
	{
		get
		{
			float speed = base.EffectiveSpeed;
			if (_EventDispatcher != null)
			{
				float endTime = _EventDispatcher.Events.NormalizedEndTime;
				if (!float.IsNaN(endTime))
				{
					if (speed > 0f)
					{
						return Length * endTime / speed;
					}
					return Length * (1f - endTime) / (0f - speed);
				}
			}
			return Length / Math.Abs(speed);
		}
		set
		{
			float length = Length;
			if (_EventDispatcher != null)
			{
				float endTime = _EventDispatcher.Events.NormalizedEndTime;
				if (!float.IsNaN(endTime))
				{
					if (base.EffectiveSpeed > 0f)
					{
						length *= endTime;
					}
					else
					{
						length *= 1f - endTime;
					}
				}
			}
			base.EffectiveSpeed = length / value;
		}
	}

	public float RemainingDuration
	{
		get
		{
			return (Length * NormalizedEndTime - Time) / base.EffectiveSpeed;
		}
		set
		{
			base.EffectiveSpeed = (Length * NormalizedEndTime - Time) / value;
		}
	}

	public abstract float Length { get; }

	public virtual bool IsLooping => false;

	public AnimancerEvent.Sequence Events
	{
		get
		{
			EventDispatcher.Acquire(this);
			return _EventDispatcher.Events;
		}
		set
		{
			if (value != null)
			{
				EventDispatcher.Acquire(this);
				_EventDispatcher.Events = value;
			}
			else if (_EventDispatcher != null)
			{
				_EventDispatcher.Events = null;
			}
		}
	}

	public bool HasEvents => _EventDispatcher != null && _EventDispatcher.HasEvents;

	public static bool AutomaticallyClearEvents { get; set; } = true;

	public void SetRoot(AnimancerPlayable root)
	{
		if (base.Root == root)
		{
			return;
		}
		if (base.Root != null)
		{
			base.Root.CancelPreUpdate(this);
			base.Root.States.Unregister(this);
			if (_EventDispatcher != null)
			{
				base.Root.CancelPostUpdate(_EventDispatcher);
			}
			if (_Parent != null)
			{
				_Parent.OnRemoveChild(this);
				_Parent = null;
			}
			base.Index = -1;
			DestroyPlayable();
		}
		base.Root = root;
		if (root != null)
		{
			root.States.Register(this);
			if (_EventDispatcher != null)
			{
				root.RequirePostUpdate(_EventDispatcher);
			}
			CreatePlayable();
		}
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			GetChild(i)?.SetRoot(root);
		}
		if (_Parent != null)
		{
			CopyIKFlags(_Parent);
		}
	}

	public void SetParent(AnimancerNode parent, int index)
	{
		if (_Parent != null)
		{
			_Parent.OnRemoveChild(this);
			_Parent = null;
		}
		if (parent == null)
		{
			base.Index = -1;
			return;
		}
		SetRoot(parent.Root);
		base.Index = index;
		_Parent = parent;
		parent.OnAddChild(this);
		CopyIKFlags(parent);
	}

	internal void ClearParent()
	{
		base.Index = -1;
		_Parent = null;
	}

	protected void ChangeMainObject<T>(ref T currentObject, T newObject) where T : Object
	{
		if (newObject == null)
		{
			throw new ArgumentNullException("newObject");
		}
		if ((object)currentObject != (object)newObject)
		{
			if (_Key == (object)currentObject)
			{
				Key = newObject;
			}
			currentObject = newObject;
			RecreatePlayable();
		}
	}

	protected virtual void OnSetIsPlaying()
	{
	}

	public sealed override void CreatePlayable()
	{
		base.CreatePlayable();
		if (_MustSetTime)
		{
			_MustSetTime = false;
			RawTime = _Time;
		}
		if (!_IsPlaying)
		{
			_Playable.Pause();
		}
		_IsPlayingDirty = false;
	}

	public void Play()
	{
		IsPlaying = true;
		base.Weight = 1f;
		if (AutomaticallyClearEvents)
		{
			EventDispatcher.TryClear(_EventDispatcher);
		}
	}

	public override void Stop()
	{
		base.Stop();
		IsPlaying = false;
		Time = 0f;
		if (AutomaticallyClearEvents)
		{
			EventDispatcher.TryClear(_EventDispatcher);
		}
	}

	protected internal override void OnStartFade()
	{
		if (AutomaticallyClearEvents)
		{
			EventDispatcher.TryClear(_EventDispatcher);
		}
	}

	public virtual void MoveTime(float time, bool normalized)
	{
		AnimancerPlayable root = base.Root;
		if (root != null)
		{
			_TimeFrameID = root.FrameID;
		}
		if (normalized)
		{
			time *= Length;
		}
		_Time = time;
		_Playable.SetTime(time);
	}

	protected void CancelSetTime()
	{
		_MustSetTime = false;
	}

	protected internal override void Update(out bool needsMoreUpdates)
	{
		base.Update(out needsMoreUpdates);
		if (_IsPlayingDirty)
		{
			_IsPlayingDirty = false;
			if (_IsPlaying)
			{
				_Playable.Play();
			}
			else
			{
				_Playable.Pause();
			}
		}
		if (_MustSetTime)
		{
			_MustSetTime = false;
			RawTime = _Time;
		}
	}

	public virtual void Destroy()
	{
		if (_Parent != null)
		{
			_Parent.OnRemoveChild(this);
			_Parent = null;
		}
		base.Index = -1;
		EventDispatcher.TryClear(_EventDispatcher);
		AnimancerPlayable root = base.Root;
		if (root != null)
		{
			root.States.Unregister(this);
			if (_Playable.IsValid())
			{
				root._Graph.DestroyPlayable(_Playable);
			}
		}
	}

	public virtual void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		clips.Gather(Clip);
		for (int i = ChildCount - 1; i >= 0; i--)
		{
			GetChild(i).GatherAnimationClips(clips);
		}
	}

	protected internal override bool IsPlayingAndNotEnding()
	{
		if (!_IsPlaying)
		{
			return false;
		}
		float speed = base.EffectiveSpeed;
		if (speed > 0f)
		{
			float endTime;
			if (_EventDispatcher != null)
			{
				endTime = _EventDispatcher.Events.NormalizedEndTime;
				endTime = (float.IsNaN(endTime) ? Length : (endTime * Length));
			}
			else
			{
				endTime = Length;
			}
			return Time <= endTime;
		}
		if (speed < 0f)
		{
			float endTime;
			if (_EventDispatcher != null)
			{
				endTime = _EventDispatcher.Events.NormalizedEndTime;
				endTime = (float.IsNaN(endTime) ? 0f : (endTime * Length));
			}
			else
			{
				endTime = 0f;
			}
			return Time >= endTime;
		}
		return true;
	}

	public override string ToString()
	{
		string type = GetType().Name;
		Object mainObject = MainObject;
		if (mainObject != null)
		{
			return mainObject.name + " (" + type + ")";
		}
		return type;
	}

	protected override void AppendDetails(StringBuilder text, string separator)
	{
		text.Append(separator).Append("Key: ").Append(AnimancerUtilities.ToStringOrNull(_Key));
		Object mainObject = MainObject;
		if (mainObject != _Key as Object)
		{
			text.Append(separator).Append("MainObject: ").Append(AnimancerUtilities.ToStringOrNull(mainObject));
		}
		base.AppendDetails(text, separator);
		text.Append(separator).Append("IsPlaying: ").Append(IsPlaying);
		try
		{
			text.Append(separator).Append("Time (Normalized): ").Append(Time);
			text.Append(" (").Append(NormalizedTime).Append(')');
			text.Append(separator).Append("Length: ").Append(Length);
			text.Append(separator).Append("IsLooping: ").Append(IsLooping);
		}
		catch (Exception value)
		{
			text.Append(separator).Append(value);
		}
		text.Append(separator).Append("Events: ");
		if (_EventDispatcher != null && _EventDispatcher.Events != null)
		{
			text.Append(_EventDispatcher.Events.DeepToString(multiLine: false));
		}
		else
		{
			text.Append("null");
		}
	}

	public string GetPath()
	{
		if (_Parent == null)
		{
			return null;
		}
		StringBuilder path = ObjectPool.AcquireStringBuilder();
		AppendPath(path, _Parent);
		AppendPortAndType(path);
		return path.ReleaseToString();
	}

	private static void AppendPath(StringBuilder path, AnimancerNode parent)
	{
		if (parent is AnimancerState parentState && parentState._Parent != null)
		{
			AppendPath(path, parentState._Parent);
			if (parent is AnimancerState state)
			{
				state.AppendPortAndType(path);
			}
			else
			{
				path.Append(" -> ").Append(parent.GetType());
			}
		}
		else
		{
			path.Append("Layers[").Append(parent.Layer.Index).Append("].States");
		}
	}

	private void AppendPortAndType(StringBuilder path)
	{
		path.Append('[').Append(base.Index).Append("] -> ")
			.Append(GetType().Name);
	}
}
