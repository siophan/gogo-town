using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace Animancer;

public class ControllerState : AnimancerState
{
	public interface ITransition : ITransition<ControllerState>, Animancer.ITransition, IHasKey, IPolymorphic
	{
	}

	public enum ActionOnStop
	{
		DefaultState,
		RewindTime,
		Continue
	}

	public class DampedFloatParameter
	{
		public ParameterID parameter;

		public float smoothTime;

		public float currentValue;

		public float targetValue;

		public float maxSpeed;

		public float velocity;

		public DampedFloatParameter(ParameterID parameter, float smoothTime, float defaultValue = 0f, float maxSpeed = float.PositiveInfinity)
		{
		}

		public void Apply(ControllerState controller)
		{
		}

		public void Apply(ControllerState controller, float deltaTime)
		{
		}
	}

	public readonly struct ParameterID
	{
		public readonly string Name = null;

		public readonly int Hash = 0;

		public ParameterID(string name)
		{
		}

		public ParameterID(int hash)
		{
		}

		public ParameterID(string name, int hash)
		{
		}

		public static implicit operator ParameterID(string name)
		{
			return default;
		}

		public static implicit operator ParameterID(int hash)
		{
			return default;
		}

		public static implicit operator int(ParameterID parameter)
		{
			return 0;
		}

		[Conditional("UNITY_EDITOR")]
		public void ValidateHasParameter(RuntimeAnimatorController controller, AnimatorControllerParameterType type)
		{
		}

		public override string ToString()
		{
			return null;
		}
	}

	private RuntimeAnimatorController _Controller;

	private new AnimatorControllerPlayable _Playable;

	private ActionOnStop[] _ActionsOnStop;

	public const float DefaultFadeDuration = -1f;

	public RuntimeAnimatorController Controller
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

	public AnimatorControllerPlayable Playable
	{
		get
		{
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			return default;
		}
	}

	public ActionOnStop[] ActionsOnStop
	{
		get
		{
			return null;
		}
		set
		{
		}
	}

	public int[] DefaultStateHashes { get; set; }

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

	public virtual int ParameterCount => 0;

	protected override float RawTime
	{
		get
		{
			return 0f;
		}
		set
		{
		}
	}

	public override float Length => 0f;

	public override bool IsLooping => false;

	[Conditional("UNITY_ASSERTIONS")]
	public void AssertParameterValue(float value, [CallerMemberName] string parameterName = null)
	{
	}

	public override void CopyIKFlags(AnimancerNode node)
	{
	}

	public virtual int GetParameterHash(int index)
	{
		return 0;
	}

	public ControllerState(RuntimeAnimatorController controller)
	{
	}

	public ControllerState(RuntimeAnimatorController controller, params ActionOnStop[] actionsOnStop)
	{
	}

	protected override void CreatePlayable(out Playable playable)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		playable = default;
	}

	public override void RecreatePlayable()
	{
	}

	public AnimatorStateInfo GetStateInfo(int layerIndex)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public void GatherDefaultStates()
	{
	}

	public override void Stop()
	{
	}

	public void ApplyActionsOnStop()
	{
	}

	public override void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
	}

	public override void Destroy()
	{
	}

	public static float GetFadeDuration(float fadeDuration)
	{
		return 0f;
	}

	public void CrossFade(int stateNameHash, float fadeDuration = -1f, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
	}

	public void CrossFade(string stateName, float fadeDuration = -1f, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
	}

	public void CrossFadeInFixedTime(int stateNameHash, float fadeDuration = -1f, int layer = -1, float fixedTime = 0f)
	{
	}

	public void CrossFadeInFixedTime(string stateName, float fadeDuration = -1f, int layer = -1, float fixedTime = 0f)
	{
	}

	public void Play(int stateNameHash, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
	}

	public void Play(string stateName, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
	}

	public void PlayInFixedTime(int stateNameHash, int layer = -1, float fixedTime = 0f)
	{
	}

	public void PlayInFixedTime(string stateName, int layer = -1, float fixedTime = 0f)
	{
	}

	public bool GetBool(int id)
	{
		return false;
	}

	public bool GetBool(string name)
	{
		return false;
	}

	public void SetBool(int id, bool value)
	{
	}

	public void SetBool(string name, bool value)
	{
	}

	public float GetFloat(int id)
	{
		return 0f;
	}

	public float GetFloat(string name)
	{
		return 0f;
	}

	public void SetFloat(int id, float value)
	{
	}

	public void SetFloat(string name, float value)
	{
	}

	public int GetInteger(int id)
	{
		return 0;
	}

	public int GetInteger(string name)
	{
		return 0;
	}

	public void SetInteger(int id, int value)
	{
	}

	public void SetInteger(string name, int value)
	{
	}

	public void SetTrigger(int id)
	{
	}

	public void SetTrigger(string name)
	{
	}

	public void ResetTrigger(int id)
	{
	}

	public void ResetTrigger(string name)
	{
	}

	public AnimatorControllerParameter GetParameter(int index)
	{
		return null;
	}

	public int GetParameterCount()
	{
		return 0;
	}

	public bool IsParameterControlledByCurve(int id)
	{
		return false;
	}

	public bool IsParameterControlledByCurve(string name)
	{
		return false;
	}

	public float GetLayerWeight(int layerIndex)
	{
		return 0f;
	}

	public void SetLayerWeight(int layerIndex, float weight)
	{
	}

	public int GetLayerCount()
	{
		return 0;
	}

	public int GetLayerIndex(string layerName)
	{
		return 0;
	}

	public string GetLayerName(int layerIndex)
	{
		return null;
	}

	public AnimatorStateInfo GetCurrentAnimatorStateInfo(int layerIndex = 0)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public AnimatorStateInfo GetNextAnimatorStateInfo(int layerIndex = 0)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public bool HasState(int layerIndex, int stateID)
	{
		return false;
	}

	public bool IsInTransition(int layerIndex = 0)
	{
		return false;
	}

	public AnimatorTransitionInfo GetAnimatorTransitionInfo(int layerIndex = 0)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return default;
	}

	public AnimatorClipInfo[] GetCurrentAnimatorClipInfo(int layerIndex = 0)
	{
		return null;
	}

	public void GetCurrentAnimatorClipInfo(int layerIndex, List<AnimatorClipInfo> clips)
	{
	}

	public int GetCurrentAnimatorClipInfoCount(int layerIndex = 0)
	{
		return 0;
	}

	public AnimatorClipInfo[] GetNextAnimatorClipInfo(int layerIndex = 0)
	{
		return null;
	}

	public void GetNextAnimatorClipInfo(int layerIndex, List<AnimatorClipInfo> clips)
	{
	}

	public int GetNextAnimatorClipInfoCount(int layerIndex = 0)
	{
		return 0;
	}
}
