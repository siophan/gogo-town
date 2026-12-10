using System;
using System.Collections.Generic;
using Core.UI.DataTable;
namespace GGT.Recovery.States {
    public static class RestoredDataTableSchemaCodex {
        const string S="Core.UI.DataTable.DataTableSchema`1";
        const string C=S+"/ColumnGetter`1";
        [Restores(S,".ctor")]
        public static void Construct<TContents>(DataTableSchema<TContents> self) where TContents:IDataTableContents {
            self.m_columnGetters=new Dictionary<int,object>();self.m_updateColumns=new Dictionary<int,float>();
        }
        [Restores(S,"get_ColumnCount")]
        public static int Count<TContents>(DataTableSchema<TContents> self) where TContents:IDataTableContents=>self.m_columnGetters.Count;
        [Restores(S,"ShouldUpdateOverTime")]
        public static bool Update<TContents>(DataTableSchema<TContents> self,int a_column,out float a_time) where TContents:IDataTableContents=>self.m_updateColumns.TryGetValue(a_column,out a_time);
        [Restores(S,"SetRowStateGetter")]
        public static void SetRow<TContents>(DataTableSchema<TContents> self,Func<TContents,int,bool> a_func) where TContents:IDataTableContents=>self.m_rowStateGetter=a_func;
        [Restores(S,"SetColumnGetter")]
        public static void SetColumn<TContents,TResult>(DataTableSchema<TContents> self,int a_column,Func<TContents,int,TResult> a_getter,float a_updateOverTime) where TContents:IDataTableContents {
            self.m_columnGetters[a_column]=new DataTableSchema<TContents>.ColumnGetter<TResult>(a_getter);
            self.m_updateColumns[a_column]=a_updateOverTime;
        }
        [Restores(S,"GetRowState")]
        public static bool Row<TContents>(DataTableSchema<TContents> self,IDataTableContents a_contents,int a_row) where TContents:IDataTableContents {
            if(self.m_rowStateGetter==null)return false;
            if(!(a_contents is TContents typed))throw new Exception(string.Format("Contents {0} is not of type {1}",a_contents,typeof(TContents)));
            return self.m_rowStateGetter(typed,a_row);
        }
        [Restores(S,"GetColumnValue")]
        public static T ColumnUntyped<TContents,T>(DataTableSchema<TContents> self,IDataTableContents a_contents,int a_row,int a_column) where TContents:IDataTableContents {
            if(!(a_contents is TContents typed))throw new Exception(string.Format("Contents {0} is not of type {1}",a_contents,typeof(TContents)));
            return self.GetColumnValue<T>(typed,a_row,a_column);
        }
        [Restores(S,"GetColumnValue")]
        public static T ColumnTyped<TContents,T>(DataTableSchema<TContents> self,TContents a_dataTableContents,int a_row,int a_column) where TContents:IDataTableContents {
            if(!self.m_columnGetters.TryGetValue(a_column,out var value))throw new ArgumentException(string.Format("No getter function defined for column {0}.",a_column));
            if(!(value is DataTableSchema<TContents>.IColumnGetter<T> getter))throw new InvalidCastException(string.Format("Column {0} is not of type {1}.",a_column,typeof(T)));
            return getter.GetValue(a_dataTableContents,a_row);
        }
        [Restores(C,".ctor")]
        public static void GetterCtor<TContents,T>(DataTableSchema<TContents>.ColumnGetter<T> self,Func<TContents,int,T> a_getterFunction) where TContents:IDataTableContents=>self.m_getterFunction=a_getterFunction;
        [Restores(C,"GetValue")]
        public static T GetterValue<TContents,T>(DataTableSchema<TContents>.ColumnGetter<T> self,TContents a_dataTableContents,int a_row) where TContents:IDataTableContents=>self.m_getterFunction(a_dataTableContents,a_row);
    }
}
