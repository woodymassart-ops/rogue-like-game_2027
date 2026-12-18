using System;
using UnityEngine;

namespace RogueLikeGame.UI
{
    // Seuls les choix E/R sont copiés à la création de la partie.
    public sealed class LocalOptions
    {
        public const string Prefix = "Options.";
        public const string ReducedKey = Prefix + "Reduced";
        public const string TutorialKey = Prefix + "TutorialDone";
        public static readonly int[] Limits = { 30, 60, 120, 144, -1 };
        public static readonly int[] Speeds = { 1, 2, 4 };
        public static readonly int[] Durations = { 0, 3, 5, 10 };
        public int[] Volumes = { 80, 80, 80, 80 };
        public bool Mute, VSync, Reduced, Contrast, ShowOrder, HealthNumbers;
        public bool Confirm = true, Numbers = true, Details = true, Shake = true;
        public int StarsVariant, RetryVariant = 3;
        public int Mode = -1, Width, Height, Limit = -1, Scale = 100, Speed = 1, Font = 100, Duration;

        public LocalOptions Copy()
        {
            var copy = (LocalOptions)MemberwiseClone();
            copy.Volumes = (int[])Volumes.Clone();
            return copy;
        }

        // Comparer le brouillon sans toucher aux préférences ni à la partie.
        public bool SameSettings(LocalOptions other) =>
            Volumes.AsSpan().SequenceEqual(other.Volumes) &&
            Mute == other.Mute && VSync == other.VSync && Reduced == other.Reduced &&
            Contrast == other.Contrast && ShowOrder == other.ShowOrder && HealthNumbers == other.HealthNumbers && Confirm == other.Confirm &&
            Numbers == other.Numbers && Details == other.Details && Shake == other.Shake &&
            StarsVariant == other.StarsVariant && RetryVariant == other.RetryVariant &&
            Mode == other.Mode && Width == other.Width && Height == other.Height &&
            Limit == other.Limit && Scale == other.Scale && Speed == other.Speed &&
            Font == other.Font && Duration == other.Duration;

        public static LocalOptions Load(Func<string, int, int> read)
        {
            var options = new LocalOptions();
            options.Transfer(read);
            return options;
        }

        public void Save(Action<string, int> write) =>
            Transfer((key, value) => { write(key, value); return value; });

        private void Transfer(Func<string, int, int> exchange)
        {
            int Number(string name, int value, int min, int max) =>
                Math.Clamp(exchange(Prefix + name, value), min, max);
            bool Flag(string name, bool value) => Number(name, value ? 1 : 0, 0, 1) == 1;
            int Choice(string name, int value, int[] choices)
            {
                int next = exchange(Prefix + name, value);
                return Array.IndexOf(choices, next) >= 0 ? next : choices[0];
            }
            for (int i = 0; i < Volumes.Length; i++)
                Volumes[i] = Number(PrototypeAudio.Parameters[i], Volumes[i], 0, 100);
            StarsVariant = Number(nameof(StarsVariant), StarsVariant, 0, 3);
            RetryVariant = Number(nameof(RetryVariant), RetryVariant, 0, 3);
            HealthNumbers = Flag(nameof(HealthNumbers), HealthNumbers);
            ShowOrder = Flag(nameof(ShowOrder), ShowOrder);
            Mute = Flag(nameof(Mute), Mute);
            Mode = Number(nameof(Mode), Mode, -1, 2);
            Width = Number(nameof(Width), Width, 0, 32768);
            Height = Number(nameof(Height), Height, 0, 32768);
            VSync = Flag(nameof(VSync), VSync);
            Limit = Choice(nameof(Limit), Limit, Limits);
            Scale = Number(nameof(Scale), Scale, 90, 125);
            Speed = Choice(nameof(Speed), Speed, Speeds);
            Confirm = Flag(nameof(Confirm), Confirm);
            Numbers = Flag(nameof(Numbers), Numbers);
            Details = Flag(nameof(Details), Details);
            Shake = Flag(nameof(Shake), Shake);
            Reduced = Flag(nameof(Reduced), Reduced);
            Contrast = Flag(nameof(Contrast), Contrast);
            Font = Number(nameof(Font), Font, 100, 125);
            Duration = Choice(nameof(Duration), Duration, Durations);
        }

        public static void ResetProfile(Action<string> delete) => delete(PrototypeGameController.CampKey);
    }
}
