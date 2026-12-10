using System;
using System.Collections.Generic;
using Core.GameData;

namespace GGT.Recovery.States {
    // Native evidence: Recovery/native-analysis/IsilDump/DWC.Core/Core/GameData/GameDataManager.txt.
    // Only collection construction/access and lookup are restored here. Population during world
    // initialisation and save loading remains the responsibility of the original lifecycle methods.
    public static class RestoredGameDataLookupCodex {
        const string Manager = "Core.GameData.GameDataManager";

        // Native .ctor creates List<GameData> at field offset 0xB8 before the base call.
        // Typed.BindAttributed retains the dummy constructor's base call; the helper sets the field.
        [Restores(Manager, ".ctor")]
        public static void Construct(GameDataManager self) {
            self.m_gameData = new List<GameData>();
        }

        [Restores(Manager, "get_GameData")]
        public static List<GameData> GetGameData(GameDataManager self) => self.m_gameData;

        // 0x181148F40: enumerate in order, isinst T, return the first non-null cast.
        [Restores(Manager, "TryGetData")]
        public static bool TryGetData<T>(GameDataManager self, out T a_data) where T : GameData {
            foreach (var item in self.m_gameData) {
                if (item is T typed) {
                    a_data = typed;
                    return true;
                }
            }
            a_data = null;
            return false;
        }

        // 0x181149110: first isinst T, then compare the requested Type with item.GetType().
        // The virtual call is System.Type slot 23 @ 0x2A8 = IsSubclassOf, with requested
        // Type as receiver. Preserve that direction, including a null requested Type throwing
        // only once an item passes the T test. This is intentionally not IsAssignableFrom.
        [Restores(Manager, "TryGetData")]
        public static bool TryGetData<T>(GameDataManager self, Type a_type, out T a_data) where T : GameData {
            foreach (var item in self.m_gameData) {
                if (item is T typed) {
                    var itemType = item.GetType();
                    if (a_type == itemType || a_type.IsSubclassOf(itemType)) {
                        a_data = typed;
                        return true;
                    }
                }
            }
            a_data = null;
            return false;
        }
    }
}
