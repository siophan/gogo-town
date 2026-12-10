using System;
using System.Collections.Generic;
using System.Linq;
using Core.Assets;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Grid=Core.Grids.GridManager.Grid;
using Level=Core.Level.LevelData.Level;

namespace GGT.Recovery.States
{
    public static class RestoredGridManagerSaveCodex
    {
        const string Manager="Core.Grids.GridManager";

        [Restores(Manager,"Serialize")]
        public static void SerializeManager(GridManager self,Serializer serializer)
        {
            var levels=self.m_grids.Keys.ToList();
            serializer.AddChildList(14,ref levels,new List<Level>());
            if(serializer.IsReading) self.LinkLevels(levels);
            int count=self.m_grids.Count;
            serializer.AddInt(14,ref count,0);
            if(serializer.IsReading)
            {
                for(int i=0;i<count;i++)
                {
                    var level=default(Level);
                    level.Serialize(serializer);
                    if(self.m_grids.TryGetValue(level,out var grid)) grid.Serialize(serializer);
                }
            }
            else
            {
                foreach(var pair in self.m_grids)
                {
                    var level=pair.Key;
                    level.Serialize(serializer);
                    pair.Value.Serialize(serializer);
                }
            }
        }

        [Restores(Manager,"LinkLevels")]
        public static void Link(GridManager self,List<Level> levels)
        {
            PathFindingManager.CancelAllRequests();
            var linked=new Dictionary<Level,Grid>();
            foreach(var level in levels)
            {
                if(!self.GetGridForStaticLevel(level,out var prior))
                    throw new SystemException(string.Format("Unable to find static level for {0}",level));
                linked[level]=self.m_grids[prior];
                self.m_grids.Remove(prior);
            }
            foreach(var pair in self.m_grids) self.m_newGrids[pair.Key]=pair.Value;
            self.m_grids=linked;
            for(int i=0;i<self.m_indexToGrid.Length;i++) self.m_indexToGrid[i]=null;
            foreach(var pair in self.m_grids) self.m_indexToGrid[pair.Key.LevelIndex]=pair.Value;
            if(MaintenanceSystem.Instance!=null)
            {
                MaintenanceSystem.Instance.Clear();
                foreach(var pair in self.m_grids) MaintenanceSystem.Instance.AddGrid(pair.Value);
            }
        }

        [Restores(Manager,"GetGridForStaticLevel")]
        public static bool ResolveStatic(GridManager self,Level level,out Level prior)
        {
            foreach(var pair in self.m_grids)
            {
                if(pair.Key==level)
                {
                    prior=pair.Key;
                    return true;
                }
            }
            var asset=SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(level.LevelIndex,null);
            if(asset)
            {
                prior=self.CreateGrid(asset,-1,false,true).Item1;
                return true;
            }
            prior=default;
            return false;
        }

        [Restores(Manager+"/Grid","Serialize")]
        public static void SerializeGrid(Grid self,Serializer serializer) => serializer.SerializeClass(self);

        [Restores(Manager+"/Grid","SerializeChild")]
        public static void SerializeTerrain(Grid self,Serializer serializer)
        {
            if(serializer.IsNetworking && serializer.IsReading) Grid.__f_m_terrainOverrides(self)?.Clear();
            serializer.AddDictionary(14,ref Grid.__f_m_terrainOverrides(self),new Dictionary<int,TerrainType>(),Terrain);
        }

        static void Terrain(ref int cell,ref TerrainType type,Serializer serializer)
        {
            serializer.AddInt(14,ref cell,0);
            serializer.AddSO(14,ref type,null);
        }
    }
}
