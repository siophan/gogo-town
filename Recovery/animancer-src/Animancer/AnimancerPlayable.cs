using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Animancer;

public sealed class AnimancerPlayable : PlayableBehaviour, IEnumerator, IPlayableWrapper, IAnimationClipCollection
{
	private class PostUpdate : PlayableBehaviour
	{
		private static readonly PostUpdate Template = new PostUpdate();

		private AnimancerPlayable _Root;

		private Playable _Playable;

		private bool _IsConnected;

		public bool IsConnected
		{
			get
			{
				return _IsConnected;
			}
			set
			{
				if (value)
				{
					if (!_IsConnected)
					{
						_IsConnected = true;
						_Root._Graph.Connect(_Playable, 0, _Root._RootPlayable, 1);
					}
				}
				else if (_IsConnected)
				{
					_IsConnected = false;
					_Root._Graph.Disconnect(_Root._RootPlayable, 1);
				}
			}
		}

		public static PostUpdate Create(AnimancerPlayable root)
		{
			PostUpdate instance = ScriptPlayable<PostUpdate>.Create(root._Graph, Template, 0).GetBehaviour();
			instance._Root = root;
			return instance;
		}

		public override void OnPlayableCreate(Playable playable)
		{
			_Playable = playable;
		}

		public override void PrepareFrame(Playable playable, FrameData info)
		{
			_Root.UpdateAll(_Root._PostUpdatables, info.deltaTime * info.effectiveParentSpeed);
		}
	}

	public class LayerList : IEnumerable<AnimancerLayer>, IEnumerable, IAnimationClipCollection
	{
		protected readonly AnimancerPlayable Root;

		private AnimancerLayer[] _Layers;

		protected readonly AnimationLayerMixerPlayable LayerMixer;

		private int _Count;

		public int Count
		{
			get
			{
				return _Count;
			}
			set
			{
				int count = _Count;
				if (value == count)
				{
					return;
				}
				while (value > count)
				{
					Add();
					count++;
				}
				while (value < count--)
				{
					AnimancerLayer layer = _Layers[count];
					if (layer._Playable.IsValid())
					{
						Root._Graph.DestroySubgraph(layer._Playable);
					}
					layer.DestroyStates();
				}
				Array.Clear(_Layers, value, _Count - value);
				_Count = value;
				Root._LayerMixer.SetInputCount(value);
			}
		}

		public static int DefaultCapacity { get; set; } = 4;

		public int Capacity
		{
			get
			{
				return _Layers.Length;
			}
			set
			{
				if (value <= 0)
				{
					throw new ArgumentOutOfRangeException("value", string.Format("must be greater than 0 ({0} <= 0)", value));
				}
				if (_Count > value)
				{
					Count = value;
				}
				Array.Resize(ref _Layers, value);
			}
		}

		public AnimancerLayer this[int index]
		{
			get
			{
				SetMinCount(index + 1);
				return _Layers[index];
			}
		}

		public Vector3 AverageVelocity
		{
			get
			{
				Vector3 velocity = default(Vector3);
				for (int i = 0; i < _Count; i++)
				{
					AnimancerLayer layer = _Layers[i];
					velocity += layer.AverageVelocity * layer.Weight;
				}
				return velocity;
			}
		}

		protected LayerList(AnimancerPlayable root)
		{
			Root = root;
			_Layers = new AnimancerLayer[DefaultCapacity];
		}

		internal LayerList(AnimancerPlayable root, out Playable layerMixer)
			: this(root)
		{
			layerMixer = (LayerMixer = AnimationLayerMixerPlayable.Create(root._Graph, 1));
			Root._Graph.Connect(layerMixer, 0, Root._RootPlayable, 0);
		}

		public virtual void Activate(AnimancerPlayable root)
		{
			Activate(root, LayerMixer);
		}

		protected void Activate(AnimancerPlayable root, Playable mixer)
		{
			_Layers = root.Layers._Layers;
			_Count = root.Layers._Count;
			root._RootPlayable.DisconnectInput(0);
			root._Graph.Connect(mixer, 0, root._RootPlayable, 0);
			root.Layers = this;
			root._LayerMixer = mixer;
		}

		public void SetMinCount(int min)
		{
			if (_Count < min)
			{
				Count = min;
			}
		}

		public static void SetMinDefaultCapacity(int min)
		{
			if (DefaultCapacity < min)
			{
				DefaultCapacity = min;
			}
		}

		public AnimancerLayer Add()
		{
			int index = _Count;
			if (index >= _Layers.Length)
			{
				Capacity *= 2;
			}
			_Count = index + 1;
			Root._LayerMixer.SetInputCount(_Count);
			AnimancerLayer layer = new AnimancerLayer(Root, index);
			_Layers[index] = layer;
			return layer;
		}

		public AnimancerLayer GetLayer(int index)
		{
			return _Layers[index];
		}

		public FastEnumerator<AnimancerLayer> GetEnumerator()
		{
			return new FastEnumerator<AnimancerLayer>(_Layers, _Count);
		}

		IEnumerator<AnimancerLayer> IEnumerable<AnimancerLayer>.GetEnumerator()
		{
			return GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		public void GatherAnimationClips(ICollection<AnimationClip> clips)
		{
			clips.GatherFromSource((IEnumerable)_Layers);
		}

		public virtual bool IsAdditive(int index)
		{
			return LayerMixer.IsLayerAdditive((uint)index);
		}

		public virtual void SetAdditive(int index, bool value)
		{
			SetMinCount(index + 1);
			LayerMixer.SetLayerAdditive((uint)index, value);
		}

		public virtual void SetMask(int index, AvatarMask mask)
		{
			SetMinCount(index + 1);
			if (mask == null)
			{
				mask = new AvatarMask();
			}
			LayerMixer.SetLayerMaskFromAvatarMask((uint)index, mask);
		}

		[Conditional("UNITY_EDITOR")]
		public void SetDebugName(int index, string name)
		{
		}
	}

	public class StateDictionary : IEnumerable<AnimancerState>, IEnumerable, IAnimationClipCollection
	{
		private readonly AnimancerPlayable Root;

		private readonly Dictionary<object, AnimancerState> States = new Dictionary<object, AnimancerState>(EqualityComparer);

		public static IEqualityComparer<object> EqualityComparer { get; set; } = FastComparer.Instance;

		public int Count => States.Count;

		public AnimancerState Current => Root.Layers[0].CurrentState;

		public AnimancerState this[AnimationClip clip] => States[Root.GetKey(clip)];

		public AnimancerState this[IHasKey hasKey] => States[hasKey.Key];

		public AnimancerState this[object key] => States[key];

		internal StateDictionary(AnimancerPlayable root)
		{
			Root = root;
		}

		public ClipState Create(AnimationClip clip)
		{
			return Create(Root.GetKey(clip), clip);
		}

		public ClipState Create(object key, AnimationClip clip)
		{
			ClipState state = new ClipState(clip);
			state.SetRoot(Root);
			state._Key = key;
			Register(state);
			return state;
		}

		public void CreateIfNew(AnimationClip clip0, AnimationClip clip1)
		{
			GetOrCreate(clip0);
			GetOrCreate(clip1);
		}

		public void CreateIfNew(AnimationClip clip0, AnimationClip clip1, AnimationClip clip2)
		{
			GetOrCreate(clip0);
			GetOrCreate(clip1);
			GetOrCreate(clip2);
		}

		public void CreateIfNew(AnimationClip clip0, AnimationClip clip1, AnimationClip clip2, AnimationClip clip3)
		{
			GetOrCreate(clip0);
			GetOrCreate(clip1);
			GetOrCreate(clip2);
			GetOrCreate(clip3);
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
					GetOrCreate(clip);
				}
			}
		}

		public bool TryGet(AnimationClip clip, out AnimancerState state)
		{
			if (clip == null)
			{
				state = null;
				return false;
			}
			return TryGet(Root.GetKey(clip), out state);
		}

		public bool TryGet(IHasKey hasKey, out AnimancerState state)
		{
			if (hasKey == null)
			{
				state = null;
				return false;
			}
			return TryGet(hasKey.Key, out state);
		}

		public bool TryGet(object key, out AnimancerState state)
		{
			if (key == null)
			{
				state = null;
				return false;
			}
			return States.TryGetValue(key, out state);
		}

		public AnimancerState GetOrCreate(AnimationClip clip, bool allowSetClip = false)
		{
			return GetOrCreate(Root.GetKey(clip), clip, allowSetClip);
		}

		public AnimancerState GetOrCreate(ITransition transition)
		{
			object key = transition.Key;
			if (!TryGet(key, out var state))
			{
				state = transition.CreateState();
				state.SetRoot(Root);
				state._Key = key;
				Register(state);
			}
			return state;
		}

		public AnimancerState GetOrCreate(object key, AnimationClip clip, bool allowSetClip = false)
		{
			if (TryGet(key, out var state))
			{
				if (!ReferenceEquals(state.Clip, clip))
				{
					if (!allowSetClip)
					{
						throw new ArgumentException(GetClipMismatchError(key, state.Clip, clip));
					}
					state.Clip = clip;
				}
			}
			else
			{
				state = Create(key, clip);
			}
			return state;
		}

		public static string GetClipMismatchError(object key, AnimationClip oldClip, AnimationClip newClip)
		{
			return string.Concat(
				"A state already exists using the specified 'key', but has a different AnimationClip:",
				string.Format("\n - Key: {0}", key),
				string.Format("\n - Old Clip: {0}", oldClip),
				string.Format("\n - New Clip: {0}", newClip));
		}

		internal void Register(AnimancerState state)
		{
			object key = state._Key;
			if (key != null)
			{
				if (States.ContainsKey(key))
				{
					States[key] = state;
				}
				else
				{
					States.Add(key, state);
				}
			}
		}

		internal void Unregister(AnimancerState state)
		{
			object key = state._Key;
			if (key != null)
			{
				States.Remove(key);
			}
		}

		public Dictionary<object, AnimancerState>.ValueCollection.Enumerator GetEnumerator()
		{
			return States.Values.GetEnumerator();
		}

		IEnumerator<AnimancerState> IEnumerable<AnimancerState>.GetEnumerator()
		{
			return GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		public void GatherAnimationClips(ICollection<AnimationClip> clips)
		{
			foreach (AnimancerState state in States.Values)
			{
				clips.GatherFromSource((IEnumerable)state);
			}
		}

		public bool Destroy(AnimationClip clip)
		{
			if (clip == null)
			{
				return false;
			}
			return Destroy(Root.GetKey(clip));
		}

		public bool Destroy(IHasKey hasKey)
		{
			if (hasKey == null)
			{
				return false;
			}
			return Destroy(hasKey.Key);
		}

		public bool Destroy(object key)
		{
			if (!TryGet(key, out var state))
			{
				return false;
			}
			state.Destroy();
			return true;
		}

		public void DestroyAll(IList<AnimationClip> clips)
		{
			if (clips == null)
			{
				return;
			}
			for (int i = clips.Count - 1; i >= 0; i--)
			{
				Destroy(clips[i]);
			}
		}

		public void DestroyAll(IEnumerable<AnimationClip> clips)
		{
			if (clips == null)
			{
				return;
			}
			foreach (AnimationClip clip in clips)
			{
				Destroy(clip);
			}
		}

		public void DestroyAll(IAnimationClipSource source)
		{
			if (source == null)
			{
				return;
			}
			List<AnimationClip> clips = ObjectPool.AcquireList<AnimationClip>();
			source.GetAnimationClips(clips);
			DestroyAll((IList<AnimationClip>)clips);
			ObjectPool.Release(clips);
		}

		public void DestroyAll(IAnimationClipCollection source)
		{
			if (source == null)
			{
				return;
			}
			HashSet<AnimationClip> clips = ObjectPool.AcquireSet<AnimationClip>();
			source.GatherAnimationClips(clips);
			DestroyAll((IEnumerable<AnimationClip>)clips);
			ObjectPool.Release(clips);
		}
	}

	private static float _DefaultFadeDuration = 0.25f;

	internal PlayableGraph _Graph;

	internal Playable _RootPlayable;

	internal Playable _LayerMixer;

	private Key.KeyedList<IUpdatable> _PreUpdatables;

	private Key.KeyedList<IUpdatable> _PostUpdatables;

	private PostUpdate _PostUpdate;

	private float _Speed = 1f;

	private bool _KeepChildrenConnected;

	private bool _SkipFirstFade;

	private static readonly AnimancerPlayable Template = new AnimancerPlayable();

	private List<IDisposable> _Disposables;

	private bool _ApplyAnimatorIK;

	private bool _ApplyFootIK;

	private bool _IsGraphPlaying = true;

	private static Key.KeyedList<IUpdatable> _CurrentUpdatables;

	private static int _CurrentUpdatable = -1;

	public static float DefaultFadeDuration
	{
		get
		{
			return _DefaultFadeDuration;
		}
		set
		{
			_DefaultFadeDuration = value;
		}
	}

	public PlayableGraph Graph
	{
		get
		{
			return _Graph;
		}
	}

	Playable IPlayableWrapper.Playable
	{
		get
		{
			return _LayerMixer;
		}
	}

	IPlayableWrapper IPlayableWrapper.Parent => null;

	float IPlayableWrapper.Weight => 1f;

	int IPlayableWrapper.ChildCount => Layers.Count;

	public LayerList Layers { get; private set; }

	public StateDictionary States { get; private set; }

	public IAnimancerComponent Component { get; private set; }

	public int CommandCount => Layers[0].CommandCount;

	public DirectorUpdateMode UpdateMode
	{
		get
		{
			return _Graph.GetTimeUpdateMode();
		}
		set
		{
			_Graph.SetTimeUpdateMode(value);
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
			_LayerMixer.SetSpeed(value);
		}
	}

	public bool KeepChildrenConnected
	{
		get
		{
			return _KeepChildrenConnected;
		}
		set
		{
			if (_KeepChildrenConnected == value)
			{
				return;
			}
			_KeepChildrenConnected = value;
			if (value)
			{
				_PostUpdate.IsConnected = true;
				for (int i = Layers.Count - 1; i >= 0; i--)
				{
					Layers.GetLayer(i).ConnectAllChildrenToGraph();
				}
			}
			else
			{
				for (int i = Layers.Count - 1; i >= 0; i--)
				{
					Layers.GetLayer(i).DisconnectWeightlessChildrenFromGraph();
				}
			}
		}
	}

	public bool SkipFirstFade
	{
		get
		{
			return _SkipFirstFade;
		}
		set
		{
			_SkipFirstFade = value;
			if (!value && Layers.Count < 2)
			{
				Layers.Count = 1;
				_LayerMixer.SetInputCount(2);
			}
		}
	}

	public bool IsValid => _Graph.IsValid();

	public List<IDisposable> Disposables
	{
		get
		{
			if (_Disposables == null)
			{
				_Disposables = new List<IDisposable>();
			}
			return _Disposables;
		}
	}

	public bool ApplyAnimatorIK
	{
		get
		{
			return _ApplyAnimatorIK;
		}
		set
		{
			_ApplyAnimatorIK = value;
			for (int i = Layers.Count - 1; i >= 0; i--)
			{
				Layers.GetLayer(i).ApplyAnimatorIK = value;
			}
		}
	}

	public bool ApplyFootIK
	{
		get
		{
			return _ApplyFootIK;
		}
		set
		{
			_ApplyFootIK = value;
			for (int i = Layers.Count - 1; i >= 0; i--)
			{
				Layers.GetLayer(i).ApplyFootIK = value;
			}
		}
	}

	object IEnumerator.Current => null;

	public bool IsGraphPlaying
	{
		get
		{
			return _IsGraphPlaying;
		}
		set
		{
			if (value)
			{
				UnpauseGraph();
			}
			else
			{
				PauseGraph();
			}
		}
	}

	public int PreUpdatableCount => _PreUpdatables.Count;

	public int PostUpdatableCount => _PostUpdatables.Count;

	public static AnimancerPlayable Current { get; private set; }

	public static float DeltaTime { get; private set; }

	public ulong FrameID { get; private set; }

	AnimancerNode IPlayableWrapper.GetChild(int index)
	{
		return Layers[index];
	}

	public static AnimancerPlayable Create()
	{
		PlayableGraph graph = PlayableGraph.Create();
		return ScriptPlayable<AnimancerPlayable>.Create(graph, Template, 2).GetBehaviour();
	}

	public static AnimancerPlayable Create(PlayableGraph graph)
	{
		return ScriptPlayable<AnimancerPlayable>.Create(graph, Template, 2).GetBehaviour();
	}

	public override void OnPlayableCreate(Playable playable)
	{
		_RootPlayable = playable;
		_Graph = playable.GetGraph();
		_PostUpdatables = new Key.KeyedList<IUpdatable>();
		_PreUpdatables = new Key.KeyedList<IUpdatable>();
		_PostUpdate = PostUpdate.Create(this);
		Layers = new LayerList(this, out _LayerMixer);
		States = new StateDictionary(this);
		playable.SetInputWeight(0, 1f);
	}

	[Conditional("UNITY_EDITOR")]
	public static void SetNextGraphName(string name)
	{
	}

	public bool TryGetOutput(out PlayableOutput output)
	{
		int outputCount = _Graph.GetOutputCount();
		for (int i = 0; i < outputCount; i++)
		{
			output = _Graph.GetOutput(i);
			if (output.GetSourcePlayable().Equals(_RootPlayable))
			{
				return true;
			}
		}
		output = default;
		return false;
	}

	public void CreateOutput(IAnimancerComponent animancer)
	{
		CreateOutput(animancer.Animator, animancer);
	}

	public void CreateOutput(Animator animator, IAnimancerComponent animancer)
	{
		Component = animancer;
		bool isHumanoid = animator.isHuman;
		KeepChildrenConnected = !isHumanoid;
		SkipFirstFade = isHumanoid || animator.runtimeAnimatorController == null;
		AnimationPlayableUtilities.Play(animator, _RootPlayable, _Graph);
		_IsGraphPlaying = true;
	}

	public void InsertOutputPlayable(Playable playable)
	{
		PlayableOutput output = _Graph.GetOutput(0);
		_Graph.Connect(output.GetSourcePlayable(), 0, playable, 0);
		playable.SetInputWeight(0, 1f);
		output.SetSourcePlayable(playable);
	}

	public AnimationScriptPlayable InsertOutputJob<T>(T data) where T : struct, IAnimationJob
	{
		AnimationScriptPlayable playable = AnimationScriptPlayable.Create(_Graph, data, 1);
		PlayableOutput output = _Graph.GetOutput(0);
		_Graph.Connect(output.GetSourcePlayable(), 0, playable, 0);
		playable.SetInputWeight(0, 1f);
		output.SetSourcePlayable(playable);
		return playable;
	}

	public void DestroyGraph()
	{
		if (_Graph.IsValid())
		{
			_Graph.Destroy();
		}
	}

	public bool DestroyOutput()
	{
		if (TryGetOutput(out var output))
		{
			_Graph.DestroyOutput(output);
			return true;
		}
		return false;
	}

	public override void OnPlayableDestroy(Playable playable)
	{
		AnimancerPlayable previous = Current;
		Current = this;
		DisposeAll();
		GC.SuppressFinalize(this);
		Layers = null;
		States = null;
		Current = previous;
	}

	~AnimancerPlayable()
	{
		DisposeAll();
	}

	private void DisposeAll()
	{
		if (_Disposables == null)
		{
			return;
		}
		int i = _Disposables.Count;
		DisposeNext:
		try
		{
			while (--i >= 0)
			{
				_Disposables[i].Dispose();
			}
			_Disposables.Clear();
			_Disposables = null;
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception, Component as UnityEngine.Object);
			goto DisposeNext;
		}
	}

	public object GetKey(AnimationClip clip)
	{
		if (Component != null)
		{
			return Component.GetKey(clip);
		}
		return clip;
	}

	public AnimancerState Play(AnimationClip clip)
	{
		return Play(States.GetOrCreate(clip));
	}

	public AnimancerState Play(AnimancerState state)
	{
		return GetLocalLayer(state).Play(state);
	}

	public AnimancerState Play(AnimationClip clip, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return Play(States.GetOrCreate(clip), fadeDuration, mode);
	}

	public AnimancerState Play(AnimancerState state, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		return GetLocalLayer(state).Play(state, fadeDuration, mode);
	}

	public AnimancerState Play(ITransition transition)
	{
		return Play(transition, transition.FadeDuration, transition.FadeMode);
	}

	public AnimancerState Play(ITransition transition, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		AnimancerState state = States.GetOrCreate(transition);
		state = Play(state, fadeDuration, mode);
		transition.Apply(state);
		return state;
	}

	public AnimancerState TryPlay(object key)
	{
		if (States.TryGet(key, out var state))
		{
			return Play(state);
		}
		return null;
	}

	public AnimancerState TryPlay(object key, float fadeDuration, FadeMode mode = FadeMode.FixedSpeed)
	{
		if (States.TryGet(key, out var state))
		{
			return Play(state, fadeDuration, mode);
		}
		return null;
	}

	private AnimancerLayer GetLocalLayer(AnimancerState state)
	{
		if (state.Root == this)
		{
			AnimancerLayer layer = state.Layer;
			if (layer != null)
			{
				return layer;
			}
		}
		return Layers[0];
	}

	public AnimancerState Stop(IHasKey hasKey)
	{
		return Stop(hasKey.Key);
	}

	public AnimancerState Stop(object key)
	{
		if (States.TryGet(key, out var state))
		{
			state.Stop();
		}
		return state;
	}

	public void Stop()
	{
		for (int i = Layers.Count - 1; i >= 0; i--)
		{
			Layers.GetLayer(i).Stop();
		}
	}

	public bool IsPlaying(IHasKey hasKey)
	{
		return IsPlaying(hasKey.Key);
	}

	public bool IsPlaying(object key)
	{
		if (States.TryGet(key, out var state))
		{
			return state.IsPlaying;
		}
		return false;
	}

	public bool IsPlaying()
	{
		if (!_IsGraphPlaying)
		{
			return false;
		}
		for (int i = Layers.Count - 1; i >= 0; i--)
		{
			if (Layers.GetLayer(i).IsAnyStatePlaying())
			{
				return true;
			}
		}
		return false;
	}

	public bool IsPlayingClip(AnimationClip clip)
	{
		if (!_IsGraphPlaying)
		{
			return false;
		}
		for (int i = Layers.Count - 1; i >= 0; i--)
		{
			if (Layers.GetLayer(i).IsPlayingClip(clip))
			{
				return true;
			}
		}
		return false;
	}

	public float GetTotalWeight()
	{
		float weight = 0f;
		for (int i = Layers.Count - 1; i >= 0; i--)
		{
			weight += Layers.GetLayer(i).GetTotalWeight();
		}
		return weight;
	}

	public void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
		Layers.GatherAnimationClips(clips);
	}

	bool IEnumerator.MoveNext()
	{
		for (int i = Layers.Count - 1; i >= 0; i--)
		{
			if (Layers.GetLayer(i).IsPlayingAndNotEnding())
			{
				return true;
			}
		}
		return false;
	}

	void IEnumerator.Reset()
	{
	}

	public void UnpauseGraph()
	{
		if (!_IsGraphPlaying)
		{
			_Graph.Play();
			_IsGraphPlaying = true;
		}
	}

	public void PauseGraph()
	{
		if (_IsGraphPlaying)
		{
			_Graph.Stop();
			_IsGraphPlaying = false;
		}
	}

	public void Evaluate()
	{
		_Graph.Evaluate();
	}

	public void Evaluate(float deltaTime)
	{
		_Graph.Evaluate(deltaTime);
	}

	public string GetDescription()
	{
		StringBuilder text = ObjectPool.AcquireStringBuilder();
		AppendDescription(text);
		return text.ReleaseToString();
	}

	public void AppendDescription(StringBuilder text)
	{
		text.Append("AnimancerPlayable (").Append(Component).Append(") Layer Count: ")
			.Append(Layers.Count);
		const string separator = "\n    ";
		AnimancerNode.AppendIKDetails(text, separator, this);
		int count = Layers.Count;
		for (int i = 0; i < count; i++)
		{
			text.Append(separator);
			Layers[i].AppendDescription(text, separator);
		}
		text.AppendLine();
		AppendInternalDetails(text, "    ", "        ");
	}

	public void AppendInternalDetails(StringBuilder text, string sectionPrefix, string itemPrefix)
	{
		AppendAll(text, sectionPrefix, itemPrefix, _PreUpdatables, "Pre Updatables");
		text.AppendLine();
		AppendAll(text, sectionPrefix, itemPrefix, _PostUpdatables, "Post Updatables");
		text.AppendLine();
		AppendAll(text, sectionPrefix, itemPrefix, _Disposables, "Disposables");
	}

	private static void AppendAll(StringBuilder text, string sectionPrefix, string itemPrefix, ICollection collection, string name)
	{
		int count = ((collection != null) ? collection.Count : 0);
		text.Append(sectionPrefix).Append(name).Append(": ")
			.Append(count);
		if (collection == null)
		{
			return;
		}
		foreach (object item in collection)
		{
			text.AppendLine().Append(itemPrefix).Append(item);
		}
	}

	public void RequirePreUpdate(IUpdatable updatable)
	{
		_PreUpdatables.AddNew(updatable);
	}

	public void RequirePostUpdate(IUpdatable updatable)
	{
		_PostUpdatables.AddNew(updatable);
	}

	private void CancelUpdate(Key.KeyedList<IUpdatable> updatables, IUpdatable updatable)
	{
		int index = updatables.IndexOf(updatable);
		if (index >= 0)
		{
			updatables.RemoveAtSwap(index);
			if (_CurrentUpdatable < index && _CurrentUpdatables == updatables)
			{
				_CurrentUpdatable--;
			}
		}
	}

	public void CancelPreUpdate(IUpdatable updatable)
	{
		CancelUpdate(_PreUpdatables, updatable);
	}

	public void CancelPostUpdate(IUpdatable updatable)
	{
		CancelUpdate(_PostUpdatables, updatable);
	}

	public IUpdatable GetPreUpdatable(int index)
	{
		return _PreUpdatables[index];
	}

	public IUpdatable GetPostUpdatable(int index)
	{
		return _PostUpdatables[index];
	}

	public override void PrepareFrame(Playable playable, FrameData info)
	{
		UpdateAll(_PreUpdatables, info.deltaTime * info.effectiveParentSpeed);
		if (!_KeepChildrenConnected)
		{
			_PostUpdate.IsConnected = _PostUpdatables.Count != 0;
		}
		FrameID = info.frameId;
	}

	private void UpdateAll(Key.KeyedList<IUpdatable> updatables, float deltaTime)
	{
		AnimancerPlayable previous = Current;
		Current = this;
		Key.KeyedList<IUpdatable> previousUpdatables = _CurrentUpdatables;
		_CurrentUpdatables = updatables;
		DeltaTime = deltaTime;
		int previousUpdatable = _CurrentUpdatable;
		_CurrentUpdatable = updatables.Count;
		ContinueNodeLoop:
		try
		{
			while (--_CurrentUpdatable >= 0)
			{
				updatables[_CurrentUpdatable].Update();
			}
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception, Component as UnityEngine.Object);
			goto ContinueNodeLoop;
		}
		_CurrentUpdatable = previousUpdatable;
		_CurrentUpdatables = previousUpdatables;
		Current = previous;
	}

	public static bool IsRunningPostUpdate(AnimancerPlayable animancer)
	{
		return _CurrentUpdatables == animancer._PostUpdatables;
	}
}
