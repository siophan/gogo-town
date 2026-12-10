using Core.Actors.Types;
using Core.Input.Wrapper;
namespace GGT.Recovery.States {
 public static class RestoredPlayerIdentityQueriesCodex {
  [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule","Matches")]
  public static bool MatchesId(PlayerWrapperIdentityModule self,int actorId){return PlayerActorType.Component.Components.TryGet(actorId,out var component)&&self.Matches(component);}
  [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule","Matches")]
  public static bool MatchesComponent(PlayerWrapperIdentityModule self,PlayerActorType.Component component){return component.SerializationFilename==self.m_serializationFilename;}
  [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule","TryGetFilename")]
  public static bool Filename(PlayerWrapperIdentityModule self,out string filename){
   filename=string.Empty;
   if(string.IsNullOrEmpty(self.m_serializationFilename))return false;
   // Original binary boxes literal93, not the current save-format master version.
   filename=self.m_serializationFilename+string.Format(".player{0}",93);
   return true;
  }
 }
}
