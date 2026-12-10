using Core.GameData;using Core.GameData.Data;
namespace GGT.Recovery.States {public static class RestoredCoinsAffordCodex {
 [Restores("Core.GameData.Data.GameData_Coins","CanAfford")]public static bool CanAfford(int value)=>!GameDataManager.Instance.TryGetData<GameData_Coins>(out var data)||GameData_Currency.__f_m_amount(data)>=value;
}}
