using Core.Player;using Core.Input.Wrapper;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredPlayerAppearanceQueriesCodex {
 [Restores("Core.Player.PlayerManager","GetCoopColours")]public static PlayerColourSO.PlayerColours Colours(PlayerManager self,int id){int index=unchecked(id-1);if(index<self.m_playerColourData.Colours.Length)return self.m_playerColourData.Colours[index];return default;}
 [Restores("Core.Player.PlayerManager","GetAvatar")]public static Texture2D Avatar(PlayerManager self,int id){if(id<1||id>4)return null;if(!self.m_players.TryGetValue(id,out var player))return self.GetCoopColours(id).FallbackImage;return self.GetAvatar(player);}
 [Restores("Core.Player.PlayerManager","GetAvatar")]public static Texture2D Avatar(PlayerManager self,PlayerWrapperBase player){if(!player)return null;if(player.m_identity.Avatar)return player.m_identity.Avatar;return self.GetCoopColours(player.ActorId).FallbackImage;}
}}
