using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Gameplay.Random;

namespace RogueLikeGame.Gameplay.Run
{
    [Serializable]
    public sealed class MysteryDecision
    {
        public int Round, First, Second, VetoMask, Winner;
        public int[] Gifts, Targets, Donations, Gold;
    }

    [Serializable]
    public sealed class MysteryState
    {
        public int Pending, Loot, Bonus, Promise, Chess, Loans, Relics, Budget;
        public bool Blind, Sold, LegacyRoom;
        public int Observer; // 0 ou numéro du joueur (1, 2)
        public int Voter, Vote, Veto, Gift, Target, Donation;
        internal void ClearVote() => Voter = Vote = Veto = Gift = Target = Donation = 0;
        public int[] Mana = new int[2], Bearer = new int[2], ProtectedSales = new int[2];
        public bool[] EnemyStar = new bool[2];
        public List<int> Seen = new List<int>();
        public List<MysteryDecision> Choices = new List<MysteryDecision>();
        internal void EndFight()
        {
            Array.Clear(Mana, 0, 2);
            Array.Clear(Bearer, 0, 2);
            Array.Clear(EnemyStar, 0, 2);
        }
    }

    public enum Disclosure { Visible, Vague, Hidden }

    public sealed partial class RunEngine
    {
        private enum EncounterKind { Standard, Duo, Visit }
        public const int DuoKey = 25;
        public const int DuoBook = 26;
        public const int DuoUrn = 27;
        private const int VisitChoices = 3;
        private const int MaxEncounters = 7;

        // Indices persistés dans les sauvegardes. Ajouter les nouvelles fiches à la fin.
        private static readonly (string id, int acts, int weight, EncounterKind kind, int resident, bool shared, int choices)[] Cards =
        {
            ("", 0, 0, EncounterKind.Standard, 0, false, 2),
            ("salon.ratelier", 1, 5, EncounterKind.Standard, 0, false, 2),
            ("salon.des", 3, 8, EncounterKind.Standard, 0, false, 2),
            ("salon.bertrande", 1, 8, EncounterKind.Standard, 1, true, 2),
            ("salon.echiquier", 1, 8, EncounterKind.Standard, 0, true, 2),
            ("salon.chambre_froide", 1, 8, EncounterKind.Standard, 0, false, 2),
            ("salon.portrait", 1, 8, EncounterKind.Standard, 0, true, 2),
            ("salon.dalles", 3, 8, EncounterKind.Standard, 0, false, 2),
            ("salon.visiteur", 1, 8, EncounterKind.Standard, 0, false, 2),
            ("biblio.partie", 0, 0, EncounterKind.Standard, 0, true, 2),
            ("biblio.pinchon", 2, 8, EncounterKind.Standard, 2, false, 3),
            ("biblio.copiste", 2, 8, EncounterKind.Standard, 0, true, 2),
            ("biblio.registre", 2, 10, EncounterKind.Standard, 0, false, 3),
            ("biblio.grimoire", 2, 8, EncounterKind.Standard, 0, false, 2),
            ("biblio.dime", 6, 8, EncounterKind.Standard, 0, true, 2),
            ("biblio.gobelin", 2, 8, EncounterKind.Standard, 0, false, 3),
            ("biblio.cadran", 2, 8, EncounterKind.Standard, 0, false, 2),
            ("crypte.medaillon", 0, 0, EncounterKind.Standard, 1, true, 2),
            ("crypte.pinchon", 0, 0, EncounterKind.Standard, 2, false, 2),
            ("crypte.amadis", 4, 8, EncounterKind.Standard, 3, true, 3),
            ("crypte.pacte", 4, 5, EncounterKind.Standard, 0, false, 2),
            ("crypte.forge", 4, 8, EncounterKind.Standard, 0, false, 5),
            ("crypte.pillage", 4, 8, EncounterKind.Standard, 0, true, 2),
            ("crypte.sarcophage", 4, 8, EncounterKind.Standard, 0, false, 2),
            ("crypte.reliquaire", 4, 5, EncounterKind.Standard, 0, false, 3),
            ("duo.cle", 1, 14, EncounterKind.Duo, 0, true, 3),
            ("duo.livre", 2, 14, EncounterKind.Duo, 0, false, 4),
            ("duo.urne", 4, 14, EncounterKind.Duo, 0, false, 3),
            ("salon.linge", 1, 0, EncounterKind.Visit, 1, true, VisitChoices),
            ("salon.roue", 1, 0, EncounterKind.Visit, 2, true, VisitChoices),
            ("salon.cloche", 1, 0, EncounterKind.Visit, 3, true, VisitChoices),
            ("salon.cire", 1, 0, EncounterKind.Visit, 4, true, VisitChoices),
            ("suite.drap", 6, 0, EncounterKind.Visit, 1, true, VisitChoices),
            ("suite.pesee", 6, 0, EncounterKind.Visit, 2, true, VisitChoices),
            ("suite.confession", 6, 0, EncounterKind.Visit, 3, true, VisitChoices),
            ("suite.meche", 6, 0, EncounterKind.Visit, 4, true, VisitChoices),
            ("halte.taverne", 0, 0, EncounterKind.Standard, 0, false, 1)
        };

        public ManorMap Map(RunState s) => s.Events.Promise != 0 && s.Events.Loans != 0
            ? Map(s.Seed).DoubleFollowUp() : Map(s.Seed);

        public int FollowUp(RunState s, int round)
        {
            var original = Map(s.Seed);
            var col = original[round];
            if (!col.Doors.Contains(RoomKind.Mystery)) return 0;
            bool first = original.Act(col.Act).First(x => x.Doors.Contains(RoomKind.Mystery)) == col;
            if (col.Act == 1 && first && s.Events.Chess != 0) return 9;
            if (col.Act != 2) return 0;
            if (first && s.Events.Promise != 0) return 17;
            return s.Events.Loans != 0 && first == (s.Events.Promise == 0) ? 18 : 0;
        }

        public static readonly string EncounterCatalog = string.Join(",", Cards.Select(c =>
            FormattableString.Invariant($"{c.id}/{c.acts}/{c.weight}/{(int)c.kind}/{c.resident}/{c.shared}/{c.choices}")));
        public static int EncounterCount => Cards.Length - 1;
        public static bool AvailableEncounter(int n, int players) => KnownCard(n) && (players == 2 || !DuoOnly(n));
        private static bool KnownCard(int n) => n > 0 && n < Cards.Length;
        public static bool IsVisit(int n) => KnownCard(n) && Cards[n].kind == EncounterKind.Visit;
        private static bool DuoOnly(int n) => KnownCard(n) && Cards[n].kind == EncounterKind.Duo;
        public static int Resident(int n) => KnownCard(n) ? Cards[n].resident : 0;

        // Conserver l'ordre des indices pour le tirage des visites.
        private static readonly int[] Visits = Enumerable.Range(1, Cards.Length - 1).Where(IsVisit).ToArray();
        private static readonly int[] RegularCards = Enumerable.Range(1, Cards.Length - 1).Where(n => !IsVisit(n) && Cards[n].acts != 0).ToArray();
        // Le journal est aussi la source de vérité pour les sauvegardes antérieures.
        public static int Reputation(MysteryState e, int resident)
        {
            for (int i = e.Seen.Count - 1; i >= 0; --i)
            {
                int n = e.Seen[i];
                if (Resident(n) != resident) continue;
                var d = e.Choices[i];
                int c = d.Winner == 1 ? d.Second : d.First;
                if (IsVisit(n))
                {
                    if (c != 0 && Offers[c-1].standing != 0) return Offers[c-1].standing;
                    continue;
                }
                if (n == 10 && (d.First == 2 || d.Second == 2)) return 1;
                if (n == 10 || n == 18 || c == 0 || c == 3 || n == 3 && c == 2) continue;
                return c == 1 ? 1 : -1;
            }
            return 0;
        }

        // Une ligne par choix, dans l’ordre des boutons des visites.
        private static readonly (Disclosure info, int chance, int gain, int loss, int standing)[] Offers = new (Disclosure, int, int, int, int)[VisitChoices]
        {
            (Disclosure.Visible, 100, 2, 0, 1),
            (Disclosure.Vague, 50, 5, 1, -1),
            (Disclosure.Hidden, 40, 6, 2, 0)
        };

        public static Disclosure Information(int n, int choice) =>
            IsVisit(n) && choice > 0 && choice <= Offers.Length
                ? Offers[choice-1].info : Disclosure.Visible;

        public static int ResidentGold(RunState s, int player, int choice)
        {
            int rep = Reputation(s.Events,Resident(s.Events.Pending));
            var offer = Offers[choice-1];
            int delta = Roll(s,choice) < offer.chance ? offer.gain + rep : -offer.loss;
            return Math.Max(-s.Players[player].Lueurs,Math.Max(-2,delta));
        }

        private static CommandResult ObserveSecret(RunState s, int player)
        {
            if (s.Players.Length != 2 || s.Events.Observer != 0 || s.Players[player].Lueurs < 1 ||
                Information(s.Events.Pending,3) != Disclosure.Hidden)
                return new CommandResult(CommandError.Offer,"Observation impossible.");
            s.Players[player].Lueurs--;
            s.Events.Observer = player + 1;
            s.Events.ClearVote();
            return new CommandResult(CommandError.None,null);
        }

        // Aperçu à état constant. Les rencontres précédentes peuvent changer le tirage.
        public bool PreviewTavern(RunState state, MapColumn column) =>
            column.Round >= state.Round && DrawEvent(state, column) == Tavern;

        private int DrawEvent(RunState s, MapColumn col)
        {
            var e = s.Events;
            int suite = FollowUp(s, col.Round);
            if (suite != 0) return suite;
            bool duo = s.Players.Length == 2;
            if (duo && col.Act == 2 && !e.Seen.Any(DuoOnly)) return DuoUrn;
            int visitor = 0;
            if (!e.LegacyRoom)
            {
                var visit = new Pcg32(s.Seed,0).Fork(FormattableString.Invariant($"event/visit/{col.Round}"));
                var pool = Visits.Where(n => (Cards[n].acts & (1 << col.Act)) != 0 &&
                    !e.Seen.Contains(n)).ToArray();
                var known = pool.Where(n => e.Seen.Any(id => Resident(id) == Resident(n))).ToArray();
                if (known.Length > 0) pool = known;
                if (pool.Length > 0 && visit.NextInt(duo ? 6 : 4) == 0) visitor = pool[visit.NextInt(pool.Length)];
            }
            var bag = RegularCards
                .Where(n => (duo || !DuoOnly(n)) && (Cards[n].acts & (1 << col.Act)) != 0)
                .OrderBy(n => Cards[n].id, StringComparer.Ordinal).ToList();
            var rng = new Pcg32(s.Seed, 0).Fork(FormattableString.Invariant($"event/order/{col.Act}"));
            int Weight(int n) => (col.Act == 1 && n is 2 or 7 || col.Act == 2 && n == 14) ? 4 : Cards[n].weight;
            while (bag.Count > 0)
            {
                int ticket = rng.NextInt(bag.Sum(Weight));
                int n = bag.First(x => (ticket -= Weight(x)) < 0);
                bag.Remove(n);
                if (e.Seen.Contains(n) || n == 2 && !s.Players.Any(p => p.Lueurs >= 3) ||
                    n == 10 && !s.Players.Any(p => p.Lueurs >= 1) ||
                    n == 12 && !e.Sold && s.Rival.Revenants.Count == 0) continue;
                if (n is 3 or 4 or 10 || DuoOnly(n)) return n;
                if (visitor != 0) return visitor;
                // Tirage indépendant pour préserver les suites et la priorité des visites.
                if (!e.LegacyRoom && !e.Seen.Contains(Tavern) &&
                    new Pcg32(s.Seed, 0).Fork(FormattableString.Invariant($"event/tavern/{col.Round}")).NextInt(5) == 0)
                    return Tavern;
                return n;
            }
            return visitor;
        }

        private bool ValidEvents(RunState s)
        {
            var e = s.Events;
            if (e?.Seen == null || e.Choices?.Count != e.Seen.Count || e.Seen.Count > MaxEncounters ||
                e.Seen.Distinct().Count() != e.Seen.Count || e.Seen.Any(n => !KnownCard(n) ||
                    DuoOnly(n) && s.Players.Length != 2) || (uint)e.Promise > 2 || (uint)e.Chess > 2 ||
                (uint)e.Loans >= 1 << s.Players.Length || (uint)e.Relics > 2 ||
                e.Mana?.Length != 2 || e.Bearer?.Length != 2 || e.EnemyStar?.Length != 2 ||
                e.ProtectedSales?.Length != 2 || e.Mana.Any(x => (uint)x > 20) ||
                e.ProtectedSales.Any(x => (uint)x > 2) || e.Budget < -50 || e.Budget > 15) return false;
            int last = 0, promise = 0, chess = 0, loans = 0;
            for (int i = 0; i < e.Seen.Count; i++)
            {
                var decision = e.Choices[i];
                int n = e.Seen[i];
                if (decision == null || decision.Round <= last || decision.Round > s.Round ||
                    (uint)decision.First > ChoiceCount(n) || (uint)decision.Second > ChoiceCount(n) ||
                    (uint)decision.VetoMask > 3 || decision.Winner < -1 || decision.Winner >= s.Players.Length ||
                    decision.Gifts?.Length != 2 || decision.Targets?.Length != 2 || decision.Donations?.Length != 2 ||
                    decision.Gold?.Length != s.Players.Length) return false;
                int chosen = decision.Winner == 1 ? decision.Second : decision.First;
                if (n == 3) promise = chosen;
                if (n == 4) chess = chosen;
                if (n == 10) loans = (decision.First == 2 ? 1 : 0) | (decision.Second == 2 ? 2 : 0);
                if (n == 9 && chess == 0 || n == 17 && promise == 0 || n == 18 && loans == 0) return false;
                last = decision.Round;
            }
            if (promise != e.Promise || chess != e.Chess || loans != e.Loans) return false;
            if (e.LegacyRoom && (!KnownCard(e.Pending) || IsVisit(e.Pending)) ||
                e.Observer != 0 && (s.Players.Length != 2 || (uint)(e.Observer-1) >= 2 ||
                Information(e.Pending,3) != Disclosure.Hidden)) return false;
            if (e.Pending == 0) return e.Loot == 0 && e.Bonus == 0;
            if (last >= s.Round || s.Rival?.Revenants == null || s.Phase != RunPhase.Preparation || s.Players.Any(p => p.Ready) ||
                s.Route?.Length != s.Round || (uint)e.Loot > 3 || (uint)e.Bonus > 2) return false;
            var col = Map(s)[s.Round];
            int door = s.Route.Last() - '0';
            return (uint)door < col.Doors.Count && col.Doors[door] == RoomKind.Mystery &&
                !e.Seen.Contains(e.Pending) && e.Pending == DrawEvent(s, col);
        }

        private static int Roll(RunState s, int choice) => new Pcg32(s.Seed, 0)
            .Fork(FormattableString.Invariant($"event/roll/{Cards[s.Events.Pending].id}/{choice}")).NextInt(100);

        public static bool LoanPaid(RunState s, int player) => new Pcg32(s.Seed, 0)
            .Fork(FormattableString.Invariant($"event/roll/crypte.pinchon/loan/{player}")).NextInt(100) < 70;

        // Compatibilité des requêtes hors catalogue. ValidEvents rejette ces identifiants.
        public static bool Shared(int n) => KnownCard(n) ? Cards[n].shared : n >= Cards.Length;
        public static int ChoiceCount(int n) => KnownCard(n) ? Cards[n].choices : n >= Cards.Length ? VisitChoices : 2;

        public static IEnumerable<RunUnit> StarTargets(PlayerState p) =>
            Ordered(p.Units.Where(u => !u.OnBench && !u.Hero && u.Stars < 3));
        public static RunUnit StarTarget(PlayerState p, int id = 0) =>
            StarTargets(p).FirstOrDefault(u => id == 0 || u.InstanceId == id);
        public static IEnumerable<RunUnit> BenchGifts(PlayerState p) => Ordered(p.Units.Where(u => u.OnBench && !u.Hero &&
            !u.PendingAwakening && !u.Returned && u.Items.Count == 0));
        public static RunUnit Gift(PlayerState p, int id = 0) =>
            BenchGifts(p).FirstOrDefault(u => id == 0 || u.InstanceId == id);
        private static ItemInstance Donation(PlayerState p, int id) =>
            p.Chest.FirstOrDefault(x => id == 0 || x.InstanceId == id);
        private static IEnumerable<ItemInstance> Metals(PlayerState p) => p.Inventory.Where(x =>
            x.Definition.Rarity == ItemRarity.Common).OrderBy(x => x.InstanceId);

        private int Due(RunState s, int start)
        {
            for (int r = start; r <= FinalRound; r++)
                if (!Plan[r].Hand && !s.Rival.Revenants.Any(g => g.Round == r)) return r;
            return 0;
        }

        public static IEnumerable<string> Rare(RunState s)
        {
            var relics = ManorItems.All.Where(x => x.Rarity == ItemRarity.Relic &&
                !s.ClaimedRelics.Contains(x.Id) && !s.Players.Any(p => p.Loot.Contains(x.Id)) &&
                !RunPlan.Long22.Rounds.Any(r => r.Signature == x.Id)).Select(x => x.Id).ToList();
            if (relics.Count > 0 || s.RelicPool == 0 || s.EngineItemPool == 0) return relics;
            return ManorItems.EngineIds.Take(s.EngineItemPool)
                .Where(id => ManorItems.Find(id)?.Rarity == ItemRarity.RareEngine &&
                    !s.Players.Any(p => p.Inventory.Any(x => x.Id == id) || p.Loot.Contains(id)));
        }

        public static IEnumerable<string> ForgeRelics(RunState s, int player) =>
            Rare(s).Where((_,index) => index % s.Players.Length == player);

        public static string EventItem(RunState s, int i, int option)
        {
            var rng = new Pcg32(s.Seed, 0).Fork(FormattableString.Invariant($"event/items/{s.Events.Pending}/{i}"));
            return Commons[(rng.NextInt(Commons.Length) + option) % Commons.Length];
        }

        private Stock Recruit(RunState s, bool goblin, string exclude = null)
        {
            var allowed = ShopFilter(s);
            return s.Reserve.Where(x => x.Id != exclude && x.Remaining > 0 &&
                (allowed == null || allowed.Contains(x.Id)) &&
                (goblin ? GetCost(x.Id) == 1 && Goblin(_catalog[x.Id].Definition) : GetCost(x.Id) <= 2))
                .OrderBy(x => x.Id, StringComparer.Ordinal).OrderBy(x =>
                    new Pcg32(s.Seed, 0).Fork("event/visitor/" + x.Id).NextUInt()).FirstOrDefault();
        }

        public const int Tavern = 36;
        public static IEnumerable<RunUnit> SealTargets(PlayerState p) =>
            Ordered(p.Units.Where(u => !u.Hero && u.Stars == 1));

        // Un flux par siège, indépendant des relances et du choix du partenaire.
        public (string id, int stars, int price) TavernOffer(RunState s, int seat)
        {
            int roll = Roll(s, seat + 1);
            if (roll < 30) return (null, 0, 8);
            var stock = Recruit(s, false);
            if (seat == 1 && stock?.Remaining == 1) stock = Recruit(s, false, stock.Id);
            return roll < 90 ? (stock?.Id, 2, 9) : (stock?.Id, 3, 18);
        }

        private static int Price(MysteryState e, int c) => (e.Pending,c) switch
        {
            (2,1) => 3, (2,2) => 8, (4,2) => 4, (6,2) => 3, (9,1) when e.Chess == 1 => 2,
            (10,2) => 6, (10,1 or 3) => 8 - Reputation(e,2), (21,3 or 4 or 5) => 8,
            (12,1) or (14,1) or (DuoBook,1) => 5, (12,2) => 2, (24,3) => 3, _ => 0
        };

        public string Blocked(RunState s, int i, int c, int giftId = 0, int targetId = 0, int donationId = 0)
        {
            if (c == 0) return null;
            var e = s.Events;
            int n = e.Pending;
            if (!AvailableEncounter(n, s.Players.Length) || c < 0 || c > ChoiceCount(n)) return "Choix inconnu";
            var p = s.Players[i];
            var other = s.Players[s.Players.Length - 1 - i];
            if (n == Tavern)
            {
                var offer = TavernOffer(s, i);
                if (p.Lueurs < offer.price) return "Lueurs insuffisantes";
                if (offer.stars == 0) return SealTargets(p).Any(u => u.InstanceId == targetId) ? null : "Choisis une recrue 1★";
                if (offer.id == null) return "Réserve épuisée";
                if (p.Units.Count(u => u.OnBench) >= BenchSize) return "Banc plein";
                return null;
            }
            if (p.Lueurs < Price(e,c)) return "Lueurs insuffisantes";
            int risk = (n,c) switch
            {
                (1,2) or (13,1) or (22,1) or (DuoUrn,2 or 3) => 3,
                (17,2) => e.Promise == 1 ? 2 : 3,
                (14,2) or (15,2) or (19,2) or (20,2) or (23,1) or (DuoKey,3) => 2,
                (5,2) or (7,2) or (19,3) => 1, _ => 0
            };
            if (s.Veil <= risk) return "Voile insuffisant";
            if (n == 18 && (e.Loans & (1 << i)) == 0) return "Aucun prêt";
            if (n == 21 && c <= 2 && Metals(p).Count() < 2) return "Deux communs requis";
            int slots = (n,c) switch
            {
                (1,2) => 2, (1,1) or (10,1 or 3) or (15,2) or (13,1) or (18,2) or (21,_) or (24,1) or (DuoKey,3) => 1,
                _ => 0
            };
            if (n == 21 && c <= 2) slots -= Metals(p).Take(2).Count(x => p.Chest.Contains(x));
            if (p.Chest.Count + slots > ChestSize || n == DuoKey && c < 3 && s.Players[c-1].Chest.Count >= ChestSize ||
                (n,c) is (DuoBook,4) or (DuoUrn,1) && other.Chest.Count >= ChestSize) return "Malle pleine";
            if ((n,c) is (21,1 or 2) or (DuoUrn,1) &&
                (e.Relics >= 2 || (n == 21 ? ForgeRelics(s,i).Count() < c : !Rare(s).Any()))) return "Relique indisponible";
            if ((n,c) is (20,_) or (23,1) && StarTarget(p,targetId) == null ||
                n == DuoUrn && c > 1 && StarTarget(s.Players[c-2]) == null) return "Aucune cible au plateau";
            if ((n,c) is (12,3) or (20,1) or (DuoBook,3) or (DuoUrn,1) && Gift(p,giftId) == null) return "Banc sans recrue libre";
            if ((n,c) is (12,3) or (20,1) or (DuoUrn,1) && Due(s,s.Round+1) == 0) return "Aucun combat libre";
            if (n == DuoBook && c == 4 && Donation(p,donationId) == null) return "Malle vide";
            if (n == DuoBook && c == 3)
            {
                var gift = Gift(p, giftId);
                bool assisted = PairFusion(s, gift.Id);
                if (!FitsFusion(other, gift, assisted, s.PairStars) ||
                    other.Units.Count(u => u.OnBench) >= BenchSize &&
                    Partners(other, gift).Count < PartnersNeeded(gift.Stars, assisted, s.PairStars))
                    return "Banc allié plein";
            }
            if ((n,c) is (8,1) or (15,3) or (12,1))
            {
                if (p.Units.Count(u => u.OnBench) >= BenchSize) return "Banc plein";
                var ghost = s.Rival.Revenants.Find(g => g.Owner == i && g.Round > s.Round);
                if (n == 12 && ghost == null) return "Aucun Revenant libre";
                var id = n == 12 ? ghost.Id : Recruit(s,n == 15)?.Id;
                if (id == null || !FitsFusion(p,new RunUnit { Id = id, Stars = ghost != null && n == 12 ? ghost.Stars : 1 }, PairFusion(s, id), s.PairStars))
                    return "Recrue indisponible";
                if (n == 15 && s.Players.Sum(x => x.Units.Count(u => !u.OnBench && !u.Hero && Goblin(_catalog[u.Id].Definition))) < 2)
                    return "Deux gobelins requis";
            }
            return null;
        }

        private CommandResult VoteMystery(RunState s, Command cmd)
        {
            var e = s.Events;
            int seat = cmd.PlayerId;
            if (s.Players.Length != 2 || cmd.Encounter != e.Pending || (uint)cmd.Amount > 1 ||
                cmd.Amount == 1 && (!Shared(e.Pending) || !s.Rival.CanVeto(seat)))
                return new CommandResult(CommandError.Offer, "Vote invalide");
            string error = Blocked(s, seat, cmd.Slot, cmd.UnitId, cmd.Column, cmd.ItemId);
            if (error != null) return new CommandResult(CommandError.Offer, error);
            if (e.Voter == 0 || e.Voter == seat + 1)
            {
                e.Voter = seat + 1;
                e.Vote = cmd.Slot;
                e.Veto = cmd.Amount << seat;
                e.Gift = cmd.UnitId;
                e.Target = cmd.Column;
                e.Donation = cmd.ItemId;
                return Success();
            }

            int[] Pair(int previous, int current) => seat == 0 ? new[] { current, previous } : new[] { previous, current };
            var votes = Pair(e.Vote, cmd.Slot);
            var joint = Command.Mystery(s.Round, votes[0], votes[1], e.Veto | (cmd.Amount << seat),
                Pair(e.Gift, cmd.UnitId), Pair(e.Target, cmd.Column), Pair(e.Donation, cmd.ItemId));
            // Un désaccord est journalisé sur les deux postes. Les deux joueurs revotent sans débit.
            if (!ResolveMystery(s, joint).Success) e.ClearVote();
            return Success();
        }

        private CommandResult ResolveMystery(RunState s, Command cmd, bool validateOnly = false)
        {
            var e = s.Events;
            var players = s.Players;
            bool duo = players.Length == 2;
            int n = e.Pending, a = cmd.Slot, b = cmd.Column, mask = cmd.Amount;
            CommandResult Fail(string reason) => new CommandResult(CommandError.Offer, reason);
            if (cmd.PlayerId != 0 || (uint)mask > 3 || !duo && (b != 0 || mask != 0) ||
                !Shared(n) && mask != 0) return Fail("Vote invalide");
            if (new[] { cmd.Gifts,cmd.Targets,cmd.Donations }.Any(ids => ids != null && ids.Length != 2))
                return Fail("Cibles invalides");
            int GiftId(int i) => cmd.Gifts?[i] ?? 0;
            int TargetId(int i) => cmd.Targets?[i] ?? 0;
            int DonationId(int i) => cmd.Donations?[i] ?? 0;
            if (n == DuoUrn && a >= 2 && a <= 3 && StarTarget(players[a-2],TargetId(a-2)) == null)
                return Fail("Unité indisponible");
            var choices = new[] { a,b };
            for (int i = 0; i < players.Length; i++)
            {
                if ((mask & (1 << i)) != 0 && !s.Rival.CanVeto(i)) return Fail("Veto déjà utilisé");
                string error = Blocked(s,i,choices[i],GiftId(i),TargetId(i),DonationId(i));
                if (error != null) return Fail(error);
            }
            int winner = -1;
            bool nominate = n == DuoKey && a is 1 or 2 && b is 1 or 2;
            if (duo && Shared(n) && a != b && !(nominate && a == 2))
            {
                winner = mask == 1 ? 0 : mask == 2 ? 1 :
                    new Pcg32(s.Seed,0).Fork("event/vote/" + Cards[n].id).NextInt(2);
                int selected = choices[winner];
                if (Price(e,selected) > 0) return Fail("Les deux joueurs doivent accepter la dépense.");
                string error = Blocked(s,1-winner,selected);
                if (error != null) return Fail(error);
                choices[1-winner] = selected;
            }
            if (n == DuoUrn && (a >= 2 || b >= 2) && a != b) return Fail("Accord requis pour le Voile.");
            if (n == 5 && a == 1 && b == 1) return Fail("Un seul dormeur à la fois.");
            if (duo && a == b && (n,a) == (DuoUrn,1) &&
                (e.Relics > 0 || Rare(s).Count() < 2)) return Fail("Deux reliques indisponibles.");
            if (duo && n == 21 && a is 1 or 2 && b is 1 or 2 && e.Relics > 0)
                return Fail("Une seule relique disponible.");
            if (duo && a == b && (n,a) is (DuoUrn,1) or (20,1) or (12,3) &&
                Due(s,Due(s,s.Round+1)+1) == 0) return Fail("Un seul Revenant possible.");
            string exclude = null;
            if (duo && a == b && (n,a) is (8,1) or (15,3))
            {
                var stock = Recruit(s,n == 15);
                if (n == 8 || stock.Remaining == 1) exclude = stock.Id;
                var second = Recruit(s,n == 15,exclude);
                if (second == null || !FitsFusion(players[1],new RunUnit { Id = second.Id }, PairFusion(s, second.Id), s.PairStars))
                    return Fail("Réserve insuffisante.");
            }
            if (n == 20 && a == 2 && b == 2 && s.Veil <= 4) return Fail("Voile insuffisant.");

            if (validateOnly) return Success();
            var decision = new MysteryDecision
            {
                Round = s.Round, First = a, Second = b, VetoMask = mask, Winner = winner,
                Gifts = new[] { GiftId(0),GiftId(1) }, Targets = new[] { TargetId(0),TargetId(1) },
                Donations = new[] { DonationId(0),DonationId(1) }, Gold = players.Select(p => -p.Lueurs).ToArray()
            };
            // Les cessions sont prélevées simultanément, avant toute fusion chez le destinataire.
            if (n == DuoBook && duo)
            {
                var units = players.Select((p,i) => Gift(p,GiftId(i))).ToArray();
                var items = players.Select((p,i) => Donation(p,DonationId(i))).ToArray();
                for (int i = 0; i < 2; i++)
                {
                    if (choices[i] == 3) players[i].Units.Remove(units[i]);
                    if (choices[i] == 4) players[i].Chest.Remove(items[i]);
                }
                for (int i = 0; i < 2; i++)
                {
                    var recipient = players[1-i];
                    bool gave = choices[i] is 1 or 3 or 4;
                    if (choices[i] == 1) { players[i].Lueurs -= 5; recipient.Lueurs += 5; }
                    if (choices[i] == 3) Receive(s, recipient,units[i],null);
                    if (choices[i] == 4) recipient.Chest.Add(items[i]);
                    if (gave) players[i].Lueurs += choices[1-i] is 1 or 3 or 4 ? 5 : 3;
                    else if (choices[i] == 2) players[i].Lueurs += 2;
                }
            }

            if (winner >= 0 && ((mask & (1 << winner)) != 0 || nominate)) s.Rival.Spent[winner] = true;
            if (n == DuoKey && choices[0] is 1 or 2)
            {
                if (nominate && a == 2 && b == 1)
                    foreach (var p in players) p.Lueurs += 5;
                else
                {
                    int owner = choices[0]-1;
                    players[owner].Chest.Add(NewItem(s,EventItem(s,owner,0)));
                    players[1-owner].Lueurs += nominate && a != b ? 3 : 6;
                }
            }
            var tavern = n == Tavern ? Enumerable.Range(0, players.Length).Select(i => TavernOffer(s, i)).ToArray() : null;
            var applied = new HashSet<int>();
            var relics = Rare(s).ToList();
            for (int i = 0; i < players.Length; i++)
            {
                int c = choices[i];
                if (c == 0 || n == DuoBook) continue;
                var p = players[i];
                bool first = applied.Add(c);
                if (IsVisit(n))
                {
                    p.Lueurs += ResidentGold(s,i,c);
                    continue;
                }
                int roll = Roll(s,c);
                void Veil(int delta)
                {
                    if (first || n == 20) s.Veil = Math.Max(1,Math.Min(VeilLimit(s.Threat),s.Veil + delta));
                }
                void Risk() => s.Rival.AcceptMalus(s.Round);
                void Star(PlayerState owner)
                {
                    var target = StarTarget(owner,TargetId(Array.IndexOf(players,owner)));
                    target.GrantedCopies += RivalTables.Copies(target.Stars+1) - RivalTables.Copies(target.Stars);
                    target.Stars++;
                    Awaken(target);
                }
                void RelicFor(PlayerState owner, int index = 0)
                {
                    string id = relics[index];
                    if (ManorItems.Find(id).Rarity == ItemRarity.Relic)
                    {
                        if (s.ClaimedRelics.Contains(id)) id = Rare(s).First();
                        if (ManorItems.Find(id).Rarity == ItemRarity.Relic) s.ClaimedRelics.Add(id);
                    }
                    owner.Chest.Add(NewItem(s,id));
                    e.Relics++;
                }
                void Item(int index = 0) => p.Chest.Add(NewItem(s,EventItem(s,i,index)));
                void Slot(ItemSlot slot) => p.Chest.Add(NewItem(s,Commons.First(id => ItemById(id).Slot == slot)));
                void Sacrifice()
                {
                    var u = Gift(p,GiftId(i));
                    p.Units.Remove(u);
                    int due = Due(s,s.Round+1);
                    int stars = Math.Min(u.Stars,Plan[due].RivalMaxStars);
                    int cost = GetCost(u.Id);
                    int copies = RivalTables.Copies(u.Stars) - u.GrantedCopies;
                    while (stars > 1 && (RivalTables.Copies(stars) > copies || cost * RivalTables.Copies(stars) > _rival.Income(Plan[due],duo))) stars--;
                    s.Reserve.Single(x => x.Id == u.Id).Remaining += copies - RivalTables.Copies(stars);
                    s.Rival.Revenants.Add(new Revenant { Round = due, Owner = i, InstanceId = u.InstanceId,
                        Id = u.Id, Stars = stars, Price = cost * RivalTables.Copies(stars) });
                }
                switch (n)
                {
                    case Tavern:
                        var offer = tavern[i];
                        p.Lueurs -= offer.price;
                        if (offer.stars == 0)
                        {
                            var chosen = SealTargets(p).Single(u => u.InstanceId == TargetId(i));
                            chosen.GrantedCopies += 2;
                            chosen.Stars = 2;
                            Awaken(chosen);
                        }
                        else
                        {
                            s.Reserve.Single(x => x.Id == offer.id).Remaining--;
                            var recruit = new RunUnit { Id = offer.id, InstanceId = s.NextUnitId++, Stars = offer.stars,
                                GrantedCopies = RivalTables.Copies(offer.stars) - 1, OnBench = true,
                                Column = Enumerable.Range(0, BenchSize).First(k => !p.Units.Any(u => u.OnBench && u.Column == k)) };
                            Awaken(recruit);
                            p.Units.Add(recruit);
                        }
                        break;
                    case 1:
                        Slot(ItemSlot.Weapon);
                        if (c == 2) { Slot(ItemSlot.Adornment); if (roll < 50) Veil(-3); }
                        break;
                    case 2: p.Lueurs += roll < (c == 1 ? 50 : 40) ? 2 * Price(e,c) : -Price(e,c); break;
                    case 3: e.Promise = c; if (c == 1) Veil(2); else p.Lueurs += 6 + Reputation(e,1); break;
                    case 4: e.Chess = c; p.Lueurs += c == 1 ? 3 : -4; if (c == 2) Risk(); break;
                    case 5:
                        if (c == 1) Veil(3);
                        else { e.Mana[i] = 20; if (roll < 30) Veil(-1); }
                        break;
                    case 6:
                        if (c == 1) { p.Lueurs += 6; Risk(); }
                        else
                        {
                            p.Lueurs -= 3;
                            if (first) { s.Rival.Interest = Math.Max(0,s.Rival.Interest-1); s.Rival.Causes = "révérence"; }
                        }
                        break;
                    case 7:
                        p.Lueurs += c == 1 ? 8 : 3;
                        if (c == 1) { e.EnemyStar[i] = true; Risk(); }
                        else if (roll < 25) Veil(-1);
                        break;
                    case 8 when c == 1:
                    case 15 when c == 3:
                        var stock = Recruit(s,n == 15,i == 1 ? exclude : null);
                        stock.Remaining--;
                        Receive(s, p,new RunUnit { Id = stock.Id, InstanceId = s.NextUnitId++ },null);
                        break;
                    case 8: p.Lueurs += 3; p.FreeRoll = true; break;
                    case 9:
                        bool bold = e.Chess == 2;
                        if (c == 2) p.Lueurs += 4;
                        else if (roll < (bold ? 60 : 50)) { p.Lueurs += bold ? 12 : 4; e.Budget = bold ? -50 : -20; }
                        else if (bold) Risk();
                        else p.Lueurs -= 2;
                        break;
                    case 10:
                        p.Lueurs -= Price(e,c);
                        if (c == 2) e.Loans |= 1 << i;
                        else Item(c == 1 ? 0 : 1);
                        break;
                    case 11:
                        if (c == 1)
                        {
                            int plan = new Pcg32(s.Seed,0).Fork("rival/act-3/plan").NextInt(3);
                            s.Rival.ActPlan[2] = RivalTables.Plans[plan == 2 ? 5 : 4].id;
                        }
                        else { e.Blind = true; if (roll < 25) Risk(); }
                        break;
                    case 12:
                        if (c == 1)
                        {
                            var g = s.Rival.Revenants.First(x => x.Owner == i && x.Round > s.Round);
                            var unit = new RunUnit { Id = g.Id, InstanceId = g.InstanceId, Stars = g.Stars, Returned = true };
                            if (unit.Stars > 1) Awaken(unit);
                            Receive(s, p,unit,null);
                            s.Rival.Revenants.Remove(g);
                            p.Lueurs -= 5;
                        }
                        else if (c == 2) { p.Lueurs -= 2; e.ProtectedSales[i] = 2; }
                        else { Sacrifice(); p.Lueurs += 8; }
                        break;
                    case 13:
                        if (c == 2) e.Mana[i] = 10;
                        else if (roll < 40)
                        {
                            if (e.Relics < 2 && Rare(s).Any()) RelicFor(p);
                            else Item();
                        }
                        else Veil(-3);
                        break;
                    case 14:
                        if (c == 1) { p.Lueurs -= 5; Veil(4); e.Budget = 15; Risk(); }
                        else { p.Lueurs += 9; Risk(); if (roll < 40) Veil(-2); }
                        break;
                    case 15: if (c == 1) p.Lueurs += 6; else { Item(); if (roll < 40) Veil(-2); } break;
                    case 16: e.Mana[i] = c == 1 ? 20 : 10; if (c == 1) { e.EnemyStar[i] = true; Risk(); } break;
                    case 17:
                        if (c == 1) { Veil(e.Promise == 1 ? 4 : 2); if (e.Promise == 1) e.Mana[i] = 15; }
                        else { p.Lueurs += 10; Veil(e.Promise == 1 ? -2 : -3); }
                        break;
                    case 18:
                        if (LoanPaid(s,i)) { p.Lueurs += c == 1 ? 12 : 6; if (c == 2) Item(); }
                        else if (c == 1) p.Lueurs += 3;
                        else Slot(ItemSlot.Adornment);
                        break;
                    case 19:
                        if (c == 1) { p.Lueurs += 8 + Reputation(e,3); e.Budget = 15; Risk(); }
                        else if (c == 2) { Veil(-2); e.Budget = -30; }
                        else { e.Bearer[i] = Ordered(p.Units.Where(u => !u.OnBench)).First().InstanceId; if (roll < 50) Veil(-1); }
                        break;
                    case 20: if (c == 1) Sacrifice(); else Veil(-2); Star(p); break;
                    case 21:
                        if (c <= 2)
                        {
                            foreach (var metal in Metals(p).Take(2).ToList())
                            {
                                p.Chest.Remove(metal);
                                foreach (var u in p.Units) u.Items.Remove(metal);
                            }
                            RelicFor(p,i + (c-1)*players.Length);
                        }
                        else { p.Lueurs -= 8; Item(c-3); }
                        break;
                    case 22:
                        if (c == 1) { e.Budget = -35; if (roll < 40) Veil(-3); }
                        else { p.Lueurs += 6; Risk(); }
                        break;
                    case 23:
                        if (c == 2) p.Lueurs += 3;
                        else if (roll < 30) Star(p);
                        else if (roll < 70) p.Lueurs += 8;
                        else Veil(-2);
                        break;
                    case 24: if (c == 1) Item(); else if (c == 2) p.Lueurs += 9; else { p.Lueurs -= 3; Veil(2); } break;
                    case DuoKey:
                        if (c == 3) { if (roll < 50) Item(); else Veil(-2); }
                        break;
                    case DuoUrn:
                        if (c == 1) { Sacrifice(); RelicFor(players[1-i]); }
                        else if (first) { Veil(-3); Star(players[c-2]); }
                        break;
                }
            }

            for (int i = 0; i < players.Length; i++) decision.Gold[i] += players[i].Lueurs;
            if (AvailableEncounter(n, players.Length))
            {
                e.Seen.Add(n);
                e.Choices.Add(decision);
            }
            e.ClearVote();
            e.Pending = 0;
            e.Observer = 0;
            e.LegacyRoom = false;
            foreach (var p in players) SyncRelics(p);
            AdvanceOaths(s, bowed: n == 6 && applied.Contains(2));
            Prepare(s,e.Loot,e.Bonus, n == 5 ? Array.IndexOf(choices,1) : -1);
            foreach (var p in players)
                if (p.Tree.HasDomain(CampChoice.Incense)) p.FreeRoll = true;
            if (n == 11 && choices[0] == 1)
                foreach (var p in players)
                {
                    string id = p.Offers[p.Offers.Length - 1];
                    if (!string.IsNullOrEmpty(id)) s.Reserve.First(x => x.Id == id).Remaining++;
                    p.Offers[p.Offers.Length - 1] = "";
                }
            e.Loot = e.Bonus = 0;
            return Success();
        }
    }
}
