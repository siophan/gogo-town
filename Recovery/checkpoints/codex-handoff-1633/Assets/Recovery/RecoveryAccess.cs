using System;
using System.Linq;
using System.Reflection;
namespace GGT.Recovery {
    internal static class R {
        internal const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        internal static Type Type(string name)=>System.Type.GetType(name+", DWC.Core",true);
        internal static FieldInfo Field(Type type,string name) {for(;type!=null;type=type.BaseType){var f=type.GetField(name,All|BindingFlags.DeclaredOnly);if(f!=null)return f;}return null;}
        internal static object Get(object obj,string name)=>Field(obj is Type t?t:obj.GetType(),name)?.GetValue(obj is Type?null:obj);
        internal static void Set(object obj,string name,object value) {var f=Field(obj is Type t?t:obj.GetType(),name)??throw new MissingFieldException(name);f.SetValue(obj is Type?null:obj,value);}
        internal static object Ensure(object obj,string name) {var v=Get(obj,name);if(v!=null)return v;var f=Field(obj is Type t?t:obj.GetType(),name);v=Activator.CreateInstance(f.FieldType);Set(obj,name,v);return v;}
        internal static object Call(object obj,string name,params object[] args) {var t=obj is Type ty?ty:obj.GetType();var m=t.GetMethods(All).First(x=>x.Name==name&&!x.ContainsGenericParameters&&x.GetParameters().Length==args.Length);return m.Invoke(obj is Type?null:obj,args);}
        internal static bool Flag(object obj,string name)=>Get(obj,name) is bool v&&v;
    }
}
