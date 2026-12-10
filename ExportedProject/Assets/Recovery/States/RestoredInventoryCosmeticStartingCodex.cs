using System;
using System.Linq;
using Core.Colours;
using Core.Actors.Dockable;
using Core.GameData.Data;
using Core.Level;
using Core.Mascot;
using Core.Sandbox;
using GD=Core.GameData.GameData;

namespace GGT.Recovery.States {
    // Native starting-data loops preserve loaded-game grants, null-array exceptions and order.
    // SandboxModeHelper's story-flag resolver is still a separate dependency, never hard-coded here.
    public static class RestoredInventoryCosmeticStartingCodex {
        const string Emotes="Core.GameData.Data.GameData_Inventory_Emotes";
        const string Terrain="Core.GameData.Data.GameData_Inventory_Terrain";
        const string Mascot="Core.GameData.Data.GameData_Inventory_MascotClothing";
        const string Wallpaper="Core.Colours.GameData_Inventory_Wallpapers";
        [Restores(Emotes,"GetStartingData")]
        public static GD.IStartingData EmoteStarting()=>default(GameData_Inventory_Emotes.StartingData);
        [Restores(Emotes,"InitStartingDataInternal")]
        public static void EmoteInit(GameData_Inventory_Emotes self,bool a_isNewGame,GD.IStartingData a_data) {
            if(a_data is GameData_Inventory_Emotes.StartingData data)
                foreach(var item in data.StartingInventory)self.AddNonSerializedStartingValue(item,-1);
        }
        [Restores(Wallpaper,"GetStartingData")]
        public static GD.IStartingData WallpaperStarting()=>default(GameData_Inventory_Wallpapers.StartingData);
        [Restores(Wallpaper,"InitStartingDataInternal")]
        public static void WallpaperInit(GameData_Inventory_Wallpapers self,bool a_isNewGame,GD.IStartingData a_data) {
            if(a_data is GameData_Inventory_Wallpapers.StartingData data)
                foreach(var item in data.StartingInventory)self.AddNonSerializedStartingValue(item,-1);
        }
        [Restores(Terrain,"GetStartingData")]
        public static GD.IStartingData TerrainStarting()=>default(GameData_Inventory_Terrain.StartingData);
        [Restores(Terrain,"GetStartingInventory")]
        public static TerrainType[] TerrainInventory(GD.IStartingData a_data)=>a_data is GameData_Inventory_Terrain.StartingData data?data.InitialDiscoveries:null;
        [Restores(Terrain,"InitStartingDataInternal")]
        public static void TerrainInit(GameData_Inventory_Terrain self,bool a_isNewGame,GD.IStartingData a_data) {
            if(!(a_data is GameData_Inventory_Terrain.StartingData data))return;
            var initial=data.InitialDiscoveries;
            foreach(var item in initial)self.AddNonSerializedStartingValue(item,-1);
            // Native grants explicit starting tiles even when hidden, then adds only extra visible tiles in sandbox.
            if(SandboxModeHelper.IsSandboxMode)self.UnlockAll(item=>!initial.Contains(item)&&item.m_appearsInInventory);
        }
        [Restores(Mascot,"GetStartingData")]
        public static GD.IStartingData MascotStarting()=>default(GameData_Inventory_MascotClothing.StartingData);
        [Restores(Mascot,"GetStartingInventory")]
        public static MascotElementSO[] MascotInventory(GD.IStartingData a_data)=>a_data is GameData_Inventory_MascotClothing.StartingData data?data.InitialDiscoveries:null;
        [Restores(Mascot,"InitStartingDataInternal")]
        public static void MascotInit(GameData_Inventory_MascotClothing self,bool a_isNewGame,GD.IStartingData a_data) {
            // Unlike Terrain, native sandbox dispatch precedes even the starting-data type check.
            if(SandboxModeHelper.IsSandboxMode){self.UnlockAll(item=>{if((object)item==null)throw new NullReferenceException();return true;});return;}
            if(a_data is GameData_Inventory_MascotClothing.StartingData data)
                foreach(var item in data.InitialDiscoveries)self.AddNonSerializedStartingValue(item,-1);
        }
        [Restores("Core.Actors.Dockable.GameData_Dockable_Inventory","InitStartingDataInternal")]
        public static void DockableInit(GameData_Dockable_Inventory self,bool a_isNewGame,GD.IStartingData a_data) {
            if(SandboxModeHelper.IsSandboxMode)self.UnlockAll(item=>!item.m_isHiddenContent);
        }
    }
}
