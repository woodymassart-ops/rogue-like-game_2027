using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RogueLikeGame.Gameplay.Run;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _discoveryBanner;
        private IVisualElementScheduledItem _discoveryTimer;
        private readonly Queue<(string Tag, string Title, string Body)> _discoveryQueue = new();

        private void ClearDiscoveryBanner()
        {
            _discoveryTimer?.Pause();
            _discoveryTimer = null;
            _discoveryBanner?.RemoveFromHierarchy();
            _discoveryBanner = null;
        }

        private void ResetDiscoveryQueue()
        {
            _discoveryQueue.Clear();
            ClearDiscoveryBanner();
        }

        private void DismissDiscoveryBanner()
        {
            ClearDiscoveryBanner();
            ShowNextDiscoveryBanner();
        }

        private void ShowNextDiscoveryBanner()
        {
            if (_discoveryBanner != null || _discoveryQueue.Count == 0 || _session.Page == null) return;
            ShowDiscoveryBanner(_discoveryQueue.Dequeue());
        }

        private void ShowDiscoveryBanner(DiscoveryBanner banner, bool autoHide = true) =>
            ShowDiscoveryBanner((banner.Tag, banner.Title, banner.Body), autoHide);

        private void ShowDiscoveryBanner((string Tag, string Title, string Body) banner, bool autoHide = true)
        {
            ClearDiscoveryBanner();
            if (_session.Page == null) return;
            var box = _discoveryBanner = Box(_session.Page, "row discoveryBanner");
            var copy = Box(box, "discoveryCopy grow");
            var head = Box(copy, "row discoveryHead");
            Text(head, banner.Tag, "discoveryTag");
            Text(head, banner.Title, "gold discoveryTitle wrap");
            Text(copy, banner.Body, "detail wrap discoveryBody");
            Click(box, "OK", DismissDiscoveryBanner, "choice discoveryClose");
            box.BringToFront();
            if (autoHide)
                _discoveryTimer = box.schedule.Execute(DismissDiscoveryBanner).StartingIn(6500);
        }

        private void TriggerDiscovery(DiscoveryTopic topic)
        {
            if (_shooting || (_mobile && _lesson != Lesson.Off)) return;
            var profile = ReadCamp();
            if (profile == null || !DiscoveryBanners.TryConsume(profile, topic, out var banner)) return;
            WriteCamp(profile);
            _discoveryQueue.Enqueue((banner.Tag, banner.Title, banner.Body));
            ShowNextDiscoveryBanner();
        }

        // Conseils d’interface locaux, indépendants du profil de campagne et du réseau.
        private void PreparationHint(string topic)
        {
            string key = "Manor.Preparation.Seen." + topic;
            if (PlayerPrefs.GetInt(key) != 0) return;
            PlayerPrefs.SetInt(key, 1);
            _discoveryQueue.Enqueue((DiscoveryBanners.TagLabel, UiText.T("ui.learn." + topic + ".title"),
                UiText.T("ui.learn." + topic + ".body")));
        }

        private void CheckPreparationDiscovery()
        {
            if (_autoCamp != null || _shooting || State == null) return;
            if (_lesson == Lesson.Off)
            {
                if (Player.Rank > 1) PreparationHint("rank");
                if (State.HeroLevel > 1) PreparationHint("level");
                if (Player.Locked.Any(held => held) && !Player.Pacts.Contains(Pact.Deposit)) PreparationHint("lock");
                if (Player.Units.Any(u => !u.Hero && u.Stars == 1 && RunEngine.OwnedCopies(Player, u.Id) == 2))
                    PreparationHint("pair");
                if (Player.Offers.Any(id => !string.IsNullOrEmpty(id) &&
                    RunEngine.FusionStarsOnBuy(Player, id, Assisted(id), State.PairStars) > 0))
                    PreparationHint("fusion");
            }
            foreach (var topic in DiscoveryBanners.PreparationTopics(_terrain, DeployedDefinitions()))
                TriggerDiscovery(topic);
            if (_discoveryBanner == null && _discoveryQueue.Count > 0) ShowNextDiscoveryBanner();
        }

        private void CheckCombatDiscovery()
        {
            if (_autoCamp != null || _shooting || _replay == null) return;
            foreach (var topic in DiscoveryBanners.CombatTopics(_replay))
                TriggerDiscovery(topic);
            if (_discoveryBanner == null && _discoveryQueue.Count > 0) ShowNextDiscoveryBanner();
        }

        private void AddDiscoveryToggle(VisualElement panel, CampProfile profile, Action onChanged, bool duo = false)
        {
            if (profile == null) return;
            int completed = profile.Paid?.Count ?? 0;
            bool eligible = !duo && profile.Threat == 0 && completed < CampProfile.DiscoveryRuns;
            string label = duo ? "Mode Découverte · désactivé en duo" :
                profile.Threat > 0 ? "Mode Découverte · actif uniquement à Menace 0" :
                completed >= CampProfile.DiscoveryRuns ? "Mode Découverte · terminé après 2 parties" :
                "Mode Découverte · Acte 1 simplifié (4 familles, 2 terrains)";
            var toggle = Add(panel, new Toggle { value = eligible && !profile.DiscoveryDisabled, text = label }, "discoveryToggle");
            toggle.SetEnabled(eligible);
            if (!eligible) return;
            toggle.RegisterValueChangedCallback(e =>
            {
                profile.DiscoveryDisabled = !e.newValue;
                _audio.Play(Sound.UiClick);
                onChanged();
            });
        }
    }
}
