using UnityEngine;

namespace Animancer;

public class Float3ControllerState : ControllerState
{
	public new interface ITransition : ITransition<Float3ControllerState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private ParameterID _ParameterXID;

	private ParameterID _ParameterYID;

	private ParameterID _ParameterZID;

	public ParameterID ParameterXID
	{
		get
		{
			return default;
		}
		set
		{
		}
	}

	public float ParameterX
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public ParameterID ParameterYID
	{
		get
		{
			return default;
		}
		set
		{
		}
	}

	public float ParameterY
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public ParameterID ParameterZID
	{
		get
		{
			return default;
		}
		set
		{
		}
	}

	public float ParameterZ
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public Vector3 Parameter
	{
		get
		{
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			return default;
		}
		set
		{
		}
	}

	public override int ParameterCount => 0;

	public Float3ControllerState(RuntimeAnimatorController controller, ParameterID parameterX, ParameterID parameterY, ParameterID parameterZ, params ActionOnStop[] actionsOnStop)
		: base(null)
	{
	}

	public Float3ControllerState(RuntimeAnimatorController controller, ParameterID parameterX, ParameterID parameterY, ParameterID parameterZ)
		: base(null)
	{
	}

	public override int GetParameterHash(int index)
	{
		return 0;
	}
}
