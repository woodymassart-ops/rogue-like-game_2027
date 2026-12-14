using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    public enum Counter { Break, Drain, Reap, Devour, Earth, Void, Assassin, Guard, Toll, Column, Pillory, Tide, Hook }
    public enum Pact { Credit, Deposit, Legacy, Breath, Passage, Mask }

    public static class ManorRules
    {
        public static int ShieldLoss(Counter[] counters) =>
            counters.Length == 2 && (counters.Contains(Counter.Guard) || counters.Contains(Counter.Pillory)) ? 7 : 12;

        public static string Describe(Counter c) => c switch
        {
            Counter.Break => "Brise-bouclier · départ −12 devant (−7 en paire avec Guet ou Pilori) · reculez une Terre",
            Counter.Drain => "Étouffe-mana · action 2 −25 au plus chargé · diversifiez",
            Counter.Reap => "Faucheur · départ 12 dégâts au plus fragile derrière · avancez-le",
            Counter.Devour => "Dévoreur · 18 à la première invocation, soin 10 si tuée · leurre",
            Counter.Earth => "Pare-feu Terre · départ −2 ATQ 48 tics · diversifiez",
            Counter.Void => "Pare-feu Néant · départ −2 ATQ 48 tics · diversifiez",
            Counter.Assassin => "Assassin · départ étourdit 24 tics le mieux équipé (2+) · répartissez",
            Counter.Guard => "Guet · arrière ennemi ignore le premier coup · tir rapide",
            Counter.Toll => "Péage · −15 mana après le premier don gobelin · abritez Brikk",
            Counter.Column => "Tenaille · action 2, 10 dégâts en colonne · décalez",
            Counter.Pillory => "Pilori · action 3, étourdit la plus forte ATQ 30 tics · second tireur",
            Counter.Tide => "Marée · action 2, 7 dégâts devant · reculez",
            _ => "Crochet · action 1, inverse un arrière · placez un tank derrière"
        };

        public static (string title, string price, string gain, string example) Card(Pact p) => p switch
        {
            Pact.Credit => ("Crédit court", "Aucun intérêt.", "Premier achat à crédit avant R22. Dette au prochain revenu.", "Recrutez un cogneur coûteux."),
            Pact.Deposit => ("Consigne", "Verrouillage interdit.", "Le premier achat revient à la prochaine préparation si disponible.", "Préparez une fusion."),
            Pact.Legacy => ("Héritage", "Objets sans mana initial.", "Le premier équipé tombé lègue son bonus d’attaque au plus proche.", "Armez votre avant."),
            Pact.Breath => ("Dernier souffle", "Aucun vol de mana de synergie.", "Chaque mort hors invocation cède jusqu’à 25 mana au Néant le plus proche.", "Gardez Nox derrière."),
            Pact.Passage => ("Passage secret", "Le premier arrière à gauche perd son Défensif.", "Son premier Offensif simple vise le plus chargé en mana.", "Placez un tireur à gauche."),
            _ => ("Mascarade", "Le premier avant à gauche perd son bouclier initial.", "Il reste caché jusqu’à sa première action.", "Avancez un soutien fragile.")
        };

        public static Counter[] ForRoom(RunState s) =>
            Draw(s.Seed, s.Round, s.Route?.Length >= s.Round && s.Route[s.Round - 1] == '1' ? 1 : 0, s.ReservedFamily);

        public static Counter[] Draw(ulong seed, int round, int door, int reserved = 0)
        {
            int count = round switch { 6 or 7 => 1, 13 or 14 or 20 => 2, 22 => 3, _ => 0 };
            if (count == 0) return Array.Empty<Counter>();
            var rng = new Pcg32(seed, 0).Fork(FormattableString.Invariant($"counter/{round}/{door}"));
            var pool = Enum.GetValues(typeof(Counter)).Cast<Counter>().Where(c => c != Counter.Void)
                .OrderBy(c => c.ToString(), StringComparer.Ordinal).ToList();
            var result = new List<Counter>();
            var groups = new HashSet<int>();
            if (reserved > 0)
            {
                var forced = (Counter)(reserved - 1);
                result.Add(forced);
                pool.Remove(forced);
                if (forced == Counter.Toll) groups.Add(3);
            }
            while (result.Count < count)
            {
                var c = pool[rng.NextInt(pool.Count)];
                pool.Remove(c);
                if (round == 22 && c == Counter.Drain || round < 8 && c is Counter.Devour or Counter.Assassin) continue;
                int group = c switch {
                    Counter.Assassin or Counter.Pillory or Counter.Hook => 1,
                    Counter.Reap or Counter.Column or Counter.Tide => 2,
                    Counter.Drain or Counter.Toll => 3, _ => 0 };
                if (group != 0 && !groups.Add(group)) continue;
                result.Add(c == Counter.Earth && rng.NextInt(2) == 1 ? Counter.Void : c);
            }
            return result.ToArray();
        }

        public static Pact[] Offer(ulong seed, int round, int player, IEnumerable<Pact> chosen)
        {
            var rng = new Pcg32(seed, 0).Fork(FormattableString.Invariant($"pacts/{round}/{player}"));
            var pool = Enum.GetValues(typeof(Pact)).Cast<Pact>().Except(chosen).ToList();
            var cards = new Pact[3];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = pool[rng.NextInt(pool.Count)];
                pool.Remove(cards[i]);
            }
            return cards;
        }
    }
}
