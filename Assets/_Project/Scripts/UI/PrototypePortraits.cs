using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private readonly Dictionary<string, Sprite[]> _portraits = new Dictionary<string, Sprite[]>();
        private static readonly int[] IdleCycle = { 0, 0, 1, 2, 0, 0 };
        private static readonly int[] GlowX = { -1, -1, -1, 0, 0, 1, 1, 1 }, GlowY = { -1, 0, 1, -1, 1, -1, 0, 1 };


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

        // Identifiants de base des PNG déjà dessinés vers la gauche (sprites Agent Sprite Forge des ennemis).
        private static readonly HashSet<string> FacingLeft = new HashSet<string> { "guerrier", "archer", "slime", "petit-slime", "alchimiste", "pion", "tour", "fou", "rejeton", "objet-anime", "ysold", "varimas" };

        private readonly Dictionary<Texture2D, int> _heads = new Dictionary<Texture2D, int>();

        // Première rangée vide au-dessus de la silhouette (rangées comptées depuis le bas).
        private int Head(Texture2D texture)
        {
            if (_heads.TryGetValue(texture, out int top)) return top;
            if (!texture.isReadable) return texture.height;
            var pixels = texture.GetPixels32();
            top = texture.height;
            for (int i = pixels.Length - 1; i >= 0; i--)
                if (pixels[i].a >= 32) { top = i / texture.width + 1; break; }
            _heads.Add(texture, top);
            return top;
        }

        /// <param name="overhead">Barres posées au-dessus de la tête (unités du plateau).</param>
        private bool Portrait(VisualElement parent, string id, CombatReplay.Piece piece = null, VisualElement overhead = null)
        {
            var frames = Frames(id);
            if (frames[0] == null) return false;

            // Sur une dalle : la silhouette se pose au centre de la case et déborde vers le haut sans être rognée.
            bool onboard = parent.ClassListContains("onboard");
            var box = Box(parent, onboard ? "portrait standee" : piece == null ? "portrait" : "portrait battle");
            if (onboard)
            {
                float s = Logical;
                box.pickingMode = PickingMode.Ignore;
                box.style.left = Length.Percent(50);
                box.style.marginLeft = -72 * s;
                box.style.width = 144 * s;
                box.style.bottom = Length.Percent(50);
                box.style.height = 128 * s;
            }
            var image = Add(box, new Image { pickingMode = PickingMode.Ignore }, "sprite");
            if (onboard && overhead != null)
            {
                box.Add(overhead);
                overhead.style.left = 72 * Logical - 28;
                overhead.style.right = StyleKeyword.Auto;
                overhead.style.alignItems = Align.FlexStart;
            }

            bool enemy = piece?.Side == Gameplay.Combat.CombatSide.Enemy || parent.ClassListContains("enemy") ||
                parent.ClassListContains("foe");
            if (enemy != FacingLeft.Contains(id.Replace("-elite", "")))
                image.style.scale = new Scale(new Vector3(-1, 1, 1));
            image.scaleMode = ScaleMode.StretchToFill;
            bool hit = piece?.Hit == true, attack = piece?.Acting == true, dying = piece?.Dying == true;
            bool flash = _flash && PresentationMath.Flash(_reduced, hit);
            bool single = frames[0] == frames[1] && frames[0] == frames[2];
            // Pose dessinée optionnelle ({id}_attack, {id}_ultimate) : remplace le sprite pendant l'élan.
            var special = attack ? StrikePose(id, _replay != null && _replay.Caster == piece.Id &&
                _replay.CastSlot == Gameplay.Combat.SkillSlot.Ultimate) : null;
            // Une seule échelle pour toutes les poses, marges transparentes exclues en bas.
            int maxWidth = 0, maxHeight = 0;
            foreach (var frame in special == null ? frames : new List<Sprite>(frames) { special }.ToArray())
            {
                maxWidth = Mathf.Max(maxWidth, frame.texture.width);
                maxHeight = Mathf.Max(maxHeight, frame.texture.height - Feet(frame.texture));
            }
            // Halo de l'attaquant : silhouette dorée décalée d'un pixel de sprite dans les huit directions, sous le sprite.
            var glow = new List<Image>();
            void CreateGlow()
            {
                for (int i = 0; i < 8; i++)
                {
                    var ring = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
                    ring.style.scale = image.style.scale;
                    ring.AddToClassList("sprite");
                    box.Insert(0, ring);
                    glow.Add(ring);
                }
            }
            if (attack && onboard) CreateGlow();
            int cap = piece != null ? 2 : 1;

            void Draw()
            {
                float age = piece == null ? 1 : _age;
                int tick = Mathf.FloorToInt(Time.unscaledTime * 8);
                // Élan : anticipation (pose de repos ou pose dessinée), puis frappe (pose 3) à partir de 0,3 s.
                int pose = dying || (hit && age < .12f) ? 4 : attack && age >= .3f ? 3 : IdleCycle[tick % IdleCycle.Length];
                var texture = attack && special != null && pose != 4 ? special.texture : frames[pose].texture;
                int feet = Feet(texture);
                int w = Mathf.RoundToInt(box.contentRect.width * _pixels);
                int h = Mathf.RoundToInt(box.contentRect.height * _pixels);
                int scale = onboard ? BoardScale : Mathf.Min(cap, PresentationMath.Scale(maxWidth, maxHeight, w, h));
                if (!onboard && (texture.width > w || texture.height - feet > h))
                {
                    image.scaleMode = ScaleMode.ScaleToFit;
                    image.style.left = image.style.bottom = 0;
                    image.image = texture;
                    image.style.width = box.contentRect.width;
                    image.style.height = box.contentRect.height;
                    if (overhead != null) overhead.style.bottom = box.contentRect.height;
                    return;
                }
                image.scaleMode = ScaleMode.StretchToFill;
                float t = Mathf.Clamp01(age / .22f);
                // Recul : la cible est repoussée vers l'arrière de son camp, puis revient.
                int recoil = hit && !_reduced ? Mathf.RoundToInt(4 * scale * (1 - t) * (1 - t)) * (enemy ? 1 : -1) : 0;
                bool bounce = !onboard && single && pose < 3;
                int width = texture.width * scale;
                int height = texture.height * scale;
                int lift = bounce && height - feet * scale < h ? (tick % 6 == 2 ? 2 : tick % 6 == 1 ? 1 : 0) * scale : 0;
                float fall = dying ? Mathf.Clamp01(age / .34f) : 0;
                lift += Mathf.RoundToInt(-fall * fall * h * .65f);
                image.image = flash && _elapsed < .09f ? Mask(texture) : texture;
                image.style.width = width / _pixels;
                image.style.height = height / _pixels;
                int left = (onboard ? (w - width) / 2 : Mathf.Clamp((w - width) / 2, 0, w - width)) + recoil;
                image.style.left = left / _pixels;
                int bottom = lift - feet * scale;
                if (!onboard) bottom = Mathf.Min(bottom, h - height);
                image.style.bottom = bottom / _pixels;
                image.style.opacity = 1 - fall;
                bool lit = onboard && (attack && age < PresentationMath.Wind + .1f ||
                    piece == null && parent.ClassListContains("forecastLit"));
                if (lit && glow.Count == 0) CreateGlow();
                for (int i = 0; i < glow.Count; i++)
                {
                    var ring = glow[i];
                    ring.style.display = lit ? DisplayStyle.Flex : DisplayStyle.None;
                    if (!lit) continue;
                    int dx = GlowX[i], dy = GlowY[i];
                    ring.image = Mask(texture);
                    float pulse = _reduced || piece == null ? 1 : .75f + .25f * Mathf.Sin(age * 30);
                    ring.tintColor = new Color(1f, .86f, .45f, pulse);
                    ring.style.width = width / _pixels;
                    ring.style.height = height / _pixels;
                    ring.style.left = (left + dx * scale) / _pixels;
                    ring.style.bottom = (bottom + dy * scale) / _pixels;
                }
                if (overhead != null)
                {
                    // Ancrage stable : la tête de la pose de repos, pour que les barres ne sautent pas à chaque frame.
                    int head = Head(frames[0].texture) - Feet(frames[0].texture);
                    float aboveFeet = Mathf.Round((head + 2) * scale / _pixels);
                    if (onboard)
                    {
                        // Le haut du champ commence juste sous la frise, même pendant une ruée.
                        float ceiling = box.WorldToLocal(_field.worldBound.min).y;
                        float available = box.contentRect.height - ceiling - overhead.layout.height - 2;
                        if (available > 0) aboveFeet = Mathf.Min(aboveFeet, available);
                    }
                    overhead.style.bottom = aboveFeet;
                    overhead.style.opacity = 1 - fall;
                }
            }
            OnSizeChanged(box, _ => Draw());
            if (piece != null && (hit || attack || dying)) _animate += Draw;
            else box.schedule.Execute(Draw).Every(125);
            return true;
        }
    }
}
