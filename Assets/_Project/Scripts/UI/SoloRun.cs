using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;

namespace RogueLikeGame.UI
{
    public sealed class SoloRun
    {
        private RunEngine _engine;
        private readonly Func<int, IEnumerable<RunEnemy>> _wave;
        public RunState State { get; private set; }
        // Siège local : 0 en solo ; en duo même écran il alterne, en ligne il est fixé par la connexion (#106).
        public int Seat { get; set; }
        /// <summary>Partie en ligne : le siège ne change jamais et les commandes passent par le lien réseau.</summary>
        public bool Remote => Link != null;
        public RogueLikeGame.Network.LockstepPeer Link { get; set; }
        public int SlotOwner(int column, bool bench = false) => bench ? Seat : column / RunEngine.ColumnsPerPlayer;
        public bool OwnsSlot(int column, bool bench = false) => SlotOwner(column, bench) == Seat;
        public PlayerState Player => State.Players[Seat];
        public CombatResult Combat { get; private set; }
        public int VeilLost { get; private set; }
        public int Income { get; private set; }
        public bool LevelUp { get; private set; }
        public string RunId { get; private set; } = Guid.NewGuid().ToString("N");

        public SoloRun(RunEngine engine, ulong seed, Func<int, IEnumerable<RunEnemy>> wave, int players = 1, int challengeMode = 0, int threat = 0, bool discovery = false, int relicPool = 0, int engineItemPool = -1,
            int starsVariant = 0, int retryVariant = 0, bool legacyRotation = false)
        {
            _engine = engine;
            _wave = wave;
            State = engine.Create(seed, players, challengeMode, threat, discovery, relicPool, engineItemPool, starsVariant, retryVariant, legacyRotation);
        }

        [Serializable]
        private sealed class Checkpoint
        {
            public RunState Run;
            public string Id;
            public int Cursor, Seat, ReplayVersion;
            public Lesson Tutorial;
        }

        public Lesson SavedLesson { get; private set; }

        public string Save(int cursor = 0, Lesson tutorial = Lesson.Off) =>
            UnityEngine.JsonUtility.ToJson(new Checkpoint { ReplayVersion = 5, Run = State, Id = RunId, Seat = Seat, Cursor = cursor, Tutorial = tutorial });

        public static bool MatchesSave(string json, string runId)
        {
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                var saved = UnityEngine.JsonUtility.FromJson<Checkpoint>(json);
                return saved?.Run != null && (string.IsNullOrEmpty(saved.Id) || saved.Id == runId);
            }
            catch (ArgumentException) { return false; }
        }

        public static (bool retry, bool lobby, bool confirmRetry) EndActions(RunPhase phase, bool online, bool hasSave)
        {
            bool ended = phase is RunPhase.Won or RunPhase.Lost;
            return (ended && !online, ended && online, ended && !online && hasSave);
        }

        public int BoardRevision => Link?.Log.Count ?? 0;

        public bool CanDrop(RunUnit source, int revision) =>
            source != null && State.Phase == RunPhase.Preparation && !Player.Ready &&
            (Link == null || Link.Joined && !Link.Waiting) &&
            revision == BoardRevision && CurrentSelection(source) == source;

        public RunUnit CurrentSelection(RunUnit selected) =>
            selected == null ? null : Player.Units.Find(u => u.InstanceId == selected.InstanceId);

        public string CatchUp(IReadOnlyList<Command> log, RunPhase? phase = null, string checksum = null)
        {
            for (int i = 0; i < log.Count; i++)
            {
                if (State.Phase == RunPhase.Combat && log[i].Kind != CommandKind.HoldUltimate)
                {
                    var finish = Finish();
                    if (!finish.Success) return $"Rattrapage interrompu avant la commande {i + 1} · {finish.Error}";
                }
                var applied = Apply(log[i]);
                if (!applied.Success) return $"Rattrapage interrompu à la commande {i + 1} · {applied.Error}";
            }
            // Le résultat du dernier combat n'est pas lui-même une commande.
            if (phase == RunPhase.Preparation && State.Phase == RunPhase.Combat)
            {
                var finish = Finish();
                if (!finish.Success) return "Bilan impossible · " + finish.Error;
            }
            if (phase.HasValue && State.Phase != phase ||
                !string.IsNullOrEmpty(checksum) && RogueLikeGame.Network.LockstepPeer.Checksum(State) != checksum)
                return "Rattrapage interrompu · état différent de celui de l’hôte.";
            return null;
        }

        public bool TryLoad(string json, out int cursor, Func<int, int?, RunEngine> engineForHeroes = null)
        {
            cursor = 0;
            if (string.IsNullOrEmpty(json)) return false;
            Checkpoint saved;
            try { saved = UnityEngine.JsonUtility.FromJson<Checkpoint>(json); }
            catch (ArgumentException) { return false; }
            var state = saved?.Run;
            bool oldJournal = state != null && state.Version < RunEngine.CurrentVersion;
            if (state?.Players?.Length is not (1 or 2) || (uint)saved.Seat >= state.Players.Length) return false;
            var engine = _engine;
            if (engineForHeroes != null)
            {
                foreach (var player in state.Players)
                    if (player?.Tree.Valid != true) return false;
                int first = state.Players[0].Tree.Hero;
                int? second = state.Players.Length == 2 ? state.Players[1].Tree.Hero : (int?)null;
                if (first == second) return false;
                engine = engineForHeroes(first, second);
            }
            else if (state.Players.Length != State.Players.Length) return false;
            if (state.Round > engine.FinalRound ||
                state.Phase is not (RunPhase.Preparation or RunPhase.Combat) ||
                !engine.ValidateLoad(state).Success || saved.Cursor < 0 ||
                Array.TrueForAll(state.Players, p => p.Ready) != (state.Phase == RunPhase.Combat)) return false;

            // Le journal est déterministe. Ne jamais appliquer le résultat avant la fin de la lecture.
            CombatResult combat = null;
            if (state.Phase == RunPhase.Combat)
            {
                var enemies = state.Rival == null && _wave != null ? _wave(state.Round) : engine.EnemiesOf(state);
                combat = CombatSimulator.Run(engine.BuildCombatSetup(state, enemies));
                if (Array.Exists(state.Players, p => p.HoldFrom > combat.ActionCount)) return false;
            }
            // Un journal antérieur utilisait une autre courbe de dégâts et des Éveils dès deux étoiles.
            // La v14 initiale ne faisait pas progresser Essence partagée. Ses impacts ont pu changer.
            // Avant #160, le charme pouvait consommer une impulsion et décaler les événements.
            // #163 modifie quatre vagues et Aurun au niveau 5.
            // #165 · Les nouveaux paliers peuvent décaler le journal avec un autre allié ou une rune.
            bool familyChange = combat != null && saved.ReplayVersion < 4 &&
                Array.Exists(state.Players, p => p.Tree.Choice3 != 0 ||
                    p.Units.Exists(u => u.Hero && u.Id is "auron" or "dagslys" or "peikko" or "yunnah")) &&
                (state.Players.Length > 1 || state.Players[0].Units.Exists(u => !u.OnBench && !u.Hero) ||
                    Array.Exists(engine.TerrainFor(state), t => t.Kind == TerrainKind.Rune));
            bool turretChange = combat != null && saved.ReplayVersion < 5 &&
                Array.Exists(state.Players, p => p.Units.Exists(u => u.Hero && u.Id == "peikko" && !u.OnBench));
            if (oldJournal || familyChange || turretChange || (combat != null && saved.ReplayVersion < 3 &&
                (state.Round is 6 or 7 or 14 or 15 || state.HeroLevel == 5 &&
                    Array.Exists(state.Players, p => p.Tree.Hero == 0))) ||
                (combat != null && saved.ReplayVersion < 2 &&
                Array.Exists(state.Players, p => p.Units.Exists(u => !u.OnBench && u.Awakening > 0))) ||
                (combat != null && saved.ReplayVersion == 0 && state.HeroLevel > 1 &&
                Array.Exists(state.Players, p => p.Tree.Hero == 0 && p.Tree.Choice4 == 0)))
                saved.Cursor = 0;
            if (saved.Cursor > (combat?.Events.Count ?? 0)) return false;
            _engine = engine;
            Seat = saved.Seat;
            State = state;
            // Une ancienne sauvegarde n'avait qu'un emplacement local, sans identifiant.
            RunId = string.IsNullOrEmpty(saved.Id) ? "legacy-" + state.Seed : saved.Id;
            SavedLesson = saved.Tutorial;
            Combat = combat;
            LevelUp = false;
            Income = VeilLost = 0;
            cursor = saved.Cursor;
            return true;
        }

        public RunEngine Engine => _engine;
        private IEnumerable<RunEnemy> Wave => State.Rival == null ? _wave?.Invoke(State.Round) : null;
        public IEnumerable<RunEnemy> Enemies => !_engine.HasCombat(State) ? Array.Empty<RunEnemy>() : Wave is IEnumerable<RunEnemy> wave
            ? _engine.PlaceEnemies(State, wave) : _engine.EnemiesOf(State);
        public IReadOnlyList<(int actor, long time, UnitPlacement placement)> Forecast(int count, Command move = null) =>
            _engine.ForecastTurnOrder(State, Wave, count, move);
        public int Sale(RunUnit unit) => _engine.SellValue(unit);
        /// <summary>Une commande du joueur local : en ligne, elle passe par le lien qui la numérote (#106).</summary>
        public CommandResult Send(Command command) => Link != null ? Link.Submit(command) : Apply(command);

        /// <summary>Applique une commande déjà ordonnée (locale, ou reçue de l'hôte en ligne).</summary>
        public CommandResult Apply(Command command)
        {
            if (command?.Kind == CommandKind.HoldUltimate)
            {
                var applied = _engine.ApplyHold(State, command, Combat, Wave, out var future);
                Combat = future;
                return applied;
            }
            var result = _engine.Apply(State, command, online: Remote);
            if (result.Success && command.Kind == CommandKind.Ready && State.Round != command.Round)
                Combat = null;
            if (result.Success && State.Phase == RunPhase.Combat)
                Combat = CombatSimulator.Run(_engine.BuildCombatSetup(State, Wave));
            return result;
        }

        public string DefeatNextStep()
        {
            if (State.Attempt == 0) return $"Tu avances en salle {State.Round}";
            string text = $"Même gardien, tentative {State.Attempt + 1}";
            if (State.Compensation)
            {
                text += $" · +{State.CompensationLights} lueurs incluses";
                if (Player.BonusFreeRolls > 0) text += " · 1 relance offerte";
            }
            if (State.Determination > 0) text += $" · Détermination +{State.Determination} % PV et ATQ";
            return text;
        }

        public CommandResult Finish()
        {
            int before = Player.Lueurs, veil = State.Veil;
            int level = State.HeroLevel;
            var result = _engine.ApplyCombatResult(State, Combat);
            LevelUp = result.Success && State.HeroLevel > level;
            if (result.Success)
            {
                Income = Player.Lueurs - before;
                VeilLost = veil - State.Veil;
            }
            return result;
        }
    }

    public static class PrototypeText
    {
        public static string Initials(string name)
        {
            var words = name.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            return words.Length > 1 ? $"{words[0][0]}{words[1][0]}".ToUpperInvariant()
                : name.Substring(0, Math.Min(2, name.Length)).ToUpperInvariant();
        }

        public static string ElementName(Element element) =>
            UiText.Name("element." + element, UiText.T("element.None"));

        public static string Offer(Race race, Element element, int cost)
        {
            string people = UiText.Name("race." + race, race.ToString());
            string rarity = UiText.T("ui.shop.rarity." + cost);
            return UiText.T("ui.shop.tags", people, ElementName(element)) + "\n" + rarity;
        }
    }
}
