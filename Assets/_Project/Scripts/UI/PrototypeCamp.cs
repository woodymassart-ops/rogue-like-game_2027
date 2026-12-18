using System;
using System.Collections.Generic;
using System.Linq;
using RogueLikeGame.Data;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static RogueLikeGame.UI.UiText;
using Point = System.Numerics.Vector2;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        internal const string CampKey = ProfilePrefix + "Camp";

        private static CampProfile ReadCamp()
        {
            if (!PlayerPrefs.HasKey(CampKey)) return CampProfile.New();
            try
            {
                var profile = JsonUtility.FromJson<CampProfile>(PlayerPrefs.GetString(CampKey));
                bool legacy = profile != null && profile.Version < CampProfile.CurrentVersion;
                if (profile?.Migrate() != true) return null;
                if (legacy && !WriteCamp(profile)) return null;
                return profile;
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

        private void RecordDiscoveries(IEnumerable<string> ids)
        {
            if (_shooting) return;
            var profile = ReadCamp();
            if (profile == null) return;
            bool changed = false;
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id) && _database.FindById(id) is UnitData)
                    changed |= profile.Discover(id);
            if (changed) WriteCamp(profile);
        }

        private Action _showBestiaryDetail;

        private void Bestiary(ScrollView drawer, CampProfile profile, Action close)
        {
            _database = PrototypeManor.WithLongEntries(_database, _temporaryData);
            var entries = _database.Entries.OfType<UnitData>().OrderBy(u => u.DisplayName).ToArray();
            int Group(UnitData unit) => Heroes.Index(unit.Id) >= 0 ? 0 :
                unit.Cost > 0 || unit.Id is "maree" or "objet-anime" ? 1 : 2;
            bool Known(UnitData unit) => profile.Discovered.Contains(unit.Id);
            var tabs = new[] { "Héros", "Recrues", "Ennemis" };

            void Show(int tab, UnitData selected = null)
            {
                drawer.Clear();
                drawer.scrollOffset = Vector2.zero;
                var header = Box(drawer, "row");
                Text(header, $"Bestiaire · {entries.Count(Known)}/{entries.Length}", "gold grow");
                Action back = selected == null ? close : () => Show(tab);
                _menuBack = back;
                var exit = Click(header, selected == null ? "Domaine" : "Retour", back, "choice");
                if (selected != null)
                {
                    var image = Add(drawer, new Image { scaleMode = ScaleMode.ScaleToFit }, "archivePortrait");
                    var idle = AnimationsFor(selected.Id)?.animations.idle;
                    var frames = Frames(selected.Id);
                    void Animate()
                    {
                        float time = Time.unscaledTime;
                        int index = IdleCycle[Mathf.FloorToInt(time * 5) % IdleCycle.Length];
                        image.image = idle?.Sample(time) ?? frames[index]?.texture;
                    }
                    Animate();
                    if (!_reduced) image.schedule.Execute(Animate).Every(66);
                    Text(drawer, selected.DisplayName, "gold center");
                    var families = Box(drawer, "row archiveGrid");
                    var definition = selected.ToDefinition();
                    foreach (var family in Synergies.Where(s => SynergyView.Belongs(s, definition)))
                        FamilyChip(families, family);
                    Text(drawer, $"PV {definition.MaxHealth} · Attaque {definition.Attack} · Armure {definition.Armor} · Vitesse {definition.Speed} · Mana {definition.MaxMana}", "wrap center");
                    void Ability(string label, Gameplay.Combat.SkillDefinition skill)
                    {
                        if (skill == null) return;
                        Text(drawer, $"{label} · {skill.Name}" +
                            (skill.ManaCost > 0 ? $" · {skill.ManaCost} mana" : ""), "gold wrap");
                        string effect = SkillText(definition, skill);
                        if (!string.IsNullOrEmpty(effect)) Text(drawer, effect, "detail wrap");
                    }
                    Ability("Attaque", definition.Offensive);
                    Ability("Spécial", definition.Defensive);
                    Ability("Spécial", definition.Periodic);
                    Ability("Ultime", definition.Ultimate);
                    Ability("À la mort", definition.OnDeath);
                    Ability("Phase 2", definition.PhaseTwo);
                    string story = UiText.Story(selected.Id, "bio");
                    Text(drawer, string.IsNullOrEmpty(story) ? "Aucune chronique disponible." : story, "wrap archiveStory");
                    exit.Focus();
                    return;
                }

                var filters = Box(drawer, "row");
                for (int i = 0; i < tabs.Length; i++)
                {
                    int group = i;
                    var button = Click(filters, tabs[i], () => Show(group), i == tab ? "primary grow" : "grow");
                    if (i == tab) button.Focus();
                }
                var grid = Box(drawer, "row archiveGrid");
                foreach (var unit in entries.Where(u => Group(u) == tab))
                {
                    bool known = Known(unit);
                    void Select() => Show(tab, unit);
                    var card = Click(grid, "", Select, "archiveCard");
                    var image = Add(card, new Image { image = Frames(unit.Id)[0]?.texture ??
                        Resources.Load<Texture2D>("Manor/Enemy"),
                        scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore }, "archiveArt");
                    if (!known) image.tintColor = new Color(.07f, .05f, .11f);
                    Text(card, known ? unit.DisplayName : "?", "center wrap").pickingMode = PickingMode.Ignore;
                    card.SetEnabled(known);
                    if (_shooting && known && unit.Id == Heroes.Id(0)) _showBestiaryDetail = Select;
                }
            }
            Show(0);
        }

        private void CampReward(VisualElement panel)
        {
            var score = new RunScore(State);
            var totals = Box(panel, "row endTools");
            Text(totals, UiText.T("ui.end.score", score.Total), "gold center finalValue").name = "scoreTotal";
            var receiptLabel = Text(totals, "", "center finalValue");
            receiptLabel.style.marginLeft = 24;
            receiptLabel.name = "campReceipt";
            var details = new VisualElement { name = "scoreDetails" };
            Button toggle = null;
            bool expanded = false;
            toggle = Click(totals, UiText.T("ui.end.expand"), () =>
            {
                expanded = !expanded;
                details.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
                toggle.text = UiText.T(expanded ? "ui.end.collapse" : "ui.end.expand");
            }, "discreet scoreToggle");
            panel.Add(details);
            details.style.display = DisplayStyle.None;
            void Line(string label, int points)
            {
                var row = Box(details, "row scoreLine");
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
            Text(details, UiText.T("ui.end.calculation", State.Threat, score.Percent), "gold center wrap");
            foreach (string tip in score.Tips) Text(details, "• " + tip, "detail scoreTip");

            var profile = _shooting ? CampProfile.New() : ReadCamp();
            int prevMaxThreat = profile?.MaxThreat ?? 0;
            bool paid = profile != null && profile.Settle(_session.Run.RunId, State);
            bool newThreat = paid && profile.MaxThreat > prevMaxThreat;
            bool available = profile != null && (_shooting || !paid || WriteCamp(profile));
            ExpeditionReport(panel, available ? profile.MaxThreat : null);
            if (!available)
            {
                Text(panel, "Archives non versées · profil indisponible", "error");
                return;
            }
            if (!_shooting && SoloRun.MatchesSave(PlayerPrefs.GetString(SaveKey), _session.Run.RunId)) ForgetSave();
            receiptLabel.text = UiText.T(paid ? "ui.end.balance" : "ui.end.paid",
                paid ? profile.LastGain : score.Archives, profile.Archives);

            if (_shooting) return;
            float baseDelay = State.Phase == RunPhase.Lost ? 2.2f : 1.8f;
            _audio.Schedule(Sound.MetaPage, baseDelay, forcedTake: 0);
            if (!paid)
            {
                _audio.Schedule(Sound.FamilyTier, baseDelay + .15f);
                return;
            }
            int gain = profile.LastGain;
            int step = Math.Max(1, gain / 10);
            int ticks = Math.Min(10, Math.Max(1, (gain + step - 1) / step));
            int balance = profile.Archives;
            bool skipped = false;
            string Receipt(int n) => UiText.T("ui.end.balance", n, balance - gain + n);
            RewardCounter(receiptLabel, gain, ticks, baseDelay + .15f, n => Receipt(skipped ? gain : n));
            for (int k = 0; k < ticks; k++)
            {
                float pitch = ticks == 1 ? 1f : Mathf.Lerp(1f, 1f / .76f, k / (float)(ticks - 1));
                _audio.Schedule(Sound.FamilyTier, baseDelay + .15f + k * .09f, pitch);
            }
            float finalDelay = baseDelay + .15f + ticks * .09f + .1f;
            if (newThreat) _audio.Schedule(Sound.BoardRankUp, finalDelay);
            else _audio.Schedule(Sound.RunGlimmer, finalDelay, 1.26f, 2f);
            float endAt = Time.unscaledTime + finalDelay;
            if (newThreat) return;
            panel.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (skipped || Time.unscaledTime >= endAt) return;
                skipped = true;
                receiptLabel.text = Receipt(gain);
                _audio.CancelScheduled(Sound.MetaPage);
                _audio.CancelScheduled(Sound.FamilyTier);
                _audio.CancelScheduled(Sound.BoardRankUp);
                _audio.CancelScheduled(Sound.RunGlimmer);
                _audio.Play(Sound.RunGlimmer, pitch: 1.26f, gainDb: 2f);
            });
        }

        private void DepartSolo()
        {
            void Play()
            {
                ForgetSave();
                CreateRun(_portalSeed);
                Prepare();
            }
            if (PlayerPrefs.HasKey(SaveKey)) ConfirmMenu("Remplacer la partie sauvegardée ?", "Nouvelle partie", Play, Title);
            else Play();
        }

        private static readonly (string title, Rect bounds, string notice)[] Sites =
        {
            ("Portail du domaine", new Rect(663, 706, 238, 221), null),
            ("Chapelle", new Rect(181, 111, 212, 224), null),
            ("Salle d’armes", new Rect(231, 359, 285, 186), null),
            ("Bibliothèque", new Rect(1150, 98, 277, 335), null),
            ("Atelier de Gromvir", new Rect(112, 565, 383, 214), null),
            ("Bestiaire", new Rect(528, 74, 512, 281), null),
            ("Taverne", new Rect(1052, 481, 393, 284), T("ui.domain.tavern"))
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

        private void Camp(CampProfile demo = null, CampPlace? open = null, Action depart = null,
            int walkDirection = 0, int walkFrame = -1, Point? startFeet = null, bool duo = false, bool onlineHost = false,
            ulong? seed = null)
        {
            _portalSeed = seed ?? (_shooting ? ReferenceSeed : FreshSeed());
            _portalHeroes = null;
            CampScreen.Show(this, demo, open, depart ?? DepartSolo, walkDirection, walkFrame, startFeet, duo, onlineHost);
        }

        private ulong _portalSeed;
        private int[] _portalHeroes;

        private void RosterSummary(VisualElement panel, string[] ids, bool details)
        {
            var units = ids.Select(DataFor).ToArray();
            var definitions = units.Select(u => u.ToDefinition()).ToArray();
            var families = Synergies.Where(s => s.Id != "prismatiques" && s.Id != "dormeur" &&
                definitions.Any(u => SynergyView.Belongs(s, u))).Select(s => s.DisplayName);
            Text(panel, $"Cette expédition · {ids.Length} recrues", "gold center").name = "rosterTitle";
            Text(panel, string.Join(" · ", families), "detail center wrap");
            for (int cost = 5; cost >= (details ? 1 : 4); cost--)
            {
                string tier = cost switch { 5 => "Légendaires", 4 => "Épiques", 3 => "Rares",
                    2 => "Peu communes", _ => "Communes" };
                var names = units.Where(u => (u.Id == "auron" ? 2 : u.Cost) == cost).Select(u => u.DisplayName);
                Text(panel, tier + " · " + string.Join(", ", names), cost >= 4 ? "gold center wrap" : "detail center wrap");
            }
        }

        private void RosterSheet()
        {
            var panel = MenuPanel(PreparationMenu);
            RosterSummary(panel, State.Roster?.Length > 0 ? State.Roster : State.Reserve.Select(s => s.Id).ToArray(), true);
            var back = Click(panel, "Retour", PreparationMenu, "choice");
            if (!_mobile) panel.schedule.Execute(back.Focus);
            else panel.schedule.Execute(() => panel.Q("rosterTitle").GetFirstAncestorOfType<ScrollView>()?.ScrollTo(panel.Q("rosterTitle")));
        }

        private static class CampScreen
        {
            private const float WalkFps = 11f; // cadence accordée à la marche plus rapide

            // Planche de marche 4 directions (Domaine/<héros>/), même cadre et ancrage que celle d'Auron.
            private static Texture2D[,] LoadWalkFrames(int heroIndex)
            {
                var frames = new Texture2D[PrototypeGlyphs.AuronWalkDirections.Length, PrototypeGlyphs.AuronWalkFramesPerDirection];
                for (int d = 0; d < PrototypeGlyphs.AuronWalkDirections.Length; d++)
                for (int f = 0; f < PrototypeGlyphs.AuronWalkFramesPerDirection; f++)
                {
                    var tex = PrototypeGlyphs.AuronWalk(PrototypeGlyphs.AuronWalkDirections[d], f, heroIndex == 0 ? "Auron" : Heroes.Id(heroIndex));
                    if (tex == null) return null;
                    frames[d, f] = tex;
                }
                return frames;
            }

            public static void Show(PrototypeGameController ui, CampProfile demo, CampPlace? open, Action depart,
                int initialDirection = 0, int forcedWalkFrame = -1, Point? startFeet = null, bool duo = false, bool onlineHost = false)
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
                var badges = new Label[Sites.Length];
                for (int i = 0; i < Sites.Length; i++)
                {
                    var site = Sites[i];
                    var sign = Text(world, site.title, "domainSign center");
                    sign.pickingMode = PickingMode.Ignore;
                    float signWidth = ui._mobile ? 376 : 234;
                    float signLeft = site.bounds.center.x - signWidth / 2;
                    sign.style.width = signWidth;
                    float signTop = Mathf.Max(ui._mobile ? 208 : 136, site.bounds.yMin - 18);
                    sign.style.left = signLeft;
                    sign.style.top = signTop;
                    if (i <= (int)CampPlace.Bestiary)
                    {
                        var badge = Text(world, "", "domainBadge center");
                        badge.pickingMode = PickingMode.Ignore;
                        badge.style.left = signLeft + signWidth - (ui._mobile ? 28 : 18);
                        badge.style.top = signTop - 12;
                        badge.style.display = DisplayStyle.None;
                        badges[i] = badge;
                    }
                }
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

                var feet = startFeet ?? DomainPaths.Node(open.HasValue ? (int)open.Value : DomainPaths.Center);
                var route = new Queue<Point>();
                bool left = false, wasMoving = false, leftFoot = false;
                int nearby = -1, shortcut = -1, lastStepSign = 0, lastStepFrame = -1;
                int facing = Mathf.Clamp(initialDirection, 0, PrototypeGlyphs.AuronWalkDirections.Length - 1);
                float walkTime = 0f;
                int shown = p.Tree.Hero;
                var walkFrames = LoadWalkFrames(shown);
                var anim = walkFrames == null ? ui.AnimationsFor(Heroes.Id(shown)) : null;
                Texture2D initialSprite = walkFrames != null
                    ? walkFrames[facing, forcedWalkFrame >= 0 ? forcedWalkFrame % PrototypeGlyphs.AuronWalkFramesPerDirection : PrototypeGlyphs.AuronWalkIdleFrame]
                    : anim?.animations.idle.Sample(0) ?? Resources.Load<Texture2D>($"PrototypeUnits/{Heroes.Id(shown)}_0");
                var marker = Box(world, "domainMarker");
                marker.pickingMode = PickingMode.Ignore;
                var hero = Picture(world, initialSprite, 0, 0);
                hero.AddToClassList("domainHero");
                int ax = walkFrames != null ? PrototypeGlyphs.AuronWalkAnchorX : anim?.anchor[0] ?? hero.image.width / 2;
                int ay = walkFrames != null ? PrototypeGlyphs.AuronWalkAnchorY : anim?.anchor[1] ?? hero.image.height;
                hero.style.transformOrigin = new TransformOrigin(ax, ay);
                var prompt = Text(page, "", "doorPrompt");
                prompt.style.display = DisplayStyle.None;
                var banner = Box(page, "campBar");
                var balance = Text(banner, "", "gold center");
                // Woody (16/12) : la monnaie d'Archives doit se lire d'un coup d'œil, en haut à droite.
                var purse = Box(page, "row archiveChip");
                purse.pickingMode = PickingMode.Ignore;
                Glyph(purse, PrototypeGlyphs.Archive, 3);
                var archives = Text(purse, "", "archiveCount");
                Text(purse, T("ui.domain.archives"), "archiveLabel");
                var loadout = Text(banner, "", "center");
                var hints = Text(page, T(ui._mobile ? "ui.domain.touch" : "ui.domain.mouse"), "domainHelp");
                string input = ui._mobile ? "touch" : "mouse";
                void InputHint(string key)
                {
                    if (ui._shooting || input == key) return;
                    input = key;
                    hints.text = T("ui.domain." + key);
                }
                world.RegisterCallback<PointerDownEvent>(e => InputHint(e.pointerType == UnityEngine.UIElements.PointerType.touch
                    ? "touch" : "mouse"), TrickleDown.TrickleDown);
                world.RegisterCallback<PointerMoveEvent>(e =>
                {
                    if (e.pointerType == UnityEngine.UIElements.PointerType.mouse && e.deltaPosition.sqrMagnitude > 0)
                        InputHint("mouse");
                });
                var exit = ui.Click(page, T("ui.domain.menu"), ui.Title, "campExit");
                var frame = Box(page, "campFrame");
                var header = Box(frame, "campHead");
                var drawer = Add(frame, new ScrollView(), "campDrawer");
                ScrollOnFocus(drawer);
                var footer = Box(frame, "campFoot");
                bool expanded = false;
                frame.style.display = DisplayStyle.None;
                drawer.style.display = DisplayStyle.None;
                int resumeAfter = Time.frameCount;

                void Close()
                {
                    ui._audio.Play(Sound.MetaDoorClose);
                    open = null;
                    expanded = false;
                    frame.style.display = DisplayStyle.None;
                    world.style.opacity = 1;
                    exit.style.display = DisplayStyle.Flex;
                    drawer.style.display = DisplayStyle.None;
                    drawer.Clear();
                    world.SetEnabled(true);
                    exit.SetEnabled(true);
                    hints.style.display = DisplayStyle.Flex;
                    nearby = -1;
                    Draw(false);
                    resumeAfter = Time.frameCount;
                    world.Focus();
                    ui._menuBack = ui.Title;
                }

                void Refresh(string message = "")
                {
                    balance.text = T("ui.domain.title", p.Threat);
                    archives.text = p.Archives.ToString();
                    loadout.text = T("ui.domain.loadout", Heroes.Name(p.Tree.Hero), p.Tree.Unlocked, HeroTree.TierCount);
                    loadout.tooltip = HeroTreeCatalog.Summary(p.Tree);
                    for (int i = 0; i <= (int)CampPlace.Bestiary; i++)
                    {
                        if (badges[i] == null) continue;
                        int affordable = CampHub.AffordableCount(p, (CampPlace)i);
                        badges[i].style.display = affordable > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                        if (affordable > 0) badges[i].text = affordable > 1 ? $"! {affordable}" : "!";
                    }
                    if (shown != p.Tree.Hero)
                    {
                        shown = p.Tree.Hero;
                        walkFrames = LoadWalkFrames(shown);
                        anim = ui.AnimationsFor(Heroes.Id(shown));
                        hero.image = walkFrames != null ? walkFrames[facing, PrototypeGlyphs.AuronWalkIdleFrame]
                            : anim?.animations.idle.Sample(0) ?? Resources.Load<Texture2D>($"PrototypeUnits/{Heroes.Id(shown)}_0");
                        hero.style.width = hero.image.width;
                        hero.style.height = hero.image.height;
                        ax = walkFrames != null ? PrototypeGlyphs.AuronWalkAnchorX : anim?.anchor[0] ?? hero.image.width / 2;
                        ay = walkFrames != null ? PrototypeGlyphs.AuronWalkAnchorY : anim?.anchor[1] ?? hero.image.height;
                        hero.style.transformOrigin = new TransformOrigin(ax, ay);
                    }
                    if (!open.HasValue) return;
                    var selected = open.Value;
                    Draw(false);
                    world.SetEnabled(false);
                    exit.SetEnabled(false);
                    hints.style.display = DisplayStyle.None;
                    exit.style.display = DisplayStyle.None;
                    drawer.style.display = DisplayStyle.Flex;
                    bool wide = selected is CampPlace.Tent or CampPlace.Gate;
                    bool rebuilding = frame.style.display.value == DisplayStyle.Flex;
                    var offset = rebuilding ? drawer.scrollOffset : Vector2.zero;
                    string focus = rebuilding ? (page.focusController.focusedElement as VisualElement)?.name : null;
                    frame.style.display = DisplayStyle.Flex;
                    frame.EnableInClassList("east", feet.X < DomainPaths.Width / 2);
                    frame.EnableInClassList("progression", wide || selected == CampPlace.Bestiary);
                    world.style.opacity = wide ? .22f : 1;
                    footer.EnableInClassList("gateFoot", selected == CampPlace.Gate);
                    header.Clear();
                    footer.Clear();
                    drawer.Clear();
                    drawer.EnableInClassList("progression", selected is CampPlace.Tent or CampPlace.Gate or CampPlace.Bestiary);
                    drawer.EnableInClassList("bestiary", selected == CampPlace.Bestiary);
                    if (selected == CampPlace.Bestiary)
                    {
                        ui.Bestiary(drawer, p, Close);
                        return;
                    }
                    Text(drawer, selected == CampPlace.Tent ? T("ui.talent.armory") : Sites[(int)selected].title, "gold center");
                    ui.CampOffers(drawer, p, selected, _ =>
                    {
                        bool ok = demo != null || WriteCamp(p);
                        if (!ok) p = ReadCamp() ?? p;
                        Refresh(ok ? "" : T("ui.domain.write"));
                    }, message, depart, duo, onlineHost, header, footer, expanded, value => expanded = value);
                    ui.Click(selected == CampPlace.Gate ? footer : drawer, T("ui.domain.return"), Close, "choice", quiet: true);
                    ui._menuBack = Close;
                    frame.schedule.Execute(() =>
                    {
                        if (open != selected) return;
                        var target = string.IsNullOrEmpty(focus) ? null : frame.Q(focus);
                        if (target?.enabledInHierarchy == false) target = null;
                        target ??= footer.Q<Button>("depart") ?? drawer.contentContainer.Query<Button>().Where(b => b.enabledInHierarchy).First();
                        target?.Focus();
                        drawer.scrollOffset = offset;
                        if (target != null && drawer.contentContainer.Contains(target)) drawer.ScrollTo(target);
                    });
                }

                void Draw(bool moving)
                {
                    marker.style.translate = new Translate(feet.X - 30, feet.Y - 8);
                    float scale = .85f + .15f * feet.Y / DomainPaths.Height;
                    if (walkFrames != null)
                    {
                        int frame = forcedWalkFrame >= 0
                            ? forcedWalkFrame % PrototypeGlyphs.AuronWalkFramesPerDirection
                            : moving
                                ? Mathf.FloorToInt(walkTime * WalkFps) % PrototypeGlyphs.AuronWalkFramesPerDirection
                                : PrototypeGlyphs.AuronWalkIdleFrame;
                        hero.image = walkFrames[facing, frame];
                        hero.style.scale = new Scale(new Vector3(scale, scale, 1));
                        hero.style.translate = new Translate(feet.X - ax, feet.Y - ay);
                    }
                    else
                    {
                        float bob = moving && !ui._reduced ? 4 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12)) : 0;
                        hero.style.scale = new Scale(new Vector3(left ? -scale : scale, scale, 1));
                        hero.style.translate = new Translate(feet.X - ax, feet.Y - ay - bob);
                    }
                    if (open.HasValue)
                    {
                        nearby = -1;
                        prompt.style.display = DisplayStyle.None;
                        return;
                    }
                    int door = -1;
                    for (int i = 0; i < Sites.Length; i++)
                        if (Point.DistanceSquared(feet, DomainPaths.Node(i)) <= 55 * 55) door = i;
                    if (nearby == door) return;
                    nearby = door;
                    prompt.style.display = door < 0 ? DisplayStyle.None : DisplayStyle.Flex;
                    if (door < 0) return;
                    ui._audio.Play(Sound.UiHover, pitch: .8f, gainDb: 6f);
                    var site = Sites[door];
                    int count = CampHub.AffordableCount(p, (CampPlace)door);
                    prompt.text = site.notice ?? T("ui.domain.enter", site.title, T("ui.domain.site" + door));
                    if (count > 0) prompt.text += "\n" + T("ui.domain.affordable", count);
                }

                void Enter()
                {
                    if (nearby < 0 || open.HasValue || Sites[nearby].notice != null) return;
                    ui._audio.Play(Sound.MetaDoorOpen);
                    route.Clear();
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
                        ui._audio.Play(Sound.UiClick, pitch: .92f, gainDb: -4f);
                        if (nearby == i) Enter();
                        else Walk(DomainPaths.Node(i));
                    }) { focusable = false }, r.x, r.y, r.width, r.height);
                    target.AddToClassList("destination");
                }
                prompt.pickingMode = PickingMode.Position;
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
                    if (keys?.anyKey.wasPressedThisFrame == true) InputHint("keyboard");
                    if (pad != null && (pad.leftStick.IsActuated() || pad.dpad.IsActuated() ||
                        pad.rightShoulder.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame)) InputHint("pad");
                    if (keys?.tabKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true)
                    {
                        route.Clear();
                        forcedWalkFrame = -1;
                        walkTime = 0f;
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
                    float remaining = 400 * Time.unscaledDeltaTime; // 255 jugé trop lent par Woody (16/12)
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
                    float dx = feet.X - before.X, dy = feet.Y - before.Y;
                    if (Mathf.Abs(dx) > .01f) left = dx < 0;
                    if (Mathf.Abs(dx) > .01f || Mathf.Abs(dy) > .01f)
                    {
                        if (Mathf.Abs(dx) >= Mathf.Abs(dy)) facing = dx < 0 ? 1 : 2;
                        else facing = dy < 0 ? 3 : 0;
                    }
                    wasMoving = Point.DistanceSquared(before, feet) > .001f;
                    if (wasMoving)
                    {
                        forcedWalkFrame = -1;
                        walkTime += Time.unscaledDeltaTime;
                        if (walkFrames != null)
                        {
                            int frame = Mathf.FloorToInt(walkTime * WalkFps) % PrototypeGlyphs.AuronWalkFramesPerDirection;
                            if ((frame == 0 || frame == 2) && frame != lastStepFrame)
                            {
                                leftFoot = !leftFoot;
                                ui._audio.Play(Sound.MetaStep, pitch: leftFoot ? .98f : 1.02f);
                            }
                            lastStepFrame = frame;
                        }
                        else
                        {
                            int stepSign = Mathf.Sin(Time.unscaledTime * 12f) >= 0f ? 1 : -1;
                            if (lastStepSign != 0 && stepSign != lastStepSign)
                            {
                                leftFoot = !leftFoot;
                                ui._audio.Play(Sound.MetaStep, pitch: leftFoot ? .98f : 1.02f);
                            }
                            lastStepSign = stepSign;
                        }
                    }
                    else
                    {
                        walkTime = 0f;
                        lastStepSign = 0;
                        lastStepFrame = -1;
                    }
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

        private int _partnerHero = 4;

        private void HeroSelector(VisualElement panel, CampProfile profile, Action refresh, bool duo,
            VisualElement summary, int[] offers = null)
        {
            int main = profile.Tree.Hero;
            if (offers != null && (_partnerHero == main || !offers.Contains(_partnerHero)))
                _partnerHero = offers.First(i => i != main);
            else if (_partnerHero == main || !profile.Available(_partnerHero)) _partnerHero = main == 0 ? 4 : 0;
            string initial = profile.Available(1) ? "" : T("ui.portal.start");
            var explanation = new Label(initial);
            void Row(bool partner)
            {
                int seat = partner ? 2 : 1;
                int selected = partner ? _partnerHero : main;
                string specialty = Specialty(selected);
                string name = Heroes.Name(selected);
                Text(summary, duo ? T("ui.team.seat", seat, name + " · " +
                    (_mobile ? specialty.Split('·')[0] : specialty)) : name + " · " + specialty, "center wrap heroSummary");
                var group = Box(panel, "heroGroup");
                if (duo) Text(group, T("ui.team.seat", seat, _mobile ? specialty : name), "center wrap heroSeat");
                VisualElement row = null;
                int shown = 0;
                for (int i = 0; i < Heroes.Count; i++)
                {
                    if (offers != null && profile.Available(i) && !offers.Contains(i)) continue;
                    if (shown++ % (_mobile ? 2 : 4) == 0) row = Box(group, "row");
                    int index = i;
                    bool available = profile.Available(i);
                    bool taken = partner && i == main;
                    bool chosen = selected == i;
                    string reason = taken ? T("ui.portal.taken", Heroes.Name(i)) :
                        !available ? HeroRequirement(i) : "";
                    var button = Click(row, "", () =>
                    {
                        if (reason.Length > 0)
                        {
                            explanation.text = reason;
                            explanation.schedule.Execute(() => explanation.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(explanation));
                            return;
                        }
                        if (partner) _partnerHero = index;
                        else if (!profile.SelectHero(index)) return;
                        refresh();
                    }, "choice grow heroPick", quiet: true);
                    button.name = $"hero-{seat}-{i}";
                    button.EnableInClassList("selected", chosen);
                    button.RegisterCallback<FocusInEvent>(_ => explanation.text = reason.Length > 0 ? reason : initial);
                    button.RegisterCallback<PointerEnterEvent>(_ =>
                    {
                        if (!_shooting) explanation.text = reason.Length > 0 ? reason : initial;
                    });
                    if (reason.Length > 0)
                    {
                        button.AddToClassList("heroLocked");
                        Glyph(button, PrototypeGlyphs.Lock, 2);
                    }
                    var sprite = Resources.Load<Texture2D>($"PrototypeUnits/{Heroes.Id(i)}_0")
                        ?? AnimationsFor(Heroes.Id(i))?.animations.idle.Sample(0);
                    if (sprite != null)
                    {
                        var portrait = Add(button, new Image { image = sprite, scaleMode = ScaleMode.ScaleToFit,
                            pickingMode = PickingMode.Ignore }, "heroPortrait");
                        portrait.style.height = 36;
                        portrait.style.width = Mathf.Min(48, 36f * sprite.width / sprite.height);
                    }
                    Text(button, (chosen ? "✓ " : "") + Heroes.Name(i), "center wrap heroName").pickingMode = PickingMode.Ignore;
                }
            }
            Row(false);
            if (duo) Row(true);
            Add(summary, explanation, "center wrap heroReason");
        }

        private static string Specialty(int hero) => T("ui.portal.spec" + hero);

        private static readonly string[] TalentColors =
            { "#9edaff", "#ffcf63", "#a9eb72", "#c89aff", "#ff9957", "#ffe4ae", "#6ce3dd" };

        private static void TalentArt(Button button, string id, int tier, int choice, bool locked)
        {
            var glow = Box(button, "talentGlow");
            var frame = Box(glow, "talentFrame");
            var texture = Resources.Load<Texture2D>($"HeroTalents/{id}/{tier}-{choice}");
            if (texture == null)
            {
                string symbol = (tier, choice) switch
                {
                    (1, 1) => "Flame", (1, 2) => "Mana", (2, 1) => "Sword", (2, 2) => "Rare",
                    (3, 1) => "Shield", (3, 2) => "Heart", (4, 1) => "Celestial", _ => "Void"
                };
                texture = Resources.Load<Texture2D>("Manor/" + symbol) ??
                    PrototypeGlyphs.Get(choice == 1 ? PrototypeGlyphs.Star : PrototypeGlyphs.Awakening);
            }
            var art = Add(frame, new Image { image = texture, scaleMode = ScaleMode.ScaleToFit }, "talentArt");
            if (!button.ClassListContains("treeActive")) art.tintColor = new Color(.62f, .60f, .66f);
            if (locked) Glyph(frame, PrototypeGlyphs.Lock, 2, "talentLock");
        }

        private void CampOffers(VisualElement panel, CampProfile p, CampPlace tab, Action<bool> save,
            string message, Action depart, bool duo, bool onlineHost, VisualElement header, VisualElement footer,
            bool expanded, Action<bool> rememberRules)
        {
            if (message.Length > 0) Text(panel, message, "error");
            // Le héros se choisit au Portail ; la Tente montre l'arbre du héros choisi (place limitée en 720p).
            if (tab == CampPlace.Gate)
            {
                _portalHeroes ??= p.HeroOffers(_portalSeed);
                HeroSelector(panel, p, () => save(false), duo, header, _portalHeroes);
                var engine = PrototypeManor.CreateEngine(_database, ExpeditionRounds, hero: p.Tree.Hero,
                    partner: duo ? _partnerHero : (int?)null);
                RosterSummary(panel, engine.ExpeditionRoster(_portalSeed, duo ? 2 : 1), false);
                if (onlineHost) Text(panel, "Aperçu provisoire · le héros invité peut remplacer une recrue.", "detail center wrap");
            }
            if (tab == CampPlace.Tent)
            {
                int hero = p.Tree.Hero;
                string id = Heroes.Id(hero);
                var preview = RunEngine.HeroDefinition(DataFor(id).ToDefinition(), p.Tree);
                var families = Synergies.Where(s => SynergyView.Belongs(s, preview)).Select(FamilyName);
                var heading = Text(panel, $"{Heroes.Name(hero)}  ·  {Specialty(hero).Split('·')[0].Trim()}   |   {string.Join("  +  ", families)}", "center talentHeading");
                if (ColorUtility.TryParseHtmlString(TalentColors[hero], out var accent)) heading.style.color = accent;
                var hint = new Label { enableRichText = true, pickingMode = PickingMode.Ignore };
                Button armed = null, inspected = null;
                foreach (var tier in HeroTreeCatalog.For(p.Tree.Hero))
                {
                    int tierIndex = tier.Tier;
                    bool unlocked = p.Tree.IsUnlocked(tierIndex);
                    bool nextTier = !unlocked && tierIndex == p.Tree.Unlocked + 1;
                    bool canAfford = nextTier && p.Archives >= tier.Cost;
                    int activeChoice = p.Tree.Choice(tierIndex);

                    var tierBox = Box(panel, _mobile ? "treeTier" : "row treeTier");
                    var row = tierBox;
                    if (!_mobile && tierIndex < HeroTree.TierCount)
                    {
                        Box(row, "treeLink treeWest").pickingMode = PickingMode.Ignore;
                        Box(row, "treeLink treeEast").pickingMode = PickingMode.Ignore;
                    }
                    var head = Box(row, "treeTierHead");
                    Text(head, $"{tierIndex} · {tier.Title}", "center treeTierTitle");
                    Text(head, unlocked ? (activeChoice == 0 ? T("ui.talent.default", tier.BaseSummary) : T("ui.talent.unlocked"))
                        : T("ui.talent.cost", tier.Cost),
                        "center treeTierStatus");
                    if (_mobile) row = Box(tierBox, "row");
                    for (int optIndex = 1; optIndex <= HeroTree.OptionsPerTier; optIndex++)
                    {
                        int chosenOption = optIndex;
                        var option = tier.GetOption(optIndex);
                        bool active = p.Tree.IsActive(tierIndex, optIndex);
                        string added = tierIndex == 3 ? HeroTreeCatalog.TalentFamily(id, chosenOption) : null;
                        string bonus = added == null ? "" : "+1 " + FamilyName((SynergyData)_database.FindById(added));
                        Button button = null;
                        bool touch = false;
                        button = Click(row, "", () =>
                        {
                            if ((_mobile || touch) && armed != button)
                            {
                                Explain(true);
                                return;
                            }
                            if (unlocked)
                            {
                                int target = active ? 0 : chosenOption;
                                if (p.SelectOption(tierIndex, target))
                                {
                                    _audio.Play(Sound.ItemEquip, pitch: target == 0 ? .92f : 1.06f, gainDb: 1f);
                                    save(false);
                                }
                            }
                            else if (canAfford && p.UnlockTier(tierIndex, chosenOption))
                            {
                                _audio.Play(Sound.ItemEquip, gainDb: 2f);
                                _audio.Schedule(Sound.RunGlimmer, .06f, 1.19f, 5f);
                                save(true);
                            }
                        }, "choice grow treeOption", quiet: true);

                        button.name = $"talent-{tierIndex}-{chosenOption}";
                        if (!_mobile && chosenOption == 1)
                        {
                            row.Insert(row.IndexOf(head), button);
                            button.AddToClassList("treeLeft");
                        }
                        button.EnableInClassList("treeActive", active);
                        button.EnableInClassList("treeLocked", !unlocked);
                        button.EnableInClassList("treeUnlockable", canAfford);
                        TalentArt(button, id, tierIndex, chosenOption, !unlocked);
                        var copy = Box(button, "treeCopy");
                        Text(copy, (active ? "✓ " : "") + option.Name, "treeOptionTitle");
                        if (bonus.Length > 0) Text(copy, bonus, "treeBonus");
                        foreach (var child in button.Query<VisualElement>().ToList())
                            if (child != button) child.pickingMode = PickingMode.Ignore;
                        void Explain(bool arm = false)
                        {
                            if (inspected != button)
                            {
                                inspected?.RemoveFromClassList("treePreview");
                                inspected = button;
                                inspected.AddToClassList("treePreview");
                                armed = null;
                            }
                            if (arm) armed = button;
                            string action = active ? T("ui.talent.base", tier.BaseSummary) :
                                unlocked ? T("ui.talent.equip") : canAfford ? T("ui.talent.unlock", tier.Cost) :
                                nextTier ? T("ui.talent.missing", tier.Cost - p.Archives) : T("ui.talent.previous", tierIndex - 1);
                            string confirm = armed == button && (unlocked || canAfford) ? T("ui.talent.again") : "";
                            hint.text = T("ui.talent.preview", option.Name, bonus, action, confirm, option.Description);
                        }
                        button.RegisterCallback<PointerDownEvent>(e => touch = e.pointerType == UnityEngine.UIElements.PointerType.touch, TrickleDown.TrickleDown);
                        button.RegisterCallback<PointerEnterEvent>(_ => { if (!_shooting) Explain(); });
                        button.RegisterCallback<FocusInEvent>(_ => Explain());
                    }
                }
                hint.text = T("ui.talent.hint");
                Add(footer, hint, "center wrap treeHint");
                var tentUpgrades = CampHub.UpgradesAt(CampPlace.Tent);
                var nextTent = Array.Find(tentUpgrades, u => !p.Owns(u.Choice));
                var upgrade = nextTent.Choice != CampChoice.None ? nextTent.Choice : p.NextUpgrade;
                Text(panel, T("ui.talent.progress", p.Unlocked.Count, CampProfile.DomainMax, p.RunTree.HealthBonus,
                    HeroTree.MaxHealthBonus), "center wrap");
                var foot = Box(panel, _mobile ? "treeActions" : "row treeActions");
                if (upgrade != CampChoice.None)
                {
                    var info = Array.Find(CampHub.Upgrades, u => u.Choice == upgrade);
                    int price = p.Price(upgrade);
                    var buyDomain = Click(foot, T("ui.talent.purchase", info.Title, price), () =>
                    {
                        if (p.Unlock(upgrade))
                        {
                            _audio.Play(Sound.ItemEquip, gainDb: 2f);
                            _audio.Schedule(Sound.RunGlimmer, .06f, 1.19f, 5f);
                            save(true);
                        }
                    }, _mobile ? "choice" : "choice grow", quiet: true);
                    buyDomain.name = "domainUpgrade";
                    buyDomain.SetEnabled(price >= 0 && p.Archives >= price);
                    buyDomain.tooltip = info.Summary;
                }
                Button reset = null;
                reset = Click(foot, T("ui.talent.reset", p.Tree.Refund), () =>
                {
                    var previous = _menuBack;
                    void Return()
                    {
                        CloseRelic();
                        _menuBack = previous;
                        reset.Focus();
                    }
                    var dialog = MenuPanel(Return);
                    Text(dialog, T("ui.talent.confirm", Heroes.Name(hero), p.Tree.Refund), "detail center wrap").name = "resetSummary";
                    MenuCancel(dialog, Return);
                    Click(dialog, T("ui.talent.erase"), () =>
                    {
                        Return();
                        int tiers = p.Tree.Unlocked;
                        p.ResetTree();
                        _audio.Play(Sound.MetaPage, forcedTake: 1);
                        int chimes = Math.Min(4, tiers);
                        for (int k = 0; k < chimes; k++)
                        {
                            float pitch = chimes == 1 ? 1f : Mathf.Lerp(1.3f, .85f, k / (float)(chimes - 1));
                            _audio.Schedule(Sound.RunGlimmer, .07f * (k + 1), pitch);
                        }
                        save(false);
                    }, "destructive", quiet: true);
                }, _mobile ? "destructive" : "destructive grow", quiet: true);
                reset.name = "resetTree";
                reset.SetEnabled(p.Tree.Refund > 0);
            }
            else if (tab == CampPlace.Fire)
            {
                Text(panel, $"Reliques d’expédition · {p.RelicPool}/{RunEngine.TotalRelics}   ·   Objets moteurs · {p.EngineItemPool}/{RunEngine.TotalEngineItems}", "gold center wrap");
                foreach (ExpeditionRelic relic in Enum.GetValues(typeof(ExpeditionRelic)))
                {
                    var info = ExpeditionCard(relic);
                    bool known = RunEngine.Banner(relic) || (int)relic < p.RelicPool;
                    var row = Box(panel, "row");
                    if (known) RelicArt(row, relic, 24);
                    else Glyph(row, PrototypeGlyphs.Lock, 2);
                    string condition = relic switch
                    {
                        ExpeditionRelic.CrackedVial => "3 parties ou 12 Archives cumulées",
                        ExpeditionRelic.GromvirWhistle => "Menace 1 · ou 6 parties / 30 Archives",
                        ExpeditionRelic.SplitMirror => "Menace 2 · ou 9 parties / 48 Archives",
                        ExpeditionRelic.CoffinNail or ExpeditionRelic.SurveyorCompass => "Menace 3 · ou 12 parties / 62 Archives",
                        ExpeditionRelic.ClockworkFrost => "Menace 4 · ou 15 parties / 74 Archives",
                        _ => "Menace 5 · ou 18 parties / 82 Archives"
                    };
                    Text(row, info.title + (known ? " · connue" : " · " + condition),
                        known ? "gold grow wrap" : "muted grow wrap");
                    if (known) Tooltip(row, true, false, () =>
                    {
                        Text(_tip, info.title, "gold wrap");
                        Text(_tip, info.effect, "detail wrap");
                        Text(_tip, RelicHint(relic, p.Tree), "detail wrap");
                    });
                }
                Text(panel, "En duo, la Bibliothèque prête les reliques et objets moteurs manquants.", "detail center wrap");
            }
            else if (tab == CampPlace.Gate)
            {
                Text(panel, T("ui.portal.threat", p.Threat, RunScore.Multiplier(p.Threat)), "center wrap");
                Text(panel, ThreatSummary(p.Threat), "center wrap treeLead");
                var levels = Box(panel, "row");
                for (int i = 0; i <= 5; i++)
                {
                    int level = i;
                    var select = Click(levels, (i == p.Threat ? "✓ " : "") + i, () =>
                    {
                        if (p.ChooseThreat(level))
                        {
                            _audio.Play(Sound.ThreatSet, pitch: 1f - .04f * level);
                            save(false);
                        }
                    }, "choice grow", quiet: true);
                    select.name = "threat-" + level;
                    select.EnableInClassList("selected", level == p.Threat);
                    select.SetEnabled(level <= p.MaxThreat);
                }
                var details = Add(panel, new Button(), "action discreet");
                details.name = "rules";
                var rules = Box(panel, "gateRules");
                Text(rules, T("ui.portal.threatHint"), "center wrap");
                for (int i = 1; i <= 5; i++)
                    Text(rules, i + " · " + T("ui.portal.rule" + i), i <= p.Threat ? "gold wrap" : "muted wrap");
                void ShowRules(bool visible)
                {
                    expanded = visible;
                    rememberRules(visible);
                    details.text = T(visible ? "ui.portal.hide" : "ui.portal.rules");
                    rules.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                }
                details.clicked += () => { _audio.Play(Sound.UiClick); ShowRules(!expanded); };
                ShowRules(expanded);
                AddDiscoveryToggle(panel, p, () => save(false), duo || onlineHost);
                panel.Q<Toggle>(className: "discoveryToggle").name = "discovery";
                var start = Click(footer, T(onlineHost ? "ui.portal.hostStart" : "ui.portal.depart", p.Threat), () =>
                {
                    depart();
                    _audio.Play(Sound.MetaDoorOpen, pitch: .9f);
                    _audio.Schedule(Sound.RunReady, .2f);
                }, "primary", quiet: true);
                start.name = "depart";
                start.SetEnabled(!duo || p.Available(_partnerHero));
            }
            else if (tab is CampPlace.Chapel or CampPlace.Workshop)
            {
                Text(panel, $"Domaine {p.Unlocked.Count}/{CampProfile.DomainMax} · groupe +{p.RunTree.HealthBonus} % PV (plafond +{HeroTree.MaxHealthBonus} %)", "center wrap detail");
                foreach (var upgrade in CampHub.UpgradesAt(tab))
                {
                    var item = upgrade;
                    bool owned = p.Owns(item.Choice);
                    int price = p.Price(item.Choice);
                    bool canBuy = !owned && price >= 0 && p.Archives >= price;
                    // Texte à gauche, bouton à droite : les trois cartes tiennent en 720p.
                    var card = Box(panel, "domainUpgradeCard row");
                    var texts = Box(card, "grow");
                    Text(texts, item.Title + (owned ? " · Acquis" : ""), "gold");
                    Text(texts, item.Summary, "detail wrap");
                    if (!owned)
                    {
                        string label = price < 0 ? "Prérequis" : $"{price} Archives";
                        var btn = Click(card, label, () =>
                        {
                            if (p.Unlock(item.Choice))
                            {
                                _audio.Play(Sound.ItemEquip, gainDb: 2f);
                                _audio.Schedule(Sound.RunGlimmer, .06f, 1.19f, 5f);
                                save(true);
                            }
                        }, canBuy ? "primary" : "choice", quiet: true);
                        btn.SetEnabled(canBuy);
                    }
                }
            }
            else
            {
                Text(panel, p.Paid.Count == 0 ? "Bienvenue au Domaine" :
                    $"{(p.LastWin ? "Victoire" : "Défaite")}   ·   +{p.LastGain} Archives", "gold center");
                Text(panel, "Les Archives se dépensent dans la Salle d’armes, la Chapelle et l’Atelier. Le portail permet de choisir la Menace.", "detail center wrap");
            }
        }
    }
}
