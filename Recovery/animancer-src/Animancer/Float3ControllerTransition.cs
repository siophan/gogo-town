using System;
using UnityEngine;

namespace Animancer;

[Serializable]
public class Float3ControllerTransition : ControllerTransition<Float3ControllerState>, Float3ControllerState.ITransition, ITransition<Float3ControllerState>, ITransition, IHasKey, IPolymorphic, ICopyable<Float3ControllerTransition>
{
	[SerializeField]
	private string _ParameterNameX;

	[SerializeField]
	private string _ParameterNameY;

	[SerializeField]
	private string _ParameterNameZ;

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

	public ref string ParameterNameZ
	{
		get
		{
			throw null;
		}
	}

	public Float3ControllerTransition()
	{
	}

	public Float3ControllerTransition(RuntimeAnimatorController controller, string parameterNameX, string parameterNameY, string parameterNameZ)
	{
	}

	public override Float3ControllerState CreateState()
	{
		return null;
	}

	public virtual void CopyFrom(Float3ControllerTransition copyFrom)
	{
	}
}
