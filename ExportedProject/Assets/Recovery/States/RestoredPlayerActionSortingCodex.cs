using Core.Actors.Actions;

namespace GGT.Recovery.States
{
    // ActionsSorting native 0x180EA6320..0x180EA65F7. Descending integer/float
    // comparisons use CompareTo (including its native NaN ordering), never subtraction.
    public static class RestoredPlayerActionSortingCodex
    {
        [Restores("Core.Actors.Actions.ActionsSorting", "ArchetypePriority")]
        public static int Archetypes(ActionArchetype a, ActionArchetype b)
        {
            return b.Definition.PlayerPriority.CompareTo(a.Definition.PlayerPriority);
        }

        [Restores("Core.Actors.Actions.ActionsSorting", "ArchetypePriority")]
        public static int Actions(PotentialAction a, PotentialAction b)
        {
            var left = a.Archetype;
            var right = b.Archetype;
            return right.Definition.PlayerPriority.CompareTo(left.Definition.PlayerPriority);
        }

        [Restores("Core.Actors.Actions.ActionsSorting", "PotentialPriority")]
        public static int Potential(PotentialAction a, PotentialAction b)
        {
            var left = a.Archetype;
            var right = b.Archetype;
            int order = right.Definition.PlayerPriority.CompareTo(left.Definition.PlayerPriority);
            if (order != 0) return order;
            float leftScore = PotentialAction.TryGetBestPosition(PotentialAction.__f_m_validActionPositions(a), out var leftPosition) ? leftPosition.Score : 0f;
            float rightScore = PotentialAction.TryGetBestPosition(PotentialAction.__f_m_validActionPositions(b), out var rightPosition) ? rightPosition.Score : 0f;
            return rightScore.CompareTo(leftScore);
        }

        [Restores("Core.Actors.Actions.ActionsSorting", "CheckValid")]
        public static bool Valid(bool a, bool b, out int order)
        {
            order = 0;
            if (a == b) return true;
            order = 1;
            return false;
        }
    }
}
