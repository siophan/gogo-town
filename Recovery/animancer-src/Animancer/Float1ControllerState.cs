using UnityEngine;

namespace Animancer;

public class Float1ControllerState : ControllerState
{
	public new interface ITransition : ITransition<Float1ControllerState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private ParameterID _ParameterID;

	public new ParameterID ParameterID
	{
		get
		{
			return default;
		}
		set
		{
		}
	}

	public float Parameter
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public override int ParameterCount => 0;

	public Float1ControllerState(RuntimeAnimatorController controller, ParameterID parameter, params ActionOnStop[] actionsOnStop)
		: base(null)
	{
	}

	public Float1ControllerState(RuntimeAnimatorController controller, ParameterID parameter)
		: base(null)
	{
	}

	public override int GetParameterHash(int index)
	{
		return 0;
	}
}
