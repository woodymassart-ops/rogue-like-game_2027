using System;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.Network;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    /// <summary>
    /// Coop en ligne (#106, docs/tech/coop-en-ligne.md) : créer une partie (code Relay à 6 caractères) ou la rejoindre.
    /// L'hôte est le siège 0, l'invité le siège 1. Les commandes passent par <see cref="LockstepPeer"/> ; chaque machine
    /// fait tourner sa propre copie déterministe de la partie.
    /// </summary>
    public sealed partial class PrototypeGameController
    {
        private LockstepPeer _peer;
        private IMessageLink _netLink;
        private bool _partnerGone;
        private bool? _previousBackground;
        private int _onlineAttempt;
        private int _coveredRound, _coveredLog;
        private string _coverError;
        private bool _autoPlay;
        private bool _netAlertPlayed;
        private Label _netStatus;

        private int BeginOnline()
        {
            _previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            return _onlineAttempt;
        }

        private void OnlineMenu()
        {
            ClearPage();
            SelectDecor(ManorScene.Salon);
            _session.Page.AddToClassList("home");
            var panel = KitWindow(_session.Page, "menu onlineMenu");
            Text(panel, "Coop en ligne", "title");
            Text(panel, "Crée une partie et donne le code à ton allié, ou entre le sien.", "copy");
            Click(panel, "Créer une partie", HostOnline, "primary");
            var join = Box(panel, "row");
            var code = Add(join, new TextField { maxLength = 6, value = "" }, "codeField");
            code.label = "Code";
            code.AddToClassList("grow");
            RelayFont(code);
            Click(join, "Coller", () =>
            {
                string pasted = GUIUtility.systemCopyBuffer?.Trim().ToUpperInvariant();
                if (pasted?.Length == 6) code.value = pasted;
                else _netStatus.text = "Copie un code de 6 caractères.";
            }, "choice");
            code.RegisterValueChangedCallback(e => code.SetValueWithoutNotify(e.newValue.ToUpperInvariant()));
            var profile = ReadCamp();
            if (profile != null)
            {
                var selection = Box(panel, "onlineHeroes");
                void Refresh()
                {
                    selection.Clear();
                    HeroSelector(selection, profile, () =>
                    {
                        if (!WriteCamp(profile)) profile = ReadCamp() ?? profile;
                        Refresh();
                    }, false);
                }
                Refresh();
            }
            Click(panel, "Rejoindre", () => JoinOnline(code.value), "choice");
            _netStatus = Text(panel, "", "copy");
            Click(panel, "Retour", () => { CloseOnline(); Title(); }, "choice");
            FocusFirst();
        }

        private static void RelayFont(VisualElement field)
        {
            field.style.unityFontDefinition = FontDefinition.FromFont(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            field.style.unityFontStyleAndWeight = FontStyle.Normal;
            field.style.letterSpacing = 3;
        }

        private void ShowRelayCode(string value)
        {
            ClearPage();
            var panel = KitWindow(_session.Page, "menu onlineMenu");
            Text(panel, "Partie créée", "title");
            Text(panel, "Code à donner à ton allié", "copy");
            string code = value.ToUpperInvariant();
            RelayFont(Text(panel, code, "title hostCode"));
            // La lecture explicite reste disponible même avec une police de secours mobile.
            string Read(char c) => c switch
            {
                '0' => "zéro", '1' => "un", '2' => "deux", '8' => "huit",
                'O' or 'I' or 'B' or 'Z' => "lettre " + c,
                _ => c.ToString()
            };
            Text(panel, string.Join(" · ", System.Array.ConvertAll(code.ToCharArray(), Read)), "copy center");
            Click(panel, "Copier le code", () => GUIUtility.systemCopyBuffer = code, "choice");
            _netStatus = Text(panel, "En attente de l’allié…", "copy");
            Click(panel, "Annuler", () => { CloseOnline(); Title(); }, "choice");
            FocusFirst();
        }

        private void HostOnline() => Camp(open: CampPlace.Gate, depart: () => { OnlineMenu(); HostOnline(null); });

        private async void HostOnline(string codeFile)
        {
            CloseOnline();
            int attempt = BeginOnline();
            _netStatus.text = "Connexion aux services Unity…";
            try
            {
                var link = await RelayLink.Host();
                if (attempt != _onlineAttempt) { link.Close(); return; }
                _netLink = link;
                if (codeFile != null) System.IO.File.WriteAllText(codeFile, link.JoinCode);
                ulong seed = TitleSeed();
                StartOnlineRun(seed, host: true);
                ShowRelayCode(link.JoinCode);
            }
            catch (Exception e)
            {
                if (attempt != _onlineAttempt) return;
                Debug.LogWarning("Coop en ligne (hôte) : " + e);
                if (_netStatus != null) _netStatus.text = "Impossible de créer la partie : vérifie la connexion Internet.";
                CloseOnline();
            }
        }

        private async void JoinOnline(string code)
        {
            CloseOnline();
            if (string.IsNullOrWhiteSpace(code) || code.Trim().Length != 6)
            {
                _netStatus.text = "Le code fait 6 caractères.";
                return;
            }
            int attempt = BeginOnline();
            _netStatus.text = "Connexion à la partie…";
            try
            {
                var link = await RelayLink.Join(code);
                if (attempt != _onlineAttempt) { link.Close(); return; }
                _netLink = link;
                CreateRun(1, 2, onlineSeat: 1, handshake: true); // l'empreinte du catalogue ne dépend pas de la graine
                _peer = new LockstepPeer(false, _netLink, Application.version, State.CatalogFingerprint, 0,
                    command => _session.Run.Apply(command), CanApplyOnline, () => LockstepPeer.Checksum(State),
                    tree: ReadCamp()?.RunTree ?? default);
                Wire(_peer);
                _peer.Welcomed += (seed, log) =>
                {
                    StartOnlineRun(seed, host: false);
                    // Rattrapage : rejouer tout le journal reçu, combats compris (déterministe).
                    string error = _session.Run.CatchUp(log);
                    if (error != null)
                    {
                        CloseOnline();
                        OnlineMenu();
                        Notice(error);
                        return;
                    }
                    // Resume peut vider les commandes en attente et déclencher le combat.
                    if (State.Phase == RunPhase.Combat) BeginReplay();
                    else Prepare();
                    _peer.Resume(log.Count);
                    if (_autoPlay) _session.Page.schedule.Execute(AutoBuy).ExecuteLater(500);
                };
            }
            catch (Exception e)
            {
                if (attempt != _onlineAttempt) return;
                Debug.LogWarning("Coop en ligne (invité) : " + e);
                _netStatus.text = "Impossible de rejoindre : code inconnu ou connexion coupée.";
                CloseOnline();
            }
        }


        /// <summary>Essai automatique de la connexion (#106) : -netHost [-netCodeFile chemin] ou -netJoin CODE.</summary>
        private void AutoOnline(string[] args)
        {
            int host = Array.IndexOf(args, "-netHost"), join = Array.IndexOf(args, "-netJoin");
            if (host < 0 && join < 0) return;
            _autoPlay = Array.IndexOf(args, "-netPlay") >= 0;
            OnlineMenu();
            if (host >= 0)
            {
                int file = Array.IndexOf(args, "-netCodeFile");
                HostOnline(file >= 0 && file + 1 < args.Length ? args[file + 1] : null);
            }
            else if (join + 1 < args.Length) JoinOnline(args[join + 1]);
        }

        /// <summary>Essai automatique : achète la première offre, puis affiche les sommes de contrôle.</summary>
        private void AutoBuy()
        {
            if (!_autoPlay) return;
            _session.Page.schedule.Execute(() =>
            {
                var offers = Player.Offers;
                for (int slot = 0; slot < offers.Length; slot++)
                    if (!string.IsNullOrEmpty(offers[slot]))
                    {
                        var r = _session.Run.Send(Command.Buy(Me, State.Round, slot, offers[slot]));
                        Debug.Log($"[Coop] achat J{Me + 1} : {r.Code} {r.Error} · phase {State.Phase} · lueurs {Player.Lueurs}");
                        if (r.Code != CommandError.Pending) AfterSend(Command.Buy(Me, State.Round, slot, offers[slot]), r);
                        break;
                    }
                Debug.Log($"[Coop] offres J{Me + 1} : {string.Join(",", offers)}");
            }).ExecuteLater(1500);
            _session.Page.schedule.Execute(() => Debug.Log($"[Coop] somme {LockstepPeer.Checksum(State)} · journal {_peer?.Log.Count}"))
                .ExecuteLater(8000);
        }

        // L’invité peut encore lire le bilan du combat quand l’hôte tranche le mystère.
        // Laisser la commande en file jusqu’à l’ouverture de sa scène et de son bilan.
        private bool CanApplyOnline() => _session.Run != null && State.Phase == RunPhase.Preparation && _replay == null &&
            (Me == 0 || State.Events.Pending == 0 || _guestResult != null);

        private void StartOnlineRun(ulong seed, bool host)
        {
            CreateRun(seed, 2, onlineSeat: host ? 0 : 1, handshake: host);
            _lesson = Lesson.Off;
            _partnerGone = false;
            _netAlertPlayed = false;
            if (!host) { _session.Run.Link = _peer; return; }
            _peer = new LockstepPeer(true, _netLink, Application.version, State.CatalogFingerprint, seed,
                command => _session.Run.Apply(command), CanApplyOnline, () => LockstepPeer.Checksum(State),
                ReadCamp()?.RunTree ?? default, State.Threat, State.StarsVariant, State.RetryVariant);
            _peer.GuestPrepared += tree =>
            {
                CreateRun(seed, 2, onlineSeat: 0);
                _session.Run.Link = _peer;
                _lesson = Lesson.Off;
            };
            Wire(_peer);
            _peer.PartnerJoined += () =>
            {
                if (_partnerGone)
                {
                    _partnerGone = false;
                    _coverError = null;
                    if (_replay != null) { _speeds.Clear(); BuildPlaybackControls(); }
                    Notice("Ton allié est de retour.");
                    return;
                }
                Prepare();
            };
            _session.Run.Link = _peer;
        }

        private void Wire(LockstepPeer peer)
        {
            peer.Applied += OnNetApplied;
            peer.PlaybackChanged += RefreshPlayback;
            peer.Applied += (c, r) => Debug.Log($"[Coop] appliquée {(c == null ? "refus" : c.Kind.ToString())} J{(c?.PlayerId ?? -1) + 1} · journal {peer.Log.Count}");
            bool started = false;
            peer.PartnerJoined += () =>
            {
                started = true;
                _netAlertPlayed = false;
                _audio.Play(Sound.RunReady, pitch: 1.12f);
                Debug.Log("[Coop] allié connecté");
                AutoBuy();
            };
            peer.Welcomed += (s, l) => Debug.Log($"[Coop] bienvenue graine {s} · {l.Count} commandes");
            peer.Desynced += reason =>
            {
                if (!_netAlertPlayed) { _netAlertPlayed = true; _audio.Play(Sound.RunVeilLoss, pitch: 1.26f, gainDb: -6f); }
                Debug.LogError("[Coop] Désynchronisation : " + reason);
                Notice("Désynchronisation détectée : " + reason + " Reviens au menu et recrée la partie.");
            };
            peer.Disconnected += () =>
            {
                if (_peer != peer) return; // Rattrapage déjà interrompu, conserver son diagnostic.
                // Le bilan reste consultable indépendamment de la présence du partenaire.
                if (State.Phase is RunPhase.Won or RunPhase.Lost)
                {
                    CloseOnline();
                    return;
                }
                // Une candidature refusée ne doit pas déclencher le remplacement de l’allié.
                if (peer.IsHost && !started) return;
                if (!_netAlertPlayed) { _netAlertPlayed = true; _audio.Play(Sound.RunVeilLoss, pitch: 1.26f, gainDb: -6f); }
                _session.Page.SetEnabled(true);
                _partnerGone = peer.IsHost;
                if (_replay != null)
                {
                    _speeds.Clear();
                    BuildPlaybackControls();
                }
                _coveredRound = -1;
                Notice(peer.IsHost
                    ? "Ton allié s’est déconnecté. Il peut revenir avec le même code ; tu peux continuer, ses choix seront automatiques."
                    : peer.Refusal ?? "La connexion avec l’hôte est coupée. Reviens au menu.");
                CoverAbsentPartner();
                if (State.Phase == RunPhase.Combat && _replay == null) BeginReplay();
            };
        }

        /// <summary>Une commande ordonnée par l'hôte : la mienne (écho) ou celle de mon allié.</summary>
        private void OnNetApplied(Command command, CommandResult result)
        {
            if (State.Phase == RunPhase.Combat)
            {
                if (_replay == null) BeginReplay();
                return;
            }
            if (command?.Kind == CommandKind.Ready && command.Round != State.Round)
            {
                EnterPreparation();
                return;
            }
            if (_mapBeforePreparation && command == null) return;
            if (_visitReply != null && (command == null || command.PlayerId == Me))
            {
                _visitReply(command != null && result.Success);
                return;
            }
            if (_refreshVisit != null && command != null && command.PlayerId != Me)
            {
                if (_visitReply == null && command.Kind is CommandKind.ChooseLoot or CommandKind.BuyMerchantSlot
                    or CommandKind.ChooseExpeditionRelic) _refreshVisit();
                return;
            }
            if (command == null)
            {
                _session.Page.SetEnabled(true);
                RefreshPreparation(true);
                Notice("L’hôte a refusé cette action.");
                return;
            }
            if (command.Kind == CommandKind.ResolveMystery)
            {
                if (_guestResult != null) _guestResult();
                else Prepare();
                return;
            }
            if (command.Kind == CommandKind.ObserveMystery) { OpenMystery(); return; }
            if (command.PlayerId == Me)
            {
                AfterSend(command, result);
                if (command.Kind is CommandKind.ChoosePact or CommandKind.ChooseExpeditionRelic) FocusPreparation();
            }
            else if (State.Phase == RunPhase.Preparation && _guide?.panel != null)
            {
                _audio.PartnerSound(command.Kind, toMe: true);
                RefreshPreparation(true);
            }
        }

        private void CoverAbsentPartner()
        {
            if (_peer == null || !_peer.IsHost || !_partnerGone || State.Phase != RunPhase.Preparation) return;
            // Le journal change à chaque commande acceptée. Ne pas répéter un refus à chaque image.
            if (_coveredRound == State.Round && _coveredLog == _peer.Log.Count) return;
            _coveredRound = State.Round;
            _coverError = null;
            // Une commande par Éveil et une marge pour les autres décisions, jusqu’au Prêt.
            int budget = State.Players[1].Units.Count + 10;
            while (State.Phase == RunPhase.Preparation && _partnerGone)
            {
                var command = _session.Run.Engine.NextAbsentCommand(State, 1);
                if (command == null) break;
                if (command.Kind == CommandKind.Ready && State.Rival != null && !State.Rival.DoorAgreed)
                {
                    if (!State.Rival.DoorConfirmed(0)) break;
                    command = Command.ChooseDoor(1, State.Round, State.Rival.Votes[0]);
                }
                if (--budget < 0) { _coverError = "Trop de décisions successives."; break; }
                var result = _peer.SubmitFor(1, command);
                if (!result.Success) { _coverError = result.Error; break; }
            }
            _coveredLog = _peer.Log.Count;
            if (_coverError != null)
                Notice("Ton allié absent ne peut pas se préparer. " + _coverError);
        }

        private void Notice(string text)
        {
            if (_notice != null && _notice.panel != null) _notice.text = text;
            else if (_netStatus != null) _netStatus.text = text;
        }

        private void PumpOnline()
        {
            _peer?.Pump();
            if (_peer == null) return;
            if (!_peer.IsHost && _peer.Refusal != null)
            {
                Notice(_peer.Refusal);
                CloseOnline();
                return;
            }
            CoverAbsentPartner();
            if (State.Phase == RunPhase.Combat && _replay == null) BeginReplay();
        }

        private void CloseOnline()
        {
            _onlineAttempt++;
            if (_previousBackground.HasValue) Application.runInBackground = _previousBackground.Value;
            _previousBackground = null;
            _partnerGone = false;
            _coverError = null;
            _netLink?.Close();
            _netLink = null;
            _peer = null;
            if (_session.Run != null) _session.Run.Link = null;
        }

        private static ulong TitleSeed()
        {
            byte[] bytes = Guid.NewGuid().ToByteArray();
            ulong seed = BitConverter.ToUInt64(bytes, 0);
            return seed == 0 ? 1 : seed;
        }
    }
}
