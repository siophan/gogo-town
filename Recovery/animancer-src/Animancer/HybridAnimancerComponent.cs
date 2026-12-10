using System.Collections.Generic;
using UnityEngine;

namespace Animancer;

[AddComponentMenu("Animancer/Hybrid Animancer Component")]
[HelpURL("https://kybernetik.com.au/animancer/api/Animancer/HybridAnimancerComponent")]
public class HybridAnimancerComponent : NamedAnimancerComponent
{
	[SerializeField]
	[Tooltip("The main Animator Controller that this object will play")]
	private ControllerTransition _Controller;

	public ref ControllerTransition Controller
	{
		get
		{
			throw null;
		}
	}

	protected override void OnEnable()
	{
	}

	public override void GatherAnimationClips(ICollection<AnimationClip> clips)
	{
	}

	public ControllerState PlayController()
	{
		return null;
	}

	public void CrossFade(int stateNameHash, float fadeDuration = -1f, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
	}

	public AnimancerState CrossFade(string stateName, float fadeDuration = -1f, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
		return null;
	}

	public void CrossFadeInFixedTime(int stateNameHash, float fadeDuration = -1f, int layer = -1, float fixedTime = 0f)
	{
	}

	public AnimancerState CrossFadeInFixedTime(string stateName, float fadeDuration = -1f, int layer = -1, float fixedTime = 0f)
	{
		return null;
	}

	public void Play(int stateNameHash, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
	}

	public AnimancerState Play(string stateName, int layer = -1, float normalizedTime = float.NegativeInfinity)
	{
		return null;
	}

	public void PlayInFixedTime(int stateNameHash, int layer = -1, float fixedTime = 0f)
	{
	}

	public AnimancerState PlayInFixedTime(string stateName, int layer = -1, float fixedTime = 0f)
	{
		return null;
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
