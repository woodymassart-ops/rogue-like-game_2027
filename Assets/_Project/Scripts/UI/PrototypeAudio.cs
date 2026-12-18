using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using static RogueLikeGame.UI.Sound;

namespace RogueLikeGame.UI
{
    public readonly struct SoundLayer
    {
        public readonly Sound Sound;
        public readonly float Delay;
        public readonly float Pitch;
        public readonly float GainDb;

        public SoundLayer(Sound sound, float delay, float pitch, float gainDb)
        {
            Sound = sound;
            Delay = delay;
            Pitch = pitch;
            GainDb = gainDb;
        }
    }

    public readonly struct ScheduledCue
    {
        public readonly Sound Sound;
        public readonly float Delay;
        public readonly float Pitch;
        public readonly float GainDb;
        public readonly bool IsJingle;

        public ScheduledCue(Sound sound, float delay, float pitch = 1f, float gainDb = 0f, bool isJingle = false)
        {
            Sound = sound;
            Delay = delay;
            Pitch = pitch;
            GainDb = gainDb;
            IsJingle = isJingle;
        }
    }

    /// <summary>
    /// Règles pures de filtrage, cooldowns, vitesse (x2/x4) et densité en combat, testables sans Unity.
    /// </summary>
    public sealed class CueGate
    {
        private float _majorUntil, _finaleUntil, _warningUntil;

        public void Accent(int level, float now)
        {
            if (level == 4) _finaleUntil = now + .85f;
            if (level >= 3) _majorUntil = now + .48f;
        }

        // Temps réel, sans cumul. Les queues des voix déjà en cours suivent aussi le mix.
        public float SecondaryDb(float now) => -Math.Max(
            10f * Mathf.Clamp01((_finaleUntil - now) / .22f),
            7f * Mathf.Clamp01((_majorUntil - now) / .18f));

        public bool Warn(float now)
        {
            if (now < _warningUntil) return false;
            _warningUntil = now + .7f;
            _lastUltReady = now;
            return true;
        }

        public static Sound MergeImpact(Sound current, Sound next)
        {
            // Une seule frappe audible par salve. Préserver le tintement même en absorption partielle.
            if (current == None || next == CmbHitShield) return next;
            if (current == CmbHitShield) return current;
            return PrototypeAudio.Spec(next).Priority > PrototypeAudio.Spec(current).Priority ? next : current;
        }

        private readonly HashSet<(int Target, EffectKind Effect)> _activeEffects = new HashSet<(int, EffectKind)>();
        private readonly Dictionary<int, float> _stuns = new Dictionary<int, float>();
        private readonly Queue<float> _fast = new Queue<float>();
        private readonly Queue<float> _density = new Queue<float>();
        private readonly Queue<float> _crits = new Queue<float>();
        private readonly Dictionary<Sound, float> _nextCue = new Dictionary<Sound, float>();
        private float _death = -100f, _lastTick = -100f, _lastUltReady = -100f, _lastFastHit = -100f,
            _lastStatUp = -100f, _lastStatDown = -100f, _lastShift = -100f;
        private bool _dense, _skipLight;

        public void Reset()
        {
            _majorUntil = _finaleUntil = _warningUntil = 0;
            _activeEffects.Clear();
            _stuns.Clear();
            _fast.Clear();
            _density.Clear();
            _crits.Clear();
            _nextCue.Clear();
            _death = _lastTick = _lastUltReady = _lastFastHit = _lastStatUp = _lastStatDown = _lastShift = -100f;
            _dense = _skipLight = false;
        }

        public void OnEffectEnded(int target, EffectKind effect) => _activeEffects.Remove((target, effect));

        public bool TryRegisterEffect(CombatEvent e)
        {
            if (e.ActionIndex == 0) return false;
            if (e.Effect == EffectKind.SoulLink && e.Target == e.Actor) return false;
            return _activeEffects.Add((e.Target, e.Effect));
        }

        public static bool IsKeyCombatSound(Sound sound) => sound is
            CmbHitCrit or UltCast or UltImpact or CmbBossPhase or CmbDeathBoss or
            CmbDeathUnit or CmbDeathEnemy or CmbCombo or CmbSilenceTick or CmbHitSilence or CmbEnd or CmbStart;

        public static bool IsTickEvent(CombatEventType type) => type == CombatEventType.EffectTick;

        public static float SilenceWaveGainOffset(int waveNumber) =>
            waveNumber <= 3 ? 0f : Mathf.Max(-6f, -2f * (waveNumber - 3));

        /// <summary>Vérifie si un événement de combat doit jouer, et renvoie le décalage de gain en dB.</summary>
        public bool AllowEvent(CombatEvent e, Sound sound, int speed, float now, out float gainDb,
            bool enemy = false, int maxHealth = 0)
        {
            gainDb = 0f;
            if (sound == None) return false;

            // Mise en place silencieuse (Givre, Brume, bonus de famille, buffs de départ).
            if (e.ActionIndex == 0 && e.Type is CombatEventType.EffectApplied or CombatEventType.StatusApplied
                or CombatEventType.ShieldGained or CombatEventType.StatChanged or CombatEventType.PositionChanged)
                return false;

            if (e.Type == CombatEventType.EffectApplied)
            {
                if (!TryRegisterEffect(e)) return false;
                if (speed >= 4 && sound != StsFreeze && sound != StsCharm) return false;
            }
            else if (e.Type == CombatEventType.EffectTick)
            {
                if (speed >= 4) return false;
                float gap = speed >= 2 ? .5f : .25f;
                if (now - _lastTick < gap) return false;
                _lastTick = now;
                return AllowSound(sound, speed, now, out gainDb, fromTick: true);
            }
            else if (e.Type == CombatEventType.StatusApplied)
            {
                if (speed >= 4 && sound != StsCharm) return false;
            }
            else if (sound == CmbShieldGain)
            {
                if (speed >= 4) return false;
                if (speed >= 2) gainDb -= 3f;
            }
            else if (sound is StatUp or StatDown or Shift)
            {
                if (speed >= 4) return false;
                float last = sound == StatUp ? _lastStatUp : sound == StatDown ? _lastStatDown : _lastShift;
                if (now - last < .5f) return false;
                if (sound == StatUp) _lastStatUp = now;
                else if (sound == StatDown) _lastStatDown = now;
                else _lastShift = now;
                if (speed >= 2) gainDb -= 3f;
            }
            else if (sound == UltReady)
            {
                if (enemy && speed >= 2) return false;
                if (now - _lastUltReady < 1.5f) return false;
                _lastUltReady = now;
                if (enemy) gainDb -= 4f;
            }
            else if (sound == CmbHeal)
            {
                if (speed >= 4 && maxHealth > 0 && e.Amount * 100L <= maxHealth * 15L) return false;
            }
            else if (sound == CmbStun)
            {
                if (_stuns.TryGetValue(e.Target, out float until) && until > now) return false;
                _stuns[e.Target] = now + 1f;
            }
            else if (sound == CmbSilenceTick)
            {
                gainDb += SilenceWaveGainOffset(e.WaveNumber);
            }

            if (!AllowSound(sound, speed, now, out float speedGain)) return false;
            gainDb += speedGain;
            return true;
        }

        /// <summary>Vérifie les règles de vitesse, budget x4, morts et régulateur de densité pour un son de combat.</summary>
        public bool AllowSound(Sound sound, int speed, float now, out float gainDb, bool fromTick = false)
        {
            gainDb = 0f;
            if (sound == None) return false;

            if (sound == CmbSwingLight && speed > 1) return false;
            if (sound is CmbHeal or CmbShieldGain or CmbSummon or CmbStun or StsNegated or StsCharm or CmbCombo)
            {
                if (_nextCue.TryGetValue(sound, out float next) && now < next) return false;
                _nextCue[sound] = now + (speed >= 4 ? .22f : speed >= 2 ? .14f : .08f);
            }
            if (speed >= 4 && (fromTick || sound is StsAfflict or StsBoon or RegenTick or CmbShieldGain or StatUp or StatDown or Shift))
                return false;

            bool key = !fromTick && IsKeyCombatSound(sound);
            int priority = fromTick ? 1 : PrototypeAudio.Spec(sound).Priority;

            // Fenêtre de 80 ms entre morts ordinaires (CmbDeathBoss la contourne).
            if (sound is CmbDeathEnemy or CmbDeathUnit)
            {
                if (now < _death) return false;
                _death = now + .08f;
            }

            // Impacts légers/lourds/bouclier : atténuation en x2 (-3 dB) et x4 (-5 dB, 1 / 0,12 s).
            if (!fromTick && sound is CmbHitLight or CmbHitHeavy or CmbHitShield)
            {
                if (speed >= 4)
                {
                    if (now - _lastFastHit < .12f) return false;
                    _lastFastHit = now;
                    gainDb -= 5f;
                }
                else if (speed >= 2)
                {
                    gainDb -= 3f;
                }
            }

            // Budget de départs en x4 : 10 / s dont 4 réservés aux priorités >= 7 ; les sons clés ne sont jamais coupés.
            while (_fast.Count > 0 && now - _fast.Peek() >= 1f) _fast.Dequeue();
            if (speed >= 4 && !key)
            {
                int limit = priority >= 7 ? 10 : 6;
                if (_fast.Count >= limit) return false;
            }

            // Régulateur de densité sur 3 s (hystérésis 18 -> 12).
            while (_density.Count > 0 && now - _density.Peek() >= 3f) _density.Dequeue();
            if (_density.Count > 18) _dense = true;
            else if (_density.Count < 12) _dense = false;

            if (_dense && !key)
            {
                if (sound == CmbHitLight)
                {
                    _skipLight = !_skipLight;
                    if (_skipLight) return false;
                }
                if (priority <= 3) gainDb -= 2f;
            }

            if (speed >= 4) _fast.Enqueue(now);
            _density.Enqueue(now);
            return true;
        }

        /// <summary>P1-5 : au plus 2 critiques avec couches par seconde ; au-delà, couche métal seule.</summary>
        public bool AllowCritLayers(float now)
        {
            while (_crits.Count > 0 && now - _crits.Peek() >= 1f) _crits.Dequeue();
            if (_crits.Count >= 2) return false;
            _crits.Enqueue(now);
            return true;
        }
    }

    public sealed class PrototypeAudio
    {
        public static readonly string[] Parameters = { "MasterVol", "MusicVol", "SfxVol", "UiVol" };

        public static float Decibels(float volume) =>
            20 * Mathf.Log10(Mathf.Max(.0001f, Mathf.Clamp01(volume) * Mathf.Clamp01(volume)));

        public static float LinearDb(float db) => Mathf.Pow(10f, db / 20f);

        /// <summary>Correction de niveau par thème (sans toucher aux fichiers musicaux) pour viser -16 LUFS avant le gain de -10 dB.</summary>
        public static float ThemeTrimDb(Sound theme, int act = 1) => theme switch
        {
            Sound.Boss => -3.9f,
            Sound.Combat => act switch { 2 => -2.8f, 3 => -2.6f, _ => -1.4f },
            Sound.Preparation => act switch { 2 => .9f, 3 => .4f, _ => .8f },
            Sound.Titre => 0f,
            _ => 0f
        };

        public static (Sound Clip, float Pitch, float GainDb) Variation(Sound sound) => sound switch
        {
            Assistance => (CmbSummon, 1.32f, -5f),
            FamilyTier => (RunGlimmer, .76f, -6f),
            RegenTick => (CmbHeal, 1.26f, -15f),
            ThornHit => (CmbHitLight, 1.35f, -9f),
            AwakeningChosen => (UltReady, .89f, -4f),
            StarThree => (BoardFusion, .84f, 0f),
            ThreatSet => (RunVeilLoss, 1f, -8f),
            PartnerReady => (RunReady, .84f, -6f),
            GiftReceived => (RunGlimmer, 1.19f, -4f),
            StatUp => (StsBoon, 1.12f, -11f),
            StatDown => (StsAfflict, .84f, -11f),
            Shift => (ItemDrop, 1.2f, -10f),
            _ => (sound, 1f, 0f)
        };

        /// <summary>Table explicite bus, gain (dB), priorité (1-10), variation de hauteur et cooldown par son (P1-9).</summary>
        public static (int Bus, float GainDb, int Priority, float Jitter, float Cooldown) Spec(Sound sound) => sound switch
        {
            CmbStart => (2, -6f, 6, .02f, 0f),
            CmbSwingLight => (2, -10f, 1, .06f, 0f),
            CmbHitLight => (2, -6f, 4, .06f, 0f),
            CmbHitHeavy => (2, -6f, 5, .06f, 0f),
            CmbHitCrit => (2, -4f, 8, .05f, 0f),
            CmbHitShield => (2, -7f, 4, .06f, 0f),
            CmbHitSilence => (2, -8f, 6, .03f, 0f),
            CmbHeal => (2, -8f, 3, .04f, 0f),
            CmbShieldGain => (2, -10f, 3, .04f, 0f),
            CmbStun => (2, -7f, 3, .04f, 0f),
            CmbSummon => (2, -7f, 3, .04f, 0f),
            CmbDeathUnit => (2, -6f, 7, .04f, .08f),
            CmbDeathEnemy => (2, -6f, 7, .04f, .08f),
            CmbEnd => (2, -6f, 8, 0f, 0f),
            StsCharm => (2, -6f, 6, .02f, 0f),
            StsNegated => (2, -7f, 6, .04f, 0f),
            UltReady => (2, -9f, 3, .02f, 1.5f),
            UltCast => (2, -5f, 9, .02f, 0f),
            UltImpact => (2, -4f, 9, .04f, 0f),
            ShopBuy => (2, -3f, 9, .04f, 0f),
            ShopSell => (2, -3f, 9, .04f, 0f),
            ShopReroll => (2, -3f, 9, .04f, 0f),
            ShopDenied => (2, -6f, 9, .02f, 0f),
            BoardPickup => (2, -5f, 9, .04f, 0f),
            BoardDrop => (2, -5f, 9, .04f, 0f),
            BoardFusion => (2, -3f, 9, .02f, 0f),
            RunReady => (2, -3f, 9, .02f, 0f),
            RunGlimmer => (2, -9f, 9, 0f, 0f),
            RunVeilLoss => (2, -2f, 9, .02f, 0f),
            UiClick => (3, -8f, 9, .04f, 0f),
            UiHover => (3, -20f, 9, .04f, .12f),
            CmbSilenceTick => (2, -8f, 6, .02f, 0f),
            RunRoundWin => (2, -6f, 9, 0f, 0f),
            RunRoundLoss => (2, -6f, 9, 0f, 0f),
            ShopLock => (2, -6f, 9, .04f, 0f),
            ShopUnlock => (2, -6f, 9, .04f, 0f),
            StsAfflict => (2, -9f, 2, .03f, 0f),
            StsBoon => (2, -9f, 2, .03f, 0f),
            StsFreeze => (2, -6f, 6, .03f, 0f),
            CmbBossPhase => (2, -3f, 10, .02f, 0f),
            CmbDeathBoss => (2, -3f, 10, .02f, 0f),
            CmbCombo => (2, -5f, 8, 0f, 0f),
            BoardRankUp => (2, -3f, 9, 0f, 0f),
            ItemEquip => (2, -6f, 9, .04f, 0f),
            ItemDrop => (2, -7f, 9, .04f, 0f),
            MetaStep => (2, -18f, 1, .10f, 0f),
            MetaDoorOpen => (2, -9f, 9, .03f, 0f),
            MetaDoorClose => (2, -10f, 9, .03f, 0f),
            MetaPage => (2, -7f, 9, .03f, 0f),
            Victory => (1, -4f, 10, 0f, 0f),
            Defeat => (1, -4f, 10, 0f, 0f),
            Assistance => (2, Variation(Assistance).GainDb, 8, .02f, 0f),
            FamilyTier => (2, Variation(FamilyTier).GainDb, 9, 0f, 0f),
            RegenTick => (2, Variation(RegenTick).GainDb, 1, .03f, .25f),
            ThornHit => (2, Variation(ThornHit).GainDb, 2, .05f, 0f),
            AwakeningChosen => (2, Variation(AwakeningChosen).GainDb, 9, 0f, 0f),
            StarThree => (2, Variation(StarThree).GainDb, 9, 0f, 0f),
            ThreatSet => (2, Variation(ThreatSet).GainDb, 9, 0f, 0f),
            PartnerReady => (2, Variation(PartnerReady).GainDb, 9, 0f, 0f),
            GiftReceived => (2, Variation(GiftReceived).GainDb, 9, 0f, 0f),
            StatUp => (2, Variation(StatUp).GainDb, 2, .03f, .5f),
            StatDown => (2, Variation(StatDown).GainDb, 2, .03f, .5f),
            Shift => (2, Variation(Shift).GainDb, 2, .04f, .5f),
            _ => throw new ArgumentOutOfRangeException(nameof(sound), sound, "Son absent de la table Spec.")
        };

        /// <summary>Table par effet durable (P1-1).</summary>
        public static (Sound Sound, float Pitch, float GainDb) EffectCue(EffectKind kind) => kind switch
        {
            EffectKind.Poison => (StsAfflict, 1.19f, -9f),
            EffectKind.Burn => (StsAfflict, 1.06f, -9f),
            EffectKind.Corruption => (StsAfflict, .79f, -9f),
            EffectKind.Bleed => (StsAfflict, .94f, -9f),
            EffectKind.Slow => (StsAfflict, .67f, -10f),
            EffectKind.Haste => (StsBoon, 1.19f, -9f),
            EffectKind.Regeneration => (CmbHeal, 1.12f, -9f),
            EffectKind.Mark => (ItemEquip, .8f, -8f),
            EffectKind.SoulLink => (StsBoon, .89f, -8f),
            EffectKind.Mute => (CmbHitSilence, 1.33f, -10f),
            EffectKind.Freeze => (StsFreeze, 1f, -6f),
            EffectKind.FrostWard => (None, 1f, 0f),
            _ => (None, 1f, 0f)
        };

        /// <summary>Hauteur distincte par combinaison élémentaire, sur une gamme mineure (P2-12).</summary>
        public static float ComboPitch(UltimateCombo combo) => combo switch
        {
            UltimateCombo.Brasier => 1.00f,
            UltimateCombo.Vapeurs => 1.19f,
            UltimateCombo.Eboulement => .75f,
            UltimateCombo.Eclipse => .67f,
            UltimateCombo.Gouffre => .79f,
            UltimateCombo.Eclats => 1.33f,
            UltimateCombo.Fonte => .89f,
            UltimateCombo.Racines => .84f,
            UltimateCombo.Aurore => 1.26f,
            UltimateCombo.Corruption => .94f,
            _ => 1f
        };

        private static readonly SoundLayer[] CritLayers =
        {
            new SoundLayer(CmbHitHeavy, 0f, .85f, -7f),
            new SoundLayer(StsNegated, .03f, 1.5f, -14f)
        };
        private static readonly SoundLayer[] BuyLayers = { new SoundLayer(RunGlimmer, .05f, 1.26f, -8f) };
        private static readonly SoundLayer[] SellLayers = { new SoundLayer(RunGlimmer, .03f, .89f, -10f) };
        private static readonly SoundLayer[] RankUpLayers =
        {
            new SoundLayer(RunGlimmer, .07f, 1.00f, -9f),
            new SoundLayer(RunGlimmer, .14f, 1.12f, -9f),
            new SoundLayer(RunGlimmer, .21f, 1.19f, -9f)
        };
        private static readonly SoundLayer[] FusionLayers = { new SoundLayer(RunGlimmer, .405f, 1.33f, -9f) };
        private static readonly SoundLayer[] StarThreeLayers =
        {
            new SoundLayer(UltImpact, 0f, 1.12f, -8f),
            new SoundLayer(BoardRankUp, .405f, 1.12f, -9f),
            new SoundLayer(RunGlimmer, .52f, 1.5f, -11f)
        };
        private static readonly SoundLayer[] AwakeningLayers = { new SoundLayer(StsBoon, .11f, 1.26f, -10f) };
        private static readonly SoundLayer[] BossDeathLayers = { new SoundLayer(CmbDeathEnemy, 0f, .80f, -6f) };
        private static readonly SoundLayer[] GiftLayers = { new SoundLayer(RunGlimmer, .08f, 1.50f, -4f) };

        public static SoundLayer[] Layers(Sound sound) => sound switch
        {
            CmbHitCrit => CritLayers,
            ShopBuy => BuyLayers,
            ShopSell => SellLayers,
            BoardRankUp => RankUpLayers,
            BoardFusion => FusionLayers,
            StarThree => StarThreeLayers,
            AwakeningChosen => AwakeningLayers,
            CmbDeathBoss => BossDeathLayers,
            GiftReceived => GiftLayers,
            _ => Array.Empty<SoundLayer>()
        };

        public static Sound Cue(CombatEvent e, int health = 0, int mana = 0, bool enemy = false,
            bool ultimate = false, bool boss = false, int level = 0)
        {
            switch (e.Type)
            {
                case CombatEventType.CombatStarted: return CmbStart;
                case CombatEventType.SkillUsed: return e.Slot == SkillSlot.Ultimate ? UltCast : None; // Woody (0.7.1) : plus de son à chaque tour d’attaque
                case CombatEventType.Damage:
                    if ((e.Flags & CombatEventFlags.Silence) != 0) return CmbHitSilence;
                    if (e.Absorbed > 0) return CmbHitShield;
                    if (e.Actor == -1) return ThornHit;
                    if (ultimate) return UltImpact;
                    if ((e.Flags & CombatEventFlags.Critical) != 0) return CmbHitCrit;
                    if (level == 0) level = CombatReplay.Intensity(e, health);
                    return level >= 2 ? CmbHitHeavy : CmbHitLight;
                case CombatEventType.Heal: return CmbHeal;
                case CombatEventType.ShieldGained: return CmbShieldGain;
                case CombatEventType.ManaChanged: return mana > 0 && e.Amount > 0 && e.After == mana ? UltReady : None;
                case CombatEventType.Stunned: return CmbStun;
                case CombatEventType.Summoned: return CmbSummon;
                case CombatEventType.UnitDied: return boss && enemy ? CmbDeathBoss : enemy ? CmbDeathEnemy : CmbDeathUnit;
                case CombatEventType.SilenceTick: return CmbSilenceTick;
                case CombatEventType.CombatEnded: return CmbEnd;
                case CombatEventType.StatusApplied: return e.Status == CombatStatus.Charm ? StsCharm : None;
                case CombatEventType.EffectNegated: return StsNegated;
                case CombatEventType.Combo: return CmbCombo;
                case CombatEventType.UnitMoved:
                case CombatEventType.UltimateHeld: return None;
                case CombatEventType.PhaseChanged: return CmbBossPhase;
                case CombatEventType.EffectApplied: return EffectCue(e.Effect).Sound;
                case CombatEventType.EffectTick:
                    if (e.Value3 > 0) return CmbHitShield;
                    if (e.Value2 < 0) return StsAfflict;
                    return e.Value2 > 0 ? RegenTick : None;
                case CombatEventType.StatChanged:
                    if (e.ActionIndex <= 0 || e.Amount == 0) return None;
                    return e.Amount > 0 ? StatUp : StatDown;
                case CombatEventType.PositionChanged: return e.ActionIndex > 0 ? Shift : None;
                case CombatEventType.EffectUpdated:
                case CombatEventType.EffectEnded:
                case CombatEventType.DefensiveFailed:
                case CombatEventType.TurnStarted:
                case CombatEventType.UnitPlaced: return None;
                default: throw new ArgumentOutOfRangeException(nameof(e));
            }
        }

        /// <summary>Son explicite pour chaque commande de préparation (P1-6, P1-7, P2-18, P2-19).</summary>
        public static Sound CommandCue(CommandKind kind, int fusionStars = 0)
        {
            if (fusionStars >= 3) return StarThree;
            if (fusionStars == 2) return BoardFusion;
            return kind switch
            {
                CommandKind.None => None,
                CommandKind.BuyUnit => ShopBuy,
                CommandKind.SellUnit => ShopSell,
                CommandKind.Reroll => ShopReroll,
                CommandKind.ToggleLock => None,
                CommandKind.LevelUpOutpost => BoardRankUp,
                CommandKind.PlaceUnit => BoardDrop,
                CommandKind.MoveUnit => BoardDrop,
                CommandKind.GiveLueurs => RunGlimmer,
                CommandKind.GiveUnit => BoardDrop,
                CommandKind.Ready or CommandKind.HoldUltimate => RunReady,
                CommandKind.ChooseRelic => ItemEquip,
                CommandKind.Unready => UiClick,
                CommandKind.EquipRelic => ItemEquip,
                CommandKind.ChooseAwakening => AwakeningChosen,
                CommandKind.EquipItem => ItemEquip,
                CommandKind.UnequipItem => ItemDrop,
                CommandKind.MoveItem => ItemEquip,
                CommandKind.DiscardItem => ItemDrop,
                CommandKind.GiveItem => ItemDrop,
                CommandKind.ChooseLoot => ItemDrop,
                CommandKind.ChooseDoor => MetaDoorOpen,
                CommandKind.RequestCopy => MetaPage,
                CommandKind.AcceptRelay => RunReady,
                CommandKind.DeclineRelay => UiClick,
                CommandKind.ToggleMerchant => ShopSell,
                CommandKind.ResolveMystery => RunVeilLoss,
                CommandKind.ChoosePact => RunVeilLoss,
                CommandKind.ObserveMystery => MetaPage,
                CommandKind.VoteMystery => UiClick,
                CommandKind.ChooseExpeditionRelic => ItemEquip,
                CommandKind.BuyMerchantSlot => ShopBuy,
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Commande inconnue.")
            };
        }

        /// <summary>Séquence ordonnée de fin de combat et de fin de run (P1-4, P2-15).</summary>
        public static List<ScheduledCue> ResultCues(CombatOutcome outcome, int loss, int coins,
            RunPhase phase = RunPhase.Preparation, bool endedAlready = false)
        {
            var list = new List<ScheduledCue>();
            if (!endedAlready) list.Add(new ScheduledCue(CmbEnd, 0f));

            if (phase == RunPhase.Won)
            {
                list.Add(new ScheduledCue(Victory, .25f, 1f, 0f, isJingle: true));
                list.Add(new ScheduledCue(CmbDeathBoss, .35f, 1.12f, -3f));
                list.Add(new ScheduledCue(BoardRankUp, 1.20f));
                return list;
            }
            if (phase == RunPhase.Lost)
            {
                list.Add(new ScheduledCue(Defeat, .25f, .84f, 0f, isJingle: true));
                list.Add(new ScheduledCue(CmbHitSilence, .25f, .70f, 2f));
                return list;
            }

            if (outcome == CombatOutcome.Victory)
            {
                list.Add(new ScheduledCue(Victory, .25f, 1f, 0f, isJingle: true));
            }
            else if (outcome == CombatOutcome.Defeat)
            {
                list.Add(new ScheduledCue(Defeat, .25f, 1f, 0f, isJingle: true));
                if (loss > 0) list.Add(new ScheduledCue(RunVeilLoss, .90f));
            }
            else
            {
                list.Add(new ScheduledCue(RunRoundWin, .25f, .89f));
                if (loss > 0) list.Add(new ScheduledCue(RunVeilLoss, .90f));
            }

            int n = Math.Min(Math.Max(0, coins), 8);
            for (int k = 0; k < n; k++)
            {
                float pitch = n == 1 ? 1f : 1f + .5f * k / (n - 1);
                float gain = k == n - 1 ? 3f : 0f;
                list.Add(new ScheduledCue(RunGlimmer, 1.20f + k * .09f, pitch, gain));
            }
            return list;
        }

        private struct TimedEntry
        {
            public float At;
            public Sound Sound;
            public float Pitch;
            public float GainDb;
            public bool IsJingle;
            public int ForcedTake;
            public bool IsLayer;
        }

        private struct DuckEntry
        {
            public float Db;
            public float Until;
        }

        private readonly PrototypeSoundBank _bank;
        private readonly AudioSource _jingle;
        private AudioSource _music, _outgoing;
        private float _currentTrim, _outgoingTrim;
        private float _duckDb, _fadeIn, _fadeOut;
        private bool _result;
        private AudioLowPassFilter _filter, _outgoingFilter;
        private readonly AudioSource[] _voices = new AudioSource[16];
        private readonly float[] _secondaryVolume = new float[16];
        private float _dangerDb;
        public bool Danger { get; set; }

        public void WarnUltimate()
        {
            if (_gate.Warn(Time.unscaledTime)) Play(UltReady, pitch: 1.26f, gainDb: -3f);
        }
        private readonly Sound[] _sounds = new Sound[16];
        private readonly float[] _started = new float[16];
        private readonly Dictionary<Sound, int> _last = new Dictionary<Sound, int>();
        private readonly List<TimedEntry> _scheduled = new List<TimedEntry>();
        private readonly List<DuckEntry> _ducks = new List<DuckEntry>();
        private readonly CueGate _gate = new CueGate();
        private float _hover, _partnerCooldown, _lastBuy = -10f, _phaseFilterUntil;
        private int _buyStreak, _caster = -1;
        private bool _area, _impacted, _ended;
        private float _cutoff = 22000f;
        private float _nextCritDuck;
        private uint _state = 41729;

        private float Draw()
        {
            _state = unchecked(_state * 1664525u + 1013904223u);
            return (_state >> 8) / 16777216f;
        }

        public PrototypeAudio(GameObject owner)
        {
            PrototypeGameController.Boot("Resources.Load / PrototypeSoundBank");
            _bank = Resources.Load<PrototypeSoundBank>("PrototypeSoundBank");
            if (!_bank)
            {
                Debug.LogWarning("Audio absent. Utiliser Rogue Like Game/Audio/Générer les sons du prototype.");
                return;
            }
            PrototypeGameController.Boot("Banque chargée / création des sources audio");
            if (!UnityEngine.Object.FindAnyObjectByType<AudioListener>()) owner.AddComponent<AudioListener>();
            AudioSource Source(int bus)
            {
                var child = new GameObject("Audio " + Parameters[bus]);
                child.transform.SetParent(owner.transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = _bank.Group(bus);
                return source;
            }
            _music = Source(1);
            _outgoing = Source(1);
            _music.loop = _outgoing.loop = true;
            _outgoingFilter = _outgoing.gameObject.AddComponent<AudioLowPassFilter>();
            _filter = _music.gameObject.AddComponent<AudioLowPassFilter>();
            _jingle = Source(1);
            _jingle.volume = LinearDb(Spec(Victory).GainDb);
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source(2);
            PrototypeGameController.Boot("AudioMixer / volumes");
            for (int i = 0; i < Parameters.Length; i++) Apply(i, Volume(i));
        }

        public static float Volume(int i) => Mathf.Clamp01(
            PlayerPrefs.GetInt(LocalOptions.Prefix + Parameters[i],
                Mathf.RoundToInt(PlayerPrefs.GetFloat(Parameters[i], .8f) * 100)) / 100f);

        public void Apply(int i, float value)
        {
            if (_bank) _bank.Group(0).audioMixer.SetFloat(Parameters[i], Decibels(value));
        }

        public static Sound CombatTheme(int round, int finalRound) =>
            round >= finalRound || (round > 0 && finalRound == RunPlan.Long22.Rounds.Count && RunPlan.Long22[round].Boss)
                ? Boss : Combat;

        /// <summary>Acte en cours (1 à 3) : choisit la musique de préparation et de combat de l'acte.</summary>
        public int Act { get; set; } = 1;

        public void Duck(float db, float seconds)
        {
            if (!_bank || seconds <= 0f) return;
            float depth = -Mathf.Abs(db);
            _ducks.Add(new DuckEntry { Db = depth, Until = Time.unscaledTime + seconds });
        }

        public void Schedule(Sound sound, float delay, float pitch = 1f, float gainDb = 0f, int forcedTake = -1)
        {
            if (!_bank || sound == None) return;
            if (delay <= 0f)
            {
                Play(sound, 1, pitch, gainDb, forcedTake);
                return;
            }
            _scheduled.Add(new TimedEntry
            {
                At = Time.unscaledTime + delay,
                Sound = sound,
                Pitch = pitch,
                GainDb = gainDb,
                ForcedTake = forcedTake
            });
        }

        public void CancelScheduled(Sound sound = None)
        {
            if (sound == None) _scheduled.Clear();
            else _scheduled.RemoveAll(x => x.Sound == sound);
        }

        public void CommandSound(CommandKind kind, int fusionStars = 0)
        {
            if (!_bank) return;
            if (fusionStars >= 3)
            {
                Play(StarThree);
                return;
            }
            if (fusionStars == 2)
            {
                if (kind == CommandKind.BuyUnit) PlayBuy();
                Play(BoardFusion);
                return;
            }
            switch (kind)
            {
                case CommandKind.BuyUnit:
                case CommandKind.BuyMerchantSlot: PlayBuy(); break;
                case CommandKind.GiveItem: Play(ItemDrop, pitch: 1.12f); break;
                case CommandKind.ChooseDoor: Play(MetaDoorOpen, pitch: 1.12f, gainDb: -1f); break;
                case CommandKind.ToggleMerchant: Play(ShopSell, pitch: 1.2f, gainDb: -7f); break;
                case CommandKind.ChooseRelic:
                case CommandKind.EquipRelic:
                    Play(ItemEquip);
                    Play(UltReady, pitch: .84f, gainDb: 3f);
                    break;
                case CommandKind.ResolveMystery: Play(RunVeilLoss, pitch: 1.26f, gainDb: -6f); break;
                case CommandKind.ChoosePact: Play(RunVeilLoss, pitch: .84f, gainDb: -4f); break;
                case CommandKind.ObserveMystery:
                case CommandKind.RequestCopy: Play(MetaPage, forcedTake: 2); break;
                default: Play(CommandCue(kind, 0)); break;
            }
        }

        private void PlayBuy()
        {
            float now = Time.unscaledTime;
            if (now - _lastBuy < .4f) _buyStreak = Math.Min(3, _buyStreak + 1);
            else if (now - _lastBuy > 1f) _buyStreak = 0;
            _lastBuy = now;
            Play(ShopBuy, pitch: Mathf.Pow(1.12f, _buyStreak));
        }

        public void PartnerSound(CommandKind kind, bool toMe = true)
        {
            if (!_bank) return;
            float now = Time.unscaledTime;
            if (now < _partnerCooldown) return;
            Sound cue = kind switch
            {
                CommandKind.Ready => PartnerReady,
                CommandKind.GiveUnit or CommandKind.GiveLueurs or CommandKind.GiveItem when toMe => GiftReceived,
                CommandKind.RequestCopy => MetaPage,
                _ => None
            };
            if (cue == None) return;
            _partnerCooldown = now + 1f;
            Play(cue, forcedTake: cue == MetaPage ? 2 : -1);
        }

        public void Theme(Sound theme)
        {
            if (!_bank) return;
            _gate.Reset();
            Danger = false;
            _dangerDb = 0;
            _caster = -1;
            _area = _impacted = _ended = false;
            _scheduled.Clear();
            _jingle.Stop();
            _result = false;
            _cutoff = 22000f;
            _phaseFilterUntil = 0f;
            float trim = ThemeTrimDb(theme, Act);
            int take = theme == Sound.Preparation || theme == Sound.Combat ? Math.Max(0, Math.Min(Act, PrototypeSoundBank.Takes) - 1) : 0;
            var clip = _bank.Clip(theme, take);
            if (!clip) clip = _bank.Clip(theme);
            if (_music.isPlaying && _music.clip == clip)
            {
                _currentTrim = trim;
                return;
            }
            // Une transition interrompue conserve la piste la plus audible.
            bool reverse = _outgoing.isPlaying && _outgoing.clip == clip;
            if (reverse || _fadeIn >= _fadeOut)
            {
                (_music, _outgoing) = (_outgoing, _music);
                (_filter, _outgoingFilter) = (_outgoingFilter, _filter);
                (_fadeIn, _fadeOut) = (_fadeOut, _fadeIn);
                (_currentTrim, _outgoingTrim) = (_outgoingTrim, _currentTrim);
            }
            _currentTrim = trim;
            if (reverse) return;
            _fadeIn = 0f;
            _filter.cutoffFrequency = _cutoff;
            _music.clip = clip;
            _music.volume = 0f;
            _music.Play();
        }

        public void Result(CombatOutcome outcome, int loss, int coins, RunPhase phase = RunPhase.Preparation)
        {
            if (!_bank) return;
            _result = true;
            Danger = false;
            _scheduled.Clear();
            if (phase == RunPhase.Lost) _cutoff = 800f;
            float now = Time.unscaledTime;
            foreach (var cue in ResultCues(outcome, loss, coins, phase, _ended))
            {
                if (cue.Delay <= 0f && !cue.IsJingle)
                {
                    Play(cue.Sound, 1, cue.Pitch, cue.GainDb);
                }
                else
                {
                    _scheduled.Add(new TimedEntry
                    {
                        At = now + cue.Delay,
                        Sound = cue.Sound,
                        Pitch = cue.Pitch,
                        GainDb = cue.GainDb,
                        IsJingle = cue.IsJingle,
                        ForcedTake = -1
                    });
                }
            }
        }

        public void Update()
        {
            if (!_bank) return;
            float now = Time.unscaledTime;
            for (int i = _scheduled.Count - 1; i >= 0; i--)
            {
                if (now < _scheduled[i].At) continue;
                var entry = _scheduled[i];
                _scheduled.RemoveAt(i);
                if (entry.IsJingle)
                {
                    var clip = _bank.Clip(entry.Sound);
                    if (clip)
                    {
                        _jingle.clip = clip;
                        _jingle.pitch = entry.Pitch;
                        _jingle.volume = LinearDb(Spec(entry.Sound).GainDb + entry.GainDb);
                        _jingle.Play();
                    }
                }
                else
                {
                    PlayVoice(entry.Sound, 1, entry.Pitch, entry.GainDb, entry.ForcedTake,
                        neverSteal: false, isLayer: entry.IsLayer);
                }
            }

            float dt = Time.unscaledDeltaTime;
            float targetCutoff = now < _phaseFilterUntil ? Mathf.Min(_cutoff, 2000f) : _cutoff;
            _filter.cutoffFrequency = Mathf.MoveTowards(_filter.cutoffFrequency, targetCutoff, dt * 20000f);

            // Ducking non cumulatif : le plus profond en cours gagne ; attaque ~80 ms, relâche ~0,5 s.
            float targetDuck = 0f;
            for (int i = _ducks.Count - 1; i >= 0; i--)
            {
                if (now >= _ducks[i].Until) _ducks.RemoveAt(i);
                else if (_ducks[i].Db < targetDuck) targetDuck = _ducks[i].Db;
            }
            float duckRate = targetDuck < _duckDb ? 100f : 16f;
            _duckDb = Mathf.MoveTowards(_duckDb, targetDuck, dt * duckRate);

            _fadeIn = Mathf.MoveTowards(_fadeIn, _result ? 0f : 1f, _result ? dt : dt / 1.5f);
            _fadeOut = Mathf.MoveTowards(_fadeOut, 0f, dt / 1.5f);
            float secondary = LinearDb(_gate.SecondaryDb(now));
            for (int i = 0; i < _voices.Length; i++)
                if (_secondaryVolume[i] > 0 && _voices[i].isPlaying)
                    _voices[i].volume = _secondaryVolume[i] * secondary;
            _dangerDb = Mathf.MoveTowards(_dangerDb, Danger ? 2f : 0f, dt * 1.5f);
            _music.volume = LinearDb(-10f + _currentTrim + _duckDb + _dangerDb) * _fadeIn;
            _outgoing.volume = LinearDb(-10f + _outgoingTrim + _duckDb) * _fadeOut;
            if (_fadeOut == 0f && _outgoing.isPlaying) _outgoing.Stop();
            if (_result && _fadeIn == 0f && _music.isPlaying) _music.Stop();
        }

        public void Replay(CombatResult combat, int from, CombatReplay replay, int speed)
        {
            if (!_bank) return;
            float now = Time.unscaledTime;
            int to = replay.Cursor;
            _gate.Accent(replay.Level, now);
            if (replay.ReleaseThisStep) Play(FamilyTier, pitch: 1.18f);
            Sound impact = None;
            float impactPan = 0;
            Sound stepEffect = None;
            float stepEffectPitch = 1f, stepEffectGain = 0f;
            bool stepEffectCorruption = false;
            bool stepHasTick = false;

            for (int i = from; i < to; i++)
            {
                var e = combat.Events[i];
                int level = replay.StepLevels[i - from];
                if (e.Type == CombatEventType.EffectEnded)
                {
                    _gate.OnEffectEnded(e.Target, e.Effect);
                    continue;
                }

                var target = e.Target < 0 ? null : combat.Units[e.Target];
                var unit = target?.Definition;
                bool enemy = target?.Side == CombatSide.Enemy;
                bool isBoss = enemy && e.Type == CombatEventType.UnitDied && level == 3;
                var sound = Cue(e, unit?.MaxHealth ?? 0, unit?.Ultimate == null ? 0 : unit.MaxMana,
                    enemy, _caster >= 0 && _caster == e.Actor, isBoss, level);

                if (e.Type == CombatEventType.SkillUsed || e.Type == CombatEventType.TurnStarted ||
                    e.Type == CombatEventType.SilenceTick)
                {
                    _caster = sound == UltCast ? e.Actor : -1;
                    _area = e.Type == CombatEventType.SilenceTick ||
                        (e.Type == CombatEventType.SkillUsed && e.TargetCount > 1);
                    _impacted = false;
                }

                // Pour le héros, seule la fenêtre de retenue donne le signal, pas le plein de mana.
                if (sound == None || sound == UltReady && replay.IsHero(e.Target)) continue;

                if (sound == CmbSilenceTick) _cutoff = Mathf.Max(1500f, _cutoff * .8f);
                if (sound == CmbEnd)
                {
                    _ended = true;
                    Danger = false;
                    if (level == 4) Duck(-6f, .8f);
                    Play(CmbEnd, speed, level == 4 ? 1.26f : 1f);
                    continue;
                }
                if (sound == CmbBossPhase)
                {
                    _phaseFilterUntil = Mathf.Max(_phaseFilterUntil, now + 1.2f);
                    Play(CmbBossPhase, speed, .89f);
                    continue;
                }
                if (sound == CmbCombo)
                {
                    var combo = (UltimateCombo)e.Value;
                    if (_gate.AllowEvent(e, sound, speed, now, out float comboGain))
                    {
                        Play(CmbCombo, speed, ComboPitch(combo), comboGain);
                        if (combo == UltimateCombo.Eclipse)
                            PlayVoice(CmbHitSilence, speed, 1.2f, -12f - Spec(CmbHitSilence).GainDb, -1, false, true);
                    }
                    continue;
                }
                if (e.Type == CombatEventType.EffectApplied)
                {
                    if (!_gate.TryRegisterEffect(e)) continue;
                    if (speed >= 4 && sound != StsFreeze && sound != StsCharm) continue;
                    var cue = EffectCue(e.Effect);
                    if (stepEffect == None || Spec(cue.Sound).Priority > Spec(stepEffect).Priority)
                    {
                        stepEffect = cue.Sound;
                        stepEffectPitch = cue.Pitch;
                        stepEffectGain = cue.GainDb - Spec(cue.Sound).GainDb;
                        stepEffectCorruption = e.Effect == EffectKind.Corruption;
                    }
                    continue;
                }
                if (e.Type == CombatEventType.EffectTick)
                {
                    if (stepHasTick) continue;
                    if (!_gate.AllowEvent(e, sound, speed, now, out float tickGain)) continue;
                    stepHasTick = true;
                    if (sound == CmbHitShield)
                    {
                        PlayVoice(CmbHitShield, speed, 1.3f, -15f - Spec(CmbHitShield).GainDb + tickGain, -1, true, false);
                    }
                    else if (e.Value2 < 0)
                    {
                        float pitch = EffectCue(e.Effect).Pitch * 1.12f;
                        PlayVoice(StsAfflict, speed, pitch, -15f - Spec(StsAfflict).GainDb + tickGain, -1, neverSteal: true, isLayer: false);
                    }
                    else if (e.Value2 > 0)
                    {
                        PlayVoice(RegenTick, speed, 1f, tickGain, -1, neverSteal: true, isLayer: false);
                    }
                    continue;
                }
                if (Hit(sound) || sound == ThornHit)
                {
                    if (!_impacted)
                    {
                        impactPan = impact == None ? (enemy ? .24f : -.24f) : 0f;
                        impact = CueGate.MergeImpact(impact, sound);
                    }
                    continue;
                }

                if (sound == CmbDeathUnit && level == 3)
                {
                    Play(sound, speed, .8f);
                    continue;
                }
                if (!_gate.AllowEvent(e, sound, speed, now, out float extraGain, enemy, unit?.MaxHealth ?? 0))
                    continue;

                float eventPitch = sound == Shift && e.Actor != e.Target ? .9f / 1.2f : 1f;
                if (sound == UltCast)
                    eventPitch = combat.Units[e.Actor].Definition.Id switch
                    {
                        "virecric" => 1.24f, "mere-braisiere" => .82f, "mechambre" => 1.09f, _ => eventPitch
                    };
                float pan = sound == CmbHeal ? (enemy ? .24f : -.24f) : 0f;
                bool layeredCast = sound == UltCast && (replay.Assistant != null || replay.ReleaseThisStep);
                Play(sound, speed, eventPitch, extraGain + (level == 1 || layeredCast ? -3f : 0f), pan: pan);
            }

            if (stepEffect != None && _gate.AllowSound(stepEffect, speed, now, out float stepEffGain))
            {
                Play(stepEffect, speed, stepEffectPitch, stepEffectGain + stepEffGain);
                if (stepEffectCorruption)
                    PlayVoice(CmbHitSilence, speed, 1.5f, -16f - Spec(CmbHitSilence).GainDb, -1, false, true);
            }

            if (_area && impact != None) _impacted = true;
            if (impact != None && _gate.AllowSound(impact, speed, now, out float impactGain))
            {
                float pitch = impact == CmbHitShield ? .87f : 1f;
                if (impact == UltImpact && _caster >= 0)
                {
                    switch (combat.Units[_caster].Definition.Id)
                    {
                        case "primas": impact = CmbHitCrit; pitch = 1.28f; break;
                        case "kelemis": impact = CmbHitHeavy; pitch = .87f; break;
                        case "gileon": impact = CmbHitShield; pitch = 1.42f; break;
                        case "nerath": impact = CmbHitCrit; pitch = .78f; break;
                        case "ryujin": impact = CmbHitHeavy; pitch = .72f; break;
                        case "eldrichter": impact = CmbHitShield; pitch = 1.17f; break;
                        case "sourdent": impact = CmbHitHeavy; pitch = 1.35f; break;
                        case "enversiere": impact = CmbHitShield; pitch = 1.48f; break;
                    }
                }
                Play(impact, speed, pitch, impactGain + (impact == CmbHitLight ? -4f : 0f), pan: impactPan);
            }
        }

        private static bool Hit(Sound s) => (s >= CmbHitLight && s <= CmbHitSilence) || s == UltImpact;
        private static bool IsEffectVoice(Sound s) => s is StsAfflict or StsBoon or StsFreeze;

        public void Play(Sound s, int speed = 1, float pitch = 1f, float gainDb = 0f, int forcedTake = -1, bool neverSteal = false,
            float pan = 0f)
        {
            if (!_bank || s == None) return;
            float now = Time.unscaledTime;
            if (s == UiHover)
            {
                if (now < _hover) return;
                _hover = now + Spec(UiHover).Cooldown;
                neverSteal = true;
            }
            float basePitch = s == CmbHitCrit ? pitch * .95f : pitch;
            PlayVoice(s, speed, basePitch, gainDb, forcedTake, neverSteal, isLayer: false, pan: pan);

            var layers = Layers(s);
            if (layers.Length > 0 && (s != CmbHitCrit || _gate.AllowCritLayers(now)))
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    var layer = layers[i];
                    float delta = layer.GainDb - Spec(layer.Sound).GainDb;
                    if (layer.Delay <= 0f)
                        PlayVoice(layer.Sound, speed, layer.Pitch, delta, -1, neverSteal: false, isLayer: true);
                    else
                        _scheduled.Add(new TimedEntry
                        {
                            At = now + layer.Delay,
                            Sound = layer.Sound,
                            Pitch = layer.Pitch,
                            GainDb = delta,
                            ForcedTake = -1,
                            IsLayer = true
                        });
                }
            }
        }

        private void PlayVoice(Sound s, int speed, float pitch, float gainDb, int forcedTake, bool neverSteal, bool isLayer,
            float pan = 0f)
        {
            if (!_bank || s == None) return;
            float now = Time.unscaledTime;
            var spec = Spec(s);
            int free = -1, weakest = -1, weakestHit = -1, hits = 0, heals = 0, effects = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying) { free = i; continue; }
                if (Hit(_sounds[i]))
                {
                    hits++;
                    if (weakestHit < 0 || Spec(_sounds[i]).Priority < Spec(_sounds[weakestHit]).Priority)
                        weakestHit = i;
                }
                if (_sounds[i] == CmbHeal) heals++;
                if (IsEffectVoice(_sounds[i])) effects++;
                int p = Spec(_sounds[i]).Priority;
                if (weakest < 0 || p < Spec(_sounds[weakest]).Priority ||
                    (p == Spec(_sounds[weakest]).Priority && _started[i] < _started[weakest]))
                    weakest = i;
            }
            // Même plafond pour les doublures. Un impact majeur peut remplacer un coup mineur.
            if (Hit(s) && hits >= 3)
            {
                if (isLayer || neverSteal || spec.Priority <= Spec(_sounds[weakestHit]).Priority) return;
                free = weakestHit;
            }
            if ((s == CmbHeal && heals >= 2) || (IsEffectVoice(s) && effects >= 2)) return;
            if (free < 0 && (neverSteal || isLayer || spec.Priority < Spec(_sounds[weakest]).Priority))
                return;

            int slot = free >= 0 ? free : weakest;
            var variation = Variation(s);
            int take;
            if (forcedTake >= 0 && forcedTake < PrototypeSoundBank.Takes)
                take = forcedTake;
            else
                take = _last.TryGetValue(variation.Clip, out int last)
                    ? (last + 1 + (int)(Draw() * 2)) % PrototypeSoundBank.Takes
                    : (int)(Draw() * PrototypeSoundBank.Takes);
            _last[variation.Clip] = take;

            var clip = _bank.Clip(variation.Clip, take);
            if (!clip) clip = _bank.Clip(variation.Clip, 0);
            if (!clip) return;

            _sounds[slot] = s;
            _started[slot] = now;
            var voice = _voices[slot];
            voice.Stop();
            voice.panStereo = pan;
            voice.outputAudioMixerGroup = _bank.Group(spec.Bus);
            voice.clip = clip;
            float jitter = isLayer ? 0f : spec.Jitter;
            voice.pitch = variation.Pitch * pitch + (2f * Draw() - 1f) * jitter;
            float volJitterDb = (2f * Draw() - 1f) * (s == CmbCombo ? 1f : .75f);
            voice.volume = LinearDb(spec.GainDb + gainDb + volJitterDb);
            bool secondary = s is CmbHitLight or CmbHitHeavy or CmbHitCrit or CmbHitShield or CmbHitSilence
                or CmbShieldGain or CmbHeal or CmbStun or CmbSummon or ThornHit or RegenTick or StsAfflict
                or StsBoon or StsFreeze or StsCharm or StsNegated or StatUp or StatDown or Shift or CmbSilenceTick;
            _secondaryVolume[slot] = secondary ? voice.volume : 0f;
            if (secondary) voice.volume *= LinearDb(_gate.SecondaryDb(now));
            voice.Play();

            if (!isLayer)
            {
                if (s == CmbHitCrit && speed == 1 && now >= _nextCritDuck)
                {
                    Duck(-2f, .16f);
                    _nextCritDuck = now + .8f;
                }
                else if (s == UltImpact) Duck(-3f, .28f);
                else if (s == AwakeningChosen) Duck(-3f, .55f);
                else if (s == UltCast) Duck(-4f, clip.length);
                else if (s == BoardFusion) Duck(-4f, clip.length);
                else if (s == StarThree) Duck(-5f, clip.length + .5f);
                else if (s == BoardRankUp) Duck(-3f, .8f);
                else if (s == CmbCombo) Duck(-3f, .6f);
                else if (s == CmbBossPhase) Duck(-6f, 1.5f);
                else if (s == CmbDeathBoss) Duck(-8f, 1.5f);
            }
        }
    }
}
