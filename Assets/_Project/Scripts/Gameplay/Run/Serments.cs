using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    public enum OathGoal
    {
        Victory, Kills, Actions, Recruit, Shields, Debuffs, Eclipse, Held, Families,
        Comeback, Endurance, Speed, Healing, Ultimates, Secret, Peaks, Queen, Portrait
    }

    [Serializable]
    public sealed class Oath
    {
        public string Id;
        public OathGoal Goal;
        public int Progress;
        public bool Affinity;
        public bool Open => Progress >= Target;
        public int Target => Goal switch
        {
            OathGoal.Kills => 4, OathGoal.Actions => 24, OathGoal.Shields => 100,
            OathGoal.Debuffs or OathGoal.Portrait => 40, OathGoal.Held => 2, OathGoal.Families => 3,
            OathGoal.Endurance => 301, OathGoal.Healing => 100,
            OathGoal.Ultimates => 12, OathGoal.Queen => 7, OathGoal.Peaks => 8, OathGoal.Secret => 6, _ => 1
        };
    }

    public sealed partial class RunEngine
    {
        private Oath[] DrawOaths(RunState state)
        {
            var book = new List<Oath>();
            void Add(string id, string allies, params OathGoal[] goals)
            {
                if (!state.Roster.Contains(id) || GetCost(id) < 3) return;
                var rng = new Pcg32(state.Seed, 0).Fork("serment/" + id);
                var oath = new Oath { Id = id, Goal = goals[rng.NextInt(goals.Length)] };
                var friends = allies.Split(' ');
                oath.Affinity = _heroes.Take(state.Players.Length).Any(h => h != null && friends.Contains(h.Id));
                if (oath.Affinity) oath.Progress = oath.Target;
                book.Add(oath);
            }
            Add("idole", "auron dagslys fab", OathGoal.Victory);
            Add("elise", "peikko dorchadas", OathGoal.Kills, OathGoal.Actions);
            Add("faconneur", "fab yunnah", OathGoal.Actions, OathGoal.Victory);
            Add("ipapip", "lysanne dagslys", OathGoal.Recruit);
            Add("bibliothecaire", "yunnah lysanne dorchadas", OathGoal.Kills);
            Add("canon", "peikko auron", OathGoal.Shields, OathGoal.Debuffs, OathGoal.Ultimates,
                OathGoal.Endurance, OathGoal.Speed, OathGoal.Healing);
            // Garder au moins une épique libre. Seule la tourelle de Peikko garantit une Ultime de zone.
            if (state.Roster.Contains("toltaak"))
            {
                bool splash = _heroes.Take(state.Players.Length).Any(h => h?.Id == "peikko");
                Add("seredon", "fab dorchadas", OathGoal.Eclipse, splash ? OathGoal.Held : OathGoal.Ultimates,
                    OathGoal.Families, OathGoal.Comeback);
            }
            // Sans Toltaak ni Seredon, laisser libre la première nouvelle épique de la rotation triée.
            string free = state.Roster.Any(id => id is "toltaak" or "seredon") ? null :
                state.Roster.FirstOrDefault(id => id is "eldrichter" or "gileon" or "kelemis" or "nerath" or "primas" or "ryujin");
            if (free != "nerath") Add("nerath", "dorchadas", OathGoal.Kills);
            if (free != "ryujin") Add("ryujin", "yunnah", OathGoal.Ultimates);
            if (free != "eldrichter") Add("eldrichter", "fab", OathGoal.Shields);
            if (free != "primas") Add("primas", "auron", OathGoal.Eclipse);
            if (free != "kelemis") Add("kelemis", "fab", OathGoal.Speed);
            if (free != "gileon") Add("gileon", "lysanne", OathGoal.Debuffs);
            Add("dalleva", "", OathGoal.Shields);
            Add("don-gabriel", "", OathGoal.Healing);
            Add("maitre-brumes", "", OathGoal.Peaks);
            Add("mechambre", "", OathGoal.Queen);
            Add("mere-braisiere", "", OathGoal.Healing);
            Add("virecric", "", OathGoal.Endurance, OathGoal.Families);
            Add("sourdent", "", OathGoal.Eclipse, OathGoal.Ultimates);
            Add("enversiere", "", OathGoal.Portrait);
            Add("simplepaul", "", OathGoal.Secret);
            return book.ToArray();
        }

        private bool ValidOaths(RunState state)
        {
            if (!(state.Oaths?.Length > 0)) return true; // Expédition antérieure au Codex.
            if (_core == null || state.Roster == null ||
                !state.Roster.SequenceEqual(ExpeditionRoster(state.Seed, state.Players.Length))) return false;
            var expected = DrawOaths(state);
            return expected.Length == state.Oaths.Length && expected.Zip(state.Oaths, (x, y) =>
                y != null && x.Id == y.Id && x.Goal == y.Goal && x.Affinity == y.Affinity &&
                y.Progress >= x.Progress && y.Progress <= x.Target).All(ok => ok);
        }

        // Seulement sur les commandes acceptées et le résultat définitif, jamais sur une prévision.
        private void AdvanceOaths(RunState state, CombatResult fight = null, bool bowed = false)
        {
            var book = state.Oaths;
            if (!(book?.Length > 0)) return;
            void Credit(OathGoal goal, int amount = 1, bool best = false)
            {
                foreach (var oath in book)
                {
                    if (oath.Open || oath.Goal != goal) continue;
                    oath.Progress = (int)Math.Min(oath.Target, best ? Math.Max(oath.Progress, amount) :
                        oath.Progress + (long)amount);
                    if (oath.Open && GetCost(oath.Id) == 3 &&
                        !book.Any(o => o != oath && !o.Affinity && o.Open && GetCost(o.Id) == 3))
                        foreach (var player in state.Players) player.OathRoll = true;
                }
            }

            if (bowed) Credit(OathGoal.Portrait, 40);
            if (state.Events.Chess == 2) Credit(OathGoal.Queen, 7);
            if (state.Events.Promise == 1) Credit(OathGoal.Secret, 6);
            if (book.Any(o => !o.Open && o.Goal == OathGoal.Recruit) &&
                state.Players.Any(p => p.Units.Any(u => u.Id == "thierry"))) Credit(OathGoal.Recruit);
            if (fight == null) return;

            bool won = fight.Outcome == CombatOutcome.Victory;
            if (won)
            {
                Credit(OathGoal.Victory);
                Credit(OathGoal.Queen);
                Credit(OathGoal.Secret);
                Credit(OathGoal.Peaks, fight.Units.Any(u => u.Side == CombatSide.Player &&
                    !u.IsSummon && u.Definition.Id == "harpie") ? 8 : 1);
                if (fight.ActionCount < 40) Credit(OathGoal.Speed);
            }
            Credit(OathGoal.Endurance, (int)Math.Min(301, fight.EndTime), true);
            Credit(OathGoal.Actions, fight.ActionCount);
            var team = fight.Units.Where(u => !u.IsSummon && u.Side == CombatSide.Player).ToArray();
            Credit(OathGoal.Families, Families.Count(match =>
                team.Where(u => match(u.Definition)).Select(u => u.Definition.Id).Distinct().Count() >= 2), true);

            bool Ally(int id) => (uint)id < fight.Units.Count && fight.Units[id].Side == CombatSide.Player;
            int friends = team.Length, foes = fight.Units.Count(u => !u.IsSummon && u.Side == CombatSide.Enemy);
            var held = new HashSet<int>();
            int caster = -1, action = -1, kills = 0, lastAction = -1;
            foreach (var e in fight.Events)
            {
                // Comme dans le bilan, ne pas compter un déséquilibre transitoire au milieu d'une zone.
                if (won && lastAction != e.ActionIndex && friends == 1 && foes >= 3) Credit(OathGoal.Comeback);
                lastAction = e.ActionIndex;
                if (e.Type == CombatEventType.Damage && Ally(e.Target)) Credit(OathGoal.Shields, e.Absorbed);
                if (e.Type == CombatEventType.EffectTick && Ally(e.Target))
                {
                    if (e.Value3 > 0) Credit(OathGoal.Shields, e.Value3);
                    if (e.HealthChange > 0 && Ally(e.Actor)) Credit(OathGoal.Healing, e.HealthChange);
                }
                if (e.Type == CombatEventType.UnitDied && !fight.Units[e.Target].IsSummon)
                {
                    if (Ally(e.Target)) friends--;
                    else
                    {
                        foes--;
                        Credit(OathGoal.Kills);
                        if (caster == e.Actor && action == e.ActionIndex) Credit(OathGoal.Held, ++kills, true);
                    }
                }
                if (!Ally(e.Actor)) continue;
                if (e.Type == CombatEventType.Heal && Ally(e.Target)) Credit(OathGoal.Healing, e.Amount);
                if (e.Type == CombatEventType.Combo && e.Value == (int)UltimateCombo.Eclipse) Credit(OathGoal.Eclipse);
                if (e.Type == CombatEventType.UltimateHeld) held.Add(e.Actor);
                if (e.Type == CombatEventType.SkillUsed && e.Slot == SkillSlot.Ultimate)
                {
                    Credit(OathGoal.Ultimates);
                    if (held.Remove(e.Actor))
                    {
                        caster = e.Actor;
                        action = e.ActionIndex;
                        kills = 0;
                    }
                }
                if (e.Target >= 0 && !Ally(e.Target) && (e.Type == CombatEventType.Stunned ||
                    e.Type == CombatEventType.StatChanged && e.Value < 0 ||
                    e.Type == CombatEventType.StatusApplied && e.Status == CombatStatus.Charm ||
                    e.Type == CombatEventType.EffectApplied && e.Effect is EffectKind.Burn or EffectKind.Poison
                        or EffectKind.Bleed or EffectKind.Freeze or EffectKind.Slow or EffectKind.Mark or EffectKind.Mute or EffectKind.Corruption))
                {
                    Credit(OathGoal.Debuffs);
                    Credit(OathGoal.Portrait);
                }
            }
        }
    }
}
