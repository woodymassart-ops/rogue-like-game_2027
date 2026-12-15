using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{
    [Serializable]
    public sealed class SkillEffectData
    {
        [field: SerializeField] public EffectKind Kind { get; private set; }
        [field: SerializeField] public EffectScope Scope { get; private set; }
        [field: SerializeField] public int Percent { get; private set; }
        [field: SerializeField] public int Flat { get; private set; }
        [field: SerializeField] public UnitData SummonUnit { get; private set; }

        [SerializeField] private int _count, _stars, _durationTicks;
        [SerializeField] private SummonPlacement _placement;
        [SerializeField] private bool _countsForVictory;

        public SkillEffectData(EffectKind kind, int flat = 0, int percent = 0,
            EffectScope scope = EffectScope.Targets, UnitData summonUnit = null,
            int count = 1, int stars = 1, SummonPlacement placement = SummonPlacement.NearCaster, bool victory = false,
            int durationTicks = 0)
        {
            Kind = kind;
            Flat = flat;
            Percent = percent;
            Scope = kind == EffectKind.Summon ? EffectScope.Self : scope;
            SummonUnit = summonUnit;
            _count = count;
            _stars = stars;
            _placement = placement;
            _countsForVictory = victory;
            _durationTicks = durationTicks;
        }

        internal void Check(string id, List<string> errors, HashSet<GameEntry> path)
        {
            if (Kind == EffectKind.FrostWard || !Enum.IsDefined(typeof(EffectKind), Kind) || !Enum.IsDefined(typeof(EffectScope), Scope))
                errors.Add($"{id} : type ou portée d’effet inconnu.");
            if ((Flat < 0 && Kind != EffectKind.ArmorBuff) || Percent < 0) errors.Add($"{id} : valeur d’effet négative.");
            if (_durationTicks < 0 || (_durationTicks != 0 && Kind != EffectKind.ArmorBuff))
                errors.Add($"{id} : durée de bonus d’armure invalide.");
            if (Kind >= EffectKind.Poison && Kind <= EffectKind.Freeze && (Flat <= 0 || _count <= 0))
                errors.Add($"{id} : montant et durée en actions doivent être positifs.");
            if (Kind == EffectKind.Stun && Flat <= 0) errors.Add($"{id} : durée d’étourdissement non positive.");
            if (Kind == EffectKind.ManaSteal && Scope != EffectScope.Targets)
                errors.Add($"{id} : le vol de mana doit viser les cibles.");
            if (Percent != 0 && Kind != EffectKind.Damage && Kind != EffectKind.Heal && Kind != EffectKind.Shield)
                errors.Add($"{id} : pourcentage incompatible avec cet effet.");
            if ((Kind == EffectKind.SwapRows || Kind == EffectKind.Summon) && Flat != 0)
                errors.Add($"{id} : cet effet ne prend pas de montant.");
            if (Kind == EffectKind.Summon)
            {
                if (Scope != EffectScope.Self || SummonUnit == null) errors.Add($"{id} : invocation invalide.");
                else SummonUnit.Check(errors, path);
            }
            else if (SummonUnit != null) errors.Add($"{id} : invocation inattendue.");
        }

        public SkillEffect ToDefinition() => Kind switch
        {
            EffectKind.Damage => SkillEffect.Damage(Percent, Flat, Scope),
            EffectKind.Heal => SkillEffect.Heal(Percent, Flat, Scope),
            EffectKind.Shield => SkillEffect.Shield(Percent, Flat, Scope),
            EffectKind.NegateNextHit => SkillEffect.NegateNextHit(scope: Scope),
            EffectKind.NegateNextUltimate => SkillEffect.NegateNextUltimate(Scope),
            EffectKind.Stealth => SkillEffect.Stealth(Flat, Scope),
            EffectKind.Taunt => SkillEffect.Taunt(Flat, Scope),
            EffectKind.Charm => SkillEffect.Charm(Flat, Scope),
            EffectKind.Stun => SkillEffect.Stun(Flat, Scope),
            EffectKind.ManaGain => SkillEffect.ManaGain(Flat, Scope),
            EffectKind.ManaSteal => SkillEffect.ManaSteal(Flat),
            EffectKind.ManaDrain => SkillEffect.ManaDrain(Flat, Scope),
            EffectKind.SwapRows => SkillEffect.SwapRows(Scope),
            EffectKind.Summon => SkillEffect.Summon(Gameplay.Run.RunEngine.AtStars(
                SummonUnit.ToDefinition(), Math.Max(1, _stars)), Math.Max(1, _count), _placement, _countsForVictory),
            EffectKind.ArmorBuff => SkillEffect.ArmorBuff(Flat, _durationTicks, Scope),
            EffectKind.AttackBuff => SkillEffect.AttackBuff(Flat, scope: Scope),
            >= EffectKind.Poison and <= EffectKind.Freeze => SkillEffect.Lasting(Kind, Flat, _count, Scope),
            _ => throw new InvalidOperationException("Effet inconnu.")
        };
    }
}
