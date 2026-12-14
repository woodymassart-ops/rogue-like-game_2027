using System;
using System.Collections.Generic;
using static RogueLikeGame.Gameplay.Run.RivalTables;

namespace RogueLikeGame.Gameplay.Run
{
    // Simulation compacte : un compteur en base 3 par type représente aussi les fusions en chaîne.
    internal sealed class RivalEvaluator
    {
        private readonly RoundPlan _line;
        private readonly RivalSettings _settings;
        private readonly int _plan;
        private readonly int[] _copies = new int[Ids.Length];
        private readonly Stats[] _stats = new Stats[Ids.Length];
        private readonly double _target;
        private struct Stats
        {
            public double Health, Damage;
            public int Tank, Support, Plan, Adapt;
        }

        public RivalEvaluator(RoundPlan line, RivalSettings settings, int plan, ScoutReport scout)
        {
            _line = line;
            // Une place disparaît aux élites. Pas de vente forcée hors changement d'acte.
            _capacity = line.RivalSlots + RunEngine.BenchSize;
            for (int k = line.Round; k < Slots.Length; k++)
                _capacity = Math.Min(_capacity, Slots[k] + RunEngine.BenchSize);
            _settings = settings;
            _plan = plan;
            double health = 0, damage = 0;
            int price = 0;
            for (int i = 0; i < Ids.Length; i++)
            {
                string id = Ids[i];
                if (!Allowed(line.Act, id)) continue;
                var d = settings.Lookup(id);
                _stats[i] = new Stats
                {
                    Health = d.MaxHealth * (1 + .12 * d.Armor),
                    Damage = d.Attack * d.Speed,
                    Tank = Tank(id) ? 1 : 0, Support = Support(id) ? 1 : 0,
                    Plan = Array.IndexOf(Plans[plan].favorites, id) >= 0 ? 100 : 50,
                    Adapt = scout.Adapt(id).bonus
                };
                health += _stats[i].Health;
                damage += _stats[i].Damage;
                price += Cost(id);
            }
            // IF de référence : palette moyenne à la valeur cible, avec rendement décroissant des étoiles.
            double count = (double)Target[line.Round-1] * Palettes[line.Act-1].Length / price;
            double equivalent = Math.Min(count, Math.Min((count + line.RivalSlots) / 2,
                (count + 3 * line.RivalSlots) / 3));
            double factor = equivalent / Palettes[line.Act-1].Length;
            _target = Math.Max(1, health * damage * factor * factor);
        }

        private double Score(int focus = -1, bool merged = false, bool candidate = false)
        {
            int n = 0, tanks = 0, support = 0, plan = 0, adapt = 0, fusion = 0, types = 0, isolated = 0;
            double health = 0, damage = 0;
            for (int i = 0; i < _copies.Length; i++)
            {
                int c = _copies[i];
                if (c == 0) continue;
                types++;
                if (c == 1) isolated++;
                // À l'achat, comparer la progression de la filière visée, banc compris.
                // Les paires des autres types ne doivent pas saturer le terme avant la fusion.
                if (focus >= 0 && focus != i) continue;
                if (merged) fusion = 100;
                else if (c % 3 == 2 || c % 9 == 7) fusion += 60;
                else if (c % 9 >= 4) fusion += 25;
            }
            // Projection en boutique : priorité aux étoiles. L'alignement final est glouton.
            for (int value = 9, scale = 4; value > 0 && n < _line.RivalSlots; value /= 3, scale /= 2)
            for (int i = 0; i < _copies.Length && n < _line.RivalSlots; i++)
            {
                int k = Math.Min(_copies[i] / value % 3, _line.RivalSlots - n);
                if (k == 0) continue;
                var s = _stats[i];
                n += k;
                tanks += s.Tank * k;
                support += s.Support * k;
                plan += s.Plan * k;
                adapt += s.Adapt * k;
                health += s.Health * scale * k;
                damage += s.Damage * scale * k;
            }
            if (n == 0) return 0;
            // En boutique le signal s'applique à l'offre, même si la copie rejoint le banc.
            if (focus >= 0) adapt = candidate ? _stats[focus].Adapt : 0;
            var p = Plans[_plan];
            var w = Weights[_line.Act-1];
            double roles = 100 - .5 * (Math.Abs(100.0 * tanks / n - p.tank) +
                Math.Abs(100.0 * support / n - p.support) +
                Math.Abs(100.0 * (n - tanks - support) / n - p.damage));
            double power = Math.Min(100, 100 * health * damage / _target);
            fusion = Math.Max(0, Math.Min(100, fusion - 15 * Math.Min(isolated, Math.Max(0, types - 4))));
            return (w.plan * (double)plan / n + w.roles * roles + w.power * power +
                w.fusion * fusion + w.adapt * Math.Min(100, adapt) * _settings.Scout / 100.0) / 100;
        }

        private int _size;
        private readonly int _capacity;
        private readonly int[] _offers = new int[PlayerState.ShopSlots];
        public int Choose(PlayerState army, bool random, Random.Pcg32 choice)
        {
            Array.Clear(_copies, 0, _copies.Length);
            _size = army.Units.Count;
            foreach (var u in army.Units) _copies[Array.IndexOf(Ids,u.Id)] += Copies(u.Stars);
            for (int i = 0; i < _offers.Length; i++) _offers[i] = Array.IndexOf(Ids, army.Offers[i]);
            double gain = Search(army.Lueurs, random ? 1 : _settings.Depth, random ? choice : null, out int slot);
            return random || gain >= Threshold ? slot : -1;
        }

        private double Search(int gold, int depth, Random.Pcg32 random, out int slot)
        {
            slot = -1;
            double best = double.NegativeInfinity;
            int legal = 0;
            for (int i = 0; i < _offers.Length; i++)
            {
                int index = _offers[i];
                if (index < 0) continue;
                int cost = Cost(Ids[index]), c = _copies[index];
                int delta = c % 9 == 8 ? -3 : c % 3 == 2 ? -1 : 1;
                if (cost > gold || (_line.RivalMaxStars < 3 && c == 8) ||
                    _size + delta > _capacity) continue;
                // Ne pas bloquer le banc avec des doubles ★★ sans place pour les deux ★ suivantes.
                if (delta > 0 && _size + 2 >= _capacity && !HasFusionPath(index)) continue;
                if (random != null)
                {
                    if (random.NextInt(++legal) == 0) slot = i;
                    continue;
                }
                if (Array.IndexOf(_offers, index) < i) continue;
                double before = Score(index);
                _copies[index]++;
                _size += delta;
                _offers[i] = -1;
                double after = Score(index, delta < 0, true);
                double q = (after - before) / cost;
                if (depth > 1 && gold > cost)
                    q += Math.Max(0, Search(gold - cost, depth - 1, null, out _));
                _offers[i] = index;
                _size -= delta;
                _copies[index]--;
                if (q < best) continue;
                if (q == best)
                {
                    string other = Ids[_offers[slot]];
                    if (cost > Cost(other) || cost == Cost(other) && string.CompareOrdinal(Ids[index], other) >= 0) continue;
                }
                best = q;
                slot = i;
            }
            return best;
        }

        private bool HasFusionPath(int purchase)
        {
            for (int i = 0; i < _copies.Length; i++)
            {
                int count = _copies[i] + (i == purchase ? 1 : 0);
                if (count == 0) continue;
                if (count + (3 - count % 3) > StockSize(Ids[i])) continue;
                if (_line.RivalMaxStars == 2 && count >= 6) continue;
                if (count % 3 + _capacity - _size - 1 >= 2) return true;
            }
            return false;
        }

        public List<RunUnit> Align(List<RunUnit> units, Random.Pcg32 random)
        {
            Array.Clear(_copies, 0, _copies.Length);
            var team = new List<RunUnit>();
            foreach (var unit in units) unit.OnBench = true;
            while (team.Count < Math.Min(units.Count, _line.RivalSlots))
            {
                RunUnit winner = null;
                double best = double.NegativeInfinity;
                foreach (var u in units)
                {
                    if (!u.OnBench) continue;
                    int i = Array.IndexOf(Ids, u.Id);
                    _copies[i] += Copies(u.Stars);
                    double score = random == null ? Score() : random.NextInt(100000);
                    _copies[i] -= Copies(u.Stars);
                    if (score <= best) continue;
                    best = score;
                    winner = u;
                }
                winner.OnBench = false;
                team.Add(winner);
                _copies[Array.IndexOf(Ids, winner.Id)] += Copies(winner.Stars);
            }
            int bench = 0;
            foreach (var u in units) if (u.OnBench) u.Column = bench++;
            return team;
        }
    }
}
