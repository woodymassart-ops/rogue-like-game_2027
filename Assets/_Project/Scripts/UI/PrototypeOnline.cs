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
        private Label _netStatus;

        private void OnlineMenu()
        {
            ClearPage();
            SelectDecor(ManorScene.Salon);
            _session.Page.AddToClassList("home");
            var panel = KitWindow(_session.Page, "menu");
            Text(panel, "Coop en ligne", "title");
            Text(panel, "Créez une partie et donnez le code à votre allié, ou entrez le sien.", "copy");
            Click(panel, "Créer une partie", HostOnline, "primary");
            var code = Add(panel, new TextField { maxLength = 6, value = "" }, "codeField");
            code.label = "Code";
            Click(panel, "Rejoindre", () => JoinOnline(code.value), "choice");
            _netStatus = Text(panel, "", "copy");
            Click(panel, "Retour", () => { CloseOnline(); Title(); }, "choice");
            FocusFirst();
        }

        private async void HostOnline()
        {
            CloseOnline();
            _netStatus.text = "Connexion aux services Unity…";
            try
            {
                var link = await RelayLink.Host();
                _netLink = link;
                ulong seed = TitleSeed();
                StartOnlineRun(seed, host: true);
                ClearPage();
                var panel = KitWindow(_session.Page, "menu");
                Text(panel, "Partie créée", "title");
                Text(panel, "Code à donner à votre allié :", "copy");
                Text(panel, link.JoinCode, "title gold");
                _netStatus = Text(panel, "En attente de l’allié…", "copy");
                Click(panel, "Annuler", () => { CloseOnline(); Title(); }, "choice");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Coop en ligne (hôte) : " + e);
                if (_netStatus != null) _netStatus.text = "Impossible de créer la partie : vérifiez la connexion Internet.";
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
            _netStatus.text = "Connexion à la partie…";
            try
            {
                _netLink = await RelayLink.Join(code);
                CreateRun(1, 2, onlineSeat: 1); // l'empreinte du catalogue ne dépend pas de la graine
                _peer = new LockstepPeer(false, _netLink, Application.version, State.CatalogFingerprint, 0,
                    command => _session.Run.Apply(command), CanApplyOnline, () => LockstepPeer.Checksum(State));
                Wire(_peer);
                _peer.Welcomed += (seed, log) =>
                {
                    StartOnlineRun(seed, host: false);
                    // Rattrapage : rejouer tout le journal reçu, combats compris (déterministe).
                    foreach (var command in log)
                    {
                        if (State.Phase == RunPhase.Combat) _session.Run.Finish();
                        _session.Run.Apply(command);
                    }
                    _peer.Resume(log.Count);
                    Prepare();
                    if (State.Phase == RunPhase.Combat) BeginReplay();
                };
            }
            catch (Exception e)
            {
                Debug.LogWarning("Coop en ligne (invité) : " + e);
                _netStatus.text = "Impossible de rejoindre : code inconnu ou connexion coupée.";
                CloseOnline();
            }
        }

        private bool CanApplyOnline() => _session.Run != null && State.Phase != RunPhase.Combat && _replay == null;

        private void StartOnlineRun(ulong seed, bool host)
        {
            CreateRun(seed, 2, onlineSeat: host ? 0 : 1);
            _lesson = Lesson.Off;
            _partnerGone = false;
            if (!host) { _session.Run.Link = _peer; return; }
            _peer = new LockstepPeer(true, _netLink, Application.version, State.CatalogFingerprint, seed,
                command => _session.Run.Apply(command), CanApplyOnline, () => LockstepPeer.Checksum(State));
            Wire(_peer);
            _peer.PartnerJoined += () =>
            {
                if (_partnerGone) { _partnerGone = false; Notice("Votre allié est de retour."); return; }
                Prepare();
            };
            _session.Run.Link = _peer;
        }

        private void Wire(LockstepPeer peer)
        {
            peer.Applied += OnNetApplied;
            peer.Desynced += reason =>
            {
                Debug.LogError("Désynchronisation : " + reason);
                Notice("Désynchronisation détectée : " + reason + " Revenez au menu et recréez la partie.");
            };
            peer.Disconnected += () =>
            {
                _partnerGone = true;
                CoverAbsentPartner();
                if (State.Phase == RunPhase.Combat && _replay == null) BeginReplay();
                Notice(peer.IsHost
                    ? "Votre allié s’est déconnecté. Il peut revenir avec le même code ; sinon, continuez : ses tours seront passés."
                    : peer.Refusal ?? "La connexion avec l’hôte est coupée. Revenez au menu.");
            };
        }

        /// <summary>Une commande ordonnée par l'hôte : la mienne (écho) ou celle de mon allié.</summary>
        private void OnNetApplied(Command command, CommandResult result)
        {
            if (command == null) { Notice("L’hôte a refusé cette action."); RefreshPreparation(true); return; }
            if (command.PlayerId == Me) { AfterSend(command, result); return; }
            if (State.Phase == RunPhase.Combat && _replay == null) BeginReplay();
            else if (State.Phase == RunPhase.Preparation && _replay == null) RefreshPreparation(true);
        }

        /// <summary>Hôte seul, allié parti : son « Prêt » est passé pour que la partie continue.</summary>
        private void CoverAbsentPartner()
        {
            if (_peer == null || !_peer.IsHost || !_partnerGone || State.Phase != RunPhase.Preparation) return;
            if (!State.Players[1].Ready) _peer.SubmitFor(1, Command.Ready(1, State.Round));
        }

        private void Notice(string text)
        {
            if (_notice != null && _notice.panel != null) _notice.text = text;
            else if (_netStatus != null) _netStatus.text = text;
        }

        private void PumpOnline() => _peer?.Pump();

        private void CloseOnline()
        {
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
