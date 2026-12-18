using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        // Format des planches horizontales exportées avec leur manifeste.
#pragma warning disable CS0649 // Champs renseignés par JsonUtility.
        [Serializable] private sealed class AnimationManifest
        {
            public int[] canvas, anchor;
            public string facing;
            public Motions animations;
        }

        [Serializable] private sealed class Motions
        {
            public Motion idle, attack, ultimate, hit, death, walk;
        }

        [Serializable] private sealed class Motion
        {
            [Serializable] public sealed class Frame { public int ms; }
            [Serializable] public sealed class Events { public int release, burst; }
            public string sheet;
            public Frame[] frames;
            public Events events;
            public bool loop;
#pragma warning restore CS0649
            private Texture2D[] _images;
            private int _duration;
            public float Duration => _duration / 1000f;
            public IReadOnlyList<Texture2D> Images => _images;

            public bool Load(string path, int width, int height, List<Texture2D> owned)
            {
                var strip = Resources.Load<Texture2D>(path + System.IO.Path.GetFileNameWithoutExtension(sheet));
                if (strip != null && frames == null && loop && width > 0 && strip.width % width == 0)
                {
                    frames = new Frame[strip.width / width];
                    for (int i = 0; i < frames.Length; i++) frames[i] = new Frame { ms = 120 };
                }
                if (strip == null || !strip.isReadable || frames == null || strip.height != height ||
                    strip.width != width * frames.Length || Array.Exists(frames, f => f == null || f.ms <= 0))
                    return false;
                _images = new Texture2D[frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    var image = new Texture2D(width, height, TextureFormat.RGBA32, false)
                        { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                    image.SetPixels(strip.GetPixels(i * width, 0, width, height));
                    image.Apply(false);
                    owned.Add(image);
                    _images[i] = image;
                    _duration += frames[i].ms;
                }
                return true;
            }

            public Texture2D Sample(float seconds)
            {
                int ms = Mathf.FloorToInt(seconds * 1000);
                if (loop) ms %= _duration;
                for (int i = 0; i < frames.Length - 1; i++)
                {
                    ms -= frames[i].ms;
                    if (ms < 0) return _images[i];
                }
                return _images[frames.Length - 1];
            }
        }

        private readonly Dictionary<string, AnimationManifest> _animations = new();
        private readonly List<Texture2D> _animationFrames = new();

        private readonly Dictionary<string, Motion> _walks = new();
        private Motion StandaloneWalk(string id, Texture2D idle)
        {
            if (_walks.TryGetValue(id, out var cached)) return cached;
            var walk = new Motion { sheet = id + "_walk_sheet.png", loop = true };
            return _walks[id] = walk.Load($"PrototypeUnits/Anim/{id}/", idle.width, idle.height, _animationFrames)
                ? walk : null;
        }

        private AnimationManifest AnimationsFor(string id)
        {
            if (_animations.TryGetValue(id, out var cached)) return cached;
            string path = $"PrototypeUnits/Anim/{id}/";
            var json = Resources.Load<TextAsset>(path + id + "_animations");
            if (json == null && id.EndsWith("-elite", StringComparison.Ordinal))
                return _animations[id] = AnimationsFor(id.Substring(0, id.Length - 6));
            var data = json == null ? null : JsonUtility.FromJson<AnimationManifest>(json.text);
            var m = data?.animations;
            if (m == null || data.canvas?.Length != 2 || data.anchor?.Length != 2)
                return _animations[id] = null;
            Motion Load(Motion clip) => clip != null && !string.IsNullOrEmpty(clip.sheet) &&
                clip.Load(path, data.canvas[0], data.canvas[1], _animationFrames) ? clip : null;
            if (Load(m.idle) == null) return _animations[id] = null;
            m.attack = Load(m.attack);
            m.ultimate = Load(m.ultimate);
            m.hit = Load(m.hit);
            m.death = Load(m.death);
            m.walk = Load(m.walk) ?? StandaloneWalk(id, m.idle.Images[0]);
            return _animations[id] = data;
        }
    }
}
