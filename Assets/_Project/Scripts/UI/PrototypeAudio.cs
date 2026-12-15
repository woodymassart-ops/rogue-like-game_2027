using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using static RogueLikeGame.UI.Sound;

namespace RogueLikeGame.UI
{
    public sealed class PrototypeAudio
    {
        public static readonly string[] Parameters = { "MasterVol", "MusicVol", "SfxVol", "UiVol" };
        public static float Decibels(float volume) =>
            20 * Mathf.Log10(Mathf.Max(.0001f, Mathf.Clamp01(volume) * Mathf.Clamp01(volume)));

        public static Sound Cue(CombatEvent e, int health = 0, int mana = 0, bool enemy = false, bool ultimate = false)
        {
            switch (e.Type)
            {
                case CombatEventType.CombatStarted: return CmbStart;
                case CombatEventType.SkillUsed: return e.Slot == SkillSlot.Ultimate ? UltCast : None; // Woody (0.7.1) : plus de son à chaque tour d’attaque
                case CombatEventType.Damage:
                    if ((e.Flags & CombatEventFlags.Silence) != 0) return CmbHitSilence;
                    if (e.Absorbed > 0 && e.Amount == 0) return CmbHitShield;
                    if (ultimate) return UltImpact;
                    if ((e.Flags & CombatEventFlags.Critical) != 0) return CmbHitCrit;
                    if (e.Absorbed > 0) return CmbHitShield;
                    return health > 0 && e.Amount * 100L >= health * 15L ? CmbHitHeavy : CmbHitLight;
                case CombatEventType.Heal: return CmbHeal;
                case CombatEventType.ShieldGained: return CmbShieldGain;
                case CombatEventType.ManaChanged: return mana > 0 && e.Amount > 0 && e.After == mana ? UltReady : None;
                case CombatEventType.Stunned: return CmbStun;
                case CombatEventType.Summoned: return CmbSummon;
                case CombatEventType.UnitDied: return enemy ? CmbDeathEnemy : CmbDeathUnit;
                case CombatEventType.SilenceTick: return CmbSilenceTick;
                case CombatEventType.CombatEnded: return CmbEnd;
                case CombatEventType.StatusApplied: return e.Status == CombatStatus.Charm ? StsCharm : None;
                case CombatEventType.EffectNegated: return StsNegated;
                case CombatEventType.Combo: return Assistance;
                case CombatEventType.PhaseChanged: return UltCast;
                case CombatEventType.EffectApplied:
                    return e.Effect switch
                    {
                        EffectKind.Regeneration or EffectKind.Haste => CmbHeal,
                        EffectKind.SoulLink => CmbShieldGain,
                        EffectKind.Mark or EffectKind.Mute => StsCharm,
                        EffectKind.Freeze => CmbStun,
                        EffectKind.FrostWard => None,
                        _ => StsCharm
                    };
                case CombatEventType.EffectUpdated:
                case CombatEventType.EffectTick:
                case CombatEventType.EffectEnded:
                case CombatEventType.StatChanged:
                case CombatEventType.DefensiveFailed:
                case CombatEventType.PositionChanged:
                case CombatEventType.TurnStarted:
                case CombatEventType.UnitPlaced: return None;
                default: throw new ArgumentOutOfRangeException(nameof(e));
            }
        }

        public void CommandSound(CommandKind kind, bool fusion)
        {
            Play(kind switch
            {
                CommandKind.BuyUnit => ShopBuy,
                CommandKind.SellUnit => ShopSell,
                CommandKind.Reroll => ShopReroll,
                CommandKind.MoveItem or CommandKind.EquipItem => BoardDrop,
                CommandKind.UnequipItem => BoardPickup,
                CommandKind.ChooseLoot => ShopBuy,
                CommandKind.MoveUnit => BoardDrop,
                CommandKind.PlaceUnit => BoardDrop,
                CommandKind.Ready => RunReady,
                _ => None
            });
            if (fusion) Play(BoardFusion);
        }

        private readonly PrototypeSoundBank _bank;
        private readonly AudioSource _jingle;
        private AudioSource _music, _outgoing;
        private float _gain = .31623f, _fadeIn, _fadeOut;
        private bool _result;
        private AudioLowPassFilter _filter, _outgoingFilter;
        private readonly AudioSource[] _voices = new AudioSource[16];
        private readonly Sound[] _sounds = new Sound[16];
        private readonly float[] _started = new float[16];
        private readonly Dictionary<Sound, int> _last = new Dictionary<Sound, int>();
        private readonly Dictionary<int, float> _stuns = new Dictionary<int, float>();
        private readonly Queue<float> _fast = new Queue<float>();
        private float _death, _hover, _duckUntil, _release, _nextCoin;
        private int _coins, _caster = -1;
        private bool _area, _impacted, _ended;
        private float _cutoff = 22000;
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
            _jingle.volume = .5f;
            for (int i = 0; i < _voices.Length; i++) _voices[i] = Source(2);
            PrototypeGameController.Boot("AudioMixer / volumes");
            for (int i = 0; i < Parameters.Length; i++) Apply(i, Volume(i));
        }

        public static float Volume(int i) => PlayerPrefs.GetFloat(Parameters[i], .8f);
        public void Apply(int i, float value)
        {
            if (_bank) _bank.Group(0).audioMixer.SetFloat(Parameters[i], Decibels(value));
        }

        public static Sound CombatTheme(int round, int finalRound) =>
            round >= finalRound || (round > 0 && finalRound == RunPlan.Long22.Rounds.Count && RunPlan.Long22[round].Boss)
                ? Sound.Boss : Sound.Combat;

        /// <summary>Acte en cours (1 à 3) : choisit la musique de préparation et de combat de l'acte.</summary>
        public int Act { get; set; } = 1;

        public void Theme(Sound theme)
        {
            if (!_bank) return;
            _stuns.Clear();
            _caster = -1;
            _area = _impacted = _ended = false;
            _fast.Clear();
            _coins = 0;
            _death = 0;
            _jingle.Stop();
            _result = false;
            _cutoff = 22000;
            int take = theme == Sound.Preparation || theme == Sound.Combat ? Math.Max(0, Math.Min(Act, PrototypeSoundBank.Takes) - 1) : 0;
            var clip = _bank.Clip(theme, take);
            if (!clip) clip = _bank.Clip(theme);
            if (_music.isPlaying && _music.clip == clip) return;
            // Une transition interrompue conserve la piste la plus audible.
            bool reverse = _outgoing.isPlaying && _outgoing.clip == clip;
            if (reverse || _fadeIn >= _fadeOut)
            {
                (_music, _outgoing) = (_outgoing, _music);
                (_filter, _outgoingFilter) = (_outgoingFilter, _filter);
                (_fadeIn, _fadeOut) = (_fadeOut, _fadeIn);
            }
            if (reverse) return;
            _fadeIn = 0;
            _filter.cutoffFrequency = _cutoff;
            _music.clip = clip;
            _music.volume = 0;
            _music.Play();
        }

        public void Result(CombatOutcome outcome, int loss, int coins)
        {
            if (!_bank) return;
            _result = true;
            if (!_ended) Play(CmbEnd);
            if (loss > 0) Play(RunVeilLoss);
            _coins = coins;
            _nextCoin = Time.unscaledTime + .45f;
            if (outcome == CombatOutcome.Draw) return;
            bool won = outcome == CombatOutcome.Victory;
            Play(won ? RunRoundWin : RunRoundLoss);
            _jingle.clip = _bank.Clip(won ? Victory : Defeat);
            _jingle.PlayDelayed(.4f);
        }

        public void Update()
        {
            if (!_bank) return;
            float now = Time.unscaledTime;
            if (_coins > 0 && now >= _nextCoin)
            {
                Play(RunGlimmer);
                _nextCoin = now + .125f;
                _coins--;
            }
            float dt = Time.unscaledDeltaTime;
            _filter.cutoffFrequency = Mathf.MoveTowards(_filter.cutoffFrequency, _cutoff, dt * 20000);
            bool duck = now < _duckUntil;
            _gain = Mathf.MoveTowards(_gain, duck ? .2f : .31623f,
                dt * (duck ? 12 : now < _release ? .26f : .21f));
            _fadeIn = Mathf.MoveTowards(_fadeIn, _result ? 0 : 1, _result ? dt : dt / 1.5f);
            _fadeOut = Mathf.MoveTowards(_fadeOut, 0, dt / 1.5f);
            _music.volume = _gain * _fadeIn;
            _outgoing.volume = _gain * _fadeOut;
            if (_fadeOut == 0 && _outgoing.isPlaying) _outgoing.Stop();
            if (_result && _fadeIn == 0 && _music.isPlaying) _music.Stop();
        }

        public void Replay(CombatResult combat, int from, int to, int speed)
        {
            if (!_bank) return;
            Sound impact = None;
            for (int i = from; i < to; i++)
            {
                var e = combat.Events[i];
                var target = e.Target < 0 ? null : combat.Units[e.Target];
                var unit = target?.Definition;
                var sound = Cue(e, unit?.MaxHealth ?? 0, unit?.Ultimate == null ? 0 : unit.MaxMana,
                    target?.Side == CombatSide.Enemy, _caster >= 0 && _caster == e.Actor);
                if (e.Type == CombatEventType.SkillUsed || e.Type == CombatEventType.TurnStarted ||
                    e.Type == CombatEventType.SilenceTick)
                {
                    _caster = sound == UltCast ? e.Actor : -1;
                    _area = e.Type == CombatEventType.SilenceTick ||
                        e.Type == CombatEventType.SkillUsed && e.TargetCount > 1;
                    _impacted = false;
                }
                if (sound == CmbSilenceTick) _cutoff = Mathf.Max(1500, _cutoff * .8f);
                if (sound == CmbEnd)
                {
                    _ended = true;
                    Play(CmbEnd);
                    continue;
                }
                if (sound == CmbStun)
                {
                    if (_stuns.TryGetValue(e.Target, out float until) && until > Time.unscaledTime) continue;
                    _stuns[e.Target] = Time.unscaledTime + 1;
                }
                if (Hit(sound))
                {
                    if (!_impacted && Priority(sound) > Priority(impact)) impact = sound;
                }
                else if (speed == 1 || sound != CmbSwingLight) Play(sound, speed);
            }
            if (_area && impact != None) _impacted = true;
            Play(impact, speed);
        }

        public static (Sound Clip, float Pitch) Variation(Sound sound) => sound switch
        {
            Assistance => (CmbSummon, 1.32f),
            FamilyTier => (RunGlimmer, .76f),
            _ => (sound, 1f)
        };

        private static bool Hit(Sound s) => (s >= CmbHitLight && s <= CmbHitSilence) || s == UltImpact;
        private static bool Death(Sound s) => s == CmbDeathEnemy || s == CmbDeathUnit;
        private static int Priority(Sound s) => s switch
        {
            None => 0, CmbSwingLight => 1, CmbHitLight => 3, CmbHitHeavy => 4, StsNegated => 5,
            CmbDeathEnemy => 6, CmbDeathUnit => 6, CmbHitCrit => 7, UltCast => 8, UltImpact => 8,
            _ => s >= ShopBuy || s == CmbSilenceTick || s == UltReady ? 8 : 2
        };

        public void Play(Sound s, int speed = 1)
        {
            if (!_bank || s == None) return;
            float now = Time.unscaledTime;
            if (Death(s) && now < _death || s == UiHover && now < _hover) return;
            while (_fast.Count > 0 && now - _fast.Peek() >= 1) _fast.Dequeue();
            // Réserver quatre des douze départs par seconde aux retours importants.
            if (speed >= 4 && _fast.Count >= (Priority(s) >= 6 ? 12 : 8)) return;
            int free = -1, weakest = -1, hits = 0, heals = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying) { free = i; continue; }
                if (Hit(_sounds[i])) hits++;
                if (_sounds[i] == CmbHeal) heals++;
                if (weakest < 0 || Priority(_sounds[i]) < Priority(_sounds[weakest]) ||
                    Priority(_sounds[i]) == Priority(_sounds[weakest]) && _started[i] < _started[weakest])
                    weakest = i;
            }
            if (Hit(s) && hits >= 3 || s == CmbHeal && heals >= 2) return;
            if (free < 0 && Priority(s) < Priority(_sounds[weakest])) return;
            int slot = free >= 0 ? free : weakest;
            if (speed >= 4) _fast.Enqueue(now);
            if (Death(s)) _death = now + .08f;
            if (s == UiHover) _hover = now + .12f;
            int take = _last.TryGetValue(s, out int last) ? (last + 1 + (int)(Draw() * 2)) % 3 : (int)(Draw() * 3);
            _last[s] = take;
            _sounds[slot] = s;
            _started[slot] = now;
            var voice = _voices[slot];
            voice.Stop();
            bool ui = s == UiClick || s == UiHover;
            voice.outputAudioMixerGroup = _bank.Group(ui ? 3 : 2);
            var variation = Variation(s);
            voice.clip = _bank.Clip(variation.Clip, take);
            voice.pitch = variation.Pitch + (2 * Draw() - 1) * (Hit(s) ? .08f : .04f);
            float gain = ui ? (s == UiHover ? .1f : .398f) : s >= ShopBuy ? .708f : .5f;
            voice.volume = gain * Mathf.Pow(10, (Draw() - .5f) * .15f) * (speed > 1 && Hit(s) ? .6f : 1);
            voice.Play();
            if (s == UltCast || s == BoardFusion)
            {
                _duckUntil = Mathf.Max(_duckUntil, now + voice.clip.length);
                _release = _duckUntil + .5f;
            }
        }
    }
}
