using System;
using System.Collections.Generic;
using System.Reflection;
namespace GGT.Recovery.States {
 public static class RestoredAttributeQueriesCodex {
  const string T="Core.Utils.AttributeUtils";
  [Restores(T,"GetFieldsWithAttributes")]
  public static List<FieldInfo> Fields<A>(Type type)where A:Attribute{var result=new List<FieldInfo>();foreach(var field in type.GetFields((BindingFlags)28))foreach(var attribute in field.CustomAttributes)if(attribute.Constructor.DeclaringType==typeof(A))result.Add(field);return result;}
  [Restores(T,"GetPropertiesWithAttributes")]
  public static List<PropertyInfo> Properties<A>(Type type)where A:Attribute{var result=new List<PropertyInfo>();foreach(var property in type.GetProperties((BindingFlags)28))foreach(var attribute in property.CustomAttributes)if(attribute.Constructor.DeclaringType==typeof(A))result.Add(property);return result;}
  [Restores(T,"GetAttributes")]
  public static List<A> Attributes<A>(Type type,bool inherit)where A:Attribute{var result=new List<A>();foreach(var value in type.GetCustomAttributes(inherit)){var attribute=value as A;if(attribute!=null)result.Add(attribute);}return result;}
  [Restores(T,"GetAttribute")]
  public static A AttributeForType<A>(Type type)where A:Attribute{foreach(var value in type.GetCustomAttributes(false)){var attribute=value as A;if(attribute!=null)return attribute;}return null;}
  [Restores(T,"GetAttribute")]
  public static A AttributeForProvider<A>(ICustomAttributeProvider provider)where A:Attribute{if(provider==null)return null;foreach(var value in provider.GetCustomAttributes(false)){var attribute=value as A;if(attribute!=null)return attribute;}return null;}
 }
}
