using Core.Actors;
using Core.Collectables;
using Core.Currency;
using Core.Data;
namespace GGT.Recovery.States {
    public static class RestoredCollectableTypeQueryCodex {
        [Restores("Core.Collectables.CollectableSystem","GetActorTypeForCollectable")]
        public static ActorType GetActorType(ICollectable a_collectable) {
            var vars=GlobalVariableManager.Get<GlobalVars_Actors>();
            var actual=a_collectable.GetType();
            if(a_collectable is CurrencyType currency)
                return currency.CollectableType!=null?currency.CollectableType:vars.Collectable_Generic;
            foreach(var mapping in vars.CollectableMappings)
                foreach(var reference in mapping.Types) {
                    var declared=TypeRef.__f_m_type(reference);
                    // Native vslot23 @680 is declared.IsSubclassOf(actual), intentionally this direction.
                    if(declared==actual||declared.IsSubclassOf(actual))return mapping.ActorType;
                }
            return vars.Collectable_Generic;
        }
    }
}
