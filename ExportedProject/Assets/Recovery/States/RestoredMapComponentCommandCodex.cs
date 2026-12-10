using Core.Actors;using Core.Commands;using Core.Serialization;using Core.Types;
namespace GGT.Recovery.States {public static class RestoredMapComponentCommandCodex {
 const string T="Core.Commands.ComponentCommandBase`1";
 [Restores(T,"ValidateInternal")]
 public static bool Validate<TComponent>(ComponentCommandBase<TComponent> self) where TComponent:IActorComponent {var component=ComponentCache.Get<TComponent>();return component.TryGet(self.PlayerId);}
 [Restores(T,"SerializeInternal")]
 public static void Write<TComponent>(ComponentCommandBase<TComponent> self,ref SerializerNetworkWrite a_writer)where TComponent:IActorComponent {var component=ComponentCache.Get<TComponent>();component.TryGet(self.PlayerId);a_writer.SerializeStruct(ref component);}
 [Restores(T,"DeserializeMessageInternal")]
 public static void Read<TComponent>(ComponentCommandBase<TComponent> self,ref SerializerNetworkRead a_reader)where TComponent:IActorComponent {var component=ComponentCache.Get<TComponent>();component.TryGet(self.PlayerId);a_reader.SerializeStruct(ref component);component.Commit(true);}
}}
