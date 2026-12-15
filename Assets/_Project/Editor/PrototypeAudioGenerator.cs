using System;
using System.IO;
using System.Reflection;
using RogueLikeGame.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace RogueLikeGame.EditorTools
{
    // En batch, FirstImport est désactivé et la banque versionnée peut être ancienne.
    internal sealed class PrototypeAudioBuild : UnityEditor.Build.IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) =>
            PrototypeAudioGenerator.EnsureBank();
    }

    public static class PrototypeAudioGenerator
    {
        private const string Root = "Assets/_Project/Audio/";
        private const string BankPath = Root + "Resources/PrototypeSoundBank.asset";
        private const string MixerPath = Root + "Prototype.mixer";

        [MenuItem("Rogue Like Game/Audio/Générer les sons du prototype")]
        public static void Generate() => Build(true);

        [InitializeOnLoadMethod]
        private static void FirstImport()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                    File.Exists(PrototypeSynth.PathFor(Sound.Defeat, 1))) EnsureBank();
            };
        }

        internal static void EnsureBank()
        {
            if (!File.Exists(BankPath) || Stale()) Build(false);
        }

        private static void Build(bool render)
        {
            Directory.CreateDirectory(Root + "SFX");
            Directory.CreateDirectory(Root + "Music");
            Directory.CreateDirectory(Root + "Resources");
            var paths = new string[((int)Sound.Defeat + 1) * PrototypeSoundBank.Takes];
            for (var sound = Sound.CmbStart; sound <= Sound.Defeat; sound++)
            {
                // Préparation et combat ont une prise par acte (1 à 3) ; les autres musiques n'en ont qu'une.
                int count = ActMusic(sound) ? PrototypeSoundBank.Takes : sound >= Sound.Preparation ? 1 : PrototypeSoundBank.Takes;
                for (int i = 0; i < count; i++)
                {
                    string path = PrototypeSynth.PathFor(sound, i + 1);
                    paths[(int)sound * PrototypeSoundBank.Takes + i] = ClipPath(sound, i + 1);
                    if (render && !ActMusic(sound) || render && i == 0)
                        File.WriteAllBytes(path, PrototypeSynth.Render(sound, PrototypeSynth.Seed(sound, i + 1)));
                }
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var clips = Array.ConvertAll(paths, path =>
            {
                if (path == null) return null;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip) throw new InvalidDataException(path);
                return clip;
            });
            var groups = MixerGroups();
            var bank = AssetDatabase.LoadAssetAtPath<PrototypeSoundBank>(BankPath);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<PrototypeSoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            bank.Populate(groups, clips);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssetIfDirty(groups[0].audioMixer);
            AssetDatabase.SaveAssetIfDirty(bank);
            foreach (string key in PrototypeAudio.Parameters)
                if (!groups[0].audioMixer.GetFloat(key, out _))
                    throw new InvalidDataException("Paramètre audio inaccessible : " + key);
        }

        public static string KenneyPath(Sound sound, int take) => Root + "SFX/Kenney/" +
            Path.GetFileNameWithoutExtension(PrototypeSynth.PathFor(sound, take)).Replace("sfx_", "") + ".ogg";

        // Sons Kenney (CC0) d'abord, synthé en secours ; une prise Kenney absente reprend une prise Kenney existante.
        public static string ClipPath(Sound sound, int take)
        {
            // Musiques ACE-Step 1.5 (MIT) : Music/<nom>.ogg prime sur la boucle de synthé.
            if (sound >= Sound.Preparation && sound < Sound.Victory)
            {
                string name = Root + "Music/" + Path.GetFileNameWithoutExtension(PrototypeSynth.PathFor(sound, 1));
                // Musique de l'acte (mus_combat_acte2.ogg) ; à défaut, celle de l'acte 1.
                if (ActMusic(sound) && take > 1 && File.Exists(name + "_acte" + take + ".ogg")) return name + "_acte" + take + ".ogg";
                if (File.Exists(name + ".ogg")) return name + ".ogg";
                take = 1;
            }
            int count = sound >= Sound.Preparation ? 1 : PrototypeSoundBank.Takes;
            for (int i = 0; i < count; i++)
            {
                string path = KenneyPath(sound, (take - 1 + i) % count + 1);
                if (File.Exists(path)) return path;
            }
            return PrototypeSynth.PathFor(sound, take);
        }

        internal static bool ActMusic(Sound sound) => sound == Sound.Preparation || sound == Sound.Combat;

        private static bool Stale()
        {
            var bank = AssetDatabase.LoadAssetAtPath<PrototypeSoundBank>(BankPath);
            if (!bank || bank.ClipCount != ((int)Sound.Defeat + 1) * PrototypeSoundBank.Takes) return true;
            for (var sound = Sound.CmbStart; sound <= Sound.Defeat; sound++)
            {
                int count = ActMusic(sound) ? PrototypeSoundBank.Takes : sound >= Sound.Preparation ? 1 : PrototypeSoundBank.Takes;
                for (int take = 1; take <= count; take++)
                    if (AssetDatabase.GetAssetPath(bank.Clip(sound, take - 1)) != ClipPath(sound, take))
                        return true;
            }
            return false;
        }

        // Unity 7000.0.0a23 : les constructeurs de groupes sont internes à l'éditeur.
        private static AudioMixerGroup[] MixerGroups()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Instance | BindingFlags.Static;
            var type = typeof(AssetDatabase).Assembly.GetType("UnityEditor.Audio.AudioMixerController")
                ?? typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController", true);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (!mixer)
                mixer = (AudioMixer)type.GetMethod("CreateMixerControllerAtPath", flags)
                    .Invoke(null, new object[] { MixerPath });
            var master = (AudioMixerGroup)type.GetProperty("masterGroup", flags).GetValue(mixer);
            var groups = new[] { master, null, null, null };
            string[] names = { "Master", "Music", "SFX", "UI" };
            var exposed = type.GetProperty("exposedParameters", flags);
            var itemType = exposed.PropertyType.GetElementType();
            var parameters = Array.CreateInstance(itemType, groups.Length);
            // En batchmode, le mixer peut n'avoir aucune vue. Le routage dépend
            // uniquement des enfants de Master, y compris après un import interrompu.
            var children = master.GetType().GetProperty("children", flags);
            for (int i = 0; i < groups.Length; i++)
            {
                if (i > 0)
                {
                    var buses = (AudioMixerGroup[])children.GetValue(master) ?? Array.Empty<AudioMixerGroup>();
                    groups[i] = Array.Find(buses, g => g && g.name == names[i]);
                    if (!groups[i])
                    {
                        groups[i] = (AudioMixerGroup)type.GetMethod("CreateNewGroup", flags)
                            .Invoke(mixer, new object[] { names[i], false });
                        type.GetMethod("AddChildToParent", flags).Invoke(mixer, new object[] { groups[i], master });
                        EditorUtility.SetDirty(master);
                    }
                }
                var parameter = Activator.CreateInstance(itemType);
                var guid = groups[i].GetType().GetMethod("GetGUIDForVolume", flags).Invoke(groups[i], null);
                itemType.GetField("guid", flags).SetValue(parameter, guid);
                itemType.GetField("name", flags).SetValue(parameter, PrototypeAudio.Parameters[i]);
                parameters.SetValue(parameter, i);
                EditorUtility.SetDirty(groups[i]);
            }
            exposed.SetValue(mixer, parameters);
            EditorUtility.SetDirty(mixer);
            return groups;
        }
    }
}
