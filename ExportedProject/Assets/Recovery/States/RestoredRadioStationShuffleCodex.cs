using System.Collections.Generic;using Core.Audio;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredRadioStationShuffleCodex {
 [Restores("Radio","ShuffleStation")]public static void Shuffle(Radio self,RadioStationBase station,bool newSeed,Radio.RadioData data){int seed;if(newSeed)seed=Rando.global.Next();else{var seeds=Radio.__f_m_shuffleSeeds(self);seed=CollectionExtensions.GetValueOrDefault(seeds,station,Rando.global.Next());}Rando.transitory.Reinitialise(seed);data.Shuffle(seed);Radio.__f_m_shuffleSeeds(self)[station]=seed;}
}}
