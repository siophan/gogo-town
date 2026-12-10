using Core.GameData;
using Core.Networking;
using Core.Serialization;
using GameDataBaseType=Core.GameData.GameData;
namespace GGT.Recovery.States {
    // Native Core/GameData/GameData.txt. Split from manager lifecycle so published data classes
    // can use base UID/start/post/exit behavior while OnWorldInitialised stays staged.
    // Original-entry lifecycle tests and isolated Unity currency PostInit/exit have passed.
    public static class RestoredGameDataBaseCodex {
        const string D="Core.GameData.GameData";
        [Restores(D, "Serialize")]
        public static void DataSerialize(GameDataBaseType self, Serializer a_serializer) => a_serializer.SerializeClass(self);
        [Restores(D, "SerializeChild")]
        public static void DataSerializeChild(GameDataBaseType self, Serializer a_serializer) => self.UID.AddSerialize(a_serializer, 14);
        [Restores(D, "InitStartingData")]
        public static void InitStartingData(GameDataBaseType self, bool a_isNewGame, GameDataSetup.GameDataRef a_dataRef) {
            self.UID = a_dataRef.UID;
            self.InitStartingDataInternal(a_isNewGame, a_dataRef.StartingData);
        }
        [Restores(D, "PostInit")]
        public static void DataPostInit(GameDataBaseType self) {
            self.PostInitInternal();
            if (self is INetworkStatusHandler networking) networking.InitNetworking();
        }
        [Restores(D, "OnGameExit")]
        public static void DataExit(GameDataBaseType self) {
            if (self is INetworkStatusHandler networking) networking.DisposeNetworking();
        }

    }
}
