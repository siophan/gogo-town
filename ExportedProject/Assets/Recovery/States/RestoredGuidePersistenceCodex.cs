using System.Collections.Generic;using Core.Guide;using Core.Serialization;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGuidePersistenceCodex {
 const string I="Core.Guide.GuideCollection/Instance",E="Core.Guide.GuideCollection/GuideEntry";
 [Restores(I,"Serialize")]public static void Serialize(GuideCollection.Instance self,Serializer a_serializer)=>a_serializer.SerializeClass(self);
 [Restores(I,"SerializeChild")]public static void Child(GuideCollection.Instance self,Serializer a_serializer)=>a_serializer.AddList(14,ref GuideCollection.Instance.__f_m_unlockedList(self),new List<UID>());
 [Restores(E,"Equals")]public static bool Equal(ref GuideCollection.GuideEntry self,GuideCollection.GuideEntry other)=>GuideCollection.GuideEntry.__f_m_id(ref self)==GuideCollection.GuideEntry.__f_m_id(ref other);
 [Restores(E,"Equals")]public static bool EqualObject(ref GuideCollection.GuideEntry self,object obj)=>obj is GuideCollection.GuideEntry other&&self.Equals(other);
 [Restores(E,"GetHashCode")]public static int Hash(ref GuideCollection.GuideEntry self){var data=UID.__f_m_data(ref GuideCollection.GuideEntry.__f_m_id(ref self));return data!=null&&data.Length==2?unchecked((int)data[0]^(int)(data[0]>>32)^(int)data[1]^(int)(data[1]>>32)):0;}
}}
