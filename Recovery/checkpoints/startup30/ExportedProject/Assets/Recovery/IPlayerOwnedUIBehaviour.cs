// Original game adds this contract to its customized UnityEngine.UI assembly.
// Stock UGUI does not contain it. DWC.Core's reference is redirected to this equivalent contract.
namespace UnityEngine.EventSystems
{
    public interface IPlayerOwnedUIBehaviour { int PlayerId { get; } }
}
