using System;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private const string CampKey = "Manor.Camp";

        private static CampProfile ReadCamp()
        {
            if (!PlayerPrefs.HasKey(CampKey)) return CampProfile.New();
            try
            {
                var profile = JsonUtility.FromJson<CampProfile>(PlayerPrefs.GetString(CampKey));
                return profile?.Migrate() == true ? profile : null;
            }
            catch (ArgumentException) { return null; }
        }

        private static bool WriteCamp(CampProfile profile)
        {
            try
            {
                PlayerPrefs.SetString(CampKey, JsonUtility.ToJson(profile));
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException) { return false; }
        }

        private void CampReward(VisualElement panel)
        {
            var profile = _shooting ? CampProfile.New() : ReadCamp();
            bool paid = profile != null && profile.Settle(_session.Run.RunId, State);
            if (profile == null || (!_shooting && paid && !WriteCamp(profile)))
            {
                Text(panel, "Archives non versées · profil indisponible", "error");
                return;
            }
            if (!_shooting) ForgetSave();
            string receipt = paid ? $"+{profile.LastGain} Archives" : "Archives déjà versées";
            Text(panel, $"{receipt}   ·   Solde {profile.Archives}", "gold center").name = "campReceipt";
        }

        private static string Caption(CampChoice c) => c switch
        {
            CampChoice.Front => "Avant",
            CampChoice.Back => "Arrière",
            CampChoice.Guard => "Garde",
            CampChoice.Assault => "Assaut",
            CampChoice.Spur => "Éperon",
            CampChoice.Incense => "Encensoir",
            CampChoice.Hourglass => "Sablier",
            _ => "—"
        };

        private static VisualElement Glow(VisualElement parent, int x, int y, int radius)
        {
            var group = At(parent, new VisualElement(), x, y, 0, 0);
            for (int r = radius; r > 0; r -= Mathf.Max(1, radius / 6))
            {
                var ring = At(group, new VisualElement(), -r, -r, 2*r, 2*r);
                ring.style.backgroundColor = new Color(1, .56f, .12f, .15f);
                ring.style.borderBottomLeftRadius = ring.style.borderBottomRightRadius =
                    ring.style.borderTopLeftRadius = ring.style.borderTopRightRadius = r;
            }
            return group;
        }

        private static VisualElement[] Motes(VisualElement parent, int count)
        {
            var dots = new VisualElement[count];
            for (int i = 0; i < count; i++)
            {
                dots[i] = At(parent, new VisualElement(), 0, 0, 2, 2);
                dots[i].style.backgroundColor = new Color(1,.82f,.35f);
            }
            return dots;
        }

        private static void Drift(VisualElement dot, float x, float y, float alpha)
        {
            dot.style.translate = new Translate(Mathf.Round(x), Mathf.Round(y));
            dot.style.opacity = Mathf.Clamp01(alpha);
        }

        private static Action<float> CampArt(VisualElement layer, CampPlace place, bool upgraded)
        {
            string key = Sites[(int)place].title.ToLowerInvariant();
            var tex = Resources.Load<Texture2D>($"Campement/camp-{key}-{(upgraded ? 2 : 1)}");
            int x = -(tex.width / 2), y = -tex.height;
            // Découpage en bandes pour animer la cloche et le fanion sans doubler le motif.
            Image Slice(int a, int b, int w, int h)
            {
                var image = At(layer, new Image { image = tex, scaleMode = ScaleMode.StretchToFill },
                    x+a, y+b, w, h);
                image.sourceRect = new Rect(a,b,w,h);
                return image;
            }

            Image Patch(int a, int b, int w, int h)
            {
                if (b > 0) Slice(0,0,tex.width,b);
                Slice(0,b,a,h);
                Slice(a+w,b,tex.width-a-w,h);
                Slice(0,b+h,tex.width,tex.height-b-h);
                var part = Slice(a,b,w,h);
                part.style.transformOrigin = new TransformOrigin(w/2,0);
                return part;
            }

            if (place == CampPlace.Chapel)
            {
                var bell = upgraded ? Patch(31,16,13,16) : Patch(28,27,11,14);
                var candles = upgraded
                    ? new[] { Glow(layer,-18,-28,6), Glow(layer,-14,-25,5), Glow(layer,14,-25,5), Glow(layer,18,-28,6) }
                    : new[] { Glow(layer,1,-35,7) };
                return t =>
                {
                    for (int i = 0; i < candles.Length; i++)
                        candles[i].style.opacity = .68f + .3f * Mathf.Sin(15*t+i*2);
                    bell.style.rotate = new Rotate(Angle.Degrees(8 * Mathf.Sin(t*10) * Mathf.Max(0,1-t%6*.65f)));
                };
            }
            if (place == CampPlace.Tent)
            {
                Image flag = null;
                if (upgraded) flag = Patch(68,0,29,15);
                else Picture(layer,tex,x,y);
                var lamp = Glow(layer,0,upgraded ? -29 : -14,10);
                layer.style.transformOrigin = new TransformOrigin(0,0);
                return t =>
                {
                    layer.style.scale = new Scale(new Vector3(1,1+.012f*Mathf.Sin(t*2),1));
                    lamp.style.opacity = .65f+.3f*Mathf.Sin(4*t);
                    if (flag != null) flag.style.rotate = new Rotate(Angle.Degrees(4*Mathf.Sin(t*3)));
                };
            }
            bool fire = place == CampPlace.Fire;
            var halo = fire ? Glow(layer,0,-6,upgraded ? 62 : 34) : null;
            if (fire) halo.style.scale = new Scale(new Vector3(1,.34f,1));
            var body = Picture(layer,tex,x,y);
            body.style.transformOrigin = new TransformOrigin(-x,-y);
            var forge = !fire && upgraded ? Glow(layer,-9,-24,18) : null;
            var sparks = Motes(layer, fire ? 10 : 6);
            return t =>
            {
                float pulse = .65f + .24f*Mathf.Sin(t*12) + .1f*Mathf.Sin(t*21);
                if (fire)
                {
                    halo.style.opacity = pulse;
                    body.tintColor = new Color(1,.8f+.2f*pulse,.75f+.25f*pulse);
                    body.style.scale = new Scale(new Vector3(1,.96f+.08f*pulse,1));
                }
                if (forge != null) forge.style.opacity = pulse;
                for (int i = 0; i < sparks.Length; i++)
                {
                    float age = fire ? (t+i*.13f)%1 : (t+i*.035f)%3*2;
                    float dx = Mathf.Sin(i*7+age*2);
                    Drift(sparks[i], fire ? dx*13 : (upgraded ? 16 : 24)+dx*age*22,
                        fire ? -18-age*53 : (upgraded ? -25 : -51)-40*age*(1-age), 1-age);
                }
            };
        }

        // Centres et pieds de camp-sprites.json, dans le repère du fond.
        private static readonly (string title, int x, int y, int dx, int dy)[] Sites =
        {
            ("Retour au menu", 355, 108, 355, 137),
            ("Chapelle", 505, 226, 444, 230),
            ("Tente", 420, 300, 330, 304),
            ("Feu", 235, 304, 313, 315),
            ("Atelier", 140, 228, 230, 239)
        };

        private static T At<T>(VisualElement parent, T item, float x, float y, float w, float h) where T : VisualElement
        {
            parent.Add(item);
            item.style.position = Position.Absolute;
            item.style.left = x;
            item.style.top = y;
            item.style.width = w;
            item.style.height = h;
            if (!(item is Button)) item.pickingMode = PickingMode.Ignore;
            return item;
        }

        private static Image Picture(VisualElement parent, Texture2D texture, int x, int y) =>
            At(parent, new Image { image = texture, scaleMode = ScaleMode.StretchToFill }, x, y, texture.width, texture.height);

        private void Camp(CampProfile demo = null, CampPlace? open = null) => CampScreen.Show(this, demo, open);

        private static class CampScreen
        {
            public static void Show(PrototypeGameController ui, CampProfile demo, CampPlace? open)
            {
                ui.ClearPage();
                var p = demo ?? ReadCamp();
                if (p == null)
                {
                    var error = ui.KitWindow(ui._session.Page, "summary");
                    Text(error, "Profil illisible ou version plus récente. Données conservées.", "detail wrap");
                    ui.Click(error, "Retour", ui.Title, "choice");
                    ui.FocusFirst();
                    return;
                }

                ui._session.Page.AddToClassList("clearing");
                var world = At(ui._session.Page, new VisualElement(), 0, 0, 640, 360);
                var sky = Picture(world, Resources.Load<Texture2D>("Campement/camp-fond"), 0, 0);
                void Fit(Vector2 size)
                {
                    float scale = Mathf.Min(size.x / 640, size.y / 360);
                    if (!(scale > 0)) return;
                    world.style.scale = new Scale(new Vector3(scale, scale, 1));
                    ui.SetPosition(world, size.x / 2 - 320, size.y / 2 - 180);
                    // Les bords de la clairière remplissent aussi les écrans larges.
                    float width = size.x / scale, height = size.y / scale;
                    ui.SetBounds(sky, (640-width)/2, (360-height)/2, width, height);
                }
                void ResizeCamp(GeometryChangedEvent e) => Fit(e.newRect.size);
                ui._session.Page.RegisterCallback<GeometryChangedEvent>(ResizeCamp);
                world.RegisterCallback<DetachFromPanelEvent>(_ => ui._session.Page.UnregisterCallback<GeometryChangedEvent>(ResizeCamp));
                Fit(ui._session.Page.contentRect.size);
                var layers = new VisualElement[Sites.Length];
                var targets = new Button[Sites.Length];
                var versions = new int[Sites.Length];
                var motion = new Action<float>[Sites.Length];
                var selected = open ?? CampPlace.Fire;
                var here = Sites[(int)selected];
                Vector2 feet = open.HasValue ? new Vector2(here.dx, here.dy) : new Vector2(322, 253);
                Vector2 start = feet, end = feet;
                float departure = -2;
                bool walking = false, left = feet.x > here.x;
                var anim = ui.AnimationsFor("auron");
                var hero = Picture(world, anim?.animations.idle.Sample(0) ?? Resources.Load<Texture2D>("PrototypeUnits/auron_0"), 0, 0);
                var banner = Box(ui._session.Page, "campBar");
                var balance = Text(banner, "", "gold center");
                var loadout = Text(banner, "", "center");
                var exit = ui.Click(ui._session.Page, "Retour au menu", ui.Title, "campExit");
                var drawer = Add(ui._session.Page, new ScrollView(), "campDrawer");
                drawer.style.display = DisplayStyle.None;
                void Close()
                {
                    open = null;
                    drawer.style.display = DisplayStyle.None;
                    foreach (var target in targets) target.SetEnabled(true);
                    exit.SetEnabled(true);
                    targets[(int)selected].Focus();
                    ui._menuBack = ui.Title;
                }

                void Refresh(string message = "")
                {
                    var kit = p.Kit;
                    balance.text = $"{p.Archives} Archives   ·   Capacité {kit.Cost} / {CampKit.Capacity}";
                    loadout.text = $"Objet {Caption(kit.Tool)}   ·   Talent {Caption(kit.Talent)}   ·   Variante {Caption(kit.Ultimate)}";
                    if (!open.HasValue) return;
                    foreach (var target in targets) target.SetEnabled(false);
                    exit.SetEnabled(false);
                    drawer.style.display = DisplayStyle.Flex;
                    drawer.EnableInClassList("east", Sites[(int)selected].x < 320);
                    drawer.Clear();
                    Text(drawer, Sites[(int)selected].title, "gold center");
                    ui.CampOffers(drawer, p, selected, choice =>
                    {
                        bool ok = demo != null || WriteCamp(p);
                        if (!ok) p = ReadCamp() ?? p;
                        if (ok && choice)
                        {
                            TransformSite((int)selected);
                            if (versions[(int)CampPlace.Fire] == 1) TransformSite((int)CampPlace.Fire);
                        }
                        Refresh(ok ? "" : "Écriture impossible");
                    }, message);
                    ui.Click(drawer, "Revenir au camp", Close, "choice");
                    ui._menuBack = Close;
                    drawer.schedule.Execute(() => drawer.contentContainer.Query<Button>().Where(b => b.enabledInHierarchy).First()?.Focus());
                }

                void Build(int i)
                {
                    layers[i].Clear();
                    versions[i] = CampHub.Version(p, (CampPlace)i);
                    motion[i] = CampArt(layers[i], (CampPlace)i, versions[i] == 2);
                }

                void TransformSite(int i)
                {
                    if (ui._reduced) { Build(i); return; }
                    var burst = At(world, new VisualElement(), Sites[i].x, Sites[i].y - 30, 0, 0);
                    var light = Glow(burst, 0, 0, 60);
                    var dust = Motes(burst, 18);
                    float since = Time.unscaledTime;
                    burst.schedule.Execute(() =>
                    {
                        float age = Time.unscaledTime - since;
                        light.style.opacity = Mathf.Clamp01(1 - age * 2);
                        if (age >= .16f && versions[i] != CampHub.Version(p, (CampPlace)i)) Build(i);
                        for (int j = 0; j < dust.Length; j++)
                            Drift(dust[j], Mathf.Cos(j * 7) * age * 74, Mathf.Sin(j * 7) * age * 46 - age * 26, 1 - age);
                        if (age >= 1) burst.RemoveFromHierarchy();
                    }).Every(33);
                }

                void Travel(CampPlace place)
                {
                    selected = place;
                    var site = Sites[(int)place];
                    start = feet;
                    end = new Vector2(site.dx, site.dy);
                    left = end.x < start.x;
                    departure = Time.unscaledTime;
                    walking = true;
                }

                foreach (int i in new[] { 1, 4, 2, 3 })
                {
                    layers[i] = At(world, new VisualElement(), Sites[i].x, Sites[i].y, 0, 0);
                    Build(i);
                }
                var flies = Motes(world, 20);
                for (int n = 0; n < Sites.Length; n++)
                {
                    int i = n;
                    var site = Sites[i];
                    int w = i switch { 0 => 88, 1 => 76, 2 => 134, 3 => 104, _ => 132 };
                    int h = i switch { 0 => 58, 2 => 71, 3 => 74, _ => 80 };
                    var target = targets[i] = At(world, new Button(() => Travel((CampPlace)i)),
                        site.x - w / 2, site.y - h, w, h);
                    target.AddToClassList("destination");
                    Text(target, site.title, "placeName").pickingMode = PickingMode.Ignore;
                    target.RegisterCallback<NavigationMoveEvent>(e =>
                    {
                        var d = e.direction;
                        if (d != NavigationMoveEvent.Direction.Left && d != NavigationMoveEvent.Direction.Right &&
                            d != NavigationMoveEvent.Direction.Up && d != NavigationMoveEvent.Direction.Down) return;
                        e.StopPropagation();
                        targets[(int)CampHub.Step((CampPlace)i, d == NavigationMoveEvent.Direction.Right ||
                            d == NavigationMoveEvent.Direction.Down)].Focus();
                    }, TrickleDown.TrickleDown);
                }

                VisualElement previousFront = hero;
                void Tick()
                {
                    float t = ui._reduced ? 0 : Time.unscaledTime;
                    sky.tintColor = Color.Lerp(Color.white, new Color(.86f,.91f,1), .45f + .4f * Mathf.Sin(t * .8f));
                    for (int i = 1; i < Sites.Length; i++) motion[i](t);
                    for (int i = 0; i < flies.Length; i++)
                        Drift(flies[i], 20 + i * 137 % 590 + 12 * Mathf.Sin(t + i),
                            91 + i * 47 % 216 + 7 * Mathf.Cos(t * .7f + i), .5f + .48f * Mathf.Sin(t * 2 + i));
                    float u = ui._reduced ? 1 : Mathf.Clamp01((t - departure) / .8f);
                    if (walking)
                    {
                        feet = Vector2.Lerp(start, end, Mathf.SmoothStep(0, 1, u));
                        if (u >= 1)
                        {
                            walking = false;
                            if (selected == CampPlace.Gate) { ui.Title(); return; }
                            left = Sites[(int)selected].x < feet.x;
                            open = selected;
                            Refresh();
                        }
                    }
                    if (anim != null) hero.image = anim.animations.idle.Sample(t);
                    hero.style.scale = new Scale(new Vector3(left ? -1 : 1, 1, 1));
                    int bounce = walking ? Mathf.RoundToInt(4 * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 5))) : 0;
                    int anchor = anim?.anchor[0] ?? hero.image.width / 2;
                    Drift(hero, feet.x - (left ? hero.image.width - anchor : anchor),
                        feet.y - (anim?.anchor[1] ?? hero.image.height) - bounce, 1);
                    VisualElement front = null;
                    foreach (var layer in layers)
                        if (layer != null && layer.style.top.value.value > feet.y &&
                            (front == null || layer.style.top.value.value < front.style.top.value.value)) front = layer;
                    if (front == previousFront) return;
                    previousFront = front;
                    if (front != null) hero.PlaceBehind(front);
                    else hero.PlaceInFront(layers[3]);
                }
                ui._menuBack = ui.Title;
                world.RegisterCallback<DetachFromPanelEvent>(_ => ui._menuBack = null);
                Refresh();
                Tick();
                world.schedule.Execute(Tick).Every(33);
                if (!open.HasValue) world.schedule.Execute(targets[(int)selected].Focus);
            }
        }

        private void CampOffers(VisualElement panel, CampProfile p, CampPlace tab, Action<bool> save, string message)
        {
            var kit = p.Kit;
            void Offer(CampChoice choice, string effect)
            {
                bool owned = p.Owns(choice);
                int price = p.Price(choice);
                var next = kit;
                bool active = choice == kit.Tool || choice == kit.Talent || choice == kit.Ultimate;
                var value = active ? CampChoice.None : choice;
                if (tab == CampPlace.Workshop) next.Tool = value;
                if (tab == CampPlace.Tent) next.Talent = value;
                if (tab == CampPlace.Chapel) next.Ultimate = value;
                string action = !owned ? price < 0 ? "Verrouillé" : $"Ouvrir · {price} Archives"
                    : active ? "Retirer" : next.Valid ? "Choisir" : "Capacité dépassée";
                var button = Click(panel, $"{Caption(choice)} · {effect}   /   {action}", () =>
                {
                    if (owned ? p.Select(next) : p.Unlock(choice)) save(!owned);
                }, "choice campOffer");
                button.SetEnabled(owned ? next.Valid : price >= 0 && p.Archives >= price);
            }

            if (tab == CampPlace.Workshop)
            {
                Text(panel, "Objet commun équipé · 2 points et 1 lueur au départ", "detail center wrap");
                Offer(CampChoice.Spur, "Récupération");
                Offer(CampChoice.Incense, "Mana initial");
                Offer(CampChoice.Hourglass, "Initiative");
            }
            else if (tab == CampPlace.Tent)
            {
                Text(panel, "Placement · 1 point. Lien d’essence remplace les 14 dégâts par un objet animé. −10 % de PV pour privilégier un rang libre.", "detail center wrap");
                Offer(CampChoice.Front, "Premier rang");
                Offer(CampChoice.Back, "Second rang");
            }
            else if (tab == CampPlace.Chapel)
            {
                Text(panel, "Ultime · 1 point. Au lieu de 14 dégâts, un seul objet animé à la fois. Base 20 PV, 5 Atq avant talent.", "detail center wrap");
                Offer(CampChoice.Guard, "22 PV · 3 Atq");
                Offer(CampChoice.Assault, "16 PV · 6 Atq");
            }
            else
            {
                Text(panel, p.Paid.Count == 0 ? "Bienvenue au Domaine" :
                    $"{(p.LastWin ? "Victoire" : "Défaite")}   ·   +{p.LastGain} Archives", "gold center");
                Text(panel, "La préparation s’applique au prochain départ. Une reprise conserve son équipement.", "detail center wrap");
                Click(panel, "Kit d’origine · gratuit", () => { p.Select(default); save(false); }, "choice");
            }
            Text(panel, message == "" ? "Archives partagées avec le catalogue · changement gratuit" : message, "muted center wrap");
        }
    }
}
