using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Point = System.Numerics.Vector2;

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
            var score = new RunScore(State);
            void Line(string label, int points)
            {
                var row = Box(panel, "row scoreLine");
                Text(row, label, "detail");
                Text(row, points.ToString(), "gold");
            }
            Line("Round atteint", score.Round);
            Line($"Mini-boss vaincus · {State.MiniBossWins}", score.MiniBosses);
            Line($"Boss vaincus · {State.BossWins}", score.Bosses);
            Line($"Élites vaincues · {State.EliteWins}", score.Elites);
            Line($"Lueurs restantes · {score.RemainingLights} (max. 10 pts)", score.Lights);
            Line($"Unités trois étoiles · {score.ThreeStars} (max. 30 pts)", score.Stars);
            Line("Bonus de victoire", score.Victory);
            Text(panel, $"Score {score.Total}   ·   1 Archive par tranche de 35 pts entamée", "gold center").name = "scoreTotal";
            foreach (string tip in score.Tips) Text(panel, "• " + tip, "detail scoreTip");

            var profile = _shooting ? CampProfile.New() : ReadCamp();
            bool paid = profile != null && profile.Settle(_session.Run.RunId, State);
            if (profile == null || (!_shooting && paid && !WriteCamp(profile)))
            {
                Text(panel, "Archives non versées · profil indisponible", "error");
                return;
            }
            if (!_shooting) ForgetSave();
            string receipt = paid ? $"+{profile.LastGain} Archives" : $"+{score.Archives} Archives déjà versées";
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

        private static readonly (string title, Rect bounds, string notice)[] Sites =
        {
            ("Portail du domaine", new Rect(663, 706, 238, 221), null),
            ("Chapelle", new Rect(181, 111, 212, 224), null),
            ("Salle d'armes", new Rect(231, 359, 285, 186), null),
            ("Bibliothèque", new Rect(1150, 98, 277, 335), null),
            ("Atelier de Gromvir", new Rect(112, 565, 383, 214), null),
            ("Manoir Steinhart", new Rect(528, 74, 512, 281), "Bientôt : choix du héros"),
            ("Taverne", new Rect(1052, 481, 393, 284), "Bientôt : jouer à deux")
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

                var page = ui._session.Page;
                page.AddToClassList("clearing");
                var world = At(page, new VisualElement(), 0, 0, DomainPaths.Width, DomainPaths.Height);
                world.pickingMode = PickingMode.Position;
                world.focusable = true;
                Picture(world, Resources.Load<Texture2D>("Domaine/domaine"), 0, 0);
                void Fit(Vector2 size)
                {
                    float scale = Mathf.Min(size.x / DomainPaths.Width, size.y / DomainPaths.Height);
                    if (!(scale > 0)) return;
                    world.style.scale = new Scale(new Vector3(scale, scale, 1));
                    ui.SetPosition(world, (size.x - DomainPaths.Width) / 2, (size.y - DomainPaths.Height) / 2);
                }
                void ResizeCamp(GeometryChangedEvent e) => Fit(e.newRect.size);
                page.RegisterCallback<GeometryChangedEvent>(ResizeCamp);
                Fit(page.contentRect.size);

                var feet = DomainPaths.Node(open.HasValue ? (int)open.Value : DomainPaths.Center);
                var route = new Queue<Point>();
                bool left = false, wasMoving = false;
                int nearby = -1, shortcut = -1;
                // Raccourci graphique V1 : sprite unique retourné en attendant la marche à quatre directions.
                var anim = ui.AnimationsFor("auron");
                var hero = Picture(world, anim?.animations.idle.Sample(0) ?? Resources.Load<Texture2D>("PrototypeUnits/auron_0"), 0, 0);
                int ax = anim?.anchor[0] ?? hero.image.width / 2;
                int ay = anim?.anchor[1] ?? hero.image.height;
                hero.style.transformOrigin = new TransformOrigin(ax, ay);
                var prompt = Text(world, "", "doorPrompt");
                prompt.style.display = DisplayStyle.None;
                var banner = Box(page, "campBar");
                var balance = Text(banner, "", "gold center");
                var loadout = Text(banner, "", "center");
                var hints = Text(page, "Tab · bâtiment suivant     E / Entrée / A · entrer", "domainHelp");
                var exit = ui.Click(page, "Retour au menu", ui.Title, "campExit");
                var drawer = Add(page, new ScrollView(), "campDrawer");
                drawer.style.display = DisplayStyle.None;
                int resumeAfter = Time.frameCount;

                void Close()
                {
                    open = null;
                    drawer.style.display = DisplayStyle.None;
                    world.SetEnabled(true);
                    exit.SetEnabled(true);
                    hints.style.display = DisplayStyle.Flex;
                    resumeAfter = Time.frameCount;
                    world.Focus();
                    ui._menuBack = ui.Title;
                }

                void Refresh(string message = "")
                {
                    var kit = p.Kit;
                    balance.text = $"Domaine Steinhart   ·   {p.Archives} Archives   ·   Capacité {kit.Cost} / {CampKit.Capacity}";
                    loadout.text = $"Objet {Caption(kit.Tool)}   ·   Talent {Caption(kit.Talent)}   ·   Variante {Caption(kit.Ultimate)}";
                    if (!open.HasValue) return;
                    var selected = open.Value;
                    Draw(false);
                    world.SetEnabled(false);
                    exit.SetEnabled(false);
                    hints.style.display = DisplayStyle.None;
                    drawer.style.display = DisplayStyle.Flex;
                    drawer.EnableInClassList("east", feet.X < DomainPaths.Width / 2);
                    drawer.Clear();
                    Text(drawer, Sites[(int)selected].title, "gold center");
                    ui.CampOffers(drawer, p, selected, _ =>
                    {
                        bool ok = demo != null || WriteCamp(p);
                        if (!ok) p = ReadCamp() ?? p;
                        Refresh(ok ? "" : "Écriture impossible");
                    }, message);
                    ui.Click(drawer, "Revenir au domaine", Close, "choice");
                    ui._menuBack = Close;
                    drawer.schedule.Execute(() => drawer.contentContainer.Query<Button>().Where(b => b.enabledInHierarchy).First()?.Focus());
                }

                void Draw(bool moving)
                {
                    float scale = .85f + .15f * feet.Y / DomainPaths.Height;
                    float bob = moving && !ui._reduced ? 4 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12)) : 0;
                    hero.style.scale = new Scale(new Vector3(left ? -scale : scale, scale, 1));
                    hero.style.translate = new Translate(feet.X - ax, feet.Y - ay - bob);
                    int door = -1;
                    for (int i = 0; i < Sites.Length; i++)
                        if (Point.DistanceSquared(feet, DomainPaths.Node(i)) <= 55 * 55) door = i;
                    if (nearby == door) return;
                    nearby = door;
                    prompt.style.display = door < 0 ? DisplayStyle.None : DisplayStyle.Flex;
                    if (door < 0) return;
                    var pos = DomainPaths.Node(door);
                    prompt.style.left = Mathf.Clamp(pos.X - 210, 0, DomainPaths.Width - 420);
                    prompt.style.top = pos.Y - 148;
                    var site = Sites[door];
                    prompt.text = site.notice == null ? "Entrer · " + site.title : site.title + "\n" + site.notice;
                    prompt.style.height = site.notice == null ? 52 : 80;
                }

                void Enter()
                {
                    if (nearby < 0 || open.HasValue || Sites[nearby].notice != null) return;
                    route.Clear();
                    if (nearby == (int)CampPlace.Gate) { ui.Title(); return; }
                    open = (CampPlace)nearby;
                    Refresh();
                }

                void Walk(Point goal)
                {
                    world.Focus();
                    route.Clear();
                    foreach (var point in DomainPaths.Route(feet, goal)) route.Enqueue(point);
                }

                for (int n = 0; n < Sites.Length; n++)
                {
                    int i = n;
                    var r = Sites[i].bounds;
                    var target = At(world, new Button(() =>
                    {
                        if (nearby == i) Enter();
                        else Walk(DomainPaths.Node(i));
                    }) { focusable = false }, r.x, r.y, r.width, r.height);
                    target.AddToClassList("destination");
                }
                prompt.BringToFront();
                prompt.RegisterCallback<ClickEvent>(_ => Enter());
                world.RegisterCallback<ClickEvent>(e =>
                {
                    if (e.target != world || open.HasValue) return;
                    var point = new Point(e.localPosition.x, e.localPosition.y);
                    if (Point.Distance(point, DomainPaths.Project(point)) <= 22) Walk(point);
                });

                // Sur la carte, le pavé et Tab pilotent Aurun. Les panneaux gardent leur navigation native.
                void Navigation(NavigationMoveEvent e)
                {
                    if (!open.HasValue) e.StopPropagation();
                }
                var root = page.panel.visualTree;
                root.RegisterCallback<NavigationMoveEvent>(Navigation, TrickleDown.TrickleDown);
                world.RegisterCallback<DetachFromPanelEvent>(_ =>
                {
                    root.UnregisterCallback<NavigationMoveEvent>(Navigation, TrickleDown.TrickleDown);
                    page.UnregisterCallback<GeometryChangedEvent>(ResizeCamp);
                    ui._menuBack = null;
                });

                void Tick()
                {
                    if (open.HasValue || ui._shooting || Time.frameCount <= resumeAfter) return;
                    var keys = Keyboard.current;
                    var pad = Gamepad.current;
                    if (keys?.tabKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true)
                    {
                        route.Clear();
                        shortcut = (shortcut + 1) % Sites.Length;
                        feet = DomainPaths.Node(shortcut);
                        Draw(false);
                        return;
                    }
                    if (keys?.enterKey.wasPressedThisFrame == true || keys?.numpadEnterKey.wasPressedThisFrame == true ||
                        keys?.eKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                    {
                        Enter();
                        return;
                    }

                    var direction = Direction(keys, pad);
                    if (direction == Point.Zero && route.Count == 0 && !wasMoving) return;
                    var before = feet;
                    float remaining = 255 * Time.unscaledDeltaTime;
                    if (direction != Point.Zero)
                    {
                        route.Clear();
                        // Sous-pas pour rester dans le couloir même lors d'une trame longue.
                        while (remaining > 0)
                        {
                            float step = Mathf.Min(remaining, 6);
                            feet = DomainPaths.Project(feet + direction * step);
                            remaining -= step;
                        }
                    }
                    while (route.Count > 0 && remaining > 0)
                    {
                        var delta = route.Peek() - feet;
                        float length = delta.Length();
                        if (length > remaining)
                        {
                            feet += delta * (remaining / length);
                            break;
                        }
                        feet = route.Dequeue();
                        remaining -= length;
                    }
                    if (Mathf.Abs(feet.X - before.X) > .01f) left = feet.X < before.X;
                    wasMoving = Point.DistanceSquared(before, feet) > .001f;
                    Draw(wasMoving);
                }

                ui._menuBack = ui.Title;
                Refresh();
                Draw(false);
                if (!open.HasValue) world.Focus();
                world.schedule.Execute(Tick).Every(1);
            }

            private static Point Direction(Keyboard keys, Gamepad pad)
            {
                Vector2 stick = pad == null ? Vector2.zero : pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                if (keys != null)
                {
                    // Les codes physiques WASD correspondent déjà à ZQSD sur un clavier AZERTY.
                    if (keys.wKey.isPressed || keys.zKey.isPressed || keys.upArrowKey.isPressed) stick.y++;
                    if (keys.sKey.isPressed || keys.downArrowKey.isPressed) stick.y--;
                    if (keys.aKey.isPressed || keys.qKey.isPressed || keys.leftArrowKey.isPressed) stick.x--;
                    if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) stick.x++;
                }
                stick = Vector2.ClampMagnitude(stick, 1);
                return new Point(stick.x, -stick.y);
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
