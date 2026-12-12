using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private readonly Dictionary<string, Sprite[]> _portraits = new Dictionary<string, Sprite[]>();
        private static readonly int[] IdleCycle = { 0, 0, 1, 2, 0, 0 };


        private readonly Dictionary<Texture2D, int> _feet = new Dictionary<Texture2D, int>();
        private readonly Dictionary<Texture2D, Texture2D> _masks = new Dictionary<Texture2D, Texture2D>();

        private int Feet(Texture2D texture)
        {
            if (_feet.TryGetValue(texture, out int bottom)) return bottom;
            if (!texture.isReadable) return 0;
            var pixels = texture.GetPixels32();
            bottom = PresentationMath.Feet(texture.width, texture.height, i => pixels[i].a >= 32);
            _feet.Add(texture, bottom);
            return bottom;
        }

        private Texture2D Mask(Texture2D texture)
        {
            if (!texture.isReadable) return texture;
            if (_masks.TryGetValue(texture, out var mask)) return mask;
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            mask = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point };
            mask.SetPixels32(pixels);
            mask.Apply(false, true);
            _masks.Add(texture, mask);
            return mask;
        }

        private Sprite[] Frames(string id)
        {
            if (!_portraits.TryGetValue(id, out var frames))
            {
                frames = new Sprite[5];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Resources.Load<Sprite>($"PrototypeUnits/{id}_{i}");
                var first = System.Array.Find(frames, sprite => sprite != null);
                for (int i = 0; i < frames.Length; i++)
                    if (frames[i] == null) frames[i] = first;
                _portraits.Add(id, frames);
            }
            return frames;
        }

        private bool Portrait(VisualElement parent, string id, CombatReplay.Piece piece = null)
        {
            var frames = Frames(id);
            if (frames[0] == null) return false;

            var box = Box(parent, piece == null ? "portrait" : "portrait battle");
            if (piece == null && parent.ClassListContains("enemy") && frames[0].rect.height > 64)
                box.AddToClassList("large");
            var image = Add(box, new Image { pickingMode = PickingMode.Ignore }, "sprite");
            image.scaleMode = ScaleMode.StretchToFill;
            bool hit = piece?.Hit == true, attack = piece?.Acting == true, dying = piece?.Dying == true;
            bool flash = _flash && PresentationMath.Flash(_reduced, hit);
            bool single = frames[0] == frames[1] && frames[0] == frames[2];

            void Draw()
            {
                float age = piece == null ? 1 : _age;
                int tick = Mathf.FloorToInt(Time.unscaledTime * 8);
                int pose = dying || (hit && age < .12f) ? 4 : attack && age < .18f ? 3 : IdleCycle[tick % IdleCycle.Length];
                var texture = frames[pose].texture;
                int feet = Feet(texture);
                int w = Mathf.RoundToInt(box.contentRect.width * _pixels);
                int h = Mathf.RoundToInt(box.contentRect.height * _pixels);
                // La marge transparente varie parfois entre les poses. Garder la même échelle.
                var basis = frames[0].texture;
                int scale = PresentationMath.Scale(basis.width, basis.height - Feet(basis), w, h);
                float t = Mathf.Clamp01(age / .22f);
                float pulse = (hit ? -.22f : attack ? .22f : 0) * (1 - t) * Mathf.Cos(t * 7);
                bool bounce = single && pose < 3;
                if (bounce && tick % 6 == 0) pulse -= .04f;
                float stretch = 1 + pulse;
                int width = Mathf.RoundToInt(texture.width * scale / stretch);
                int height = Mathf.RoundToInt(texture.height * scale * stretch);
                int lift = bounce && height - feet * scale < h ? (tick % 6 == 2 ? 2 : tick % 6 == 1 ? 1 : 0) * scale : 0;
                float fall = dying ? Mathf.Clamp01(age / .34f) : 0;
                lift += Mathf.RoundToInt((attack ? 7 * Mathf.Sin(t * Mathf.PI) : 0) - fall * fall * h * .65f);
                image.image = flash && _elapsed < .05f ? Mask(texture) : texture;
                image.style.width = width / _pixels;
                image.style.height = height / _pixels;
                image.style.left = ((w - width) / 2) / _pixels;
                image.style.bottom = (lift - Mathf.RoundToInt(feet * scale * stretch)) / _pixels;
                image.style.opacity = 1 - fall;
            }
            box.RegisterCallback<GeometryChangedEvent>(_ => Draw());
            if (piece != null && (hit || attack || dying)) _animate += Draw;
            else box.schedule.Execute(Draw).Every(125);
            return true;
        }
    }
}
