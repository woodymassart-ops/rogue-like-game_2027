using System;
using System.IO;
using RogueLikeGame.UI;
using static RogueLikeGame.UI.Sound;

namespace RogueLikeGame.EditorTools
{
    public static class PrototypeSynth
    {
        public const int Rate = 44100;
        private sealed class Patch
        {
            public readonly string Name;
            public readonly int Milliseconds, Start, End;
            public readonly double Noise;
            public readonly int[] Bells;

            public Patch(string name, int ms, int start, int end, double noise, params int[] bells)
            {
                Name = name;
                Milliseconds = ms;
                Start = start;
                End = end;
                Noise = noise;
                Bells = bells;
            }
        }

        private static Patch Settings(Sound sound) => sound switch
        {
            CmbStart => new Patch("cmb_start", 800, 72, 270, .3),
            CmbSwingLight => new Patch("cmb_swing_light", 135, 510, 130, .85),
            CmbHitLight => new Patch("cmb_hit_light", 120, 310, 80, .55),
            CmbHitHeavy => new Patch("cmb_hit_heavy", 290, 155, 38, .52),
            CmbHitCrit => new Patch("cmb_hit_crit", 340, 350, 65, .45, 1100, 1650),
            CmbHitShield => new Patch("cmb_hit_shield", 235, 220, 86, .32, 780),
            CmbHitSilence => new Patch("cmb_hit_silence", 1000, 88, 43, .9),
            CmbHeal => new Patch("cmb_heal", 500, 523, 523, 0, 659, 784),
            CmbShieldGain => new Patch("cmb_shield_gain", 350, 680, 390, .06, 587),
            CmbStun => new Patch("cmb_stun", 380, 205, 80, .33, 923),
            CmbSummon => new Patch("cmb_summon", 450, 140, 390, .42, 1046),
            CmbDeathUnit => new Patch("cmb_death_unit", 620, 330, 55, .12, 587, 784),
            CmbDeathEnemy => new Patch("cmb_death_enemy", 280, 230, 49, .4, 988),
            CmbEnd => new Patch("cmb_end", 430, 82, 130, .65),
            StsCharm => new Patch("sts_charm", 1000, 784, 784, 0, 622, 523),
            StsNegated => new Patch("sts_negated", 310, 1330, 1320, .04, 1995),
            UltReady => new Patch("ult_ready", 700, 392, 784, 0, 988),
            UltCast => new Patch("ult_cast", 860, 95, 520, .38, 392),
            UltImpact => new Patch("ult_impact", 580, 145, 33, .45, 1175),
            ShopBuy => new Patch("shop_buy", 370, 784, 784, .03, 1175, 1568),
            ShopSell => new Patch("shop_sell", 260, 1175, 1175, .03, 880),
            ShopReroll => new Patch("shop_reroll", 400, 125, 82, .83),
            ShopDenied => new Patch("shop_denied", 200, 155, 122, .02),
            BoardPickup => new Patch("board_pickup", 70, 340, 520, .12),
            BoardDrop => new Patch("board_drop", 110, 230, 89, .25),
            BoardFusion => new Patch("board_fusion", 1200, 392, 392, 0, 494, 587, 784),
            RunReady => new Patch("run_ready", 490, 440, 440, .02, 660),
            RunGlimmer => new Patch("run_glimmer", 180, 1046, 1318, 0),
            RunVeilLoss => new Patch("run_veil_loss", 850, 196, 66, .34, 98),
            UiClick => new Patch("ui_click", 55, 470, 210, .16),
            UiHover => new Patch("ui_hover", 45, 590, 720, .04),
            CmbSilenceTick => new Patch("cmb_silence_tick", 850, 392, 392, .08, 311, 262),
            RunRoundWin => new Patch("run_round_win", 410, 523, 784, 0, 1046),
            RunRoundLoss => new Patch("run_round_loss", 430, 294, 147, .1),
            ShopLock => new Patch("shop_lock", 90, 560, 200, .28),
            ShopUnlock => new Patch("shop_unlock", 110, 270, 650, .22),
            StsAfflict => new Patch("sts_afflict", 220, 300, 140, .35),
            StsBoon => new Patch("sts_boon", 260, 420, 880, .1, 1046),
            StsFreeze => new Patch("sts_freeze", 300, 2400, 1800, .55, 3136),
            CmbBossPhase => new Patch("cmb_boss_phase", 1200, 70, 45, .5, 220, 233),
            CmbDeathBoss => new Patch("cmb_death_boss", 1500, 180, 40, .45, 392, 311, 262),
            CmbCombo => new Patch("cmb_combo", 450, 260, 520, .2, 784, 1175),
            BoardRankUp => new Patch("board_rank_up", 700, 392, 784, .05, 523, 587, 622, 784),
            ItemEquip => new Patch("item_equip", 150, 1800, 900, .3, 2637),
            ItemDrop => new Patch("item_drop", 180, 260, 120, .5),
            MetaStep => new Patch("meta_step", 90, 140, 70, .8),
            MetaDoorOpen => new Patch("meta_door_open", 600, 110, 160, .6),
            MetaDoorClose => new Patch("meta_door_close", 350, 160, 60, .55),
            MetaPage => new Patch("meta_page", 250, 900, 400, .9),
            _ => throw new ArgumentOutOfRangeException(nameof(sound))
        };

        public static string PathFor(Sound sound, int take) => "Assets/_Project/Audio/" +
            (sound >= Sound.Preparation ? "Music/mus_" + sound.ToString().ToLowerInvariant() +
                (sound >= Victory ? "_jingle" : "") : $"SFX/sfx_{Settings(sound).Name}_{take:00}") + ".wav";

        public static uint Seed(Sound sound, int take) => unchecked((uint)sound * 2654435761u + (uint)take * 7919u);

        private static double Noise(ref uint seed)
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return seed / 2147483648.0 - 1;
        }

        public static byte[] Render(Sound sound, uint seed)
        {
            if (sound >= Sound.Preparation) return Wav(Score(sound, seed));
            var p = Settings(sound);
            var samples = new float[Rate * p.Milliseconds / 1000];
            double phase = 0, hiss = 0, tuning = 1 + .055 * Noise(ref seed);
            double smoothing = sound == CmbHitSilence ? .012 : .36;
            for (int i = 0; i < samples.Length; i++)
            {
                double x = i / (double)samples.Length;
                double hz = p.End + (p.Start - p.End) * (1 - x) * (1 - x);
                phase += hz * tuning / Rate;
                hiss += smoothing * (Noise(ref seed) - hiss);
                double tone = sound == ShopDenied ? Triangle(phase) : Math.Sin(2 * Math.PI * phase);
                double envelope = Math.Min(1, i / 90.0) * (1 - x) * (1 - x);
                if (sound == ShopReroll || sound == CmbEnd) envelope *= 1 - (x * 7 % 1);
                if (sound == UltCast || sound == CmbStart) envelope = Math.Sin(Math.PI * x);
                samples[i] = (float)(envelope * (tone * (1 - p.Noise) + hiss * p.Noise));
            }
            for (int j = 0; j < p.Bells.Length; j++)
            {
                double start = p.Milliseconds * .00068 * (j + 1) / p.Bells.Length;
                Note(samples, start, p.Milliseconds * .001 - start, p.Bells[j] * tuning, .65, true);
            }
            return Wav(samples);
        }

        private static double Triangle(double phase) => 4 * Math.Abs(phase % 1 - .5) - 1;

        private static void Note(float[] data, double start, double duration, double hz, double gain, bool bell)
        {
            int offset = (int)(start * Rate), length = (int)(duration * Rate);
            for (int i = 0; i < length && offset + i < data.Length; i++)
            {
                double phase = hz * i / Rate;
                double wave = bell ? Math.Sin(phase * 2 * Math.PI) + .22 * Math.Sin(phase * 6.01 * Math.PI)
                    : Triangle(phase);
                double decay = 1 - i / (double)length;
                data[offset + i] += (float)(wave * gain * Math.Min(1, i / 220.0) * decay * decay);
            }
        }

        private static float[] Score(Sound sound, uint seed)
        {
            bool combat = sound == Combat || sound == Boss;
            double beat = 60.0 / (combat ? 112 : sound == Defeat ? 60 : 84);
            int steps = combat ? 8 : 6;
            double step = beat / (combat ? 2 : 3);
            int bars = combat ? 32 : 84;
            var data = new float[(int)Math.Round(Rate * (sound == Victory ? 4 : sound == Defeat ? 3 : bars * steps * step))];
            int[] motif = combat || sound == Defeat ? new[] { 7, 3, 0 } : new[] { 0, 2, 3, 7 };
            double Hz(int n) => 261.625565 * Math.Pow(2, n / 12.0);
            if (sound >= Victory)
            {
                for (int j = 0; j < motif.Length; j++)
                    Note(data, j * beat * .75, j == 3 ? 2.38 : beat, Hz(motif[j]), 1, true);
                Note(data, 0, 3, Hz(-12), .45, false);
                return data;
            }
            int[] roots = { 0, -5, -2, -7, 0, 3, -5, -2 };
            int[] arp = { 0, 7, 12, 14, 12, 7, 3, 7 };
            for (int bar = 0; bar < bars; bar++)
            {
                int root = roots[bar % roots.Length];
                double time = bar * steps * step;
                if (bar % 8 == 0)
                    for (int j = 0; j < motif.Length; j++)
                        Note(data, time + j * beat, beat * (j == 3 ? 2 : .92), Hz(12 + motif[j]), .38, true);
                for (int j = 0; j < steps; j++)
                {
                    double t = time + step * j;
                    if (j % (combat ? 2 : 3) == 0)
                        Note(data, t, beat, Hz(root - 12), .65, false);
                    if (bar % 8 < 6)
                        Note(data, t, step, Hz(root + arp[j] + (bar % 16 >= 8 ? 12 : 0)), .23, false);
                    if (!combat) continue;
                    int at = (int)Math.Round(t * Rate);
                    for (int k = 0; k < 3600; k++)
                    {
                        double x = k / 3600.0;
                        double drum = j % 4 == 0 ? Math.Sin(k * (.021 - .007 * x)) * .6
                            : Noise(ref seed) * (j % 4 == 2 ? .18 : .045);
                        data[at + k] += (float)(drum * (1 - x) * (1 - x));
                    }
                }
            }
            return data;
        }

        private static byte[] Wav(float[] data)
        {
            float peak = .0001f;
            foreach (float sample in data) peak = Math.Max(peak, Math.Abs(sample));
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + data.Length * 2);
            writer.Write("WAVEfmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(Rate);
            writer.Write(Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(data.Length * 2);
            foreach (float sample in data) writer.Write((short)Math.Round(sample * 23170 / peak));
            return stream.ToArray();
        }
    }
}
