using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

namespace Animancer;

public struct AnimancerEvent : IEquatable<AnimancerEvent>
{
	public class Sequence : IEnumerable<AnimancerEvent>, IEnumerable, ICopyable<Sequence>
	{
		[Serializable]
		public class Serializable : ICopyable<Serializable>
		{
			[SerializeField]
			private float[] _NormalizedTimes;

			[SerializeField]
			private UnityEvent[] _Callbacks;

			[SerializeField]
			private string[] _Names;

			private Sequence _Events;

			public ref float[] NormalizedTimes
			{
				get
				{
					return ref _NormalizedTimes;
				}
			}

			public ref UnityEvent[] Callbacks
			{
				get
				{
					return ref _Callbacks;
				}
			}

			public ref string[] Names
			{
				get
				{
					return ref _Names;
				}
			}

			public Sequence Events
			{
				get
				{
					if (_Events == null)
					{
						GetEventsOptional();
						if (_Events == null)
						{
							_Events = new Sequence();
						}
					}
					return _Events;
				}
				set
				{
					_Events = value;
				}
			}

			internal Sequence InitializedEvents => _Events;

			public Sequence GetEventsOptional()
			{
				if (_Events != null || _NormalizedTimes == null)
				{
					return _Events;
				}
				int timeCount = _NormalizedTimes.Length;
				if (timeCount == 0)
				{
					return null;
				}
				int callbackCount = ((_Callbacks != null) ? _Callbacks.Length : 0);
				// The last serialized time (and callback, if there is one for it) is the end event.
				Action callback = ((callbackCount >= timeCount--) ? GetInvoker(_Callbacks[timeCount]) : null);
				AnimancerEvent endEvent = new AnimancerEvent(_NormalizedTimes[timeCount], callback);
				_Events = new Sequence(timeCount)
				{
					EndEvent = endEvent,
					Count = timeCount,
					_Names = _Names
				};
				for (int i = 0; i < timeCount; i++)
				{
					callback = ((i < callbackCount) ? GetInvoker(_Callbacks[i]) : DummyCallback);
					_Events._Events[i] = new AnimancerEvent(_NormalizedTimes[i], callback);
				}
				return _Events;
			}

			public static implicit operator Sequence(Serializable serializable)
			{
				return serializable?.GetEventsOptional();
			}

			public static Action GetInvoker(UnityEvent callback)
			{
				if (HasPersistentCalls(callback))
				{
					return callback.Invoke;
				}
				return DummyCallback;
			}

			public static bool HasPersistentCalls(UnityEvent callback)
			{
				if (callback == null)
				{
					return false;
				}
				return callback.GetPersistentEventCount() > 0;
			}

			public float GetNormalizedEndTime(float speed = 1f)
			{
				if (_NormalizedTimes == null || _NormalizedTimes.Length == 0)
				{
					return GetDefaultNormalizedEndTime(speed);
				}
				return _NormalizedTimes[_NormalizedTimes.Length - 1];
			}

			public void SetNormalizedEndTime(float normalizedTime)
			{
				if (_NormalizedTimes == null || _NormalizedTimes.Length == 0)
				{
					_NormalizedTimes = new float[1] { normalizedTime };
				}
				else
				{
					_NormalizedTimes[_NormalizedTimes.Length - 1] = normalizedTime;
				}
			}

			public void CopyFrom(Serializable copyFrom)
			{
				if (copyFrom == null)
				{
					_NormalizedTimes = null;
					_Callbacks = null;
					_Names = null;
					return;
				}
				AnimancerUtilities.CopyExactArray(copyFrom._NormalizedTimes, ref _NormalizedTimes);
				AnimancerUtilities.CopyExactArray(copyFrom._Callbacks, ref _Callbacks);
				AnimancerUtilities.CopyExactArray(copyFrom._Names, ref _Names);
			}
		}

		internal const string IndexOutOfRangeError = "index must be within the range of 0 <= index < Count";

		private AnimancerEvent[] _Events;

		public const int DefaultCapacity = 8;

		private int _Version;

		private AnimancerEvent _EndEvent = new AnimancerEvent(float.NaN, null);

		private string[] _Names;

		public int Count { get; private set; }

		public bool IsEmpty => _EndEvent.callback == null && float.IsNaN(_EndEvent.normalizedTime) && Count == 0;

		public int Capacity
		{
			get
			{
				return _Events.Length;
			}
			set
			{
				if (value < Count)
				{
					throw new ArgumentOutOfRangeException("value", "Capacity cannot be set lower than Count");
				}
				if (value == _Events.Length)
				{
					return;
				}
				if (value > 0)
				{
					AnimancerEvent[] newEvents = new AnimancerEvent[value];
					if (Count > 0)
					{
						Array.Copy(_Events, 0, newEvents, 0, Count);
					}
					_Events = newEvents;
				}
				else
				{
					_Events = Array.Empty<AnimancerEvent>();
				}
			}
		}

		public int Version
		{
			get
			{
				return _Version;
			}
			private set
			{
				_Version = value;
			}
		}

		public AnimancerEvent EndEvent
		{
			get
			{
				return _EndEvent;
			}
			set
			{
				_EndEvent = value;
			}
		}

		public Action OnEnd
		{
			get
			{
				return _EndEvent.callback;
			}
			set
			{
				_EndEvent.callback = value;
			}
		}

		public float NormalizedEndTime
		{
			get
			{
				return _EndEvent.normalizedTime;
			}
			set
			{
				_EndEvent.normalizedTime = value;
			}
		}

		public ref string[] Names
		{
			get
			{
				return ref _Names;
			}
		}

		public AnimancerEvent this[int index] => _Events[index];

		public AnimancerEvent this[string name] => _Events[IndexOfRequired(name)];

		[Conditional("UNITY_ASSERTIONS")]
		public void SetShouldNotModifyReason(string reason)
		{
		}

		[Conditional("UNITY_ASSERTIONS")]
		public void OnSequenceModified()
		{
		}

		public static float GetDefaultNormalizedStartTime(float speed)
		{
			return (speed < 0f) ? 1 : 0;
		}

		public static float GetDefaultNormalizedEndTime(float speed)
		{
			return (speed < 0f) ? 0 : 1;
		}

		public string GetName(int index)
		{
			if (_Names != null && _Names.Length > index)
			{
				return _Names[index];
			}
			return null;
		}

		public void SetName(int index, string name)
		{
			if (_Names == null)
			{
				_Names = new string[Capacity];
			}
			else if (_Names.Length <= index)
			{
				string[] names = new string[Capacity];
				Array.Copy(_Names, names, _Names.Length);
				_Names = names;
			}
			_Names[index] = name;
		}

		public int IndexOf(string name, int startIndex = 0)
		{
			if (_Names == null)
			{
				return -1;
			}
			int count = Mathf.Min(Count, _Names.Length);
			for (; startIndex < count; startIndex++)
			{
				if (_Names[startIndex] == name)
				{
					return startIndex;
				}
			}
			return -1;
		}

		public int IndexOfRequired(string name, int startIndex = 0)
		{
			startIndex = IndexOf(name, startIndex);
			if (startIndex >= 0)
			{
				return startIndex;
			}
			throw new ArgumentException("No event exists with the name '" + name + "'.");
		}

		public Sequence()
		{
			_Events = Array.Empty<AnimancerEvent>();
		}

		public Sequence(int capacity)
		{
			_Events = ((capacity > 0) ? new AnimancerEvent[capacity] : Array.Empty<AnimancerEvent>());
		}

		public Sequence(Sequence copyFrom)
		{
			_Events = Array.Empty<AnimancerEvent>();
			if (copyFrom != null)
			{
				CopyFrom(copyFrom);
			}
		}

		[Conditional("UNITY_ASSERTIONS")]
		public void AssertNormalizedTimes(AnimancerState state)
		{
			if (Count == 0 || (_Events[0].normalizedTime >= 0f && _Events[Count - 1].normalizedTime < 1f))
			{
				return;
			}
			throw new ArgumentOutOfRangeException("normalizedTime", "Events on looping animations are triggered every loop and must be" + string.Format(" within the range of 0 <= {0} < 1.\n{1}\n{2}", "normalizedTime", state, DeepToString()));
		}

		[Conditional("UNITY_ASSERTIONS")]
		public void AssertNormalizedTimes(AnimancerState state, bool isLooping)
		{
		}

		public string DeepToString(bool multiLine = true)
		{
			StringBuilder text = ObjectPool.AcquireStringBuilder().Append(ToString()).Append('[')
				.Append(Count)
				.Append(']')
				.Append(multiLine ? "\n{" : " {");
			for (int i = 0; i < Count; i++)
			{
				if (multiLine)
				{
					text.Append("\n   ");
				}
				else if (i > 0)
				{
					text.Append(',');
				}
				text.Append(" [");
				text.Append(i).Append("] ");
				_Events[i].AppendDetails(text);
				string name = GetName(i);
				if (name != null)
				{
					text.Append(", Name: '").Append(name).Append('\'');
				}
			}
			if (multiLine)
			{
				text.Append("\n    [End] ");
			}
			else
			{
				if (Count > 0)
				{
					text.Append(',');
				}
				text.Append(" [End] ");
			}
			_EndEvent.AppendDetails(text);
			text.Append(multiLine ? "\n}\n" : " }");
			return text.ReleaseToString();
		}

		public FastEnumerator<AnimancerEvent> GetEnumerator()
		{
			return new FastEnumerator<AnimancerEvent>(_Events, Count);
		}

		IEnumerator<AnimancerEvent> IEnumerable<AnimancerEvent>.GetEnumerator()
		{
			return GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		public int IndexOf(AnimancerEvent animancerEvent)
		{
			return IndexOf(Count / 2, animancerEvent);
		}

		public int IndexOfRequired(AnimancerEvent animancerEvent)
		{
			return IndexOfRequired(Count / 2, animancerEvent);
		}

		public int IndexOf(int indexHint, AnimancerEvent animancerEvent)
		{
			if (Count == 0)
			{
				return -1;
			}
			if (indexHint >= Count)
			{
				indexHint = Count - 1;
			}
			AnimancerEvent otherEvent = _Events[indexHint];
			if (otherEvent == animancerEvent)
			{
				return indexHint;
			}
			if (otherEvent.normalizedTime > animancerEvent.normalizedTime)
			{
				while (--indexHint >= 0)
				{
					otherEvent = _Events[indexHint];
					if (otherEvent.normalizedTime < animancerEvent.normalizedTime)
					{
						return -1;
					}
					if (otherEvent.normalizedTime == animancerEvent.normalizedTime && otherEvent.callback == animancerEvent.callback)
					{
						return indexHint;
					}
				}
			}
			else
			{
				while (otherEvent.normalizedTime == animancerEvent.normalizedTime)
				{
					indexHint--;
					if (indexHint < 0)
					{
						break;
					}
					otherEvent = _Events[indexHint];
				}
				while (++indexHint < Count)
				{
					otherEvent = _Events[indexHint];
					if (otherEvent.normalizedTime > animancerEvent.normalizedTime)
					{
						return -1;
					}
					if (otherEvent.normalizedTime == animancerEvent.normalizedTime && otherEvent.callback == animancerEvent.callback)
					{
						return indexHint;
					}
				}
			}
			return -1;
		}

		public int IndexOfRequired(int indexHint, AnimancerEvent animancerEvent)
		{
			indexHint = IndexOf(indexHint, animancerEvent);
			if (indexHint >= 0)
			{
				return indexHint;
			}
			throw new ArgumentException(string.Format("Event not found in {0} '{1}'.", "Sequence", animancerEvent));
		}

		public int Add(AnimancerEvent animancerEvent)
		{
			int index = Insert(animancerEvent.normalizedTime);
			_Events[index] = animancerEvent;
			return index;
		}

		public int Add(float normalizedTime, Action callback)
		{
			return Add(new AnimancerEvent(normalizedTime, callback));
		}

		public int Add(int indexHint, AnimancerEvent animancerEvent)
		{
			indexHint = Insert(indexHint, animancerEvent.normalizedTime);
			_Events[indexHint] = animancerEvent;
			return indexHint;
		}

		public int Add(int indexHint, float normalizedTime, Action callback)
		{
			return Add(indexHint, new AnimancerEvent(normalizedTime, callback));
		}

		public void AddRange(IEnumerable<AnimancerEvent> enumerable)
		{
			foreach (AnimancerEvent item in enumerable)
			{
				Add(item);
			}
		}

		public void AddCallback(int index, Action callback)
		{
			ref AnimancerEvent animancerEvent = ref _Events[index];
			animancerEvent.callback = (Action)Delegate.Combine(animancerEvent.callback, callback);
			Version++;
		}

		public void AddCallback(string name, Action callback)
		{
			AddCallback(IndexOfRequired(name), callback);
		}

		public void RemoveCallback(int index, Action callback)
		{
			ref AnimancerEvent animancerEvent = ref _Events[index];
			animancerEvent.callback = (Action)Delegate.Remove(animancerEvent.callback, callback);
			if (animancerEvent.callback == null)
			{
				animancerEvent.callback = DummyCallback;
			}
			Version++;
		}

		public void RemoveCallback(string name, Action callback)
		{
			RemoveCallback(IndexOfRequired(name), callback);
		}

		public void SetCallback(int index, Action callback)
		{
			ref AnimancerEvent animancerEvent = ref _Events[index];
			animancerEvent.callback = callback;
			Version++;
		}

		public void SetCallback(string name, Action callback)
		{
			SetCallback(IndexOfRequired(name), callback);
		}

		[Conditional("UNITY_ASSERTIONS")]
		private static void AssertCallbackUniqueness(Action oldCallback, Action newCallback, string target)
		{
		}

		[Conditional("UNITY_ASSERTIONS")]
		private void AssertEventUniqueness(int index, AnimancerEvent newEvent)
		{
		}

		public int SetNormalizedTime(int index, float normalizedTime)
		{
			AnimancerEvent animancerEvent = _Events[index];
			if (animancerEvent.normalizedTime == normalizedTime)
			{
				return index;
			}
			int moveTo = index;
			if (animancerEvent.normalizedTime < normalizedTime)
			{
				while (moveTo < Count - 1 && !(_Events[moveTo + 1].normalizedTime >= normalizedTime))
				{
					moveTo++;
				}
			}
			else
			{
				while (moveTo > 0 && !(_Events[moveTo - 1].normalizedTime <= normalizedTime))
				{
					moveTo--;
				}
			}
			if (index != moveTo)
			{
				string name = GetName(index);
				Remove(index);
				index = moveTo;
				Insert(index);
				if (!string.IsNullOrEmpty(name))
				{
					SetName(index, name);
				}
			}
			animancerEvent.normalizedTime = normalizedTime;
			_Events[index] = animancerEvent;
			Version++;
			return index;
		}

		public int SetNormalizedTime(string name, float normalizedTime)
		{
			return SetNormalizedTime(IndexOfRequired(name), normalizedTime);
		}

		public int SetNormalizedTime(AnimancerEvent animancerEvent, float normalizedTime)
		{
			return SetNormalizedTime(IndexOfRequired(animancerEvent), normalizedTime);
		}

		private int Insert(float normalizedTime)
		{
			int index = Count;
			while (index > 0 && _Events[index - 1].normalizedTime > normalizedTime)
			{
				index--;
			}
			Insert(index);
			return index;
		}

		private int Insert(int indexHint, float normalizedTime)
		{
			if (Count == 0)
			{
				// Native really assigns Count here and leaves indexHint as it was given.
				Count = 0;
			}
			else
			{
				if (indexHint >= Count)
				{
					indexHint = Count - 1;
				}
				if (_Events[indexHint].normalizedTime > normalizedTime)
				{
					while (indexHint > 0 && _Events[indexHint - 1].normalizedTime > normalizedTime)
					{
						indexHint--;
					}
				}
				else
				{
					while (indexHint < Count && _Events[indexHint].normalizedTime <= normalizedTime)
					{
						indexHint++;
					}
				}
			}
			Insert(indexHint);
			return indexHint;
		}

		private void Insert(int index)
		{
			int capacity = _Events.Length;
			if (Count == capacity)
			{
				if (capacity == 0)
				{
					capacity = DefaultCapacity;
					_Events = new AnimancerEvent[DefaultCapacity];
				}
				else
				{
					capacity *= 2;
					if (capacity < DefaultCapacity)
					{
						capacity = DefaultCapacity;
					}
					AnimancerEvent[] events = new AnimancerEvent[capacity];
					Array.Copy(_Events, 0, events, 0, index);
					if (Count > index)
					{
						Array.Copy(_Events, index, events, index + 1, Count - index);
					}
					_Events = events;
				}
			}
			else if (Count > index)
			{
				Array.Copy(_Events, index, _Events, index + 1, Count - index);
			}
			if (_Names != null)
			{
				if (_Names.Length < capacity)
				{
					string[] names = new string[capacity];
					Array.Copy(_Names, 0, names, 0, Math.Min(_Names.Length, index));
					if (index <= Count && index < _Names.Length)
					{
						Array.Copy(_Names, index, names, index + 1, Count - index);
					}
					_Names = names;
				}
				else
				{
					if (Count > index)
					{
						Array.Copy(_Names, index, _Names, index + 1, Count - index);
					}
					_Names[index] = null;
				}
			}
			Count++;
			Version++;
		}

		public void Remove(int index)
		{
			Count--;
			if (index < Count)
			{
				Array.Copy(_Events, index + 1, _Events, index, Count - index);
				if (_Names != null)
				{
					int nameCount = Mathf.Min(Count + 1, _Names.Length);
					if (index + 1 < nameCount)
					{
						Array.Copy(_Names, index + 1, _Names, index, nameCount - index - 1);
					}
					_Names[nameCount - 1] = null;
				}
			}
			else if (_Names != null && index < _Names.Length)
			{
				_Names[index] = null;
			}
			_Events[Count] = default(AnimancerEvent);
			Version++;
		}

		public bool Remove(string name)
		{
			int index = IndexOf(name);
			if (index >= 0)
			{
				Remove(index);
				return true;
			}
			return false;
		}

		public bool Remove(AnimancerEvent animancerEvent)
		{
			int index = IndexOf(animancerEvent);
			if (index >= 0)
			{
				Remove(index);
				return true;
			}
			return false;
		}

		public void Clear()
		{
			if (_Names != null)
			{
				Array.Clear(_Names, 0, _Names.Length);
			}
			Array.Clear(_Events, 0, Count);
			Count = 0;
			Version++;
			_EndEvent = new AnimancerEvent(float.NaN, null);
		}

		public void CopyFrom(Sequence copyFrom)
		{
			if (copyFrom == null)
			{
				if (_Names != null)
				{
					Array.Clear(_Names, 0, _Names.Length);
				}
				Array.Clear(_Events, 0, Count);
				Count = 0;
				Capacity = 0;
				_EndEvent = default(AnimancerEvent);
				return;
			}
			AnimancerUtilities.CopyExactArray(copyFrom._Names, ref _Names);
			int sourceCount = copyFrom.Count;
			if (Count > sourceCount)
			{
				// Native passes (sourceCount - Count) as the length here, which is negative on this path.
				Array.Clear(_Events, Count, sourceCount - Count);
			}
			else if (_Events.Length < sourceCount)
			{
				Capacity = sourceCount;
			}
			Count = sourceCount;
			Array.Copy(copyFrom._Events, 0, _Events, 0, sourceCount);
			_EndEvent = copyFrom._EndEvent;
		}

		public void AddAllEvents(AnimationClip animation)
		{
			if (animation == null)
			{
				return;
			}
			float length = animation.length;
			AnimationEvent[] animationEvents = animation.events;
			Capacity += animationEvents.Length;
			int index = -1;
			for (int i = 0; i < animationEvents.Length; i++)
			{
				AnimationEvent animationEvent = animationEvents[i];
				index = Add(index + 1, new AnimancerEvent(animationEvent.time / length, DummyCallback));
				SetName(index, animationEvent.functionName);
			}
		}

		public void CopyTo(AnimancerEvent[] array, int index)
		{
			Array.Copy(_Events, 0, array, index, Count);
		}
	}

	public float normalizedTime = 0f;

	public Action callback = null;

	public const float AlmostOne = (float)Math.PI * 113f / 355f;

	public static readonly Action DummyCallback = Dummy;

	private static AnimancerState _CurrentState;

	private static AnimancerEvent _CurrentEvent;

	public static AnimancerState CurrentState => _CurrentState;

	public static ref readonly AnimancerEvent CurrentEvent
	{
		get
		{
			return ref _CurrentEvent;
		}
	}

	private static void Dummy()
	{
	}

	public static bool IsNullOrDummy(Action callback)
	{
		return callback == null || callback == DummyCallback;
	}

	public AnimancerEvent(float normalizedTime, Action callback)
	{
		this.normalizedTime = normalizedTime;
		this.callback = callback;
	}

	public override string ToString()
	{
		StringBuilder text = ObjectPool.AcquireStringBuilder();
		text.Append("AnimancerEvent(");
		AppendDetails(text);
		return text.Append(')').ReleaseToString();
	}

	public void AppendDetails(StringBuilder text)
	{
		text.Append("NormalizedTime: ").Append(normalizedTime).Append(", Callback: ");
		if (callback == null)
		{
			text.Append("null");
		}
		else if (callback.Target == null)
		{
			text.Append(callback.Method.DeclaringType.FullName).Append('.').Append(callback.Method.Name);
		}
		else
		{
			text.Append("(Target: '").Append(callback.Target).Append("', Method: ")
				.Append(callback.Method.DeclaringType.FullName)
				.Append('.')
				.Append(callback.Method.Name)
				.Append(')');
		}
	}

	public void Invoke(AnimancerState state)
	{
		AnimancerState previousState = _CurrentState;
		AnimancerEvent previousEvent = _CurrentEvent;
		_CurrentState = state;
		_CurrentEvent = this;
		try
		{
			callback();
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception, state?.Root?.Component as UnityEngine.Object);
		}
		_CurrentState = previousState;
		_CurrentEvent = previousEvent;
	}

	public static float GetFadeOutDuration()
	{
		return GetFadeOutDuration(CurrentState, AnimancerPlayable.DefaultFadeDuration);
	}

	public static float GetFadeOutDuration(float minDuration)
	{
		return GetFadeOutDuration(CurrentState, minDuration);
	}

	public static float GetFadeOutDuration(AnimancerState state, float minDuration)
	{
		if (state == null)
		{
			return minDuration;
		}
		float time = state.Time;
		float speed = state.EffectiveSpeed;
		if (speed == 0f)
		{
			return minDuration;
		}
		if (state.IsLooping)
		{
			float previousTime = time - speed * Time.deltaTime;
			float inverseLength = 1f / state.Length;
			if (Math.Floor(time * inverseLength) != Math.Floor(previousTime * inverseLength))
			{
				return minDuration;
			}
		}
		float remainingDuration;
		if (speed > 0f)
		{
			remainingDuration = (state.Length - time) / speed;
		}
		else
		{
			remainingDuration = time / (0f - speed);
		}
		return Math.Max(minDuration, remainingDuration);
	}

	public static bool operator ==(AnimancerEvent a, AnimancerEvent b)
	{
		return a.normalizedTime == b.normalizedTime && a.callback == b.callback;
	}

	public static bool operator !=(AnimancerEvent a, AnimancerEvent b)
	{
		return !(a == b);
	}

	public bool Equals(AnimancerEvent animancerEvent)
	{
		return this == animancerEvent;
	}

	public override bool Equals(object obj)
	{
		return obj is AnimancerEvent animancerEvent && this == animancerEvent;
	}

	public override int GetHashCode()
	{
		int hashCode = -78069441;
		hashCode = hashCode * -1521134295 + normalizedTime.GetHashCode();
		if (callback != null)
		{
			hashCode = hashCode * -1521134295 + callback.GetHashCode();
		}
		return hashCode;
	}
}
