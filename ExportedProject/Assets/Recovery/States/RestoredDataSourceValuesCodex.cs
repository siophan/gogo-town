using System;
using System.Collections.Generic;
using Core.Common.Data;
using Core.Common.Data.Types;
using Core.Serialization;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredDataSourceValuesCodex {
        const string D="Core.Common.Data.DataSourceValue`1/Data",R="Core.Common.Data.DataSource`1/Ref";
        [Restores("Core.Common.Data.GlobalDataCollection/Instance",".ctor")]
        public static void GlobalCtor(GlobalDataCollection.Instance self) {
            self.DataSourceCache=new Dictionary<UID,DataSource>();self.RuntimeCache=new Dictionary<UID,DataSource.IRuntimeCache>();self.RegisteredInstances=new Dictionary<UID,DataInstance>();
        }
        [Restores(D,"get_ID")]
        public static UID ID<T>(DataSourceValue<T>.Data self)=>DataSourceValue<T>.Data.__f_m_uid(self);
        [Restores(D,"set_ID")]
        public static void SetID<T>(DataSourceValue<T>.Data self,UID value)=>DataSourceValue<T>.Data.__f_m_uid(self)=value;
        [Restores(D,"get_DebugName")]
        public static string Name<T>(DataSourceValue<T>.Data self)=>self.Name;
        [Restores(D,"ToString")]
        public static string Format<T>(DataSourceValue<T>.Data self)=>self.Value.ToString();
        [Restores("Core.Common.Data.Types.BoolDataSource","GetInstanceType")]
        public static Type BoolType(BoolDataSource self)=>typeof(BoolDataSource);
        [Restores("Core.Common.Data.Types.IntDataSource","GetInstanceType")]
        public static Type IntType(IntDataSource self)=>typeof(IntDataInstance);
        [Restores("Core.Common.Data.Types.FloatDataSource","GetInstanceType")]
        public static Type FloatType(FloatDataSource self)=>typeof(FloatDataInstance);
        [Restores("Core.Common.Data.Types.StringDataSource","GetInstanceType")]
        public static Type StringType(StringDataSource self)=>typeof(StringDataInstance);
        [Restores(R,".ctor")]
        public static void Construct<T>(ref DataSource<T>.Ref self,UID collection,UID item)where T:IData {self.CollectionId=collection;self.ItemId=item;self.Name=string.Empty;}
        [Restores(R,".ctor")]
        public static void ConstructText<T>(ref DataSource<T>.Ref self,string collection,string item)where T:IData {self.CollectionId=UID.Create(collection);self.ItemId=UID.Create(item);self.Name=string.Empty;}
        [Restores(R,"FromUnityGUID")]
        public static DataSource<T>.Ref FromUnity<T>(string collection,string item)where T:IData {DataSource<T>.Ref result=default;result.CollectionId=UID.CreateFromUnityGUID(collection);result.ItemId=UID.CreateFromUnityGUID(item);result.Name=string.Empty;return result;}
        [Restores(R,"get_DebugName")]
        public static string DebugName<T>(ref DataSource<T>.Ref self)where T:IData=>self.Name;
        [Restores(R,"get_HasValue")]
        public static bool HasValue<T>(ref DataSource<T>.Ref self)where T:IData=>self.CollectionId.IsValid()&&self.ItemId.IsValid();
        [Restores(R,"Equals")]
        public static bool TypedEquals<T>(ref DataSource<T>.Ref self,DataSource<T>.Ref other)where T:IData=>self.CollectionId==other.CollectionId&&self.ItemId.Equals(other.ItemId);
        [Restores(R,"Equals")]
        public static bool ObjectEquals<T>(ref DataSource<T>.Ref self,object obj)where T:IData=>obj is DataSource<T>.Ref other&&object.Equals(self.Name,other.Name)&&object.Equals(self.CollectionId,other.CollectionId)&&object.Equals(self.ItemId,other.ItemId);
        [Restores(R,"GetHashCode")]
        public static int Hash<T>(ref DataSource<T>.Ref self)where T:IData=>HashCode.Combine(self.CollectionId,self.ItemId);
        [Restores(R,"Serialize")]
        public static void Serialize<T>(ref DataSource<T>.Ref self,Serializer serializer)where T:IData=>serializer.SerializeStruct(ref self);
        [Restores(R,"SerializeChild")]
        public static void Child<T>(ref DataSource<T>.Ref self,Serializer serializer)where T:IData {self.CollectionId.AddSerialize(serializer,14);self.ItemId.AddSerialize(serializer,14);}
    }
}
