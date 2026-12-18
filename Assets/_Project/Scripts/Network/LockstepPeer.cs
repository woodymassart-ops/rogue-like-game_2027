using System;
using System.Collections.Generic;
using System.Globalization;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

namespace RogueLikeGame.Network
{
    /// <summary>Un canal de messages texte, fiable et ordonné (Relay en jeu, mémoire en test).</summary>
    public interface IMessageLink
    {
        bool IsOpen { get; }
        void Send(string message);
        bool TryReceive(out string message);
        /// <summary>Fait avancer le transport (une fois par image en jeu).</summary>
        void Tick();
        void Close();
    }

    /// <summary>Paire de liens en mémoire pour les tests : ce que l'un envoie, l'autre le reçoit.</summary>
    public sealed class MemoryLink : IMessageLink
    {
        private readonly Queue<string> _inbox = new Queue<string>();
        private MemoryLink _other;
        private bool _open = true;

        public static (MemoryLink a, MemoryLink b) Pair()
        {
            var a = new MemoryLink();
            var b = new MemoryLink();
            a._other = b;
            b._other = a;
            return (a, b);
        }

        public MemoryLink Reconnect()
        {
            if (!_open || _other._open) throw new InvalidOperationException();
            _inbox.Clear();
            _other = new MemoryLink { _other = this };
            return _other;
        }

        public bool IsOpen => _open && _other._open;
        public void Send(string message) { if (IsOpen) _other._inbox.Enqueue(message); }
        public bool TryReceive(out string message)
        {
            if (_inbox.Count > 0) { message = _inbox.Dequeue(); return true; }
            message = null;
            return false;
        }
        public void Tick() { }
        public void Close() => _open = false;
        /// <summary>Test : injecte un message brut, par exemple un doublon ou un message hors d'ordre.</summary>
        public void Inject(string message) => _inbox.Enqueue(message);
    }

    /// <summary>
    /// Coop en ligne en lockstep (#106, docs/tech/coop-en-ligne.md). L'hôte numérote toutes les commandes, les siennes
    /// et celles de l'allié, puis les diffuse : les deux machines appliquent exactement la même suite au même moteur
    /// déterministe. Rien de l'état n'est envoyé, seulement les commandes, une poignée de main et des sommes de contrôle.
    /// </summary>
    public sealed class LockstepPeer
    {
        public const int Protocol = 16;
        public static readonly string EncounterHash = Hash(RunEngine.EncounterCatalog);
        public bool Waiting { get; private set; }
        public bool Alone { get; private set; }
        public RunPhase? SnapshotPhase { get; private set; }
        public string SnapshotSum { get; private set; }
        private readonly Func<RunPhase> _phase;
        public event Action CheckpointChanged;

        private double _waitingSince;
        public const int DefaultWaitSeconds = 300;

        public int RemainingWait(double now, int seconds = DefaultWaitSeconds) =>
            Waiting ? (int)Math.Ceiling(Math.Max(0, Math.Max(1, seconds) - Math.Max(0, now - _waitingSince))) : 0;

        public void ContinueAlone()
        {
            if (!IsHost || !Waiting) return;
            Alone = true;
            Partner = false;
            _requests.Clear();
            Waiting = false;
            _link.Close();
        }

        // Le lecteur le plus avancé fixe la première action modifiable. Sur le canal
        // ordonné, les deux commandes éventuelles et leurs empreintes précèdent la reprise.
        public Func<int> NextCombatAction { get; set; }
        public Func<ulong> CombatFingerprint { get; set; }
        public bool Synchronizing { get; private set; }
        private readonly Command[] _holds = new Command[2];
        public int ResumeAction { get; private set; }
        private double _now, _holdDeadline;

        private void Freeze(Command order)
        {
            _holds[order.PlayerId] = order;
            if (Synchronizing) return;
            Synchronizing = true;
            _holdDeadline = _now + 8;
            _link.Send(FormattableString.Invariant($"FREEZE|{_log.Count}"));
        }

        private void ResolveHolds(int guestAction)
        {
            int hostAction = NextCombatAction?.Invoke() ?? 0;
            foreach (var order in _holds)
            {
                if (order == null || hostAction <= 0 || guestAction <= 0 || SkipAgreed) continue;
                order.FromAction = Math.Max(ResumeAction, Math.Max(hostAction, guestAction));
                var result = Order(order);
                if (result.Success) Applied?.Invoke(order, result);
            }
            Array.Clear(_holds, 0, _holds.Length);
            _link.Send("THAW");
        }

        private readonly int[] _speeds = { 1, 1 };
        private int _skipMask;
        public int MySpeed => _speeds[Seat];
        public int AllySpeed => _speeds[1 - Seat];
        public int PlaybackSpeed => Math.Min(MySpeed, AllySpeed);
        public bool WantsSkip => (_skipMask & (1 << Seat)) != 0;
        public bool AllyWantsSkip => (_skipMask & (1 << (1 - Seat))) != 0;
        public bool SkipAgreed => _skipMask == 3;
        public event Action PlaybackChanged;

        public void ChooseSpeed(int speed)
        {
            if (!ValidSpeed(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
            RequestPlayback(speed);
        }

        public void ToggleSkip() => RequestPlayback(0);

        private static bool ValidSpeed(int speed) => speed == 1 || speed == 2 || speed == 4;

        private void RequestPlayback(int value)
        {
            if (!Partner || Waiting || Synchronizing) return;
            if (IsHost) ChangePlayback(0, value);
            else _link.Send(FormattableString.Invariant($"PLAY|{_log.Count}|{value}"));
        }

        private void ChangePlayback(int seat, int value)
        {
            if (SkipAgreed) return;
            if (value == 0) _skipMask ^= 1 << seat;
            else if (ValidSpeed(value)) _speeds[seat] = value;
            else return;
            SendPlayback();
            PlaybackChanged?.Invoke();
        }

        private void SendPlayback() => _link.Send(FormattableString.Invariant(
            $"PLAYBACK|{_log.Count}|{_speeds[0]}|{_speeds[1]}|{_skipMask}"));
        public int StarsVariant { get; private set; }
        public int RetryVariant { get; private set; }
        public int Threat { get; private set; }
        public HeroTree HostTree { get; private set; }
        public HeroTree GuestTree { get; private set; }
        private bool _initialized;
        public event Action<HeroTree> GuestPrepared;

        private readonly IMessageLink _link;
        private readonly Func<Command, CommandResult> _apply;
        private readonly Func<bool> _canApply;
        private readonly Func<string> _checksum;
        private readonly List<Command> _log = new List<Command>();
        private readonly SortedDictionary<int, Command> _ahead = new SortedDictionary<int, Command>();
        private readonly Queue<(int revision, Command command)> _requests = new Queue<(int, Command)>();
        private readonly Dictionary<int, string> _mine = new Dictionary<int, string>();
        private readonly Dictionary<int, string> _theirs = new Dictionary<int, string>();
        private bool _wasOpen, _resumed;

        public bool IsHost { get; }
        public int Seat => IsHost ? 0 : 1;
        public string Version { get; }
        public string Catalog { get; }
        public ulong Seed { get; private set; }
        public string[] SnapshotRoster { get; private set; }
        public bool LegacyRotation { get; private set; }
        public Func<string[]> CurrentRoster { private get; set; }
        public bool Joined { get; private set; }
        public bool Partner { get; private set; }
        public string Refusal { get; private set; }
        public IReadOnlyList<Command> Log => _log;

        /// <summary>Une commande ordonnée a été appliquée sans passer par <see cref="Submit"/> sur cette machine.</summary>
        public event Action<Command, CommandResult> Applied;
        /// <summary>L'invité a reçu la graine et le journal : créer la partie, la rejouer, puis appeler <see cref="Resume"/>.</summary>
        public event Action<ulong, IReadOnlyList<Command>> Welcomed;
        public event Action<string> Desynced;
        public event Action Disconnected;
        public event Action PartnerJoined;

        public LockstepPeer(bool host, IMessageLink link, string version, string catalog, ulong seed,
            Func<Command, CommandResult> apply, Func<bool> canApply = null, Func<string> checksum = null,
            HeroTree? tree = null, int threat = 0, int starsVariant = 0, int retryVariant = 0, Func<RunPhase> phase = null)
        {
            var selection = tree ?? new HeroTree { Hero = host ? 0 : 1 };
            if ((uint)starsVariant > 3 || (uint)retryVariant > 3 || !selection.Valid || (uint)threat > 5) throw new ArgumentException("Préparation invalide.");
            if (host) { StarsVariant = starsVariant; RetryVariant = retryVariant; Threat = threat; HostTree = selection; }
            IsHost = host;
            _link = link ?? throw new ArgumentNullException(nameof(link));
            Version = version ?? "";
            Catalog = catalog ?? "";
            Seed = seed;
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _canApply = canApply ?? (() => true);
            _checksum = checksum;
            _phase = phase;
            Joined = host;
            if (!host) _link.Send(Join("HELLO", Protocol.ToString(CultureInfo.InvariantCulture), Version, Catalog, JsonUtility.ToJson(selection), EncounterHash));
        }

        /// <summary>Une commande du joueur local. L'hôte l'applique tout de suite ; l'invité attend l'écho.</summary>
        public CommandResult Submit(Command command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            if (Waiting || !IsHost && !Joined) return CommandResult.Pending();
            command.PlayerId = Seat;
            if (command.Kind == CommandKind.HoldUltimate && Partner)
            {
                if (Synchronizing || SkipAgreed) return CommandResult.Pending();
                if (IsHost) { Freeze(command); return CommandResult.Pending(); }
                Synchronizing = true;
            }
            if (!IsHost)
            {
                _link.Send(Join("REQ", _log.Count.ToString(CultureInfo.InvariantCulture), ToJson(command)));
                return CommandResult.Pending();
            }
            return Order(command);
        }

        /// <summary>Hôte seul : joue une commande à la place d'un siège (allié parti).</summary>
        public CommandResult SubmitFor(int seat, Command command)
        {
            if (!IsHost || Partner || Waiting || command.Kind == CommandKind.HoldUltimate) return CommandResult.Pending();
            command.PlayerId = seat;
            return Order(command);
        }

        /// <summary>À appeler une fois par image : lit le lien, applique ce qui peut l'être, détecte la déconnexion.</summary>
        public void Pump(double now = 0)
        {
            if (Alone) return;
            _now = now;
            _link.Tick();
            // Expiration réseau avant confirmation, sans dépenser la retenue.
            if (IsHost && Synchronizing && now >= _holdDeadline && (_holds[0] != null || _holds[1] != null))
                ResolveHolds(0);
            if (_link.IsOpen) _wasOpen = true;
            while (_link.IsOpen && Refusal == null && _link.TryReceive(out string message)) Handle(message);
            if (_link.IsOpen) Flush();
            if (_wasOpen && !_link.IsOpen)
            {
                _requests.Clear();
                _ahead.Clear();
                _mine.Clear();
                _theirs.Clear();
                _wasOpen = false;
                _resumed = false;
                Synchronizing = false;
                Array.Clear(_holds, 0, _holds.Length);
                if (IsHost && Partner && !Waiting)
                {
                    ResumeAction = Math.Max(ResumeAction, NextCombatAction?.Invoke() ?? 0);
                    CheckpointChanged?.Invoke();
                    _waitingSince = now;
                    Waiting = true;
                }
                if (!IsHost) Joined = false;
                Partner = false;
                _skipMask = 0;
                _speeds[1 - Seat] = 1;
                Disconnected?.Invoke();
            }
        }

        /// <summary>Invité : le journal reçu a été rejoué jusqu'à <paramref name="applied"/> commandes.</summary>
        public void Resume(int applied)
        {
            if (IsHost || !Partner || applied != _log.Count) return;
            Joined = true;
            _link.Send("RESUMED");
            Flush();
        }

        private CommandResult Order(Command command)
        {
            var result = _apply(command);
            if (!result.Success) return result;
            int seq = _log.Count;
            _log.Add(command);
            _link.Send(Join("CMD", seq.ToString(CultureInfo.InvariantCulture), ToJson(command)));
            AfterApply(seq, command);
            CheckpointChanged?.Invoke();
            return result;
        }

        private void Flush()
        {
            if (!_link.IsOpen || Waiting) return;
            if (IsHost)
            {
                while (_requests.Count > 0 && _canApply())
                {
                    var (revision, command) = _requests.Dequeue();
                    // Un second geste avant l’écho ne doit pas échanger une nouvelle paire.
                    // Les déplacements sur l’autre moitié sont indépendants.
                    if (command.Kind is CommandKind.MoveUnit or CommandKind.PlaceUnit &&
                        !CurrentBoard(revision))
                    {
                        _link.Send("NACK|0|Le plateau a changé.");
                        continue;
                    }
                    var result = Order(command);
                    if (result.Success) Applied?.Invoke(command, result);
                    else _link.Send(Join("NACK", ((int)result.Code).ToString(CultureInfo.InvariantCulture), result.Error ?? ""));
                }
                return;
            }
            if (!Joined) return;
            while (_ahead.Count > 0)
            {
                int next = _log.Count;
                if (!_ahead.TryGetValue(next, out var command)) break;
                if (command.Kind != CommandKind.HoldUltimate && !_canApply()) break;
                _ahead.Remove(next);
                var result = _apply(command);
                if (!result.Success)
                {
                    Joined = false;
                    Desynced?.Invoke($"Commande {next} refusée chez l'invité : {result.Error}");
                    return;
                }
                _log.Add(command);
                AfterApply(next, command);
                if (!_link.IsOpen) return; // Compare peut signaler une désynchronisation et fermer le lien.
                Applied?.Invoke(command, result);
            }
        }

        private bool CurrentBoard(int revision)
        {
            if ((uint)revision > _log.Count) return false;
            for (int i = revision; i < _log.Count; i++)
                if (_log[i].Kind == CommandKind.AcceptRelay ||
                    _log[i].PlayerId == 1 && _log[i].Kind is CommandKind.BuyUnit or CommandKind.SellUnit
                        or CommandKind.MoveUnit or CommandKind.PlaceUnit or CommandKind.Ready) return false;
            return true;
        }

        private void AfterApply(int seq, Command command)
        {
            if (command.Kind == CommandKind.HoldUltimate) ResumeAction = command.FromAction;
            else { _skipMask = 0; ResumeAction = 0; }
            if (_checksum == null || Alone) return;
            string sum = _checksum();
            if (command.Kind == CommandKind.HoldUltimate && CombatFingerprint != null)
                sum += CombatFingerprint().ToString("X16", CultureInfo.InvariantCulture);
            _mine[seq] = sum;
            _link.Send(Join("SUM", seq.ToString(CultureInfo.InvariantCulture), sum));
            Compare(seq);
        }

        private void Compare(int seq)
        {
            if (!_mine.TryGetValue(seq, out var a) || !_theirs.TryGetValue(seq, out var b)) return;
            _mine.Remove(seq);
            _theirs.Remove(seq);
            if (a != b) Desynced?.Invoke($"Sommes de contrôle différentes après la commande {seq}.");
        }

        private void Handle(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            string[] part = message.Split('|');
            switch (part[0])
            {
                case "HELLO" when IsHost:
                    if (part.Length < 5 || part[1] != Protocol.ToString(CultureInfo.InvariantCulture) || part[2] != Version)
                        _link.Send(Join("REFUSE", "Version différente : mets les deux jeux à jour."));
                    else if (part[3] != Catalog)
                        _link.Send(Join("REFUSE", "Catalogue de recrues différent."));
                    else if (part.Length != 6 || part[5] != EncounterHash)
                        _link.Send(Join("REFUSE", "Catalogue de rencontres différent."));
                    else
                    {
                        if (!_initialized)
                        {
                            HeroTree tree;
                            if (!ObjectJson(part[4])) { _link.Send(Join("REFUSE", "Arbre illisible.")); return; }
                            try { tree = JsonUtility.FromJson<HeroTree>(part[4]); }
                            catch (ArgumentException) { _link.Send(Join("REFUSE", "Arbre illisible.")); return; }
                            if (!tree.Valid) { _link.Send(Join("REFUSE", "Arbre invalide.")); return; }
                            if (tree.Hero == HostTree.Hero)
                            {
                                _link.Send(Join("REFUSE", Heroes.Name(tree.Hero) + " est déjà choisi. Sélectionne un autre héros."));
                                return;
                            }
                            GuestTree = tree;
                            _initialized = true;
                            GuestPrepared?.Invoke(tree);
                        }
                        var log = Snapshot();
                        _link.Send(Join("WELCOME", Seed.ToString(CultureInfo.InvariantCulture), JsonUtility.ToJson(log)));
                        Partner = true;
                        SendPlayback();
                        CheckpointChanged?.Invoke();
                    }
                    break;
                case "RESUMED" when IsHost && Partner && !_resumed:
                    _resumed = true;
                    Waiting = false;
                    PartnerJoined?.Invoke();
                    break;
                case "WELCOME" when !IsHost && !Partner:
                    if (part.Length < 3) { Refusal = "Accueil incomplet."; return; }
                    if (!ulong.TryParse(part[1], NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
                    { Refusal = "Graine invalide."; return; }
                    string json = Rest(part, 2);
                    if (!ObjectJson(json)) { Refusal = "Préparation illisible."; return; }
                    CommandLog snapshot;
                    try { snapshot = JsonUtility.FromJson<CommandLog>(json); }
                    catch (ArgumentException) { Refusal = "Préparation illisible."; return; }
                    if (snapshot != null && (snapshot.ProtocolVersion != Protocol || snapshot.Version != Version))
                    { Refusal = "Version différente : mets les deux jeux à jour."; return; }
                    if (!ValidSnapshot(snapshot)) { Refusal = "Préparation invalide."; return; }
                    if (snapshot.Seed != seed) { Refusal = "Graine différente du journal."; return; }
                    if (snapshot.Catalog != Catalog || snapshot.Encounters != EncounterHash)
                    { Refusal = "Catalogue différent de celui de l’hôte."; return; }
                    LoadSnapshot(seed, snapshot);
                    Partner = true;
                    Welcomed?.Invoke(Seed, _log);
                    break;
                case "REFUSE" when !IsHost:
                    Refusal = part.Length > 1 ? Rest(part, 1) : "Refusé.";
                    _link.Close();
                    break;
                case "FREEZE" when !IsHost && Partner && part.Length == 2:
                    Flush();
                    Synchronizing = true;
                    int action = Number(part[1], out int index) && index == _log.Count ? NextCombatAction?.Invoke() ?? 0 : 0;
                    _link.Send(FormattableString.Invariant($"BOUND|{action}"));
                    break;
                case "BOUND" when IsHost && Partner && Synchronizing && part.Length == 2:
                    if (_holds[0] != null || _holds[1] != null)
                        ResolveHolds(Number(part[1], out int boundary) ? boundary : 0);
                    break;
                case "THAW" when !IsHost && Partner:
                    Flush();
                    Synchronizing = false;
                    _link.Send("THAWED");
                    break;
                case "THAWED" when IsHost && Partner:
                    Synchronizing = false;
                    break;
                case "PLAY" when IsHost && Partner && _resumed && part.Length == 3:
                    if (part[1] == _log.Count.ToString(CultureInfo.InvariantCulture) &&
                        int.TryParse(part[2], NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                        ChangePlayback(1, value);
                    break;
                case "PLAYBACK" when !IsHost && Partner && part.Length == 5:
                    // Le CMD du second Prêt peut précéder ce message dans le même lot.
                    Flush();
                    if (part[1] != _log.Count.ToString(CultureInfo.InvariantCulture) ||
                        !Number(part[2], out int hostSpeed) || !ValidSpeed(hostSpeed) ||
                        !Number(part[3], out int guestSpeed) || !ValidSpeed(guestSpeed) ||
                        !Number(part[4], out int mask) || (uint)mask > 3) break;
                    _speeds[0] = hostSpeed;
                    _speeds[1] = guestSpeed;
                    _skipMask = mask;
                    PlaybackChanged?.Invoke();
                    break;
                case "REQ" when IsHost && Partner && _resumed && part.Length >= 3:
                    if (!Number(part[1], out int revision)) break;
                    var request = FromJson(Rest(part, 2));
                    if (request == null) break;
                    request.PlayerId = 1; // l'invité ne joue que pour son siège
                    if (request.Kind == CommandKind.HoldUltimate)
                    {
                        if (revision == _log.Count && !SkipAgreed) Freeze(request);
                        else if (!Synchronizing) _link.Send("THAW");
                        break;
                    }
                    _requests.Enqueue((revision, request));
                    break;
                case "CMD" when !IsHost && part.Length >= 3:
                    if (!Partner || !Number(part[1], out int seq) || seq < _log.Count || _ahead.ContainsKey(seq)) break;
                    var command = FromJson(Rest(part, 2));
                    if (command != null) _ahead[seq] = command;
                    break;
                case "SUM" when part.Length >= 3:
                    if (!Partner || !Number(part[1], out int at) || part.Length != 3 || part[2].Length == 0) break;
                    _theirs[at] = part[2];
                    Compare(at);
                    break;
                case "NACK" when !IsHost:
                    Flush();
                    if (_link.IsOpen) Applied?.Invoke(null, default);
                    break;
            }
        }

        private CommandLog Snapshot() => new CommandLog
        {
            ProtocolVersion = Protocol, Version = Version, Catalog = Catalog, Encounters = EncounterHash, Seed = Seed,
            Roster = CurrentRoster?.Invoke() ?? SnapshotRoster,
            ResumeAction = _phase?.Invoke() == RunPhase.Combat ? ResumeAction : 0,
            Commands = _log.ToArray(), StarsVariant = StarsVariant, RetryVariant = RetryVariant,
            Threat = Threat, HostTree = HostTree, GuestTree = GuestTree,
            HasPhase = _phase != null, Phase = _phase?.Invoke() ?? RunPhase.Preparation,
            Sum = _checksum?.Invoke()
        };

        public string SaveHost() => IsHost && _initialized ? JsonUtility.ToJson(Snapshot()) : null;

        public bool RestoreHost(string json, double now = 0)
        {
            if (!IsHost || _initialized || string.IsNullOrEmpty(json) || !ObjectJson(json)) return false;
            CommandLog snapshot;
            try { snapshot = JsonUtility.FromJson<CommandLog>(json); }
            catch (ArgumentException) { return false; }
            if (!ValidSnapshot(snapshot) || snapshot.ProtocolVersion != Protocol || snapshot.Version != Version ||
                snapshot.Catalog != Catalog || snapshot.Encounters != EncounterHash ||
                !snapshot.HasPhase || string.IsNullOrEmpty(snapshot.Sum)) return false;
            LoadSnapshot(snapshot.Seed, snapshot);
            _initialized = true;
            _waitingSince = now;
            Waiting = true;
            return true;
        }

        private static bool ValidSnapshot(CommandLog snapshot) =>
            snapshot?.Commands != null && !Array.Exists(snapshot.Commands, c => !ValidCommand(c)) &&
            (uint)snapshot.StarsVariant <= 3 && (uint)snapshot.RetryVariant <= 3 &&
            snapshot.HostTree.Valid && snapshot.GuestTree.Valid && snapshot.HostTree.Hero != snapshot.GuestTree.Hero &&
            (uint)snapshot.Threat <= 5 && snapshot.Phase is RunPhase.Preparation or RunPhase.Combat;

        private void LoadSnapshot(ulong seed, CommandLog snapshot)
        {
            Seed = seed;
            SnapshotRoster = snapshot.Roster;
            LegacyRotation = !(SnapshotRoster?.Length > 0);
            StarsVariant = snapshot.StarsVariant;
            RetryVariant = snapshot.RetryVariant;
            Threat = snapshot.Threat;
            HostTree = snapshot.HostTree;
            GuestTree = snapshot.GuestTree;
            SnapshotPhase = snapshot.HasPhase ? snapshot.Phase : null;
            SnapshotSum = snapshot.Sum;
            ResumeAction = snapshot.ResumeAction;
            _log.Clear();
            _log.AddRange(snapshot.Commands);
        }

        [Serializable]
        private sealed class CommandLog
        {
            public int ProtocolVersion, ResumeAction;
            public string Version, Catalog, Encounters, Sum;
            public string[] Roster;
            public ulong Seed;
            public bool HasPhase;
            public RunPhase Phase;
            public int Threat, StarsVariant, RetryVariant;
            public HeroTree HostTree, GuestTree;
            public Command[] Commands;
        }

        private static bool Number(string value, out int number) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);

        private static bool ObjectJson(string value) => value.Length >= 2 && value[0] == '{' && value[value.Length - 1] == '}';

        private static bool ValidCommand(Command command) => command != null && command.Round > 0 &&
            (uint)command.PlayerId < 2 && command.Kind != CommandKind.None && Enum.IsDefined(typeof(CommandKind), command.Kind);

        private static string ToJson(Command command) => JsonUtility.ToJson(command);
        private static Command FromJson(string json)
        {
            if (!ObjectJson(json)) return null;
            try
            {
                var command = JsonUtility.FromJson<Command>(json);
                return ValidCommand(command) ? command : null;
            }
            catch (ArgumentException) { return null; }
        }

        // Le JSON ne contient pas de « | » hors chaînes de texte : on recolle tout de même la fin par sécurité.
        private static string Rest(string[] part, int from) => string.Join("|", part, from, part.Length - from);
        private static string Join(params string[] fields) => string.Join("|", fields);

        /// <summary>Somme de contrôle d'un état de partie : SHA-256 de sa forme JSON, en hexadécimal court.</summary>
        public static string Checksum(RunState state)
        {
            string json = JsonUtility.ToJson(state);
            // Les anciens journaux ont été signés avant l’ajout de ce champ à RunState.
            if (state.Roster == null)
                json = json.Replace("\"Roster\":[],", "").Replace("\"Roster\":null,", "");
            return Hash(json);
        }

        private static string Hash(string json)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            byte[] hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json));
            return BitConverter.ToString(hash, 0, 12).Replace("-", "");
        }
    }
}
