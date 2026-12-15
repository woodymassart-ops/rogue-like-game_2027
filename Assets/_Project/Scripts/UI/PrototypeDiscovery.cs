using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Run;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private VisualElement _discoveryBanner;
        private IVisualElementScheduledItem _discoveryTimer;
        private readonly Queue<DiscoveryBanner> _discoveryQueue = new Queue<DiscoveryBanner>();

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
            ShowDiscoveryBanner(_discoveryQueue.Dequeue(), autoHide: true);
        }

        private void ShowDiscoveryBanner(DiscoveryBanner banner, bool autoHide = true)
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
            _discoveryQueue.Enqueue(banner);
            ShowNextDiscoveryBanner();
        }

        private void CheckPreparationDiscovery()
        {
            if (_shooting || State == null) return;
            foreach (var topic in DiscoveryBanners.PreparationTopics(_terrain, DeployedDefinitions()))
                TriggerDiscovery(topic);
            if (_discoveryBanner == null && _discoveryQueue.Count > 0) ShowNextDiscoveryBanner();
        }

        private void CheckCombatDiscovery()
        {
            if (_shooting || _replay == null) return;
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
