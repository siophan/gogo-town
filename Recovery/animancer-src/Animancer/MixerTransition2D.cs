using System;
using UnityEngine;

namespace Animancer;

[Serializable]
public class MixerTransition2D : MixerTransition<MixerState<Vector2>, Vector2>, MixerState.ITransition2D, ITransition<MixerState<Vector2>>, ITransition, IHasKey, IPolymorphic, ICopyable<MixerTransition2D>
{
	public enum MixerType
	{
		Cartesian,
		Directional
	}

	[SerializeField]
	private MixerType _Type;

	public ref MixerType Type
	{
		get
		{
			return ref _Type;
		}
	}

	public override MixerState<Vector2> CreateState()
	{
		switch (_Type)
		{
		case MixerType.Cartesian:
			State = new CartesianMixerState();
			break;
		case MixerType.Directional:
			State = new DirectionalMixerState();
			break;
		default:
			throw new ArgumentOutOfRangeException("_Type");
		}
		InitializeState();
		return State;
	}

	public virtual void CopyFrom(MixerTransition2D copyFrom)
	{
		CopyFrom((MixerTransition<MixerState<Vector2>, Vector2>)copyFrom);
		if (copyFrom == null)
		{
			_Type = MixerType.Cartesian;
			return;
		}
		_Type = copyFrom._Type;
	}
}
