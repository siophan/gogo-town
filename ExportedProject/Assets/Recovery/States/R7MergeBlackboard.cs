using Core.Actors.Modules;
using Core.GameLogic;

namespace GGT.Recovery.States
{
    // Round 7 merge: BlackboardComponent lazy blackboard (struct component; fields ActorId +0, Source +8, m_blackboard +16).
    public static class R7MergeBlackboard
    {
        const string T = "Core.Actors.Modules.BlackboardComponent";

        [Restores(T, "get_Blackboard")]
        public static Blackboard.Instance get_Blackboard(ref BlackboardComponent self)
        {
            if (BlackboardComponent.__f_m_blackboard(ref self) == null)
                BlackboardComponent.__f_m_blackboard(ref self) = CreateBlackboard(ref self);
            return BlackboardComponent.__f_m_blackboard(ref self);
        }

        [Restores(T, "CreateBlackboard")]
        public static Blackboard.Instance CreateBlackboard(ref BlackboardComponent self)
        {
            Blackboard.Instance inst = Blackboard.Instance.Create();
            Blackboard.Instance.__f_m_source(inst) = self.Source;
            return inst;
        }

        // Native returns the instance to the pool but leaves m_blackboard set.
        [Restores(T, "Release")]
        public static void Release(ref BlackboardComponent self)
        {
            Blackboard.Instance bb = get_Blackboard(ref self);
            if (bb != null) bb.ReturnToPool();
        }
    }
}
