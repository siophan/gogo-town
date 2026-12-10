using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Cameras;
using Core.Common;
using Core.Grids;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Sim.Systems;
using Core.Visuals;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/PFXHelper.txt, PFXHelper_NestedType__SpawnPFX_d__6.txt.
    public static class R7StoryDepsPfx
    {
        const string PFX = "Core.Visuals.PFXHelper";

        [Restores(PFX, ".cctor")]
        public static void Pfx_Cctor()
        {
            PFXHelper.__f_s_message() = new NetworkMessage_SpawnPFX();
            PFXHelper.__f_s_handleCache() = new Dictionary<object, AsyncOperationHandle<GameObject>>();
        }

        [Restores(PFX, "Network_OnTrigger")]
        public static void Pfx_Network_OnTrigger(NetworkMessage_SpawnPFX a_obj)
        {
            switch (a_obj.Mode)
            {
                case NetworkMessage_SpawnPFX.EMode.Actor:
                    PFXHelper.TriggerAtActorPosition(a_obj.Asset, a_obj.TargetId, a_obj.Position, a_obj.BindTag);
                    return;
                case NetworkMessage_SpawnPFX.EMode.Grid:
                    PFXHelper.TriggerAtGridPosition(a_obj.Asset, a_obj.Grid, a_obj.Position, true);
                    return;
                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }

        [Restores(PFX, "TriggerAtGridPosition")]
        public static void Pfx_TriggerAtGridPosition(AssetReference a_asset, GridManager.Grid a_grid, Vector3 a_gridPos, bool a_sendNetworkMsg)
        {
            if (a_asset == null || !a_asset.RuntimeKeyIsValid()) return;
            if (a_sendNetworkMsg && NetworkState.IsOnlineCoopHost)
            {
                // NetworkMessage_SpawnPFX.Set(asset, grid, pos) inlined natively
                NetworkMessage_SpawnPFX msg = PFXHelper.__f_s_message();
                msg.Mode = NetworkMessage_SpawnPFX.EMode.Grid;
                msg.Asset = a_asset;
                msg.Grid = a_grid;
                msg.Position = a_gridPos;
                NetworkMessage.SendMessage(NetworkMessage.MessageType.SPAWN_PFX, ((INetworkMessage)PFXHelper.__f_s_message()).Serialize(), false);
            }
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            if (!visuals.IsActiveLevel(Grid2D.__f_m_level(a_grid))) return;
            CameraManager cameras = SingletonManager<CameraManager>.Instance;
            if (!a_grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(a_gridPos.x), Mathf.FloorToInt(a_gridPos.z)), out GridCell cell)) return;
            if (!cameras.GridIndexVisible(GridCell.__bf_Index(ref cell))) return;
            Vector3 world = a_grid.GridToUnityWorldSpace(a_gridPos);
            PFXHelper.SpawnPFX(a_asset, world);
        }

        [Restores(PFX, "TriggerAtActorPosition")]
        public static void Pfx_TriggerAtActorPosition(AssetReference a_asset, int a_targetId, Vector3 a_localOffset, Tag a_bindTag)
        {
            if (a_asset == null || !a_asset.RuntimeKeyIsValid()) return;
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_targetId, true)) return;
            if (NetworkState.IsOnlineCoopHost)
            {
                // NetworkMessage_SpawnPFX.Set(asset, targetId, pos, tag) inlined natively
                NetworkMessage_SpawnPFX msg = PFXHelper.__f_s_message();
                msg.Mode = NetworkMessage_SpawnPFX.EMode.Actor;
                msg.TargetId = a_targetId;
                msg.Asset = a_asset;
                msg.Position = a_localOffset;
                msg.BindTag = a_bindTag;
                NetworkMessage.SendMessage(NetworkMessage.MessageType.SPAWN_PFX, ((INetworkMessage)PFXHelper.__f_s_message()).Serialize(), false);
            }
            Vector3 position;
            if (!PFXHelper.TryGetActorVisualFXPosition(a_targetId, a_localOffset, out Vector3 fxPos, a_bindTag))
            {
                PositionModule.Component comp = PositionModule.Component.Components.Get(a_targetId);
                if (!SingletonManager<CameraManager>.Instance.PositionVisible(PositionModule.Component.__f_m_levelPosition(ref comp))) return;
                position = comp.UnityWorldPosition;
            }
            else
            {
                position = fxPos;
            }
            PFXHelper.SpawnPFX(a_asset, position);
        }

        // approx: C# async method in place of the native <SpawnPFX>d__6 state machine (same awaits and branches).
        [Restores(PFX, "SpawnPFX")]
        public static async void Pfx_SpawnPFX(AssetReference a_asset, Vector3 a_worldSpacePosition)
        {
            object key = a_asset.RuntimeKey;
            if (!PFXHelper.__f_s_handleCache().TryGetValue(key, out AsyncOperationHandle<GameObject> handle))
            {
#if UNITY_EDITOR
                try
                {
                    var prefab = ExportedAssets.Load<GameObject>(a_asset);
                    handle = Addressables.ResourceManager.CreateCompletedOperationWithException(prefab, null);
                }
                catch (System.Exception error)
                {
                    handle = Addressables.ResourceManager.CreateCompletedOperationWithException<GameObject>(null, error);
                }
#else
                handle = Addressables.LoadAssetAsync<GameObject>((object)a_asset);
#endif
                PFXHelper.__f_s_handleCache()[key] = handle;
            }
            await handle.Task;
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                GameObject prefab = handle.Result;
                GenericPooling.GetParticleObjectFromPool(prefab, a_worldSpacePosition, Quaternion.identity, true, 1);
            }
            else
            {
                if (PFXHelper.__f_s_handleCache().TryGetValue(key, out AsyncOperationHandle<GameObject> cached) && cached.Equals(handle))
                    PFXHelper.__f_s_handleCache().Remove(key);
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }

        [Restores(PFX, "ClearCache")]
        public static void Pfx_ClearCache()
        {
            foreach (AsyncOperationHandle<GameObject> handle in PFXHelper.__f_s_handleCache().Values)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
            PFXHelper.__f_s_handleCache().Clear();
        }
    }
}
