using System;
using UnityEngine;

namespace Animancer;

[Serializable]
public class Float2ControllerTransition : ControllerTransition<Float2ControllerState>, Float2ControllerState.ITransition, ITransition<Float2ControllerState>, ITransition, IHasKey, IPolymorphic, ICopyable<Float2ControllerTransition>
{
	[SerializeField]
	private string _ParameterNameX;

	[SerializeField]
	private string _ParameterNameY;

	public ref string ParameterNameX
	{
		get
		{
			throw null;
		}
	}

	public ref string ParameterNameY
	{
		get
		{
			throw null;
		}
	}

	public Float2ControllerTransition()
	{
	}

	public Float2ControllerTransition(RuntimeAnimatorController controller, string parameterNameX, string parameterNameY)
	{
	}

	public override Float2ControllerState CreateState()
	{
		return null;
	}

	public virtual void CopyFrom(Float2ControllerTransition copyFrom)
	{
	}
}
