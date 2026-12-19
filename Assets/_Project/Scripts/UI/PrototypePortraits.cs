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

        // Sans squelette, relever progressivement les bords du buste (bras et manches).
        // Trois hauteurs en pixels entiers, partagées entre tous les lancers du même sprite.
        private readonly Dictionary<(Texture2D, int), Texture2D> _raised = new Dictionary<(Texture2D, int), Texture2D>();

        private Texture2D RaiseArms(Texture2D source, int level)
        {
            if (level <= 0 || !source.isReadable) return source;
            if (_raised.TryGetValue((source, level), out var pose)) return pose;
            int w = source.width, h = source.height, feet = Feet(source);
            int size = Head(source) - feet;
            var pixels = source.GetPixels32();
            var result = new Color32[pixels.Length];
            for (int x = 0; x < w; x++)
            {
                float side = Mathf.Abs(x + .5f - w * .5f) / Mathf.Max(1, size);
                float lift = Mathf.SmoothStep(0, 1, (side - .10f) / .20f) * level * .08f;
                for (int y = 0; y < h; y++)
                {
                    float v = (y - feet) / (float)Mathf.Max(1, size);
                    float sleeve = Mathf.SmoothStep(0, 1, (v - .24f) / .42f);
                    int row = Mathf.Max(0, y - Mathf.RoundToInt(size * lift * sleeve));
                    result[y * w + x] = pixels[row * w + x];
                }
            }
            pose = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            pose.SetPixels32(result);
            pose.Apply();
            _raised.Add((source, level), pose);
            return pose;
        }

        private Sprite[] Frames(string id)
        {
            if (!_portraits.TryGetValue(id, out var frames))
            {
                frames = new Sprite[5];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Resources.Load<Sprite>($"PrototypeUnits/{id}_{i}");
                var first = System.Array.Find(frames, sprite => sprite != null) ?? Resources.Load<Sprite>($"PrototypeUnits/{id}");
                if (first == null && id is "nerath" or "ryujin" or "eldrichter" or "primas" or "kelemis" or "gileon")
                    first = Frames(id switch
                    {
                        "nerath" => "nox", "ryujin" => "yunnah", "primas" => "auron",
                        "kelemis" => "seredon", "gileon" => "dorchadas", _ => "brok"
                    })[0];
                if (first == null && id is "sourdent" or "enversiere")
                    first = Frames(id == "sourdent" ? "nox" : "idole")[0];
                if (first == null && id is "mere-braisiere" or "virecric" or "mechambre")
                    first = Frames(id == "mere-braisiere" ? "taverniere" : id == "virecric" ? "herdoick" : "invite")[0];
                if (first == null && id is "dalleva" or "don-gabriel" or "maitre-brumes")
                    first = Frames(id == "dalleva" ? "brok" : id == "don-gabriel" ? "seredon" : "harpie")[0];
                if (first == null && id is "tourelle-feu" or "tourelle-poison")
                    first = Frames(id == "tourelle-feu" ? "canon" : "objet-anime")[0];
                for (int i = 0; i < frames.Length; i++)
                    if (frames[i] == null) frames[i] = first;
                _portraits.Add(id, frames);
            }
            return frames;
        }

        // Identifiants de base des PNG déjà dessinés vers la gauche (sprites Agent Sprite Forge des ennemis).
        private static readonly HashSet<string> FacingLeft = new HashSet<string> { "guerrier", "archer", "slime", "petit-slime", "alchimiste", "pion", "tour", "fou", "rejeton", "objet-anime", "ysold", "varimas", "grimoire", "veilleur", "orelie", "orsolf", "orsolf-ombre" };

        private readonly Dictionary<Texture2D, Rect> _silhouettes = new Dictionary<Texture2D, Rect>();

        private Rect Silhouette(Texture2D texture)
        {
            if (_silhouettes.TryGetValue(texture, out var bounds)) return bounds;
            int width = texture.width;
            bounds = new Rect(0, 0, width, texture.height);
            if (texture.isReadable)
            {
                var pixels = texture.GetPixels32();
                int left = width, right = -1;
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i].a < 32) continue;
                    left = Mathf.Min(left, i % width);
                    right = Mathf.Max(right, i % width);
                }
                if (right >= left) bounds = Rect.MinMaxRect(left, Feet(texture), right + 1, Head(texture));
            }
            return _silhouettes[texture] = bounds;
        }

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

        // Hauteurs tête-pieds relevées sur les planches de repos, hors armes.
        private static float BodyScale(string id) => id switch
        {
            "auron" or "dagslys" => 1.08f,
            "peikko" => 1.04f,
            "dorchadas" => 1.05f,
            _ => 1
        };

        private bool Portrait(VisualElement parent, string id, CombatReplay.Piece piece = null,
            int instanceId = 0)
        {
            var frames = Frames(id);
            if (frames[0] == null) return false;

            // Les pieds restent au centre de la case pendant les animations.
            bool onboard = parent.ClassListContains("onboard");
            var boardSlot = onboard ? parent as RuneSlot ?? parent.parent as RuneSlot : null;
            var box = Box(parent, onboard ? "portrait standee" : piece == null ? "portrait" : "portrait battle");
            if (onboard)
            {
                var anchor = boardSlot?.LocalFeet ?? Vector2.zero;
                if (boardSlot != null) boardSlot.PortraitBox = box;
                float s = Logical;
                box.pickingMode = PickingMode.Ignore;
                box.style.left = anchor.x;
                box.style.marginLeft = -72 * s;
                box.style.width = 144 * s;
                box.style.top = anchor.y - 128 * s;
                box.style.height = 128 * s;
            }
            var image = Add(box, new Image { pickingMode = PickingMode.Ignore }, "sprite");
            if (onboard)
            {
                image.AddToClassList("unitSprite");
                image.userData = id;
            }

            bool enemy = piece?.Side == Gameplay.Combat.CombatSide.Enemy || parent.ClassListContains("enemy") ||
                parent.ClassListContains("foe");
            var data = onboard ? AnimationsFor(id) : null;
            var clips = data?.animations;
            var walk = piece == null ? null : clips?.walk ?? StandaloneWalk(id, frames[0].texture);
            bool sharedScale = id is "auron" or "dalleva" or "don-gabriel" or "maitre-brumes";
            bool crowded = onboard && piece == null && sharedScale && _mobile && !_duo &&
                System.Array.Exists(State.Players, player => player.Units.Exists(unit =>
                    !unit.OnBench && unit.Id is "don-gabriel" or "maitre-brumes"));
            // Le sprite fixe détermine le gabarit dans la case, même après ajout de planches.
            float bodyScale = BodyScale(id);
            float radius = 1, above = 1, idleHeight = 1;
            if (onboard)
            {
                box.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
                for (int i = 0; i < 3; i++)
                {
                    var pose = frames[i].texture;
                    var r = Silhouette(pose);
                    float x = pose.width * .5f;
                    radius = Mathf.Max(radius, Mathf.Max(x - r.xMin, r.xMax - x));
                    above = Mathf.Max(above, r.height);
                }
                // Une seule échelle pour tout le combat, y compris les poses couchées.
                idleHeight = clips == null ? above : Silhouette(clips.idle.Images[0]).height;
                if (clips != null)
                    bodyScale *= PresentationMath.IdleScale(Silhouette(frames[0].texture).height, idleHeight);
            }
            bool leftFacing = data != null ? data.facing == "left" : FacingLeft.Contains(id.Replace("-elite", ""));
            float facing = enemy != leftFacing ? -1 : 1;
            image.style.scale = new Scale(new Vector3(facing, 1, 1));
            uint seed = unchecked((uint)instanceId * 2654435761u);
            float phase = (seed >> 16) * (2 * Mathf.PI / 65536);
            float frequency = 2 * Mathf.PI / (1.6f + .8f * (seed & 65535) / 65535);
            bool floating = id is "feu-follet" or "majordome" or "auron" or "spectre" or "spectre-elite" or "orsolf-ombre" or "grimoire" or "objet-anime";
            bool hover = false;
            if (onboard && piece == null)
            {
                parent.RegisterCallback<PointerEnterEvent>(e => hover = e.pointerType == UnityEngine.UIElements.PointerType.mouse);
                parent.RegisterCallback<PointerLeaveEvent>(_ => hover = false);
            }
            var actor = piece != null && _continuous && _actors.TryGetValue(piece.Id, out var live) ? live : null;
            bool ultimate = onboard && piece != null && _replay != null && _replay.Caster == piece.Id &&
                _replay.CastSlot == Gameplay.Combat.SkillSlot.Ultimate;
            int flashFrame = Time.frameCount;
            image.scaleMode = ScaleMode.StretchToFill;
            bool hit = piece?.Hit == true, attack = piece?.Acting == true, dying = piece?.Dying == true;
            bool flash = _flash && PresentationMath.Flash(_reduced, hit);
            bool single = frames[0] == frames[1] && frames[0] == frames[2];
            // Pose dessinée optionnelle ({id}_attack, {id}_ultimate) : remplace le sprite pendant l'élan.
            var special = attack && clips == null ? StrikePose(id, _replay != null && _replay.Caster == piece.Id &&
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
                    ring.AddToClassList("unitOutline");
                    box.Insert(0, ring);
                    glow.Add(ring);
                }
            }
            if ((attack || ultimate) && onboard) CreateGlow();
            Image[] ghosts = null;
            if (clips == null && ultimate && !_reduced && _replay.Casting &&
                StrikeStyle.Of(piece.Unit, _replay.CastSlot) == StrikeKind.Melee)
            {
                ghosts = new Image[3];
                for (int i = 0; i < ghosts.Length; i++)
                {
                    ghosts[i] = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.StretchToFill };
                    ghosts[i].AddToClassList("sprite");
                    box.Insert(0, ghosts[i]);
                }
            }
            var dust = clips == null && dying && !_reduced ? new VisualElement[5] : null;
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
            bool miniature = (sharedScale || bodyScale > 1) && (parent.ClassListContains("unitHeading") ||
                parent.parent?.ClassListContains("bench") == true);
            bool centered = miniature || parent.ClassListContains("offerBody") || parent.ClassListContains("unitHeading");
            bool closeUp = parent.ClassListContains("turn");
            int cap = piece != null ? 2 : 1;

            void Draw()
            {
                var gesture = actor == null ? _strike : actor.Attack;
                float gestureAge = actor == null ? _strikeAge : gesture?.Age ?? 0;
                if (actor != null)
                {
                    dying = piece.Dead;
                    hit = actor.HitAge < (clips?.hit?.Duration ?? .22f);
                    attack = gesture != null;
                    ultimate = attack && gesture.Slot == Gameplay.Combat.SkillSlot.Ultimate;
                    flash = actor.Flash && actor.HitAge < .02f && !actor.Connecting;
                    if (clips == null && attack) special = StrikePose(id, ultimate);
                    bool lookLeft = actor.Walking && _ending >= PresentationMath.Settle ?
                        actor.Home.x < actor.Pos.x : actor.Direction < 0;
                    facing = lookLeft != leftFacing ? -1 : 1;
                    if (clips != null) image.style.scale = new Scale(new Vector3(facing, 1, 1));
                }
                bool castingUlt = ultimate && gesture?.Caster == piece.Id && gesture.Slot == Gameplay.Combat.SkillSlot.Ultimate &&
                    gestureAge < (gesture.Clip?.Duration ?? UltEnd) && !dying;
                float age = actor != null ? dying ? actor.DeathAge : hit ? actor.HitAge : gestureAge : piece == null ? 1 : _age;
                float release = gesture?.Clip?.events?.burst is > 0 and < 750 ? gesture.Clip.events.burst / 1000f : .45f;
                float charge = Mathf.SmoothStep(0, 1, gestureAge / .25f);
                float jump = Mathf.SmoothStep(0, 1, (gestureAge - .25f) / .2f);
                float strikeHit = Mathf.SmoothStep(0, 1, (gestureAge - release) / .18f);
                float recover = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(UltImpactTime, UltEnd, gestureAge));
                float now = piece == null ? Time.unscaledTime : _portraitTime;
                int tick = Mathf.FloorToInt(now * 8 + phase);
                float sale = _saleTime - now;
                if (parent == _salePortrait)
                    image.style.translate = new Translate(sale > 0 && sale < .24f ?
                        Mathf.Round(Mathf.Sin(sale * 85) * (_reduced ? 1 : 4)) / _pixels : 0, 0, 0);
                // Élan : anticipation (pose de repos ou pose dessinée), puis frappe (pose 3) à partir de 0,3 s.
                int pose = dying || (hit && age < .12f) ? 4 : (castingUlt ? gestureAge >= release : attack && age >= .3f) ? 3 : IdleCycle[tick % IdleCycle.Length];
                if (actor?.Connecting == true && !dying) pose = 3;
                var texture = attack && special != null && pose != 4 && (gesture?.Contact == null || actor.Connecting)
                    ? special.texture : frames[pose].texture;
                if (clips != null)
                {
                    float idleTime = now + (seed >> 16) / 65536f * clips.idle.Duration;
                    var motion = gesture != null && gesture.Caster == piece?.Id ? gesture.Clip : null;
                    // Une riposte simultanée conserve son impact. Le recul reste indépendant.
                    float poseTime = actor == null ? gestureAge : gesture?.PoseTime ?? 0;
                    bool striking = motion != null && poseTime < motion.Duration;
                    texture = dying && clips.death != null ? clips.death.Sample(age) :
                        hit && clips.hit != null && age < clips.hit.Duration && (!striking || Mathf.Abs(gestureAge - gesture.Wind) > .06f)
                            ? clips.hit.Sample(age) :
                        striking ? motion.Sample(poseTime) :
                        actor?.Walking == true && walk != null ? walk.Sample(actor.Stride * walk.Duration * .5f) : clips.idle.Sample(idleTime);
                }
                else if (castingUlt && gesture.Kind == StrikeKind.Support)
                    texture = RaiseArms(texture, Mathf.RoundToInt((_reduced ? 1 : 3) * strikeHit * (1 - recover)));
                if (clips == null && actor?.Walking == true && walk != null && !attack && !hit && !dying)
                    texture = walk.Sample(actor.Stride * walk.Duration * .5f);
                int feet = clips == null ? Feet(texture) : texture.height - data.anchor[1];
                int w = Mathf.RoundToInt(box.contentRect.width * _pixels);
                int h = Mathf.RoundToInt(box.contentRect.height * _pixels);
                if (centered && w > 0 && h > 0)
                {
                    var bounds = Silhouette(texture);
                    float zoom = Mathf.Min((float)w / bounds.width, (float)h / bounds.height);
                    // Même cadre pour le banc et les fiches, y compris les silhouettes de 95 px.
                    if (miniature && sharedScale) zoom = Mathf.Min(zoom, bodyScale * Mathf.Min(w / 100f, h / 95f));
                    image.image = texture;
                    SetSize(image, texture.width * zoom / _pixels, texture.height * zoom / _pixels);
                    float centerX = facing < 0 ? texture.width - bounds.center.x : bounds.center.x;
                    SetBase(image, (w * .5f - centerX * zoom) / _pixels, (h * .5f - bounds.center.y * zoom) / _pixels);
                    return;
                }
                if (closeUp && w > 0 && h > 0)
                {
                    // Cadrage au sommet visible, même pour les PNG à marge transparente.
                    var bounds = Silhouette(texture);
                    float zoom = h / Mathf.Max(1f, bounds.height * .52f / bodyScale);
                    float center = facing < 0 ? texture.width - bounds.center.x : bounds.center.x;
                    image.scaleMode = ScaleMode.StretchToFill;
                    image.image = texture;
                    SetSize(image, texture.width * zoom / _pixels, texture.height * zoom / _pixels);
                    SetBase(image, (w * .5f - center * zoom) / _pixels, (h - bounds.yMax * zoom) / _pixels);
                    return;
                }
                int scale = onboard ? BoardScale : Mathf.Min(cap, PresentationMath.Scale(maxWidth, maxHeight, w, h));
                float fit = 1;
                if (onboard)
                {
                    // Réserver la respiration, le flottement et les pieds sous le pivot.
                    float pitch = (piece != null ? CombatPitch : _duo ? 34 : 40) * Logical * _pixels / scale;
                    float halfWidth = (piece != null ? (_duo ? 17 : 32) : _duo ? 19 : 30) * Logical * _pixels / scale;
                    // Même réserve sous chaque pivot, quelle que soit la pose de la case suivante.
                    float margin = 3 * Logical * _pixels / scale;
                    fit = Mathf.Min(1, Mathf.Min(halfWidth / radius,
                        (pitch - margin) / ((above + 3) * 1.07f)));
                    // Gabarit de repos d’Aurun (40 px du pivot au bord, 63 px de haut).
                    // Les grandes poses débordent vers le haut, les pieds restent au centre de la case.
                    float standard = Mathf.Min(1, Mathf.Min(halfWidth / 40, (pitch - margin) / (66 * 1.07f)));
                    if (sharedScale && piece != null) fit = standard;
                    if (piece == null)
                    {
                        // Sur huit files ou face à deux rangs pleins, garder les silhouettes dans leur couloir.
                        if (_duo) fit = sharedScale && id != "auron" ? .5f : .68f;
                        else if (enemy && _currentEnemies.Length > 7) fit = _mobile ? .6f : .72f;
                        else fit = crowded ? .65f : Mathf.Max(fit, .9f);
                    }
                    if (id is "don-gabriel" or "maitre-brumes") fit *= 82f / 95; // 1,3 × 63 px
                    if (_duo && piece != null && id == "auron") fit = .52f;
                    fit *= bodyScale;
                    if (enemy && !_duo && id is "pion" or "tour" or "fou" or "chandelier-mere")
                    {
                        float target = piece == null ? .9f : standard;
                        // En préparation, laisser respirer entre le corps d’Aurun et le gabarit imposé.
                        float poseHeight = piece == null && clips != null ? Silhouette(texture).height : 0;
                        fit = target * PresentationMath.IdleScale(id == "chandelier-mere" ? 70 : 68,
                            idleHeight, poseHeight, Mathf.Ceil(60 * BodyScale("auron")));
                    }
                    if (actor != null) fit *= Perspective(actor.Pos.y);
                    else if ((parent as RuneSlot ?? parent.parent as RuneSlot) is RuneSlot resting)
                        fit *= Perspective(resting.BoardFeet.y);
                    var size = new Scale(new Vector3(fit, fit, 1));
                    if (actor == null && !box.style.scale.value.Equals(size)) box.style.scale = size;
                }
                if (!onboard && (texture.width > w || texture.height - feet > h))
                {
                    image.scaleMode = ScaleMode.ScaleToFit;
                    SetBase(image, 0, 0);
                    image.image = texture;
                    SetSize(image, box.contentRect.width, box.contentRect.height);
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
                if (clips != null)
                {
                    recoil = 0;
                    if (clips.death != null) fall = dying ? Mathf.Clamp01((age - clips.death.Duration) / .2f) : 0;
                }
                else if (onboard)
                {
                    float wave = now * frequency + phase;
                    float breath = Mathf.Sin(wave);
                    float drop = piece == null && instanceId == _dropId ?
                        Mathf.Clamp01(1 - (now - _dropTime) / .2f) : 0;
                    float squash = (.09f * drop * drop + .11f * impact + .72f * fall * fall) * strength;
                    float zoom = hover ? .04f * strength : 0;
                    float sway = _reduced || dying ? 0 : .006f * Mathf.Cos(wave);
                    if (castingUlt)
                    {
                        float land = 4 * recover * (1 - recover);
                        squash += strength * (.22f * (charge - jump) - .18f * (jump - strikeHit)
                            + .08f * land);
                        float lean = gesture.Kind == StrikeKind.Melee ? .23f :
                            gesture.Kind == StrikeKind.Support ? 0 : -.18f;
                        sway += (enemy ? -1 : 1) * lean * strikeHit * (1 - recover) * strength;
                    }
                    var stretch = new Scale(new Vector3(facing * (1 + zoom + squash * .4f),
                        1 + zoom + .016f * strength * breath - squash, 1));
                    var pivot = new TransformOrigin(Length.Percent(50), (height - feet * scale) / _pixels);
                    image.style.transformOrigin = pivot;
                    if (!image.style.scale.value.Equals(stretch)) image.style.scale = stretch;
                    image.style.rotate = new Rotate(Angle.Radians(sway));
                    float rise = floating ? 1.5f + .5f * breath : 0;
                    if (castingUlt)
                        rise += 6 * jump * (1 - Mathf.SmoothStep(0, 1, recover * 2))
                            + 1.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(2 * recover - 1));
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
                if (actor != null)
                {
                    bool walking = actor.Walking && walk == null && !dying && !attack && !hit;
                    float beat = actor.Stride * Mathf.PI;
                    float bob = walking ? PresentationMath.WalkLift(beat / 16, _reduced) : 0;
                    float squashStep = walking && !_reduced ? .045f * Mathf.Max(0, 1 - bob * .65f) : 0;
                    float breath = !actor.Walking && !attack && !dying && !hit && !_reduced ?
                        .014f * Mathf.Sin(now * frequency + phase) : 0;
                    box.style.scale = new Scale(new Vector3(fit * actor.Turn * (1 + squashStep),
                        fit * (1 + breath - squashStep), 1));
                    lift += Mathf.RoundToInt(bob * _pixels);
                    box.style.rotate = new Rotate(Angle.Degrees(actor.Direction *
                        (dying && clips?.death == null && !_reduced ? 70 * fall : walking && !_reduced ? 3 + 1.8f * Mathf.Cos(beat) : 0)));
                    recoil = 0;
                }
                bool flare = castingUlt && !_reduced && gestureAge >= .33f && gestureAge < .40f;
                image.image = flare || flash && (Time.frameCount == flashFrame || age < .06f) ? Mask(texture) : texture;
                SetSize(image, width / _pixels, height / _pixels);
                int left = (onboard ? (w - width) / 2 : Mathf.Clamp((w - width) / 2, 0, w - width)) + recoil;
                if (clips != null)
                    left = w / 2 - (facing > 0 ? data.anchor[0] : texture.width - data.anchor[0]) * scale;
                int bottom = lift - feet * scale;
#if UNITY_ASSERTIONS
                if (onboard && (parent as RuneSlot ?? parent.parent as RuneSlot) is RuneSlot cell)
                {
                    cell.UnitImage = image;
                    cell.FrameAnchor = clips == null ? (Vector2?)null :
                        new Vector2(data.anchor[0], data.anchor[1]) * (scale / _pixels);
                    cell.Moving = lift != 0 || recoil != 0;
                }
#endif
                if (!onboard) bottom = Mathf.Min(bottom, h - height);
                SetBase(image, left / _pixels, bottom / _pixels);
                if (piece != null && _actors.TryGetValue(piece.Id, out var owner) && owner.Content == parent)
                {
                    var opaque = Silhouette(texture);
                    float px = scale / _pixels;
                    float pivot = clips == null ? texture.width * .5f : data.anchor[0];
                    var stretch = image.style.scale.value.value;
                    stretch.x *= box.style.scale.value.value.x;
                    stretch.y *= box.style.scale.value.value.y;
                    float x = (facing > 0 ? opaque.xMin - pivot : pivot - opaque.xMax) * Mathf.Abs(stretch.x);
                    owner.Shape = new Rect(x * px, -((opaque.yMax - feet) * stretch.y + fit * lift / scale) * px,
                        opaque.width * Mathf.Abs(stretch.x) * px, opaque.height * stretch.y * px);
                }
                image.style.opacity = 1 - fall;
                if (ghosts != null)
                {
                    float trail = castingUlt && !_reduced ? strikeHit * Mathf.Clamp01((UltImpactTime - gestureAge) / .12f) : 0;
                    Vector2 delta = trail > 0 ? UltimateOffset() : Vector2.zero;
                    for (int i = 0; i < ghosts.Length; i++)
                    {
                        var ghost = ghosts[i];
                        ghost.style.opacity = trail * (.48f - .12f * i);
                        if (trail <= 0) continue;
                        ghost.image = texture;
                        ghost.tintColor = ElementColor(gesture.Element);
                        ghost.style.scale = image.style.scale;
                        ghost.style.rotate = image.style.rotate;
                        ghost.style.transformOrigin = image.style.transformOrigin;
                        SetSize(ghost, width / _pixels, height / _pixels);
                        Vector2 lag = delta * (.16f * (i + 1));
                        SetBase(ghost, left / _pixels - lag.x, bottom / _pixels + lag.y);
                    }
                }
                bool lit = onboard && (castingUlt || attack && (actor == null ? age : gestureAge) < PresentationMath.Wind + .1f ||
                    boardSlot?.HighlightUnit == true);
                if (onboard && (lit || _options.Contrast) && glow.Count == 0) CreateGlow();
                for (int i = 0; i < glow.Count; i++)
                {
                    var ring = glow[i];
                    ring.style.display = lit || _options.Contrast ? DisplayStyle.Flex : DisplayStyle.None;
                    if (!lit && !_options.Contrast) continue;
                    int dx = GlowX[i], dy = GlowY[i];
                    ring.image = Mask(texture);
                    ring.style.transformOrigin = image.style.transformOrigin;
                    if (ring.style.scale != image.style.scale) ring.style.scale = image.style.scale;
                    ring.style.rotate = image.style.rotate;
                    float pulse = _reduced ? .55f : piece == null ? 1 :
                        .75f + .25f * Mathf.Sin(age * 30);
                    ring.tintColor = !lit ? Color.white : castingUlt ? (Color)Fade(ElementColor(gesture.Element),
                        charge * (1 - recover) * (_reduced ? .55f : .9f)) : new Color(1f, .86f, .45f, pulse);
                    SetSize(ring, width / _pixels, height / _pixels);
                    SetBase(ring, (left + dx * scale) / _pixels, (bottom + dy * scale) / _pixels);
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
