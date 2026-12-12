using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Combat;

namespace RogueLikeGame.EditorTools
{
    public sealed class BalanceTeam
    {
        public sealed class Cell
        {
            public string Id { get; set; }
            public int Stars { get; set; } = 1;
        }

        private readonly Dictionary<(CombatSide, BoardRow, int), Cell> _cells =
            new Dictionary<(CombatSide, BoardRow, int), Cell>();

        public Cell At(CombatSide side, BoardRow row, int column)
        {
            var key = (side, row, column);
            if (!_cells.TryGetValue(key, out var cell)) _cells[key] = cell = new Cell();
            return cell;
        }

        public static BalanceTeam Manor(int round)
        {
            var team = new BalanceTeam();
            void Row(CombatSide side, BoardRow row, params string[] ids)
            {
                for (int i = 0; i < ids.Length; i++)
                    team.At(side, row, i).Id = ids[i];
            }

            Row(CombatSide.Player, BoardRow.Front, "thierry", "auron", "haraald", "objet-anime");
            Row(CombatSide.Player, BoardRow.Back, null, "dorchadas", "crocs");
            foreach (var cell in PrototypeManor.Wave(round))
            {
                var target = team.At(CombatSide.Enemy, cell.row, cell.column);
                target.Id = cell.id;
                target.Stars = cell.stars;
            }
            return team;
        }

        public List<UnitPlacement> Build(GameDatabase database)
        {
            var errors = database.Validate();
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            var placements = new List<UnitPlacement>();
            foreach (var pair in _cells.OrderBy(x => x.Key))
            {
                var (side, row, column) = pair.Key;
                var cell = pair.Value;
                if (cell.Id == null) continue;
                if (column < 0 || column >= database.Settings.Columns)
                    throw new InvalidOperationException("Nombre de colonnes insuffisant pour cette composition.");
                if (!(database.FindById(cell.Id) is UnitData data))
                    throw new InvalidOperationException($"Unité absente de la base « {cell.Id} ».");
                placements.Add(new UnitPlacement(Promote(data.ToDefinition(), cell.Stars), side, row, column));
            }
            if (placements.Select(p => p.Side).Distinct().Count() != 2)
                throw new InvalidOperationException("Choisissez au moins une unité par camp.");
            return placements;
        }

        // BALANCE §1.6. Les pourcentages utilisent déjà l'attaque augmentée.
        private static UnitDefinition Promote(UnitDefinition unit, int stars)
        {
            if (stars == 1) return unit;
            if (stars < 2 || stars > 3) throw new ArgumentOutOfRangeException(nameof(stars));
            int factor = 1 << (stars - 1);
            SkillEffect Scale(SkillEffect e)
            {
                switch (e.Kind)
                {
                    case EffectKind.Damage: return SkillEffect.Damage(e.Percent, checked(e.Flat * factor), e.Scope);
                    case EffectKind.Heal: return SkillEffect.Heal(e.Percent, checked(e.Flat * factor), e.Scope);
                    case EffectKind.Shield: return SkillEffect.Shield(e.Percent, checked(e.Flat * factor), e.Scope);
                    case EffectKind.Stun: return SkillEffect.Stun(checked(e.Flat + 10 * (stars - 1)), e.Scope);
                    case EffectKind.ManaSteal: return SkillEffect.ManaSteal(checked(e.Flat * factor));
                    case EffectKind.Summon: return SkillEffect.Summon(Promote(e.SummonUnit, stars));
                    default: return e;
                }
            }

            SkillDefinition Skill(SkillDefinition s) => s == null ? null :
                new SkillDefinition(s.Name, s.Trigger, s.Targeting, s.Effects.Select(Scale),
                    s.ManaCost, s.ThresholdNumerator, s.ThresholdDenominator);

            return new UnitDefinition(unit.Id, unit.Name, unit.Race, unit.Element,
                checked(unit.MaxHealth * factor), checked(unit.Attack * factor), unit.Speed, unit.Armor,
                unit.MaxMana, unit.StartingMana, unit.CritChancePercent, Skill(unit.Offensive),
                Skill(unit.Defensive), Skill(unit.Ultimate), unit.ManaPerAttack, unit.ManaPerHitTaken);
        }
    }
}
