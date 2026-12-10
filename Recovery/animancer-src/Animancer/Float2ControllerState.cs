using UnityEngine;

namespace Animancer;

public class Float2ControllerState : ControllerState
{
	public new interface ITransition : ITransition<Float2ControllerState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	private ParameterID _ParameterXID;

	private ParameterID _ParameterYID;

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

	public Vector2 Parameter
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

	public Float2ControllerState(RuntimeAnimatorController controller, ParameterID parameterX, ParameterID parameterY, params ActionOnStop[] actionsOnStop)
		: base(null)
	{
	}

	public Float2ControllerState(RuntimeAnimatorController controller, ParameterID parameterX, ParameterID parameterY)
		: base(null)
	{
	}

	public override int GetParameterHash(int index)
	{
		return 0;
	}
}
