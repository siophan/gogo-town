using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public class PlayableAssetState : AnimancerState
{
	public interface ITransition : ITransition<PlayableAssetState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private PlayableAsset _Asset;

	private float _Length;

	private IList<Object> _Bindings;

	private bool _HasInitializedBindings;

	public PlayableAsset Asset
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public override Object MainObject
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public override float Length => 0f;

	public override bool ApplyAnimatorIK
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public override bool ApplyFootIK
	{
		get
		{
			return false;
		}
		set
		{
		}
	}

	public IList<Object> Bindings
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	protected override void OnSetIsPlaying()
	{
	}

	public override void CopyIKFlags(AnimancerNode node)
	{
	}

	public PlayableAssetState(PlayableAsset asset)
	{
	}

	protected override void CreatePlayable(out Playable playable)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		playable = default;
	}

	public void SetBindings(params Object[] bindings)
	{
	}

	private void InitializeBindings()
	{
	}

	public static void GetBindingDetails(PlayableBinding binding, out string name, out Type type, out bool isMarkers)
	{
		name = null;
		type = null;
		isMarkers = default;
	}

	public override void Destroy()
	{
	}

	protected override void AppendDetails(StringBuilder text, string separator)
	{
	}
}
