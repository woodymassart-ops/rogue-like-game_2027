using System;
using System.Collections.Generic;

namespace RogueLikeGame.Gameplay.Combat
{
    /// <summary>
    /// Empreinte FNV-1a 64 bits d'un journal de combat, pour vérifier le déterminisme (tests, coop).
    /// Chaque événement est haché champ par champ, octets en petit-boutiste, dans cet ordre :
    /// Type, ActionIndex, Time (8 octets), Actor, Target, Value, Value2, Value3, Flags.
    /// </summary>
    public static class CombatFingerprint
    {
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public static ulong Compute(IReadOnlyList<CombatEvent> events)
        {
            if (events == null)
                throw new ArgumentNullException(nameof(events));

            ulong hash = FnvOffset;
            for (int i = 0; i < events.Count; i++)
            {
                CombatEvent e = events[i];
                hash = Mix(hash, (int)e.Type);
                hash = Mix(hash, e.ActionIndex);
                hash = Mix(hash, unchecked((int)e.Time));
                hash = Mix(hash, unchecked((int)(e.Time >> 32)));
                hash = Mix(hash, e.Actor);
                hash = Mix(hash, e.Target);
                hash = Mix(hash, e.Value);
                hash = Mix(hash, e.Value2);
                hash = Mix(hash, e.Value3);
                hash = Mix(hash, e.Flags);
            }

            return hash;
        }

        private static ulong Mix(ulong hash, int value)
        {
            unchecked
            {
                uint bits = (uint)value;
                for (int shift = 0; shift < 32; shift += 8)
                    hash = (hash ^ ((bits >> shift) & 0xFFu)) * FnvPrime;
            }

            return hash;
        }
    }
}
