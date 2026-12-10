using System;
using UnityEngine;

namespace Animancer;

[Serializable]
public class Float1ControllerTransition : ControllerTransition<Float1ControllerState>, Float1ControllerState.ITransition, ITransition<Float1ControllerState>, ITransition, IHasKey, IPolymorphic, ICopyable<Float1ControllerTransition>
{
	[SerializeField]
	private string _ParameterName;

	public ref string ParameterName
	{
		get
		{
			throw null;
		}
	}

	public Float1ControllerTransition()
	{
	}

	public Float1ControllerTransition(RuntimeAnimatorController controller, string parameterName)
	{
	}

	public override Float1ControllerState CreateState()
	{
		return null;
	}

	public virtual void CopyFrom(Float1ControllerTransition copyFrom)
	{
	}
}
