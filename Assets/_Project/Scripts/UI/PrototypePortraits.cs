using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private readonly Dictionary<string, Sprite[]> _portraits = new Dictionary<string, Sprite[]>();
        private readonly List<System.Action> _portraitTicks = new List<System.Action>();
        private int _dropId;
        private float _dropTime = -1, _saleTime;
        private VisualElement _salePortrait;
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

        public static (string sprite, Color tint) EnemyArt(string id) => id switch
        {
            "grimoire" => ("fou", new Color(.65f, .85f, 1f)),
            "veilleur" => ("tour", new Color(.62f, 1f, .75f)),
            "orelie" => ("ysold", new Color(.74f, .8f, 1f)),
            "orsolf" => ("varimas", new Color(1f, .78f, .52f)),
            "orsolf-ombre" => ("spectre", new Color(.85f, .52f, 1f)),
            _ => (id, Color.white)
        };

        private Sprite[] Frames(string id)
        {
            id = EnemyArt(id).sprite;
            if (!_portraits.TryGetValue(id, out var frames))
            {
                frames = new Sprite[5];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Resources.Load<Sprite>($"PrototypeUnits/{id}_{i}");
                var first = System.Array.Find(frames, sprite => sprite != null) ?? Resources.Load<Sprite>($"PrototypeUnits/{id}");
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
        private bool Portrait(VisualElement parent, string id, CombatReplay.Piece piece = null,
            VisualElement overhead = null, int instanceId = 0)
        {
            var frames = Frames(id);
            if (frames[0] == null) return false;

            // Les pieds restent au centre de la rune pendant les animations.
            bool onboard = parent.ClassListContains("onboard");
            var box = Box(parent, onboard ? "portrait standee" : piece == null ? "portrait" : "portrait battle");
            if (onboard)
            {
                var anchor = Vector2.zero;
                if ((parent as RuneSlot ?? parent.parent as RuneSlot) is RuneSlot slot)
                {
                    anchor = slot.LocalFeet;
                    slot.PortraitBox = box;
                    var shadow = Box(parent, "contactShadow");
                    shadow.pickingMode = PickingMode.Ignore;
                    shadow.SendToBack();
                }
                float s = Logical;
                box.pickingMode = PickingMode.Ignore;
                box.style.left = anchor.x;
                box.style.marginLeft = -72 * s;
                box.style.width = 144 * s;
                box.style.top = anchor.y - 128 * s;
                box.style.height = 128 * s;
            }
            var image = Add(box, new Image { pickingMode = PickingMode.Ignore }, "sprite");
            image.tintColor = EnemyArt(id).tint;
            if (onboard && overhead != null)
            {
                box.Add(overhead);
                overhead.style.left = 72 * Logical - 28;
                overhead.style.right = StyleKeyword.Auto;
                overhead.style.alignItems = Align.FlexStart;
            }

            bool enemy = piece?.Side == Gameplay.Combat.CombatSide.Enemy || parent.ClassListContains("enemy") ||
                parent.ClassListContains("foe");
            float facing = enemy != FacingLeft.Contains(EnemyArt(id).sprite.Replace("-elite", "")) ? -1 : 1;
            image.style.scale = new Scale(new Vector3(facing, 1, 1));
            uint seed = unchecked((uint)instanceId * 2654435761u);
            float phase = (seed >> 16) * (2 * Mathf.PI / 65536);
            float frequency = 2 * Mathf.PI / (1.6f + .8f * (seed & 65535) / 65535);
            bool floating = id is "auron" or "spectre" or "spectre-elite" or "orsolf-ombre" or "grimoire" or "objet-anime";
            bool hover = false;
            if (onboard && piece == null)
            {
                parent.RegisterCallback<PointerEnterEvent>(e => hover = e.pointerType == UnityEngine.UIElements.PointerType.mouse);
                parent.RegisterCallback<PointerLeaveEvent>(_ => hover = false);
            }
            bool ultimate = piece != null && _replay?.Casting == true && _replay.Caster == piece.Id &&
                _replay.CastSlot == Gameplay.Combat.SkillSlot.Ultimate;
            int flashFrame = Time.frameCount;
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
                if (onboard && (attack || flash)) Mask(frame.texture);
                maxWidth = Mathf.Max(maxWidth, frame.texture.width);
                maxHeight = Mathf.Max(maxHeight, frame.texture.height - Feet(frame.texture));
            }
            // Halo de l'attaquant : silhouette dorée décalée d'un pixel de sprite dans les huit directions, sous le sprite.
            var glow = new List<Image>();
            void CreateGlow()
            {
                if (glow.Count != 0) return;
                if (!attack)
                    foreach (var frame in frames) Mask(frame.texture);
                for (int i = 0; i < 8; i++)
                {
                    var ring = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
                    if (ring.style.scale != image.style.scale) ring.style.scale = image.style.scale;
                    ring.AddToClassList("sprite");
                    box.Insert(0, ring);
                    glow.Add(ring);
                }
            }
            if (attack && onboard) CreateGlow();
            else if (onboard && piece == null) box.userData = (System.Action)CreateGlow;
            var dust = dying && !_reduced ? new VisualElement[5] : null;
            if (dust != null)
                for (int i = 0; i < dust.Length; i++)
                {
                    var mote = dust[i] = Box(box, "sprite");
                    mote.pickingMode = PickingMode.Ignore;
                    mote.style.backgroundColor = new Color(.94f, .8f, .61f);
                    mote.style.width = mote.style.height = 2 * BoardScale / _pixels;
                    mote.style.left = Length.Percent(50);
                    mote.style.bottom = 0;
                }
            int cap = piece != null ? 2 : 1;

            void Draw()
            {
                float age = piece == null ? 1 : _age;
                float now = piece == null ? Time.unscaledTime : _portraitTime;
                int tick = Mathf.FloorToInt(now * 8 + phase);
                float sale = _saleTime - now;
                if (parent == _salePortrait)
                    image.style.translate = new Translate(sale > 0 && sale < .24f ?
                        Mathf.Round(Mathf.Sin(sale * 85) * (_reduced ? 1 : 4)) / _pixels : 0, 0, 0);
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
                    SetBase(image, 0, 0);
                    image.image = texture;
                    SetSize(image, box.contentRect.width, box.contentRect.height);
                    if (overhead != null) SetBottom(overhead, box.contentRect.height);
                    return;
                }
                image.scaleMode = ScaleMode.StretchToFill;
                float strength = _reduced ? .3f : 1;
                float impact = hit ? Mathf.Clamp01(1 - age / .22f) : 0;
                impact *= impact;
                int recoil = Mathf.RoundToInt(3 * scale * impact * strength) * (enemy ? 1 : -1);
                int width = texture.width * scale;
                int height = texture.height * scale;
                int lift = 0;
                float fall = dying ? Mathf.Clamp01(age / .34f) : 0;
                if (onboard)
                {
                    float wave = now * frequency + phase;
                    float breath = Mathf.Sin(wave);
                    float drop = piece == null && instanceId == _dropId ?
                        Mathf.Clamp01(1 - (now - _dropTime) / .2f) : 0;
                    float squash = (.09f * drop * drop + .11f * impact + .72f * fall * fall) * strength;
                    float zoom = hover ? .04f * strength : 0;
                    float sway = _reduced || dying ? 0 : .006f * Mathf.Cos(wave);
                    var stretch = new Scale(new Vector3(facing * (1 + zoom + squash * .4f),
                        1 + zoom + .016f * strength * breath - squash, 1));
                    var pivot = new TransformOrigin(Length.Percent(50), (height - feet * scale) / _pixels);
                    image.style.transformOrigin = pivot;
                    if (!image.style.scale.value.Equals(stretch)) image.style.scale = stretch;
                    image.style.rotate = new Rotate(Angle.Radians(sway));
                    float rise = floating ? 1.5f + .5f * breath : 0;
                    if (ultimate) rise += 2 * Mathf.Clamp01((_cutInLength - _cutInLeft + age) * 7);
                    lift = Mathf.RoundToInt(rise * scale * strength * (1 - fall));
                    if (dust != null)
                        for (int i = 0; i < dust.Length; i++)
                        {
                            float u = Mathf.Clamp01((fall - .25f) / .75f);
                            dust[i].style.opacity = 4 * u * (1 - u);
                            dust[i].style.translate = new Translate(
                                Mathf.Round((i - 2) * (3 + 6 * u) * scale) / _pixels,
                                -Mathf.Round((5 + i % 3 * 3) * scale * u * (2 - u)) / _pixels, 0);
                        }
                }
                else if (single && pose < 3 && height - feet * scale < h && !_reduced)
                    lift = (tick % 6 == 2 ? 2 : tick % 6 == 1 ? 1 : 0) * scale;
                image.image = flash && (Time.frameCount == flashFrame || _shooting && age < .09f) ? Mask(texture) : texture;
                SetSize(image, width / _pixels, height / _pixels);
                int left = (onboard ? (w - width) / 2 : Mathf.Clamp((w - width) / 2, 0, w - width)) + recoil;
                int bottom = lift - feet * scale;
#if UNITY_ASSERTIONS
                if (onboard && (parent as RuneSlot ?? parent.parent as RuneSlot) is RuneSlot cell)
                {
                    cell.UnitImage = image;
                    cell.Moving = lift != 0 || recoil != 0;
                }
#endif
                if (!onboard) bottom = Mathf.Min(bottom, h - height);
                SetBase(image, left / _pixels, bottom / _pixels);
                image.style.opacity = 1 - fall;
                bool lit = onboard && (attack && age < PresentationMath.Wind + .1f ||
                    piece == null && parent.ClassListContains("forecastLit"));
                for (int i = 0; i < glow.Count; i++)
                {
                    var ring = glow[i];
                    ring.style.display = lit ? DisplayStyle.Flex : DisplayStyle.None;
                    if (!lit) continue;
                    int dx = GlowX[i], dy = GlowY[i];
                    ring.image = Mask(texture);
                    ring.style.transformOrigin = image.style.transformOrigin;
                    if (ring.style.scale != image.style.scale) ring.style.scale = image.style.scale;
                    ring.style.rotate = image.style.rotate;
                    float pulse = _reduced ? .55f : piece == null ? 1 :
                        ultimate ? .68f + .32f * Mathf.Sin((age + _cutInLength - _cutInLeft) * 16) :
                        .75f + .25f * Mathf.Sin(age * 30);
                    ring.tintColor = new Color(1f, .86f, .45f, pulse);
                    SetSize(ring, width / _pixels, height / _pixels);
                    SetBase(ring, (left + dx * scale) / _pixels, (bottom + dy * scale) / _pixels);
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
                    SetBottom(overhead, aboveFeet);
                    overhead.style.opacity = 1 - fall;
                }
            }
            OnSizeChanged(box, _ => Draw());
            // Les vignettes hors plateau ne changent que huit fois par seconde.
            int lastTick = -1;
            void Tick()
            {
                if (!onboard && parent != _salePortrait)
                {
                    int tick = Mathf.FloorToInt(Time.unscaledTime * 8 + phase);
                    if (tick == lastTick) return;
                    lastTick = tick;
                }
                Draw();
            }
            System.Action draw = Tick;
            void Register()
            {
                if (!_portraitTicks.Contains(draw)) _portraitTicks.Add(draw);
            }
            box.RegisterCallback<AttachToPanelEvent>(_ => Register());
            box.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                _portraitTicks.Remove(draw);
                if (parent == _salePortrait) _salePortrait = null;
            });
            if (box.panel != null) Register();
            return true;
        }
    }
}
