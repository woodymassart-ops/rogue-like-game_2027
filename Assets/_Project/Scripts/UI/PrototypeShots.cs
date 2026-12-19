using System;
using System.Collections;
using System.IO;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using RogueLikeGame.Network;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private bool _shooting, _livingShot;
        private Action _showOffer, _previewOffer;

        private static string _shotFolder;

        private static string ShotFolder(string[] args)
        {
            int index = Array.IndexOf(args, "-autoshot");
            return index >= 0 && index + 1 < args.Length && !string.IsNullOrWhiteSpace(args[index + 1])
                ? args[index + 1] : null;
        }

        private void StartShots()
        {
            if (_shotFolder == null) { StartAutoplay(); return; }
            _traceBoot = true;
            _shooting = true;
            _options.ShowOrder = false;
            _options.HealthNumbers = false;
            AudioListener.volume = 0f; // captures automatiques : aucun son, Woody joue sur ce PC
            StartCoroutine(Shots(_shotFolder));
        }

        private void CheckZones(params VisualElement[] zones) =>
            CheckZonesWithin(_session.Page.parent.worldBound, zones);

        private static void CheckZonesWithin(Rect safe, VisualElement[] zones)
        {
            foreach (var zone in zones)
            {
                var rect = zone.worldBound;
                if (rect.width <= 0 || rect.height <= 0) continue;
                if (rect.xMin < safe.xMin - 1 || rect.xMax > safe.xMax + 1 ||
                    rect.yMin < safe.yMin - 1 || rect.yMax > safe.yMax + 1)
                    throw new InvalidOperationException($"Zone hors écran : {zone} {rect}");
                foreach (var other in zones)
                    if (other != zone && other.worldBound.width > 0 && other.worldBound.height > 0 &&
                        new Rect(rect.x + .5f, rect.y + .5f, rect.width - 1, rect.height - 1).Overlaps(other.worldBound)) // bords jointifs à la fraction de pixel près
                        throw new InvalidOperationException($"Chevauchement : {zone} et {other}");
            }
        }

        private static void CheckWindowActions(VisualElement panel, ScrollView body)
        {
            foreach (var button in panel.Query<Button>(className: "action").ToList())
            {
                if (button.ClassListContains("optionValue") &&
                    panel.Q(className: "advancedOptions") is VisualElement group && group.Contains(button) &&
                    group.resolvedStyle.display == DisplayStyle.None) continue;
                if (button.isElided || button.layout.width < 43.9f || button.layout.height < 43.9f)
                    throw new InvalidOperationException($"Commande tronquée ou trop petite · {button.text} {button.worldBound}");
                // Le contenu peut dépasser le masque vertical, jamais son propre conteneur.
                var bounds = body != null && body.contentContainer.Contains(button) ? body.contentContainer : panel;
                CheckZonesWithin(bounds.worldBound, new VisualElement[] { button });
            }
        }

        private void CheckTitleLayout(string name)
        {
            var menu = _session.Page.Q(className: "titleMenu");
            bool saved = menu.Q<Button>("continueRun") != null;
            var primary = menu.Query<Button>(className: "primary").ToList();
            if (primary.Count != 1 || primary[0].name != (saved ? "continueRun" : "solo") ||
                menu.Q<Button>("solo")?.text != UiText.T("ui.title.play") || menu.Q<Button>("options") == null ||
                menu.Q<Button>("tutorial") == null || name.Contains("sauvegarde") && !saved)
                throw new InvalidOperationException("Titre incomplet ou action principale ambiguë");
            CheckWindowActions(menu, null);
            if (!_mobile) CheckZonesWithin(_session.Page.worldBound, menu.Query<Button>().ToList().ToArray());
        }

        private void CheckOptionsLayout(string name)
        {
            var panel = RelicModal;
            CheckZones(panel);
            var body = panel.Q<ScrollView>(className: "optionsBody");
            CheckWindowActions(panel, body);
            if (body == null)
            {
                if (name != "139-confirmation") throw new InvalidOperationException("Options sans contenu");
                return;
            }
            var tabs = panel.Q(className: "optionTabs");
            var footer = panel.Q(className: "optionFooter");
            CheckZonesWithin(panel.worldBound, new VisualElement[] { tabs, body, footer });
            if (tabs.Query<Button>(className: "activeTab").ToList().Count != 1 ||
                footer.Query<Button>().ToList().Count != 3 || body.contentViewport.layout.height < 44 ||
                body.verticalScrollerVisibility == ScrollerVisibility.Hidden)
                throw new InvalidOperationException("Onglets, défilement ou pied des options inaccessible");
            if (body.verticalScroller.highValue > 1 && body.verticalScroller.resolvedStyle.display == DisplayStyle.None)
                throw new InvalidOperationException("Ascenseur des options masqué");
            if (name.EndsWith("jeu-bas-720"))
            {
                var last = body.contentContainer.Children().Last();
                if (body.verticalScroller.highValue <= 1 || body.Q<Button>(className: "expanded") == null)
                    throw new InvalidOperationException("Variantes ou défilement absents");
                CheckZonesWithin(body.contentViewport.worldBound, new[] { last });
            }
            if (name.EndsWith("accessibilite-125") && body.Q<Label>(className: "fontSample").resolvedStyle.fontSize < 20)
                throw new InvalidOperationException("Aperçu de texte à 125 % absent");
        }

        private void CheckMenuLayout()
        {
            var panel = RelicModal;
            CheckZones(panel);
            var buttons = panel.Query<Button>().ToList();
            CheckZones(buttons.ToArray());
            var bounds = panel.worldBound;
            foreach (var control in buttons.Cast<VisualElement>().Concat(panel.Query<Label>().ToList()))
            {
                var rect = control.worldBound;
                if (rect.xMin < bounds.xMin || rect.xMax > bounds.xMax ||
                    rect.yMin < bounds.yMin || rect.yMax > bounds.yMax ||
                    control is TextElement text && text.isElided ||
                    _mobile && control is Button && (rect.width < 43.9f || rect.height < 43.9f))
                    throw new InvalidOperationException($"Menu hors cadre, tronqué ou cible trop petite : {control} {rect}");
            }
        }

        private void CheckCombatLayout()
        {
            CheckZones(_banner, _actorHud, _forecast, _menuButton.parent, _log, _speeds);
            if (!_mobile)
            {
                foreach (var slot in _slots)
                {
                    var rect = slot.Cell.worldBound;
                    if (rect.width <= 0 || rect.height <= 0) continue;
                    if (rect.Overlaps(_banner.worldBound) || rect.Overlaps(_actorHud.worldBound) ||
                        rect.Overlaps(_forecast.worldBound) || rect.Overlaps(_log.worldBound) ||
                        rect.Overlaps(_speeds.worldBound))
                        throw new InvalidOperationException("Case de combat masquée par le HUD.");
                }
            }
            if (string.IsNullOrWhiteSpace(_log.text) || _log.isElided ||
                _log.text.Contains("   /   ") || _log.text.StartsWith(UiText.T("ui.combat.tick", _replay.Time)) ||
                _speeds.Query<Button>(className: "current").ToList().Count != 1 ||
                _speeds.Q<Button>(className: "battleSkip")?.text != UiText.T("ui.combat.skip"))
                throw new InvalidOperationException("Résumé ou commandes de lecture incorrects.");
            foreach (var bar in _stage.Query(className: "overhead").ToList())
                if (!((CombatReplay.Piece)bar.userData).Dead && bar.Q(className: "chargeFill") == null) throw new InvalidOperationException("Charge absente");
        }

        private void CheckReadability(string name)
        {
            var bars = _stage.Query(className: "overhead").ToList()
                .Where(b => b.resolvedStyle.display != DisplayStyle.None).ToArray();
            if (bars.Length == 0 || name == "174-duo" && bars.Length < 12)
                throw new InvalidOperationException("Composition de combat incomplète");
            if (name.StartsWith("175-"))
            {
                var controls = _actorHud.Query<Button>().ToList();
                CheckZonesWithin(_actorHud.worldBound, controls.ToArray());
                if (controls.Count != State.Players.Length || controls.Any(b => b.isElided ||
                    b.worldBound.height < 44 || b.worldBound.width < 44 || b.Q(className: "portrait") == null))
                    throw new InvalidOperationException("Commande de retenue absente ou tronquée");
            }
            CheckZones(bars.Concat(new VisualElement[] { _actorHud, _forecast, _log, _speeds, _threat }).ToArray());
            foreach (var bar in bars)
            {
                var piece = (CombatReplay.Piece)bar.userData;
                var hp = bar.Q(className: "hpTrack");
                var mana = bar.Q(className: "manaTrack");
                bool mini = _actors[piece.Id].Mini;
                if (mana != null) CheckZones(hp, mana);
                if ((mana != null) != (!mini && piece.Unit.MaxMana > 0) ||
                    (piece.Shield > 0) != (bar.Q(className: "shieldFill") != null) ||
                    hp.worldBound.height < (mini ? 3 : 7) || bar.Query(className: "effectChip").ToList().Count > 3 ||
                    bar.Query<Label>().ToList().Any(l => l.isElided))
                    throw new InvalidOperationException($"Jauges ou effets invalides · {piece.Unit.Name}");
            }
            if (name == "174-inspection")
            {
                if (!UnitBubbleOpen) throw new InvalidOperationException("Fiche absente");
                CheckZones(_unitBubble);
                var details = _unitBubble.Query<Label>(className: "unitBubbleEffectText").ToList();
                foreach (string expected in new[] { "Mutisme · 2 actions", "Poison · 3 charges",
                    "Régénération · 1 action", "Ultime bloquée · Mutisme" })
                    if (!details.Any(l => !l.isElided && l.text.Contains(expected)))
                        throw new InvalidOperationException("Effet absent ou tronqué · " + expected);
            }
            if (name == "174-ultime-heros-x2" && !_imminent[0])
                throw new InvalidOperationException("Ultime du héros non annoncée");
            if (name == "174-menace-x4" && (!_threat.text.Contains("Ultime imminente") || _threat.isElided))
                throw new InvalidOperationException("Menace absente");
            if (name == "174-application" && !_replay.JournalMessage.Contains("applique") ||
                name == "174-declenchement" && !_replay.JournalMessage.Contains("perd"))
                throw new InvalidOperationException("Application et déclenchement ambigus dans le journal");
            if (name == "174-mana-statuts" && (_session.Page.Q(className: "manaFull") == null ||
                _session.Page.Q(className: "manaBlocked") == null ||
                _stage.Q<Label>(className: "moreEffects")?.text != "+1" ||
                _stage.Q(className: "shieldFill") == null || _stage.Q(className: "criticalHp") == null ||
                !_stage.Query<Label>(className: "effectCount").ToList().Any(l => l.text == "3")))
                throw new InvalidOperationException("Mana, bouclier ou compteurs absents");
        }

        private Rect VisibleSprite(Image image)
        {
            if (!(image?.image is Texture2D texture)) throw new InvalidOperationException("Silhouette absente");
            if (!texture.isReadable) texture = _masks.First(pair => pair.Value == texture).Key;
            var r = Silhouette(texture);
            float x = image.contentRect.width / texture.width, y = image.contentRect.height / texture.height;
            return image.LocalToWorld(new Rect(r.x * x, (texture.height - r.yMax) * y, r.width * x, r.height * y));
        }

        private void CheckRestingUnits(bool duo = false)
        {
            var bounds = new System.Collections.Generic.List<Rect>();
            foreach (var tile in _allyTiles.Select(t => (VisualElement)t.Cell).Concat(_enemyTiles.Values).OfType<RuneSlot>())
            {
                var image = tile.PortraitBox?.Q<Image>(className: "unitSprite");
                if (!(image?.image is Texture2D texture)) continue;
                var r = Silhouette(texture);
                var size = image.contentRect.size;
                Vector2 Map(float x, float y) => image.LocalToWorld(new Vector2(
                    size.x * x / texture.width, size.y * (1 - y / texture.height)));
                var a = Map(r.xMin, r.yMin);
                var b = Map(r.xMax, r.yMax);
                var rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                if (rect.width <= 0 || rect.height <= 0) throw new InvalidOperationException("Silhouette vide");
                // Les silhouettes peuvent se toucher sans masquer le rang voisin.
                foreach (var prior in bounds)
                {
                    float w = Mathf.Min(rect.xMax, prior.xMax) - Mathf.Max(rect.xMin, prior.xMin);
                    float h = Mathf.Min(rect.yMax, prior.yMax) - Mathf.Max(rect.yMin, prior.yMin);
                    float smaller = Mathf.Min(rect.width * rect.height, prior.width * prior.height);
                    if (w > 0 && h > 0 && w * h > .3f * smaller)
                        throw new InvalidOperationException($"Silhouettes superposées : {prior} et {rect}");
                }
                bounds.Add(rect);
            }
            if (bounds.Count < (duo ? 6 : 10)) throw new InvalidOperationException("Plateau de contrôle incomplet");
            if (duo) return;
            foreach (var entry in _enemyTiles)
            {
                var tile = (RuneSlot)entry.Value;
                var icons = tile.RestIcons;
                int items = EnemyAt(entry.Key.Item1, entry.Key.Item2).Items?.Count ?? 0;
                if (icons.childCount != items || tile.TerrainBand?.Floor == null && tile.Terrain != TerrainKind.None)
                    throw new InvalidOperationException($"Indicateurs ennemis incorrects au repos en {entry.Key}");
                foreach (var icon in icons.Children())
                {
                    var rect = icon.worldBound;
                    var hit = bounds.FirstOrDefault(sprite => sprite.Overlaps(rect));
                    if (icons.resolvedStyle.opacity <= 0 || rect.width <= 0 || rect.height <= 0 || hit != default)
                        throw new InvalidOperationException($"Pastille masquée ou sur un sprite en {entry.Key} : {rect} (sprite {hit})");
                }
            }
        }

        private void CheckQuietBoard(string name)
        {
            bool drag = name == "167-glisser-cases";
            if (_orderToggle.isElided || _replay == null && _forecast.Q(className: "turn") != null)
                throw new InvalidOperationException("Onglet Ordre tronqué ou ouvert au repos");
            if (_tipPinned || UnitBubbleOpen != (name == "167-fiche-clic-droit"))
                throw new InvalidOperationException("Inspection inattendue ou manquante");
            int valid = 0;
            foreach (var mark in _highlights.Children())
            {
                var cell = (RuneSlot)mark.userData;
                bool over = cell.ClassListContains("hoverDrop");
                bool destination = cell.ClassListContains("dropValid");
                var expected = over ? cell.Hover : destination ? cell.Valid : null;
                if (!drag && (over || destination) || cell.Light.image != expected ||
                    (over || destination) != (cell.Light.resolvedStyle.display != DisplayStyle.None))
                    throw new InvalidOperationException("Repère de dépôt incohérent");
                if (destination && cell.Light.image != null) valid++;
            }
            if (drag && valid == 0) throw new InvalidOperationException("Aucune destination éclairée");
        }

        private void CheckBareFeet(string shot)
        {
            var occupied = _stage.Query<RuneSlot>().ToList().Where(c => c.PortraitBox?.panel != null).ToList();
            if (!occupied.Any(c => c.ClassListContains("foe")) || !occupied.Any(c => !c.ClassListContains("foe")))
                throw new InvalidOperationException($"{shot} · Un camp manque au contrôle des pieds");

            // Examiner aussi les couches indépendantes des cases, quel que soit le nom du décor.
            foreach (var cell in occupied)
            {
                var rect = cell.worldBound;
                Check(_stage, new Rect(rect.x, rect.center.y - rect.height * .1f, rect.width, rect.height * .4f));
            }

            void Check(VisualElement element, Rect feet)
            {
                if (element == _foreground || element.ClassListContains("terrainBand") ||
                    element.ClassListContains("unitSprite") || element.ClassListContains("unitOutline") ||
                    element.ClassListContains("overhead") ||
                    element.ClassListContains("enemyRestIcons")) return;
                var style = element.resolvedStyle;
                if (style.display == DisplayStyle.None || style.opacity <= 0) return;
                if (style.visibility == Visibility.Visible && feet.Overlaps(element.worldBound) &&
                    (element is Image img && (img.image != null || img.sprite != null) ||
                     style.backgroundImage != default || style.backgroundColor.a > 0 || style.borderTopWidth > 0))
                    throw new InvalidOperationException($"{shot} · Décor sous les pieds · {element} {element.worldBound}");
                foreach (var child in element.Children()) Check(child, feet);
            }
        }

        private readonly System.Collections.Generic.Dictionary<Image, float> _overlapSince = new();
        private void CheckUnitVisibility(string shot, bool transit = false)
        {
            var camp = _preparingBoard ? _allies : _allyCamp;
            if (camp?.panel == null) return;
            var sprites = camp.parent.Query<Image>(className: "unitSprite").ToList();
            int expected = _preparingBoard
                ? State.Players.Sum(p => p.Units.Count(u => !u.OnBench)) + _currentEnemies.Length
                : _continuous ? _slots.Count(s => s.Actor != null) : _replay.Pieces.Where(p => !p.Dead || p.Dying).Select(p => (p.Side, p.Row, p.Column)).Distinct().Count();
            if (sprites.Count != expected)
                throw new InvalidOperationException($"{shot} · {sprites.Count}/{expected} unités");

            if (!_preparingBoard)
            {
                var bars = _stage.Query(className: "overhead").ToList();
                if (bars.Count + _bossHud.childCount != sprites.Count)
                    throw new InvalidOperationException($"{shot} · Jauge manquante");
                if (!transit)
                {
                    var visible = bars.Where(b => b.resolvedStyle.display != DisplayStyle.None).ToArray();
                    CheckZones(visible);
                    if (shot.StartsWith("200-"))
                    {
                        CheckZones(visible.Concat(_bossId >= 0 ? new[] { _actorHud, _bossHud } : new[] { _actorHud }).ToArray());
                        if (shot != "200-survol" && _platesLayer.Q(className: "hpValue") != null)
                            throw new InvalidOperationException("PV numériques actifs par défaut");
                    }
                    foreach (var bar in visible)
                    {
                        var actor = _actors[((CombatReplay.Piece)bar.userData).Id];
                        var rect = VisibleSprite(actor.Content.Q<Image>(className: "unitSprite"));
                        float gap = rect.yMin - bar.worldBound.yMax;
                        if (bar.worldBound.width <= 0 || bar.worldBound.height <= 0 || gap < -2 || gap > 25)
                            throw new InvalidOperationException($"{shot} · Jauge hors tête · {actor.Piece.Unit.Id} {bar.worldBound} {rect}");
                    }
                }
            }

            // Parcours du premier plan vers le fond. Un pixel couvert par deux voisins ne compte qu’une fois.
            var covered = new System.Collections.Generic.HashSet<Vector2Int>();
            float scale = Screen.height / _session.Page.panel.visualTree.layout.height;
            for (int i = sprites.Count - 1; i >= 0; i--)
            {
                var image = sprites[i];
                var texture = (Texture2D)image.image;
                // Le masque blanc d’impact conserve exactement l’alpha de la pose source.
                if (!texture.isReadable) texture = _masks.First(pair => pair.Value == texture).Key;
                var pixels = texture.GetPixels32();
                var rect = image.worldBound;
                var content = image.contentRect;
                var size = content.size;
                float middle = Silhouette(texture).center.y;
                int total = 0, hidden = 0, lower = 0, lowerHidden = 0;
                for (int y = Mathf.FloorToInt(rect.yMin * scale); y < rect.yMax * scale; y++)
                for (int x = Mathf.FloorToInt(rect.xMin * scale); x < rect.xMax * scale; x++)
                {
                    var local = image.WorldToLocal(new Vector2(x + .5f, y + .5f) / scale) - content.position;
                    int u = Mathf.FloorToInt(local.x * texture.width / size.x);
                    int v = Mathf.FloorToInt(local.y * texture.height / size.y);
                    if (u < 0 || u >= texture.width || v < 0 || v >= texture.height ||
                        pixels[(texture.height - 1 - v) * texture.width + u].a < 32) continue;
                    total++;
                    bool masked = !covered.Add(new Vector2Int(x, y));
                    if (masked) hidden++;
                    if (texture.height - 1 - v < middle)
                    {
                        lower++;
                        if (masked) lowerHidden++;
                    }
                }
                if ((shot == "195-duo-repos" || shot == "195-solo-repos") && hidden > 0)
                    throw new InvalidOperationException($"{shot} · {image.userData} · {hidden} pixels masqués au repos");
                // Une tête volumineuse peut diluer le masquage des jambes sur le plateau.
                if (transit && total > 0)
                {
                    float ratio = Mathf.Max((float)hidden / total, (float)lowerHidden / Mathf.Max(1, lower));
                    if (ratio <= .25f) _overlapSince.Remove(image);
                    else if (!_overlapSince.ContainsKey(image)) _overlapSince[image] = _clock;
                    else if (PresentationMath.ExcessOverlap(ratio, _clock - _overlapSince[image]))
                        throw new InvalidOperationException($"{shot} · {image.userData} masqué à {ratio:P1} depuis {_overlapSince[image]:F2} s");
                    continue;
                }
                if (total == 0 || hidden * 4 > total || lowerHidden * 4 > lower)
                    throw new InvalidOperationException($"{shot} · unité {i} ({image.userData}) · {hidden}/{total} pixels masqués, dont {lowerHidden}/{lower} en bas");
            }
        }

        private void CheckBodies()
        {
            // Sur ces poses de repos, les armes et étincelles sont hors des 13 colonnes du buste.
            float Body(string id)
            {
                var cell = _unitCells.First(x => x.unit.Id == id && !x.unit.OnBench).cell;
                var image = cell.Q<Image>(className: "unitSprite");
                var texture = (Texture2D)image.image;
                var data = AnimationsFor(id);
                int foot = texture.height - data.anchor[1];
                var pixels = texture.GetPixels32();
                for (int y = texture.height - 1; y >= foot; y--)
                {
                    int opaque = 0;
                    for (int x = data.anchor[0] - 6; x <= data.anchor[0] + 6; x++)
                        if (pixels[y * texture.width + x].a >= 32) opaque++;
                    if (opaque < 2) continue;
                    float h = (y + 1 - foot) * image.contentRect.height / texture.height;
                    return Vector2.Distance(image.LocalToWorld(Vector2.zero), image.LocalToWorld(Vector2.up * h));
                }
                throw new InvalidOperationException("Corps absent · " + id);
            }
            var sample = new[] { "primas", "kelemis", "gileon", "thierry", "herdoick", "tavernier", "elise" }
                .Select(Body).OrderBy(h => h).ToArray();
            float aurun = Body("auron"), median = sample[sample.Length / 2];
            if (!(aurun >= median && median > 0))
                throw new InvalidOperationException($"Corps d’Aurun {aurun:F2} sous la médiane {median:F2}");
        }

        private void CheckEnemyArea(string shot)
        {
            var enemies = _enemyTiles.Values.Select(c => c.Q<Image>(className: "unitSprite"))
                .Where(i => i != null).Select(VisibleSprite).ToArray();
            if (enemies.Length != 6) throw new InvalidOperationException("Camp ennemi incomplet");
            float width = enemies.Max(r => r.xMax) - enemies.Min(r => r.xMin);
            float height = enemies.Max(r => r.yMax) - enemies.Min(r => r.yMin);
            // Boîtes visibles en unités de panneau 1.09, hors marges transparentes.
            float reference = _mobile ? 161 * (shot == "182-plateau" ? 161 : 201)
                : 310 * (shot == "182-plateau" ? 335 : 421);
            var hero = _unitCells.First(x => x.unit.Id == "auron" && !x.unit.OnBench).cell.Q<Image>(className: "unitSprite");
            float body = hero.worldBound.height * 60 / hero.image.height;
            if (enemies.Any(r => r.height < body))
                throw new InvalidOperationException($"{shot} · pièce plus petite que le corps d’Aurun ({body:F1})");
            if (!(width * height < reference))
                throw new InvalidOperationException($"{shot} · emprise ennemie {width:F1} × {height:F1} ≥ {reference}");
        }

        private void CheckLegendaryHeights(string shot)
        {
            bool bench = shot == "183-banc";
            float Height(string id)
            {
                var cell = !_preparingBoard
                    ? _bodies[_replay.Pieces.First(p => p.Side == CombatSide.Player && p.Unit.Id == id).Id]
                    : _unitCells.First(x => x.unit.Id == id && x.unit.OnBench == bench).cell;
                var image = cell.Q<Image>(className: bench ? "sprite" : "unitSprite");
                if (!(image?.image is Texture2D texture)) throw new InvalidOperationException("Sprite absent · " + id);
                var bounds = Silhouette(texture);
                float height = image.contentRect.height * bounds.height / texture.height;
                return Vector2.Distance(image.LocalToWorld(Vector2.zero), image.LocalToWorld(Vector2.up * height));
            }
            float aurun = Height("auron");
            float correction = bench || !_duo ? 1.08f : _preparingBoard ? 1.08f * .68f / .5f : 1.08f * .52f / .425f;
            if (!bench)
            {
                // Référence 1.03 à 720p, pose de repos de 63 px, indépendante du zoom courant.
                float solo = _preparingBoard ? (_mobile ? 81.9f : 98.66f) : (_mobile ? 62.45f : 79.16f);
                float duo = _preparingBoard ? (_mobile ? 65.52f : 57f) : (_mobile ? 53.55f : 46.59f);
                float reference = _duo ? duo : solo;
                float actual = aurun * Screen.height / _session.Page.panel.visualTree.layout.height;
                float minimum = .9f * reference * correction * Screen.height / 720f;
                if (!(actual >= minimum))
                    throw new InvalidOperationException($"{shot} · Aurun {actual:F1} px, minimum #192 −10 % {minimum:F1} px");
            }
            foreach (string id in new[] { "dalleva", "don-gabriel", "maitre-brumes" })
            {
                // Comparer les légendaires au gabarit historique de 63 px.
                float ratio = Height(id) * correction / aurun;
                bool valid = id == "dalleva" ? Mathf.Abs(ratio - 1) < .1f :
                    bench ? Mathf.Abs(ratio - 95f / 63) < .1f : ratio >= 1.2f && ratio <= 1.5f;
                if (!valid)
                    throw new InvalidOperationException($"Hauteur de {id} / Aurun · {ratio:F2}");
            }
        }

        private void CheckShopLayout()
        {
            if (_offerCards.Length != PlayerState.ShopSlots || _offerCards.Length != 6)
                throw new InvalidOperationException("Six emplacements attendus.");
            CheckZonesWithin(_shop.worldBound, _offerCards);
            var upgrade = _shop.Query<Button>(className: "marketAction").ToList().Last();
            var effect = upgrade.Q<Label>(className: "actionEffect");
            if (effect == null || effect.isElided || Player.Rank < _session.Run.Engine.MaxRank &&
                (effect.text != (RankGain > 0 ? UiText.T("ui.shop.place", RankGain) : UiText.T("ui.shop.improve")) ||
                 upgrade.Q<Label>(className: "hudValue")?.text != Player.UpgradeCost.ToString()))
                throw new InvalidOperationException("Effet ou coût du rang absent.");
            if (_guide.Q<Label>(className: "teamLabel")?.text != UiText.T("ui.team.recruits") ||
                _guide.Q<Label>(className: "hudBody")?.text != $"{Deployed}/{Capacity}")
                throw new InvalidOperationException("Capacité de recrues incohérente.");
            for (int i = 0; i < _offerCards.Length; i++)
            {
                var card = _offerCards[i];
                string id = Player.Offers[i];
                if (string.IsNullOrEmpty(id)) continue;
                var surface = card.Q<Button>(className: "buySurface");
                var price = surface.Q(className: "price");
                var amount = price.Q<Label>(className: "hudValue");
                if (amount.text != _session.Run.Engine.UnitPrice(State, Player, id).ToString() ||
                    amount.worldBound.width <= 0 || card.ClassListContains("pinned") != Player.Locked[i])
                    throw new InvalidOperationException("Prix ou verrou incorrect · " + id);
                if (card.Q<Label>(className: "fusionCount")?.text.Contains("0/3") == true)
                    throw new InvalidOperationException("Compteur vide sur une offre.");
                if (_mobile) continue;
                var padlock = card.Q<Button>(className: "padlock");
                var ribbon = surface.Q<Label>(className: "ribbon");
                if (padlock == null || surface.Contains(padlock) || padlock.layout.width < 44 || padlock.layout.height < 44 ||
                    ribbon?.text != OfferName(DataFor(id)))
                    throw new InvalidOperationException("Nom ou cadenas indépendant absent · " + id);
                float width = ribbon.MeasureTextSize(ribbon.text, 0, VisualElement.MeasureMode.Undefined,
                    0, VisualElement.MeasureMode.Undefined).x;
                if (ribbon.isElided || width > ribbon.contentRect.width + .5f ||
                    _session.Run.Engine.GetCost(id) >= 3 && Mathf.Min(ribbon.resolvedStyle.paddingLeft,
                        ribbon.resolvedStyle.paddingRight) < 10 * ribbon.resolvedStyle.unitySliceScale)
                    throw new InvalidOperationException($"Nom hors ruban · {ribbon.text} ({width}/{ribbon.contentRect.width})");
                CheckZonesWithin(card.worldBound, new VisualElement[] { amount, padlock, ribbon });
            }
        }

        private void CheckPreparationLayout()
        {
            CheckZones(_banner, _forecast, _menuButton.parent, _rival, _synergyList, _reserve, _shop, _guide);
            if (_mobile && _drawerOpen && _rivalBody != null)
                CheckZones(_rivalBody, _forecast, _reserve, _shop, _guide);
            if (State.Players.Length == 2)
            {
                var relay = _guide.Q<Button>(className: "relayOpen");
                if (relay == null || relay.Query<Label>().ToList().Any(l => l.isElided) ||
                    (_session.Run.Remote ? relay.Q<Label>(className: "partnerStatus") == null :
                        relay.Q<Image>(className: "seatPortrait")?.image == null ||
                        relay.Q<Label>(className: "seatName")?.text != UiText.T("ui.online.seat", Me + 1, Heroes.Name(Player.Tree.Hero))))
                    throw new InvalidOperationException("Identité ou état du duo incomplet");
            }
            if (_purchase != null) CheckZones(_purchase, _shop);
            foreach (var cell in _allyTiles.Select(tile => (VisualElement)tile.Cell).Concat(_enemyTiles.Values))
                if (cell.worldBound.Overlaps(_shop.worldBound) || cell.worldBound.Overlaps(_reserve.worldBound) ||
                    cell.worldBound.Overlaps(_guide.worldBound) ||
                    (!_mobile && (cell.worldBound.Overlaps(_banner.worldBound) || cell.worldBound.Overlaps(_forecast.worldBound) ||
                        cell.worldBound.Overlaps(_synergyList.worldBound))))
                    throw new InvalidOperationException("Case masquée par la réserve, Prêt ou l’étal.");
            foreach (var card in _offerCards)
                if (card.worldBound.xMax > _shop.worldBound.xMax + 1 || card.Query<Label>().ToList().Any(l => l.isElided))
                    throw new InvalidOperationException("Débordement sur une offre : " +
                        string.Join(" | ", card.Query<Label>().ToList().Where(l => l.isElided).Select(l => l.text)) +
                        $" (carte {card.worldBound}, étal {_shop.worldBound})");
            if (_owner?.ClassListContains("railBadge") == true && _tip.worldBound.Overlaps(_shop.worldBound))
                throw new InvalidOperationException("La fiche de synergie masque l’étal.");
            if (_detail?.panel != null && (_detail.worldBound.Overlaps(_reserve.worldBound) ||
                _detail.worldBound.Overlaps(_shop.worldBound)))
                throw new InvalidOperationException("La fiche masque la réserve ou l’étal.");
        }

        private void CheckMapLayout()
        {
            var graph = _mapOverlay.Q(className: "mapGraph");
            var map = _session.Run.Engine.Map(State);
            int next = State.Round + 1;
            var rooms = graph.Query(className: "mapRoom").ToList();
            var exits = map[State.Round].Exits(State.CurrentRoom);
            var confirm = _mapOverlay.Q<Button>(className: "routeConfirm");
            if (string.IsNullOrEmpty(confirm?.text) || graph.Query<Label>(className: "exitName").ToList().Count != exits.Count ||
                !graph.Query<Label>(className: "exitName").ToList().Any(l => confirm.text.Contains(l.text)))
                throw new InvalidOperationException("Destination absente de la confirmation.");
            if (rooms.Count != map.Act(map[next].Act).Sum(c => c.Doors.Count) ||
                rooms.OfType<Button>().Count() != exits.Count ||
                rooms.Count(r => r.ClassListContains("selectedRoom")) != 1)
                throw new InvalidOperationException("Carte incomplète ou salles accessibles incorrectes.");
            if (_mapOverlay.Query<TextElement>().ToList().Any(t => t.isElided) ||
                rooms.Any(r => r.worldBound.width < 43 || r.worldBound.height < 43 ||
                    r.worldBound.xMin < graph.worldBound.xMin || r.worldBound.xMax > graph.worldBound.xMax))
                throw new InvalidOperationException($"Carte tronquée en {Screen.width} × {Screen.height}.");
        }

        private void CheckDoorLayout()
        {
            var doors = _rivalBody.Query<Button>(className: "door").ToList();
            var bounds = _rivalBody.contentContainer.worldBound;
            if (doors.Count != State.Rival.DoorCount || doors.Count < 2 ||
                doors.Skip(1).Where((d, i) => doors[i].worldBound.xMax > d.worldBound.xMin).Any() ||
                !doors[1].ClassListContains("chosen"))
                throw new InvalidOperationException("Disposition ou sélection des portes incorrecte.");
            foreach (var door in doors)
            {
                var plate = door.worldBound;
                if (plate.xMin < bounds.xMin || plate.xMax > bounds.xMax ||
                    plate.yMin < bounds.yMin || plate.yMax > bounds.yMax ||
                    door.Query<Label>().ToList().Any(label => label.isElided) ||
                    door.Query(className: "rivalUnit").ToList().Any(tile =>
                        tile.worldBound.xMax > plate.xMax || tile.worldBound.yMax > plate.yMax))
                    throw new InvalidOperationException($"Débordement des portes en {Screen.width} × {Screen.height}.");
            }
        }

        private const int TimeoutSeconds = 15;

        // Une autre coroutine peut encore avancer si la fin de trame ne vient pas.
        private IEnumerator FrameTimeout(string step)
        {
            yield return new WaitForSecondsRealtime(TimeoutSeconds);
            Fail($"Fin de trame absente après {TimeoutSeconds} s ({step})");
        }

        // Les suffixes correspondent au rendu réel du lecteur lancé avec -autoshot.
        private IEnumerator ProgressionShots(Func<string, IEnumerator> capture)
        {
            bool small = !_mobile && Screen.width == 1280 && Screen.height == 720;
            var page = _session.Page;
            void Submit(string name)
            {
                var button = page.Q<Button>(name);
                button.Focus();
                using var submit = NavigationSubmitEvent.GetPooled();
                button.SendEvent(submit);
            }

            if (_mobile || small)
            {
                Camp(CampProfile.New(), CampPlace.Gate);
                yield return capture(_mobile ? "169-4-ui-lot4-portail-compact" : "169-4-ui-lot4-portail-solo-720");
            }
            var fresh = CampProfile.New();
            Camp(fresh, CampPlace.Gate);
            yield return null;
            yield return null;
            Submit("hero-1-6");
            yield return capture("169-4-ui-lot4-portail-heros-verrouille");
            if (fresh.Tree.Hero != 0) { Fail("Sélection d’un héros verrouillé"); yield break; }

            Submit("hero-1-4");
            yield return null;
            yield return null;
            if (fresh.Tree.Hero != 4 || page.focusController.focusedElement != page.Q<Button>("hero-1-4"))
                { Fail("Sélection ou focus du héros perdu après reconstruction"); yield break; }

            CampProfile Veteran()
            {
                var profile = CampProfile.New();
                profile.Archives = 80;
                profile.UnlockTier(1, 1);
                profile.UnlockTier(2, 2);
                profile.UnlockTier(3, 1);
                return profile;
            }
            if (small)
            {
                int font = _options.Font;
                try
                {
                    _options.Font = 125;
                    ApplyLocal();
                    Camp(Veteran(), CampPlace.Gate, duo: true);
                    yield return capture("169-4-ui-lot4-portail-duo-720");
                }
                finally { _options.Font = font; ApplyLocal(); }
            }
            Camp(Veteran(), startFeet: DomainPaths.Node((int)CampPlace.Chapel));
            yield return capture(_mobile ? "169-4-ui-lot4-domaine-tactile" : "169-4-ui-lot4-domaine-souris");
            if (small)
            {
                Camp(Veteran(), CampPlace.Tent);
                yield return capture("169-4-ui-lot4-arbre-talents-720");
            }
            Camp(Veteran(), CampPlace.Tent);
            yield return null;
            yield return null;
            page.Q<Button>("talent-2-1").Focus();
            yield return capture("169-4-ui-lot4-arbre-talents-apercu");
            var veteran = Veteran();
            Camp(veteran, CampPlace.Tent);
            yield return null;
            yield return null;
            int balance = veteran.Archives;
            Submit("resetTree");
            yield return capture("169-4-ui-lot4-arbre-confirmation-remboursement");
            _menuBack();
            if (veteran.Tree.Unlocked != 3 || balance != veteran.Archives || RelicModal != null)
                { Fail("Annulation du remboursement incorrecte"); yield break; }

            TextField Lobby()
            {
                OnlineMenu(false, Veteran());
                return page.Q<TextField>(className: "codeField");
            }
            if (small)
            {
                Lobby().value = "ab3k9z";
                yield return capture("169-4-ui-lot4-coop-salon-720");
            }
            var field = Lobby();
            field.value = "abc";
            yield return null;
            if (field.value != "ABC" || field.label != UiText.T("ui.online.code", 3) || page.Q<Button>("joinOnline").enabledSelf)
                { Fail("Saisie ou validation du code incomplet incorrecte"); yield break; }
            field.value = "ab3k9z";
            OnlineMessage(UiText.T("ui.online.joinError"));
            yield return capture("169-4-ui-lot4-coop-connexion-erreur");
            ShowRelayCode("B8Z2O0");
            yield return capture("169-4-ui-lot4-coop-attente-partenaire");
            ShowRelayCode("B8Z2O0");
            yield return null;
            Submit("copyCode");
            yield return capture("169-4-ui-lot4-coop-code-copie");
        }

        private void CheckProgressionShot(string name)
        {
            var page = _session.Page;
            if (name.Contains("portail-"))
            {
                var frame = page.Q(className: "campFrame");
                var start = frame.Q<Button>("depart");
                int seats = name.Contains("duo") ? 2 : 1;
                if (!start.enabledSelf || frame.Query<Button>(className: "primary").ToList().Count != 1 ||
                    frame.Query<Button>(className: "heroPick").ToList().Count != seats * (name.Contains("duo") ? 3 : Heroes.Count) ||
                    frame.Query<Button>(className: "heroPick").ToList().Count(b => b.ClassListContains("selected")) != seats ||
                    frame.Query<Label>(className: "heroSummary").ToList().Count != seats ||
                    frame.Q(className: "gateRules").resolvedStyle.display != DisplayStyle.None ||
                    name.Contains("verrouille") && !frame.Q<Label>(className: "heroReason").text.Contains(Heroes.Name(6)))
                    throw new InvalidOperationException("Sélection ou départ incomplet");
                CheckZonesWithin(frame.worldBound, new[] { frame.Q(className: "campHead"), frame.Q<ScrollView>(), frame.Q(className: "campFoot") });
                CheckWindowActions(frame, frame.Q<ScrollView>());
                if (frame.Q<ScrollView>().contentViewport.layout.height < 44 ||
                    frame.Query<Label>().ToList().Any(l => l.isElided) ||
                    !name.Contains("verrouille") && page.focusController.focusedElement != start)
                    throw new InvalidOperationException("Portail tronqué ou focus initial incorrect");
            }
            if (name.EndsWith("talents-apercu") &&
                (!page.Q<Button>("talent-2-1").ClassListContains("treePreview") ||
                 !page.Q<Button>("talent-2-2").ClassListContains("treeActive")))
                throw new InvalidOperationException("Aperçu confondu avec le talent équipé");
            if (name.EndsWith("remboursement") && (RelicModal?.Q<Label>("resetSummary") == null ||
                RelicModal.Q<Button>(className: "destructive") == null || page.enabledSelf))
                throw new InvalidOperationException("Confirmation de remboursement absente");
            if (name.Contains("coop-"))
            {
                var menu = page.Q(className: "onlineMenu");
                CheckWindowActions(menu, menu.GetFirstAncestorOfType<ScrollView>());
                if (name.EndsWith("salon-720") || name.EndsWith("connexion-erreur"))
                {
                    var code = menu.Q<TextField>(className: "codeField");
                    if (code?.value != "AB3K9Z" || code.label != UiText.T("ui.online.code", 6) ||
                        menu.Q<Button>("joinOnline")?.enabledSelf != true)
                        throw new InvalidOperationException($"Code ou validation incorrects dans {name} · {code?.value} · {code?.label}");
                    if (menu.Query<Button>(className: "heroPick").ToList().Count != Heroes.Count)
                        throw new InvalidOperationException($"Sélection de héros incomplète dans {name}");
                    if (_netStatus.text != (name.EndsWith("erreur") ? UiText.T("ui.online.joinError") : ""))
                        throw new InvalidOperationException($"Message du salon incorrect dans {name} · {_netStatus.text}");
                }
                else if (menu.Q<Label>(className: "hostCode")?.text != "B8Z2O0" ||
                    menu.Q<Button>("copyCode")?.text != UiText.T(name.EndsWith("copie") ? "ui.online.copied" : "ui.online.copy") ||
                    _netStatus.text != UiText.T("ui.online.wait"))
                    throw new InvalidOperationException("Code ou état d’attente incorrect");
            }
        }

        private IEnumerator WindowShots(Func<string, IEnumerator> capture)
        {
            int font = _options.Font;
            try
            {
                if (_mobile)
                {
                    OpenOptions(true, 2, expanded: true);
                    yield return capture("169-1-ui-lot1-options-compact");
                }
                else if (Screen.width == 1920 && Screen.height == 1080)
                {
                    TitleScreen.Show(this, savedPreview: false);
                    yield return capture("169-1-ui-lot1-titre-1080");
                }
                else if (Screen.width == 1280 && Screen.height == 720)
                {
                    TitleScreen.Show(this, savedPreview: true);
                    yield return capture("169-1-ui-lot1-titre-sauvegarde-720");
                    _options.Font = 125;
                    ApplyLocal();
                    TitleScreen.Show(this, savedPreview: true);
                    yield return capture("169-1-ui-lot1-titre-texte125-720");
                    OpenOptions(true, 2);
                    yield return capture("169-1-ui-lot1-options-jeu-720");
                    OpenOptions(true, 2, expanded: true);
                    yield return null;
                    yield return null;
                    var body = RelicModal.Q<ScrollView>(className: "optionsBody");
                    body.ScrollTo(body.contentContainer.Children().Last());
                    yield return capture("169-1-ui-lot1-options-jeu-bas-720");
                    OpenOptions(true, 3);
                    yield return capture("169-1-ui-lot1-options-accessibilite-125");
                }
            }
            finally
            {
                CloseRelic();
                _options.Font = font;
                ApplyLocal();
                Title();
            }
        }

        private IEnumerator CoopEncounterShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            var solo = _session.Run;
            CreateRun(ReferenceSeed, 2);
            var host = _session.Run;
            CreateRun(ReferenceSeed, 2);
            var guest = _session.Run;
            guest.Seat = 1;
            var (server, client) = MemoryLink.Pair();
            host.Link = new LockstepPeer(true, server, "shot", host.State.CatalogFingerprint, ReferenceSeed, host.Apply);
            guest.Link = new LockstepPeer(false, client, "shot", guest.State.CatalogFingerprint, 0, guest.Apply);
            guest.Link.Welcomed += (_, log) => guest.Link.Resume(log.Count);
            host.Link.Pump();
            guest.Link.Pump();
            host.Link.Pump();
            if (!guest.Link.Joined) throw new InvalidOperationException("Connexion simulée impossible.");
            guest.Link.Applied += OnNetApplied;
            foreach (var run in new[] { solo, host, guest })
            {
                _session.Run = run;
                bool CanContinue() => _session.Page.Query<Button>().ToList().Any(b =>
                    b.enabledInHierarchy && b.text == "Continuer");
                foreach (var visit in new[] { Visit.Mystery, Visit.Treasure, Visit.Merchant, Visit.Rest, Visit.Vigil, Visit.Offering })
                {
                    ShowVisit(visit, Me);
                    if (!CanContinue()) throw new InvalidOperationException($"{visit} vide sans sortie pour J{Me+1}");
                }
                for (int n = 1; n <= RunEngine.EncounterCount + 1; n++)
                {
                    State.Events.Pending = n;
                    OpenMystery();
                    if (!_session.Page.Query<Button>().ToList().Any(b => b.enabledInHierarchy &&
                        (b.text == "Continuer" || b.ClassListContains("illustrated"))))
                        throw new InvalidOperationException($"Rencontre {n} sans choix pour J{Me+1}");
                }
                if (!run.Remote) continue;
                State.Events.Pending = 4;
                OpenMystery();
                yield return capture(Me == 0 ? "194-hote" : "194-invite");
                var button = _session.Page.Query<Button>(className: "illustrated").ToList()
                    .First(b => b.enabledInHierarchy);
                button.Focus();
                using var submit = NavigationSubmitEvent.GetPooled();
                button.SendEvent(submit);
            }
            host.Link.Pump();
            guest.Link.Pump();
            if (State.Events.Pending != 0 || State.Events.Choices.Single().Second != 1 ||
                LockstepPeer.Checksum(State) != LockstepPeer.Checksum(host.State) ||
                !_session.Page.Query<Button>().ToList().Any(b => b.enabledInHierarchy && b.text == "Continuer"))
                throw new InvalidOperationException("Échiquier bloqué ou désynchronisé.");
            yield return capture("194-bilan");
            guest.Link.Applied -= OnNetApplied;
            guest.Link = null;
        }

        private IEnumerator Shots(string folder)
        {
            Boot("Autoshot / dossier");
            try
            {
                folder = Path.GetFullPath(folder);
                Directory.CreateDirectory(folder);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                Application.Quit(1);
                yield break;
            }
            IEnumerator Capture(string name)
            {
                Boot($"{name} / mise en page");
                var timeout = StartCoroutine(FrameTimeout(name));
                yield return null;
                Boot($"{name} / reprise de trame");
                if (_replay != null && !_continuous) { UpdateStrike(); _animate?.Invoke(); }
                Boot($"{name} / attente de fin de trame");
                yield return new WaitForEndOfFrame();
                StopCoroutine(timeout);
                Boot($"{name} / capture");
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    if (_shop?.panel != null) CheckPreparationLayout();
                    if (name.StartsWith("169-2-") || name is "145-boutique" or "182-plateau" or "190-plateau" or "183-banc") CheckShopLayout();
                    bool legendary = name is "183-combat" or "184-duo" or "184-placement-duo" or "184-combat-duo";
                    CheckUnitVisibility(name);
                    if (name.StartsWith("197-") && name != "197-mort") CheckMelee(name);
                    if (name.StartsWith("195-") && (_floors.generateVisualContent != null ||
                        _floors.Children().Any(c => !c.ClassListContains("terrainBand")) ||
                        _highlights.Children().Any(c => c.resolvedStyle.display != DisplayStyle.None)))
                        throw new InvalidOperationException($"{name} · Grille ou surbrillance visible en combat");
                    if (name == "192-corps") CheckBodies();
                    if (name is "182-plateau" or "190-plateau") CheckEnemyArea(name);
                    if (legendary || name is "182-plateau" or "183-banc") CheckLegendaryHeights(name);
                    if (legendary || name == "185-pieds-libres") CheckBareFeet(name);
                    if (name == "02g-synergies")
                    {
                        var first = SynergyView.Lines(Synergies, DeployedDefinitions(), RuneMembers()).First();
                        if (first.StonePoints > 0 && !_tip.Query<Label>().ToList().Any(l => l.text == first.Contribution))
                            throw new InvalidOperationException("Contribution des pierres absente.");
                    }
                    if (name.StartsWith("199-tutoriel-") && !_banner.Query<Label>().ToList().Any(l =>
                        !l.isElided && l.text.Contains(name.EndsWith("rangs") ? "portée" : "dalle") &&
                        l.worldBound.yMax <= _banner.worldBound.yMax + 1 &&
                        l.MeasureTextSize(l.text, l.contentRect.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined).y <=
                        l.MeasureTextSize("Ag\nAg", 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).y + 1))
                        throw new InvalidOperationException("Consigne hexagonale absente ou tronquée.");
                    if (name.EndsWith("tutoriel-premier-achat") && !_banner.Query<Label>().ToList()
                        .Any(l => !l.isElided && l.text.Contains(UiText.T(_mobile ? "tuto.touch.buy" : "tuto.01.buy"))))
                        throw new InvalidOperationException("Consigne du premier achat absente.");
                    if (name.EndsWith("budget-insuffisant") && (_purchase?.Q<Label>(className: "refusal") == null ||
                        _purchase.Q<Button>(className: "primary").enabledSelf))
                        throw new InvalidOperationException("Refus absent de l’aperçu.");
                    if (name.EndsWith("double-alerte") && (!RelicUnworn || FreePlaces <= 0 || Bench == 0 ||
                        _notice.text != ReadyWarning() || State.Phase != RunPhase.Preparation ||
                        !_notice.ClassListContains("warning")))
                        throw new InvalidOperationException("Confirmation commune absente.");
                    if (name.EndsWith("fusion-verrouillage") && !_offerCards.Any(c => c.ClassListContains("pinned") &&
                        c.ClassListContains("fusion")))
                        throw new InvalidOperationException("Fusion verrouillée absente.");
                    if (name.EndsWith("synergies-nombreuses") && (_familyRows.Count <= 7 ||
                        ((ScrollView)_synergyList).verticalScroller.highValue <= 0))
                        throw new InvalidOperationException("Le rail ne déborde pas.");
                    if (name.StartsWith("167-") || name == "04-combat") CheckQuietBoard(name);
                    if (name.StartsWith("174-") || name.StartsWith("175-")) CheckReadability(name);
                    if (name == "177-impact-local" && (_replay.Level != 1 ||
                        _stage.Q<Label>(className: "damage") == null || _stage.Q(className: "spark") != null))
                        throw new InvalidOperationException("Impact local absent ou surchargé");
                    if (name == "177-imminente-x2" && (!_imminent[0] ||
                        !_holdButtons[0].text.Contains("imminente") || !_holdButtons[0].ClassListContains("primary")))
                        throw new InvalidOperationException("Signal de retenue absent");
                    if (name == "177-liberee-x4" && (_replay.Level != 3 || !_replay.ReleaseThisStep ||
                        !_log.text.Contains("libérée") || !_holdButtons[0].text.Contains("Libérée") ||
                        _replay.ComboName == null || _ultimateNotice == null ||
                        !_ultimateNotice.Query<Label>().ToList().Any(l => l.text.Contains(_replay.ComboName))))
                        throw new InvalidOperationException("Accent de libération absent");
                    if (name == "177-voile-bas" && (!_audio.Danger || !_reduced ||
                        !_session.Page.Query<Label>().ToList().Any(l => l.text == "Voile bas · 1" && !l.isElided)))
                        throw new InvalidOperationException("Alerte du Voile absente en mouvement réduit");
                    if (name == "02h-frise-prevue" && _forecast.Q(className: "turn") == null)
                        throw new InvalidOperationException("Ordre déplié sans portrait");
                    if (name == "146-plateau") CheckRestingUnits();
                    if (name == "160-fusion-compteur" && !_shop.Query<Label>(className: "fusionCount")
                        .ToList().Any(l => l.text == UiText.T(_mobile ? "ui.shop.fusionShort" : "ui.shop.fusion", 3)))
                        throw new InvalidOperationException("Fusion à trois étoiles absente");
                    if (name == "160-carte-xp" && _mapOverlay.Q(className: "mapXp") == null)
                        throw new InvalidOperationException("Gain d’XP absent");
                    if (name == "147-focus")
                    {
                        var focused = _enemyTiles.Values.OfType<RuneSlot>()
                            .Single(t => t.panel.focusController.focusedElement == t);
                        if (!focused.TerrainBand.Focused || focused.RestIcons.resolvedStyle.opacity > 0)
                            throw new InvalidOperationException("Bande de terrain absente ou pastille encore visible au focus");
                    }
                    if (name == "146-glossaire" && (_definition.resolvedStyle.display == DisplayStyle.None ||
                        !_definition.text.Contains(UiText.T("glossary.Mana"))))
                        throw new InvalidOperationException("Infobulle du glossaire absente");
                    if (name == "17-menu") CheckMenuLayout();
                    if (name == "145-fiche" || name == "153-fiche" || name.EndsWith("fiche-unite-720"))
                    {
                        var buy = _tip.Q<Button>(className: "unitBuy");
                        var close = _tip.Q<Button>(className: "unitClose");
                        if (!_tipPinned || buy == null || close == null || buy.isElided || _tip.worldBound.height <= 0)
                            throw new InvalidOperationException("Fiche épinglée ou commandes manquantes");
                        string offer = Player.Offers.First(id => !string.IsNullOrEmpty(id));
                        int cost = _session.Run.Engine.UnitPrice(State, Player, offer);
                        if (_tip.Q<Label>(className: "reserveDetail")?.text.Contains(UiText.T("ui.shop.reserve", Remaining(offer))) != true ||
                            buy.text != (cost == 0 ? UiText.T("ui.shop.free") : UiText.T("ui.shop.buy", cost)) ||
                            close.layout.width < 44 || close.layout.height < 44)
                            throw new InvalidOperationException("Réserve, prix de fiche ou fermeture incorrects");
                        if (name == "153-fiche" && (_tip.Q(className: "familyChip")?.Q<Image>() == null ||
                            _tip.Q(className: "comboChip")?.Query<Image>().ToList().Count != 2))
                            throw new InvalidOperationException("Icônes de famille ou de combinaison absentes");
                        CheckZones(_tip);
                        CheckZonesWithin(_tip.worldBound, new VisualElement[] { buy, close });
                    }
                    if (name == "153-bestiaire" && !_session.Page.Query<Button>(className: "archiveCard")
                        .ToList().Any(b => !b.enabledSelf))
                        throw new InvalidOperationException("Silhouettes absentes du Bestiaire");
                    if (name == "153-bestiaire-detail" && (_session.Page.Q<Image>(className: "archivePortrait")?.image == null ||
                        _session.Page.Q<Label>(className: "archiveStory")?.text != UiText.Story(Heroes.Id(0), "bio")))
                        throw new InvalidOperationException("Portrait ou chronique absent du Bestiaire");
                    if (name == "01-titre" || name.StartsWith("169-1-ui-lot1-titre")) CheckTitleLayout(name);
                    if (name.StartsWith("139-") || name.StartsWith("169-1-ui-lot1-options")) CheckOptionsLayout(name);
                    if (name.StartsWith("169-4-")) CheckProgressionShot(name);
                    if (name.StartsWith("169-4-ui-lot4-domaine-") || name is "34a-campement-base" or "34b-campement-ameliore" or "34e-domaine-marche" or "157-domaine-badges")
                    {
                        var destinations = _session.Page.Query<Button>(className: "destination").ToList();
                        if (destinations.Count != DomainPaths.DoorCount || destinations.Any(b => b.worldBound.height < 44 || b.worldBound.width < 44))
                            throw new InvalidOperationException("Destination absente ou trop petite");
                        CheckZones(destinations.ToArray());
                        var bar = _session.Page.Q(className: "campBar");
                        var help = _session.Page.Q<Label>(className: "domainHelp");
                        var exit = _session.Page.Q<Button>(className: "campExit");
                        CheckZones(bar, help, exit, _session.Page.Q(className: "archiveChip"));
                        if (name.StartsWith("169-4-") && (help.text != UiText.T(_mobile ? "ui.domain.touch" : "ui.domain.mouse") ||
                            !_session.Page.Q<Label>(className: "doorPrompt").text.Contains(UiText.T("ui.domain.site1"))))
                            throw new InvalidOperationException("Aide ou aperçu du bâtiment absent");
                        var signs = _session.Page.Query<Label>(className: "domainSign").ToList();
                        foreach (var sign in signs.Concat(_session.Page.Query<Label>(className: "domainBadge").ToList()))
                            if (sign.resolvedStyle.display != DisplayStyle.None && sign.worldBound.Overlaps(bar.worldBound))
                                throw new InvalidOperationException("Enseigne masquée par le bandeau");
                        if (signs.Count != DomainPaths.DoorCount || signs.Any(s => s.isElided))
                            throw new InvalidOperationException("Panonceaux absents ou tronqués");
                        if (bar.Query<Label>().ToList().Any(l => l.isElided) || help.isElided || exit.isElided)
                            throw new InvalidOperationException("Texte du domaine tronqué");
                        var hero = _session.Page.Q<Image>(className: "domainHero");
                        if (hero?.image == null)
                            throw new InvalidOperationException("Sprite d’Aurun absent dans le Domaine");
                        if (name == "157-domaine-badges")
                        {
                            var visibleBadges = _session.Page.Query<Label>(className: "domainBadge").ToList()
                                .Where(b => b.resolvedStyle.display != DisplayStyle.None).ToList();
                            if (visibleBadges.Count < 3 || visibleBadges.Any(b => b.isElided || b.worldBound.width <= 0))
                                throw new InvalidOperationException($"Badges du Domaine absents ou tronqués ({visibleBadges.Count})");
                        }
                        if (name == "34e-domaine-marche")
                        {
                            var prompt = _session.Page.Q<Label>(className: "doorPrompt");
                            if (prompt == null || prompt.resolvedStyle.display == DisplayStyle.None ||
                                !prompt.text.Contains(UiText.T("ui.domain.site4")) || prompt.isElided)
                                throw new InvalidOperationException("Libellé « Entrer » absent ou tronqué dans le Domaine");
                        }
                    }
                    if (name == "04f-effets")
                    {
                        var effectIcons = _stage.Query<Image>(className: "effectIcon").ToList();
                        if (effectIcons.Count == 0 || effectIcons.Any(i => i.image == null))
                            throw new InvalidOperationException("Icônes d’effets sur la durée absentes sur les unités");
                    }
                    if (name == "167-fiche-clic-droit" || !_mobile && name is "03b-bulle-allie" or "03c-bulle-ennemi" or "04g-bulle-combat")
                    {
                        if (!UnitBubbleOpen)
                            throw new InvalidOperationException("Bulle de clic droit absente");
                        CheckZones(_unitBubble);
                        var details = _unitBubble.Q<Button>(className: "unitBubbleDetails");
                        if (details == null || details.isElided ||
                            _unitBubble.Query<Label>().ToList().Any(l => l.isElided))
                            throw new InvalidOperationException("Bulle de clic droit incomplète ou tronquée");
                        if (name == "04g-bulle-combat" &&
                            _unitBubble.Query<Image>(className: "effectIcon").ToList().Count == 0)
                            throw new InvalidOperationException("Icônes d’effets absentes dans la bulle de combat");
                    }
                    if (name == "02m-nouveau-bandeau")
                    {
                        if (_discoveryBanner == null || _discoveryBanner.panel == null)
                            throw new InvalidOperationException("Bandeau « Nouveau » absent");
                        CheckZones(_discoveryBanner, _banner, _forecast, _menuButton.parent, _rival, _synergyList, _reserve, _shop, _guide);
                        var close = _discoveryBanner.Q<Button>(className: "discoveryClose");
                        if (close == null || close.isElided || close.worldBound.width < 43.9f || close.worldBound.height < 43.9f ||
                            _discoveryBanner.Query<Label>().ToList().Any(l => l.isElided) ||
                            _discoveryBanner.Q<Label>(className: "discoveryTag")?.text != DiscoveryBanners.TagLabel)
                            throw new InvalidOperationException("Bandeau « Nouveau » tronqué ou incomplet");
                    }
                    if (name == "156-resultat-recap" || name.StartsWith("169-3-ui-lot3-resultat-"))
                    {
                        var rows = _session.Page.Query(className: "reportRow").ToList();
                        if (rows.Count != _session.Run.Combat.Units.Count(u => u.Side == CombatSide.Player) ||
                            rows.Any(r => r.Query(className: "reportFill").ToList().Count != 3) ||
                            !_session.Page.Query<Button>().ToList().Any(b => b.text == UiText.T("ui.combat.journal")))
                            throw new InvalidOperationException("Récapitulatif incomplet");
                    }
                    if (name == "156-fin-domaine" && !_session.Page.Query<Button>().ToList()
                        .Any(b => b.text == UiText.T("ui.end.domain") && b.ClassListContains("primary")))
                        throw new InvalidOperationException("Accès au Domaine absent");
                    if (name == "156-code-coop" && (_session.Page.Q<Label>(className: "hostCode")?.text != "B8Z2O0" ||
                        !_session.Page.Query<Button>().ToList().Any(b => b.text == UiText.T("ui.online.copy"))))
                        throw new InvalidOperationException("Code ou copie absents");
                    if (name == "164-coup-critique" && _session.Page.Q<Label>(className: "critical") == null)
                        throw new InvalidOperationException("Chiffre critique absent");
                    if (name == "164-fusion-celebree" && _fusionOverlay?.Q(className: "fusionBanner") == null)
                        throw new InvalidOperationException("Célébration absente");
                    if (name == "178-vitesse-conservee" && (_speed != 4 ||
                        _speeds.Q<Button>(className: "current")?.userData is not 4))
                        throw new InvalidOperationException("Vitesse ×4 oubliée.");
                    if (name.StartsWith("178-bilan-") && (_session.Page.Q("expeditionReport") == null ||
                        _session.Page.Q(className: "veilChart")?.worldBound.width < 100 || State.History.Hardest.Count() != 3))
                        throw new InvalidOperationException("Souvenirs de partie incomplets.");
                    bool ending = name.StartsWith("178-bilan-") || name is "06-fin" or "163-fin-demo" or "164-victoire" or "169-3-ui-lot3-victoire-demo";
                    if (ending || name.StartsWith("169-3-ui-lot3-resultat-"))
                    {
                        var primary = _session.Page.Q<Button>(className: "primary");
                        var focus = ending && _mobile ? _session.Page.Q<Button>(className: "scoreToggle") : primary;
                        if (primary == null || focus == null || primary.focusController.focusedElement != focus ||
                            primary.isElided || primary.worldBound.height < 43.9f)
                            throw new InvalidOperationException("Continuation inaccessible ou sans focus.");
                    }
                    // Plateau place les cases sous _stage, frère de _field qui sert au cadrage.
                    if (name.StartsWith("169-3-ui-lot3-combat-dense"))
                    {
                        var bars = _stage.Query(className: "overhead").ToList();
                        if (bars.Count < 6 || bars.Any(b => b.Q(className: "hpTrack").worldBound.height < 7))
                            throw new InvalidOperationException("Jauges absentes ou trop fines.");
                        CheckZones(bars.Select(b => b.Q(className: "hpTrack")).ToArray());
                    }
                    if (name.EndsWith("combat-ultime") && (_stage.Q(className: "castSource") == null ||
                        _stage.Q(className: "castTarget") == null))
                        throw new InvalidOperationException("Lanceur ou cible sans repère.");
                    if (name.StartsWith("169-3-ui-lot3-recompense-") &&
                        (RelicModal.Q<Label>(className: "lootStep")?.text != UiText.T("ui.loot.next") ||
                         RelicModal.Q(className: "bearers").childCount != Player.Units.Count ||
                         RelicModal.Query<Button>().ToList().Any(b => b.isElided)))
                        throw new InvalidOperationException("Étape de butin incomplète.");
                    if (ending || name.StartsWith("169-4-ui-lot4-arbre-talents") || name is "34-campement" or "34c-arbre" or "165-arbre-talents" or "34d-menace" || name.StartsWith("137-") || name.StartsWith("138-portail") || name.StartsWith("138-arbre-"))
                    {
                        var panel = _session.Page.Q(className: ending ? "ending" : "campDrawer");
                        if (panel == null || ending &&
                            (panel.Q<Label>("campReceipt")?.text.Contains($"+{new RunScore(State).Archives} Archives") != true ||
                             panel.Query<VisualElement>(className: "scoreLine").ToList().Count != 7 ||
                             panel.Q("scoreDetails")?.resolvedStyle.display != DisplayStyle.None ||
                             panel.Q<Label>("scoreTotal") == null || panel.Q<Label>(className: "scoreTip") == null))
                            throw new InvalidOperationException("Bilan du Domaine absent");
                        var buttons = panel.contentContainer.Query<Button>().ToList();
                        if (name == "138-portail" && !_mobile &&
                            panel.Query<Image>(className: "heroPortrait").ToList().Count != 3)
                            throw new InvalidOperationException("Portraits incomplets au Portail");
                        if (ending && _mobile)
                        {
                            var viewport = panel.GetFirstAncestorOfType<ScrollView>();
                            CheckZones(viewport);
                            CheckWindowActions(panel, viewport);
                            CheckZones(panel.Q(className: "endTitle"), panel.Q(className: "veilChart"));
                        }
                        else CheckZones(panel);
                        if (panel is ScrollView scroll)
                        {
                            CheckWindowActions(panel, scroll);
                            CheckZonesWithin(scroll.contentContainer.worldBound, buttons.ToArray());
                        }
                        else if (!_mobile) CheckZones(buttons.ToArray());
                        if (buttons.Any(b => b.isElided || b.worldBound.height < 43.9f ||
                                b.worldBound.width < 43.9f || b.worldBound.xMin < panel.worldBound.xMin - 1 ||
                                b.worldBound.xMax > panel.worldBound.xMax + 1) ||
                            panel.Query<Label>().ToList().Any(l => l.isElided))
                            throw new InvalidOperationException("Domaine tronqué ou bouton trop petit");
                        if (name.StartsWith("169-4-ui-lot4-arbre-talents") || name == "165-arbre-talents" || name == "34c-arbre" || name.StartsWith("137-arbre-") || name.StartsWith("138-arbre-"))
                        {
                            CheckZones(panel, _session.Page.Q(className: "treeHint"));
                            if (panel.Query<Image>(className: "talentArt").ToList().Count(i => i.image != null) != 8)
                                throw new InvalidOperationException("Icônes de talents incomplètes");
                            var tiers = panel.Query<VisualElement>(className: "treeTier").ToList();
                            if (tiers.Count != HeroTree.TierCount)
                                throw new InvalidOperationException("Quatre paliers attendus dans la Salle d’armes");
                            int activeTotal = 0;
                            foreach (var tierRow in tiers)
                            {
                                var opts = tierRow.Query<Button>(className: "treeOption").ToList();
                                if (opts.Count != HeroTree.OptionsPerTier)
                                    throw new InvalidOperationException("Deux options attendues par palier");
                                if (opts[0].worldBound.xMax > opts[1].worldBound.xMin + 1)
                                    throw new InvalidOperationException("Options de palier non disposées côte à côte");
                                int activeInTier = opts.Count(b => b.ClassListContains("treeActive"));
                                if (activeInTier > 1)
                                    throw new InvalidOperationException("Plusieurs options actives sur un même palier");
                                activeTotal += activeInTier;
                            }
                            if (activeTotal == 0)
                                throw new InvalidOperationException("Aucune option active surlignée dans la Salle d’armes");
                        }
                    }
                    if (name.StartsWith("214-") || name is "03-placement" or "04-combat" or "156-combat-terrain" or "31a-frise-contres")
                    {
                        var bands = _floors.Query<VisualElement>(className: "terrainBand").ToList();
                        CheckZones(bands.ToArray());
                        if (bands.Count < 2 || bands.Count != _terrain.Count ||
                            bands.Select(b => ((TerrainCell)b.userData).Side).Distinct().Count() != 2 ||
                            bands.Any(b => b is not GroundMark mark || mark.Floor == null || b.worldBound.height <= 0 ||
                                b.worldBound.height >= b.worldBound.width || b.childCount != 0) ||
                            _stage.Q(className: "terrainFoot") != null || _stage.Q(className: "enemyTerrainIcon") != null ||
                            _stage.IndexOf(_floors) >= _stage.IndexOf(_highlights) ||
                            !_stage.Children().Any(c => c.ClassListContains("arena") || c.ClassListContains("allies")) ||
                            _stage.Children().Where(c => c.ClassListContains("arena") || c.ClassListContains("allies") ||
                                c.ClassListContains("preview")).Any(c => _stage.IndexOf(c) <= _stage.IndexOf(_highlights)))
                            throw new InvalidOperationException("Marques de terrain absentes ou incomplètes");
                    }
                    if (name == "31b-terrain")
                    {
                        CheckZones(_tip);
                        if (_tip.Q<Image>(className: "terrainTipIcon")?.image == null ||
                            _tip.worldBound.width <= 0 || _tip.Query<Label>().ToList().Any(l => l.isElided))
                            throw new InvalidOperationException("Infobulle de terrain absente ou tronquée");
                    }
                    if (name == "31a-frise-contres")
                    {
                        var warning = _forecast.Q<Button>(className: "counterAlert");
                        if (warning == null || warning.isElided || warning.worldBound.height < 44 ||
                            warning.worldBound.xMax > _forecast.worldBound.xMax + 1)
                            throw new InvalidOperationException("Annonce de contre hors frise");
                    }
                    if (name == "157-heros-niveau")
                    {
                        var level = _session.Page.Q<Label>(className: "heroLevel");
                        var bar = _session.Page.Q(className: "heroFill");
                        if (level == null || level.isElided || !level.text.Contains(UiText.T("ui.hero.level", 3)) ||
                            bar == null || bar.worldBound.width <= 0 ||
                            Mathf.Abs(bar.worldBound.width * 2 - bar.parent.worldBound.width) > 2)
                            throw new InvalidOperationException("Niveau ou progression du héros illisible");
                    }
                    if (name == "157-eveil-3etoiles")
                    {
                        if (_awakeningOverlay == null)
                            throw new InvalidOperationException("Fenêtre d’Éveil absente pour 157-eveil-3etoiles");
                        var labels = _awakeningOverlay.Query<Label>().ToList();
                        if (labels.Any(l => l.isElided) ||
                            !labels.Any(l => l.text?.Contains("Volée de chasse") == true) ||
                            !labels.Any(l => l.text?.Contains("Piste de sang") == true))
                            throw new InvalidOperationException("Éveils propres de Rayât absents ou tronqués");
                    }
                    if (name is "135a-offrande-seuil" or "136a-tresor-choix3" or "136b-marchand-3offres" or "157-offres-cartes")
                    {
                        var modal = _session.Page.Q(className: "encounter");
                        if (modal == null)
                            throw new InvalidOperationException($"Fenêtre absente pour {name}");
                        var cards = modal.Query<Button>(className: "relicCard").ToList();
                        if (cards.Count != 3)
                            throw new InvalidOperationException($"Trois cartes attendues pour {name}, obtenu {cards.Count}");
                        if (name == "135a-offrande-seuil")
                        {
                            var relicIcons = modal.Query<Image>(className: "relicIcon").ToList();
                            if (relicIcons.Count == 0 || relicIcons.Any(i => i.image == null))
                                throw new InvalidOperationException("Icônes de reliques absentes dans l’Offrande du Seuil");
                        }
                        if (name is "136b-marchand-3offres" or "157-offres-cartes")
                        {
                            var prices = modal.Query<Label>(className: "merchantPrice").ToList();
                            if (prices.Count != 3)
                                throw new InvalidOperationException($"Trois prix attendus chez le Marchand, obtenu {prices.Count}");
                        }
                        if (!_mobile)
                        {
                            if (cards[0].worldBound.xMax > cards[1].worldBound.xMin + 1 ||
                                cards[1].worldBound.xMax > cards[2].worldBound.xMin + 1)
                                throw new InvalidOperationException($"Les 3 cartes doivent être côte à côte en paysage PC ({name})");
                            var viewport = modal.Q<ScrollView>().contentViewport;
                            CheckZonesWithin(viewport.worldBound, modal.Query<Button>(className: "eventChoice").ToList().ToArray());
                        }
                        else if (_mobile)
                        {
                            if (cards[0].worldBound.yMax > cards[1].worldBound.yMin + 1)
                                throw new InvalidOperationException($"Liste verticale attendue sur mobile ({name})");
                        }
                    }
                    if (name is "135b-reliques-hud" or "136c-reliques-icones-hud")
                    {
                        // Une seule pastille (avec ×N au-delà d'une relique) pour ne pas chevaucher la frise.
                        if (_expeditionHud.childCount != 1)
                            throw new InvalidOperationException($"Reliques dans le bandeau : attendu 1 pastille, obtenu {_expeditionHud.childCount}");
                        if (name == "136c-reliques-icones-hud" && _expeditionHud.Q<Label>(className: "expeditionCount") == null)
                            throw new InvalidOperationException("Compteur ×N des reliques absent du bandeau");
                        var relicIcons = _expeditionHud.Query<Image>(className: "relicIcon").ToList();
                        if (relicIcons.Count != 1 || relicIcons.Any(i => i.image == null))
                            throw new InvalidOperationException($"Vraies icônes de reliques absentes du bandeau ({name})");
                        if (!_mobile && _expeditionHud.worldBound.xMin < _forecast.worldBound.xMax - 1)
                            throw new InvalidOperationException($"Bandeau de reliques chevauche la frise ({name})");
                    }
                    if (name == "135c-reliques-domaine")
                    {
                        var labels = _session.Page.Query<Label>().ToList();
                        if (!labels.Any(l => l.text?.Contains("connue") == true) ||
                            !labels.Any(l => l.text?.Contains("Menace 2") == true))
                            throw new InvalidOperationException("Reliques connues ou conditions de déblocage absentes");
                    }
                    if (name is "30-pactes" or "31-contres")
                    {
                        var cards = RelicModal.Query<Button>().ToList();
                        if (cards.Count != (name == "31-contres" ? 1 : 3) ||
                            cards.Any(b => b.worldBound.width < 44 || b.worldBound.height < 44 || b.isElided) ||
                            RelicModal.Query<Label>().ToList().Any(l => l.isElided))
                            throw new InvalidOperationException("Offrande, pactes ou contres tronqués");
                        if (!_mobile) CheckZones(cards.ToArray());
                    }
                    // #138 : la vente n'ouvre l'aperçu d'équipe que si elle change une synergie ; seule la jonction l'exige.
                    if (name == "18-jonction" || name == "19-vente-duo" && _session.Page.parent.Q(className: "teamPreview") != null)
                    {
                        var preview = _session.Page.parent.Q(className: "teamPreview");
                        if (preview == null) throw new InvalidOperationException("Aperçu duo absent");
                        CheckZones(preview);
                        var list = preview.Q(className: "teamChanges");
                        CheckZones(list, preview.Q(className: "sellButtons"));
                        var lines = list.Query<Label>().ToList();
                        if (lines.Count <= 4 && (list is ScrollView || lines.Any(l => l.isElided ||
                            l.worldBound.yMax > list.worldBound.yMax + 1)))
                            throw new InvalidOperationException("Aperçu court tronqué ou défilant");
                        if (lines.Any(l => l.text.Contains("#") || l.text.Contains("J1 ") || l.text.Contains("J2 ")))
                            throw new InvalidOperationException("Identifiant technique dans l’aperçu");
                        var actions = preview.Query<Button>().ToList();
                        if (actions.Count != 2 || actions.Any(b => b.worldBound.yMax > preview.worldBound.yMax + 1 ||
                            b.worldBound.height < 43.9f || b.isElided))
                            throw new InvalidOperationException("Confirmation duo tronquée");
                        CheckZones(actions.ToArray());
                    }
                    if (name == "20-relais" || name == "21-offre-relais")
                    {
                        var panel = _session.Page.parent.Q(className: "relayPanel");
                        if (panel == null) throw new InvalidOperationException("Relais absent");
                        CheckZones(panel);
                        var actions = panel.Query<Button>().ToList();
                        if (actions.Count != (name == "20-relais" ? 6 : 2) ||
                            actions.Any(b => b.worldBound.height < 43.9f || b.worldBound.width < 43.9f ||
                                b.worldBound.yMax > panel.worldBound.yMax + 1 || b.isElided) ||
                            panel.Query<Label>().ToList().Any(l => l.isElided))
                            throw new InvalidOperationException("Relais tronqué");
                        CheckZones(actions.ToArray());
                    }
                    if (_replay != null) CheckCombatLayout();
                    if (_mobile)
                        foreach (var button in _session.Page.parent.Query<Button>().ToList())
                        {
                            if (!button.ClassListContains("action") && !button.ClassListContains("hudButton") &&
                                !button.ClassListContains("door")) continue;
                            var rect = button.worldBound;
                            if (rect.width > 0 && rect.height > 0 && (rect.width < 35.9f || rect.height < 35.9f))
                                throw new InvalidOperationException($"Cible tactile trop petite : {button} {rect}");
                        }
                    if (_mapOverlay != null) CheckMapLayout();
                    if (name is "13-portes" or "169-3-ui-lot3-portes-selection") CheckDoorLayout();
                    var encounter = _session.Page.Q(className: "encounter");
                    if (name.StartsWith("149-") && encounter == null)
                        throw new InvalidOperationException("Mini-scène absente");
                    if (encounter != null)
                    {
                        CheckZones(encounter);
                        var expected = name switch
                        {
                            "149-scene-taverne" or "148-taverne-etoiles" or "149-scene-repos" => RoomKind.Rest,
                            "149-scene-marchand" or "148-marchand-relique" or "136b-marchand-3offres" or "157-offres-cartes" => RoomKind.Merchant,
                            "135a-offrande-seuil" or "136a-tresor-choix3" => RoomKind.Treasure,
                            _ => RoomKind.Mystery
                        };
                        var art = encounter.Q(className: "roomScene")?.style.backgroundImage.value.texture;
                        if (art == null || art != ManorPlan.Scene(expected) || _guide?.panel != null ||
                            _shop?.panel != null || _allies?.panel != null || _enemies?.panel != null)
                            throw new InvalidOperationException("Illustration absente ou plateau encore monté · " + name);
                        var choices = encounter.Query<Button>(className: "eventChoice").ToList().ToArray();
                        if (!_mobile && name.StartsWith("149-scene-"))
                        {
                            var viewport = encounter.Q<ScrollView>().contentViewport;
                            CheckZones(viewport);
                            CheckZonesWithin(viewport.worldBound, choices);
                        }
                        if (encounter.Query<Label>().ToList().Any(l => l.isElided) ||
                            choices.Any(b => b.isElided || b.worldBound.height < 44))
                            throw new InvalidOperationException("Texte tronqué · " + name);
                        if (name is "32-pnj" or "33-secret")
                        {
                            var labels = encounter.Query<Button>().ToList().Select(b => b.text).ToArray();
                            if (!labels.Any(x => x.Contains("flou")) ||
                                !labels.Any(x => x.Contains(name == "32-pnj" ? "???" : "lueurs pour toi")))
                                throw new InvalidOperationException("Indice de rencontre absent");
                        }
                        if (encounter.Query<Button>().ToList().Any(b => b.isElided || b.worldBound.height < 43.9f) ||
                            encounter.Query<Label>().ToList().Any(l => l.isElided))
                            throw new InvalidOperationException("Rencontre tronquée");
                    }
                    if (name == "160-carte-xp" || name == "156-carte-types" || name.StartsWith("132-") || name.StartsWith("128-") || name == "22-carte" || name == "22b-deplacement" || name == "22c-itineraire" || name == "23-veto" || name == "29-double-suite")
                    {
                        var graph = _mapOverlay.Q(className: "mapGraph");
                        var rooms = _mapOverlay.Query(className: "mapRoom").ToList();
                        var cut = _mapOverlay.Query<Button>().ToList().Where(b => b.resolvedStyle.display != DisplayStyle.None).Where(b =>
                                b.isElided || b.worldBound.height < 43.9f || b.worldBound.width < 43.9f)
                            .Select(b => $"bouton « {b.text} » {b.worldBound}")
                            .Concat(_mapOverlay.Query<Label>().ToList().Where(l => l.isElided).Select(l => $"texte « {l.text} » {l.worldBound}"))
                            .ToList();
                        if (rooms.Count == 0 || cut.Count > 0)
                            throw new InvalidOperationException($"Carte tronquée ({name}) : {string.Join(" ; ", cut)}");
                        CheckZonesWithin(graph.worldBound, rooms.ToArray());
                        var pawn = _mapOverlay.Q(className: "mapPawn");
                        if (pawn.resolvedStyle.backgroundImage.texture == null ||
                            graph.resolvedStyle.backgroundImage.texture == null ||
                            rooms.Any(r => r.Q(className: "mapArt")?.resolvedStyle.backgroundImage.texture == null))
                            throw new InvalidOperationException("Illustration de carte absente");
                        if (name.StartsWith("132-"))
                        {
                            float minW = rooms.Min(r => r.worldBound.width);
                            float maxW = rooms.Max(r => r.worldBound.width);
                            if (maxW - minW < 30f || graph.Query(className: "planDoor").ToList().Count < rooms.Count ||
                                graph.Query(className: "mapRoundEdge").ToList().Count < 7)
                                throw new InvalidOperationException($"Plan organique incomplet ({name})");
                        }
                        if (name == "22-carte" || name == "22b-deplacement")
                        {
                            var map = _session.Run.Engine.Map(State);
                            var targetCol = map[State.Round + 1];
                            var layout = ManorPlan.Build(map, targetCol.Act);
                            var pt = layout.SamplePawnPath(targetCol.Local - 2, State.CurrentRoom, targetCol.Local - 1,
                                State.Rival.Votes[0], name == "22-carte" ? 0f : 0.5f);
                            var expected = graph.LocalToWorld(new Vector2(pt.X * graph.layout.width, pt.Y * graph.layout.height));
                            if (Vector2.Distance(pawn.worldBound.center, expected) > 3)
                                throw new InvalidOperationException("Pion hors trajet");
                        }
                    }
                    Boot($"{name} / écriture");
                    if (name.StartsWith("193-", StringComparison.Ordinal) || name == "192-corps" || name.StartsWith("190-", StringComparison.Ordinal) || name.StartsWith("187-", StringComparison.Ordinal) || name.StartsWith("186-", StringComparison.Ordinal) || name.StartsWith("179-", StringComparison.Ordinal) || name.StartsWith("182-", StringComparison.Ordinal) ||
                        name.StartsWith("183-", StringComparison.Ordinal) || name.StartsWith("184-", StringComparison.Ordinal))
                        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), texture.EncodeToJPG(93));
                    else
                        File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
                    Boot($"{name} / enregistré");
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error);
                    Application.Quit(1);
                }
                finally { Destroy(texture); }
                // Ne pas reconstruire la page depuis la phase de rendu de WaitForEndOfFrame.
                yield return null;
            }

            // Le fondu du splash est composé après l'UI, même en fin de trame.
            Boot("Attente de SplashScreen.isFinished");
            double deadline = Time.realtimeSinceStartupAsDouble + TimeoutSeconds;
            while (!UnityEngine.Rendering.SplashScreen.isFinished)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                {
                    Fail($"SplashScreen toujours actif après {TimeoutSeconds} s");
                    yield break;
                }
                yield return null;
            }
            Boot("SplashScreen terminé");
            yield return Capture("01-titre");
            yield return PlateShots(Capture);
            foreach (int round in new[] { 1, 8, 15 })
            {
                CreateRun(ReferenceSeed);
                var engine = Data.PrototypeManor.CreateEngine(_database, 22, hero: 0);
                _session.Run = new SoloRun(engine, ReferenceSeed, _ => new[]
                {
                    new RunEnemy(new UnitPlacement(DataFor("brok").ToDefinition(), CombatSide.Enemy, BoardRow.Front, 2), 1)
                });
                State.Round = round;
                State.Route = new string('0', round);
                _lesson = Lesson.Off;
                PrepareAt(CurrentScene);
                _livingShot = true;
                Send(Command.Ready(0, State.Round));
                _livingShot = false;
                yield return Capture($"214-terrains-{_scene.ToString().ToLowerInvariant()}");
                Title();
            }
            yield return HexTerrainShots(Capture);
            yield return LivingShots(Capture);
            yield return DuelShots(Capture);
            yield return CoopEncounterShots(Capture);
            yield return LegendaryShots(Capture);
            yield return LegendaryPlateau(Capture, "186-", "mere-braisiere", "virecric", "mechambre");
            yield return LegendaryPlateau(Capture, "187-", "sourdent", "enversiere");
            yield return LegendaryPlateau(Capture, "188-", "nerath", "ryujin", "eldrichter");
            yield return LegendaryPlateau(Capture, "190-", "primas", "gileon", "kelemis");
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Player.Rank = 6;
            GiveUnit("thierry", false, BoardRow.Front, 1);
            GiveUnit("primas", false, BoardRow.Front, 2);
            GiveUnit("kelemis", false, BoardRow.Front, 3);
            GiveUnit("gileon", false, BoardRow.Back, 1);
            GiveUnit("herdoick", false, BoardRow.Back, 2);
            GiveUnit("tavernier", false, BoardRow.Back, 3);
            GiveUnit("elise", false, BoardRow.Back, 4);
            Prepare();
            yield return Capture("192-corps");
            Title();
            yield return OathShots(Capture);
            yield return RosterShots(Capture);
            yield return WindowShots(Capture);
            yield return ProgressionShots(Capture);
            yield return SpeedShot(Capture);
            yield return DemoEndShot(Capture);
            if (ExpeditionRounds == 14)
            {
                Application.Quit();
                yield break;
            }
            CreateRun(ReferenceSeed);
            Title();
            string[] tabs = { "son", "video", "jeu", "accessibilite", "donnees" };
            for (int i = 0; i < tabs.Length; i++)
            {
                OpenOptions(true, i);
                yield return Capture("139-" + tabs[i]);
            }
            OpenOptions(true, 4, resetShot: true);
            yield return Capture("139-confirmation");
            CloseRelic();
            OnlineMenu();
            _session.Page.Q<TextField>(className: "codeField").value = "ab3k9z";
            yield return Capture("01a-jonction");
            ShowRelayCode("B8Z2O0");
            yield return Capture("156-code-coop");
            CreateRun(ReferenceSeed, pactShot: true);
            Prepare();
            yield return Capture("30-pactes");
            CloseRelic();
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Buy;
            Prepare();
            yield return Capture("02a-peikko");
            yield return Capture("169-2-ui-lot2-tutoriel-premier-achat");
            GiveUnit("brok", false, BoardRow.Front, 2);
            _lesson = Lesson.Ranks;
            Prepare();
            yield return Capture("199-tutoriel-rangs");
            _lesson = Lesson.Preview;
            Prepare();
            yield return Capture("199-tutoriel-apercu");
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Prepare();
            yield return Capture("02-preparation");
            if (_mobile) yield return Capture("169-2-ui-lot2-boutique-compact");
            else if (Screen.width == 1920 && Screen.height == 1080)
                yield return Capture("169-2-ui-lot2-preparation-initiale-1080");
            else if (Screen.width == 1280 && Screen.height == 720)
            {
                yield return Capture("169-2-ui-lot2-preparation-initiale-720");
                _showOffer();
                yield return Capture("169-2-ui-lot2-fiche-unite-720");
                HideTip();
            }
            int budget = Player.Lueurs;
            Player.Lueurs = 0;
            RefreshPreparation(true);
            yield return null;
            _previewOffer();
            yield return Capture("169-2-ui-lot2-boutique-budget-insuffisant");
            Player.Lueurs = budget;
            GiveUnit("brok", true, BoardRow.Front, 0);
            var relic = new ItemInstance { InstanceId = State.NextItemId++, Id = "razolnilas" };
            Player.Chest.Add(relic);
            RefreshPreparation(true);
            PressReady();
            yield return Capture("169-2-ui-lot2-confirmation-combat-double-alerte");
            PressReady();
            if (_replay == null) { Fail("Deuxième appui sans combat"); yield break; }
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Prepare();
            for (int column = 0; column < RunEngine.ColumnsPerPlayer; column++)
                foreach (var rank in new[] { BoardRow.Front, BoardRow.Back })
                    if (!Player.Units.Any(u => !u.OnBench && u.Column == column && u.Row == rank))
                        GiveUnit(rank == BoardRow.Front ? "brok" : "dagslys", false, rank, column);
            RefreshPreparation(true);
            yield return Capture("146-plateau");
            var terrainTile = _enemyTiles.Values.OfType<RuneSlot>().First(t => t.Terrain != TerrainKind.None);
            terrainTile.Focus();
            yield return null; // Laisser la couche des terrains suivre le focus avant la capture.
            yield return Capture("147-focus");
            CreateRun(ReferenceSeed, forceDiscovery: false);
            _lesson = Lesson.Off;
            Player.Rank = 6;
            GiveUnit("haraald", false, BoardRow.Front, 1);
            var elena = GiveUnit("elena", false, BoardRow.Front, 2);
            var archer = GiveUnit("rayat", false, BoardRow.Back, 1);
            GiveUnit("simplepaul", false, BoardRow.Back, 2);
            GiveUnit("idole", false, BoardRow.Back, 3);
            GiveUnit("dagslys", false, BoardRow.Back, 4);
            Prepare();
            yield return null;
            elena.Id = "porte";
            archer.Id = "crocs";
            RefreshPreparation(true);
            yield return Capture("169-2-ui-lot2-synergies-nombreuses");
            elena.Id = "elena";
            archer.Id = "rayat";
            RefreshPreparation(true);
            yield return null;
            foreach (var shot in new[] { ("ordre", "151-familles-paliers"), ("prismatiques", "151-prismatique"),
                ("dormeur", "151-legendaire-trait") })
            {
                var family = Synergies.Single(s => s.Id == shot.Item1);
                ((UnityEngine.UIElements.ScrollView)_synergyList).ScrollTo(_familyRows[family]);
                yield return null;
                _familyTips[family]();
                LightFamily(family, true);
                yield return Capture(shot.Item2);
                HideTip();
                LightFamily(family, false);
            }
            CreateRun(ReferenceSeed, forceDiscovery: false);
            _lesson = Lesson.Off;
            State.Round = 15;
            State.Route = new string('0', State.Round);
            _session.Run.Engine.AdvanceRival(State, 16);
            Player.Rank = 6;
            Player.Lueurs = 25;
            Player.Offers[0] = "simplepaul";
            Player.Offers[1] = "seredon";
            Prepare();
            yield return Capture("148-boutique-legendaire");
            Player.MerchantOffers = new[] { "marteau_egide", "prisme_echo", RunEngine.RelicOfferId(ExpeditionRelic.DawnBanner) };
            Player.MerchantPrices = new[] { 4, 7, RunEngine.MerchantRelicPrice };
            ShowVisit(Visit.Merchant, Me);
            yield return Capture("148-marchand-relique");
            yield return Capture("149-scene-marchand");
            ShowVisit(Visit.Rest, Me);
            yield return Capture("149-scene-repos");
            State.Events.Pending = RunEngine.Tavern;
            OpenMystery();
            yield return Capture("148-taverne-etoiles");
            yield return Capture("149-scene-taverne");
            CreateRun(ReferenceSeed, forceDiscovery: false, shotRelicPool: 6);
            _lesson = Lesson.Off;
            ShowVisit(Visit.Offering, Me);
            yield return Capture("135a-offrande-seuil");
            _session.Run.Send(new Command { Kind = CommandKind.ChooseExpeditionRelic, PlayerId = Me, Round = 1 });
            Prepare();
            yield return Capture("135b-reliques-hud");
            // Captures lot 2 (#136) : Trésor 1 parmi 3, Marchand 3 offres, et 6 reliques du lot 1 avec leurs vraies icônes.
            Player.Lueurs = 25;
            Player.Loot.Clear();
            Player.Loot.AddRange(new[] { "dard", "cendre_vive", RunEngine.RelicOfferId(ExpeditionRelic.CrackedVial) });
            ShowVisit(Visit.Treasure, Me);
            yield return Capture("136a-tresor-choix3");
            Player.Loot.Clear();
            Player.MerchantOffers = new[] { "marteau_egide", "prisme_echo", RunEngine.RelicOfferId(ExpeditionRelic.GromvirWhistle) };
            Player.MerchantPrices = new[] { RunEngine.MerchantCommonEnginePrice, RunEngine.MerchantRareEnginePrice, RunEngine.MerchantRelicPrice };
            ShowVisit(Visit.Merchant, Me);
            yield return Capture("136b-marchand-3offres");
            yield return Capture("157-offres-cartes");
            Prepare();
            Player.MerchantOffers = Array.Empty<string>();
            Player.MerchantPrices = Array.Empty<int>();
            Player.ExpeditionRelics.Clear();
            Player.ExpeditionRelics.AddRange(new[]
            {
                ExpeditionRelic.SootFuse, ExpeditionRelic.MadPendulum, ExpeditionRelic.CollectorPurse,
                ExpeditionRelic.CrackedVial, ExpeditionRelic.GromvirWhistle, ExpeditionRelic.SplitMirror
            });
            Player.Chest.Add(new ItemInstance { InstanceId = State.NextItemId++, Id = "rouage" });
            RefreshPreparation(true);
            yield return Capture("136c-reliques-icones-hud");
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Prepare();
            ShowDiscoveryBanner(DiscoveryBanners.Describe(DiscoveryTopic.Terrain), autoHide: false);
            yield return Capture("02m-nouveau-bandeau");
            ClearDiscoveryBanner();
            PreparationMenu();
            yield return Capture("02-menu");
            CloseRelic();
            if (_showOffer == null) { Application.Quit(1); yield break; }
            yield return Capture("145-boutique");
            _showOffer();
            yield return Capture("145-fiche");
            ExplainTerm(_tip.Q(className: "unitStats").Query<Label>().ToList().First(l => l.text.StartsWith("Mana")));
            yield return Capture("146-glossaire");
            ExplainTerm(null);
            yield return Capture("02b-info-unite");
            HideTip();
            string savedOffer = Player.Offers[0];
            Player.Offers[0] = "brok";
            RefreshPreparation(true);
            yield return null;
            _showOffer();
            _tip.Q<Foldout>(className: "unitMore").value = true;
            yield return Capture("153-fiche");
            HideTip();
            Player.Offers[0] = savedOffer;
            RefreshPreparation(true);
            int slot = Array.FindIndex(Player.Offers, id => !string.IsNullOrEmpty(id) && PurchaseError(id, _session.Run.Engine.UnitPrice(State, Player, id)) == CommandError.None);
            if (slot < 0) { Application.Quit(1); yield break; }
            Send(Command.Buy(0, State.Round, slot, Player.Offers[slot]));
            if (_session.Selected == null) { Application.Quit(1); yield break; }
            Send(Command.Move(0, State.Round, _session.Selected.InstanceId, 1, BoardRow.Front, false));
            if (Deployed == 0) { Application.Quit(1); yield break; }
            yield return Capture("03-placement");
            yield return Capture("167-preparation-allegee");
            var dragged = _allyTiles.First(t => t.Unit != null && !t.Unit.Hero);
            var landing = _allyTiles.First(t => t.Unit == null && t.Row == Preferred(dragged.Unit)).Cell;
            var ghost = DragGhost(dragged.Unit, out var role);
            var local = _session.Page.WorldToLocal(landing.worldBound.center);
            SetPosition(ghost, local.x, local.y);
            landing.AddToClassList("hoverDrop");
            UpdateRoleHints(dragged.Unit, landing, role);
            yield return Capture("167-glisser-cases");
            landing.RemoveFromClassList("hoverDrop");
            ghost.RemoveFromHierarchy();
            EndRoleHints();
            if (!HandleUnitRightClick(dragged.Cell.worldBound.center)) { Fail("Clic droit sans unité"); yield break; }
            yield return Capture("167-fiche-clic-droit");
            HideUnitBubble();
            if (!_mobile)
            {
                var allyCell = _allyTiles.FirstOrDefault(t => t.Unit != null && !t.Unit.Hero)?.Cell
                    ?? _allyTiles.First(t => t.Unit != null).Cell;
                if (!OpenUnitBubbleFor(allyCell)) { Fail("bulle allié impossible"); yield break; }
                yield return null;
                UpdateUnitBubble();
                yield return Capture("03b-bulle-allie");
                var enemyCell = _enemyTiles.Values.FirstOrDefault(c => _unitBubbles.Any(e => e.Source == c));
                if (enemyCell == null || !OpenUnitBubbleFor(enemyCell)) { Fail("bulle ennemi impossible"); yield break; }
                yield return null;
                UpdateUnitBubble();
                yield return Capture("03c-bulle-ennemi");
                HideUnitBubble();
            }
            _livingShot = true;
            Send(Command.Ready(0, State.Round));
            _livingShot = false;
            if (_replay == null) { Application.Quit(1); yield break; }
            int halfway = _session.Run.Combat.Events.Count / 2;
            yield return null;
            while (_replay.Cursor < halfway && !TickCombat(1f / 60)) { }
            if (_replay.Cursor < halfway) { Fail("replay bloqué avant la mi-combat"); yield break; }
            yield return Capture("04-combat");
            yield return Capture("156-combat-terrain");
            PreparationMenu();
            yield return Capture("17-menu");
            CloseRelic();
            LastCombat();
            yield return Capture("04-journal");
            CloseRelic();
            FinishReplay();
            yield return Capture("05-resultat");
            yield return Capture("156-resultat-recap");
            bool reduced = _reduced;
            _reduced = false;
            try
            {
                yield return FusionShots(Capture);
                yield return SynergyShots(Capture);
                yield return TeamShots(Capture);
                yield return StrikeShots(Capture);
                yield return EffectShots(Capture);
                yield return DuoCombatShot(Capture);
                yield return ResultShots(Capture);
                yield return RelicShots(Capture);
                yield return EndShots(Capture);
                CreateRun(ReferenceSeed);
                _lesson = Lesson.Off;
                GiveUnit("thierry", false, BoardRow.Front, 1);
                GiveUnit("dagslys", false, BoardRow.Back, 2);
                _session.Run.Engine.AdvanceRival(State, _session.Run.Engine.FinalRound);
                State.Round = 8;
                PrepareAt(ManorScenes.SceneFor(State.Round, 22));
                yield return Capture("07-bibliotheque");
                State.Round = 15;
                PrepareAt(ManorScenes.SceneFor(State.Round, 22));
                yield return Capture("08-crypte");
                State.Round = 14;
                int retryVariant = State.RetryVariant;
                State.RetryVariant = 3;
                State.Attempt = 2;
                PrepareAt(ManorScenes.SceneFor(State.Round, 22));
                ShowRival(false);
                yield return Capture("155-determination");
                ShowRival(true);
                yield return Capture("155-apercu-ennemi");
                ShowRival(false);
                State.Attempt = 0;
                State.RetryVariant = retryVariant;
                State.Round = 22;
                PrepareAt(ManorScenes.SceneFor(State.Round, 22));
                yield return Capture("09-boss-orsolf");
                State.ChallengeMode = 2;
                State.Counters = ManorRules.ForRoom(State);
                PrepareAt(CurrentScene);
                yield return Capture("31a-frise-contres");
                var marked = _terrain.First(t => t.Side == CombatSide.Enemy);
                Tooltip(_enemyTiles[(marked.Row, marked.Column)], false, false, () => Text(_tip, "Effet actif tant que l’unité occupe la case.", "detail"))();
                yield return Capture("31b-terrain");
                HideTip();
                ShowCounters(State.Counters, State.Round, false);
                yield return Capture("31-contres");
                CloseRelic();
                State.Counters = Array.Empty<Counter>();
                State.ChallengeMode = 0;
                State.Round = 14;
                PrepareAt(ManorScenes.SceneFor(State.Round, 22));
                yield return Capture("10-orelie");
                State.Round = 9;
                PrepareAt(CurrentScene);
                ShowRival(true);
                yield return Capture("11-rival-annonce");
                State.Round = 16;
                PrepareAt(CurrentScene);
                ShowRival(true);
                yield return Capture("12-rival-crypte");
                CreateRun(ReferenceSeed);
                _lesson = Lesson.Off;
                PrepareAt(CurrentScene);
                Send(Command.ChooseDoor(0, State.Round, 1));
                ShowRival(true);
                if (_rivalBody is ScrollView drawer)
                {
                    yield return null;
                    drawer.ScrollTo(drawer.Q(className: "doors"));
                }
                yield return Capture("13-portes");
                yield return Capture("169-3-ui-lot3-portes-selection");
                OpenMap();
                yield return Capture("22-carte");
                _positionMapPawn(0.5f);
                yield return Capture("22b-deplacement");
                CloseMap();
                // Deux ventes successives montrent le fantôme sur le plateau et aux portes.
                // #157 : une salle sans combat se résout dès « Prêt » ; on la traverse sans vendre.
                for (int sales = 0, guard = 0; sales < 2 && guard < 6; guard++)
                {
                    bool fight = _session.Run.Engine.HasCombat(State);
                    if (fight)
                    {
                        string id = State.Reserve.First(s => s.Remaining > 0 && _session.Run.Engine.GetCost(s.Id) == 1).Id;
                        State.Reserve.Single(s => s.Id == id).Remaining--;
                        var sold = GiveUnit(id, true, BoardRow.Front, 0);
                        if (!_session.Run.Send(Command.Sell(0, State.Round, sold.InstanceId)).Success)
                            throw new InvalidOperationException("Vente impossible");
                        sales++;
                    }
                    if (!_session.Run.Send(Command.Ready(0, State.Round)).Success || fight && !_session.Run.Finish().Success)
                        throw new InvalidOperationException("Vente ou combat impossible");
                    if (State.Events.Pending != 0) _session.Run.Send(Command.Mystery(State.Round));
                    if (Player.Loot.Count > 0) _session.Run.Send(Command.ChooseLoot(0, State.Round, 0));
                }
                // Le Revenant revient deux rounds après la vente : avancer jusqu'à lui.
                for (int guard = 0; !_session.Run.Enemies.Any(e => e.Ghost) && guard < 6; guard++)
                {
                    bool fight = _session.Run.Engine.HasCombat(State);
                    _session.Run.Send(Command.Ready(0, State.Round));
                    if (fight) _session.Run.Finish();
                    if (State.Events.Pending != 0) _session.Run.Send(Command.Mystery(State.Round));
                    if (Player.Loot.Count > 0) _session.Run.Send(Command.ChooseLoot(0, State.Round, 0));
                }
                if (!_session.Run.Enemies.Any(e => e.Ghost)) throw new InvalidOperationException("Revenant absent");
                PrepareAt(CurrentScene);
                ShowRival(true);
                yield return Capture("14-revenant");
                OpenMap();
                yield return Capture("22c-itineraire");
                yield return Capture("132-plan-acte1");
                yield return Capture("156-carte-types");
                yield return Capture("160-carte-xp");
                CloseMap();
            }
            finally { _reduced = reduced; }
            Application.Quit();
        }

        private IEnumerator TeamShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed, 2);
            _lesson = Lesson.Off;
            RunUnit Place(string id, int column)
            {
                State.Reserve.First(s => s.Id == id).Remaining--;
                var unit = new RunUnit { Id = id, Column = column, Row = BoardRow.Front, InstanceId = State.NextUnitId++ };
                State.Players[column / RunEngine.ColumnsPerPlayer].Units.Add(unit);
                return unit;
            }
            var brok = Place("brok", 3);
            Place("thierry", 1);
            Place("haraald", 6);
            Place("brikk", 7);
            Prepare();
            yield return capture("03d-camera-duo");
            yield return capture("169-2-ui-lot2-preparation-duo");
            void Dismiss()
            {
                _session.Page.parent.Q(className: "veil")?.RemoveFromHierarchy();
                _session.Page.SetEnabled(true);
            }
            // #137 : en duo le partenaire par défaut est Dagslys ; on prend le premier déplacement de Brok qui change l'équipe.
            var move = State.Players.SelectMany(p => p.Units).Where(u => !u.Hero).OrderBy(u => u != brok)
                .SelectMany(u => Enumerable.Range(0, RunEngine.ColumnsPerPlayer * 2)
                    .SelectMany(c => new[] { BoardRow.Front, BoardRow.Back }.Select(r => Command.Move(0, State.Round, u.InstanceId, c, r, false))))
                .FirstOrDefault(c => TeamChanges(c).Count > 0);
            if (move == null) throw new InvalidOperationException("Aucun déplacement ne change l’équipe en duo (aperçu impossible)");
            PreviewMove(move);
            yield return capture("18-jonction");
            Dismiss();
            Send(move);
            // Vend la première unité du joueur 1 dont la vente change l'équipe (l'aperçu n'apparaît que dans ce cas).
            var sold = Player.Units.Where(u => !u.Hero).OrderBy(u => u != brok)
                .FirstOrDefault(u => TeamChanges(Command.Sell(Me, State.Round, u.InstanceId)).Count > 0);
            Sell(sold ?? brok);
            yield return capture("19-vente-duo");
            Dismiss();
            var gift = GiveUnit("haraald", true, BoardRow.Front, 0);
            var copy = Place("haraald", 5);
            copy.OnBench = true;
            copy.Column = 0;
            State.Reserve.First(s => s.Id == gift.Id).Remaining--;
            if (!_session.Run.Send(Command.RequestCopy(1, State.Round, gift.Id)).Success)
                throw new InvalidOperationException("Demande de copie impossible");
            RefreshPreparation(true);
            Relay(0);
            yield return capture("20-relais");
            Dismiss();
            if (!_session.Run.Send(Command.GiveUnit(0, State.Round, gift.InstanceId)).Success)
                throw new InvalidOperationException("Proposition impossible");
            Relay(1);
            yield return capture("21-offre-relais");
            Dismiss();
            if (!_session.Run.Send(Command.ChooseDoor(1, State.Round, 1, true)).Success)
                throw new InvalidOperationException("Veto impossible");
            OpenMap();
            yield return capture("23-veto");
            CloseMap();
            foreach (var shot in new[] { (3,"24-promesse"), (25,"25-cle"), (26,"26-livre"), (27,"27-urne"), (28,"32-pnj"), (35,"33-secret") })
            {
                State.Events.Pending = shot.Item1;
                State.Events.Observer = shot.Item1 == 35 ? 2 : 0;
                OpenMystery();
                yield return capture(shot.Item2);
                if (shot.Item1 == 25) yield return capture("149-scene-mystere");
            }
            State.Events.Observer = 0;
            State.Events.Pending = 0;
            State.Events.Choices.Add(new MysteryDecision { Round = State.Round, First = 2, Second = 2,
                Gold = new[] { 5, 5 }, Winner = -1 });
            MysteryResult("La clé unique",RoomKind.Mystery,25,State.Players.Select(p =>
                p.Inventory.ToDictionary(x => x.InstanceId, x => x.Definition.Name)).ToArray(),
                State.Players.Select(p => p.Units.ToDictionary(u => u.InstanceId, u => (u.Id, u.Stars))).ToArray(), State.Veil);
            yield return capture("28-bilan-mystere");
            yield return capture("149-scene-resultat");
            State.Events.Choices.RemoveAt(State.Events.Choices.Count - 1);
            Prepare();
            State.Events.Promise = State.Events.Loans = 1;
            State.Round = 15;
            State.Route = new string('0',15);
            _session.Run.Engine.AdvanceRival(State,16);
            State.Rival.Interest = 3;
            State.Rival.LastCombatCauses = "victoire ≥80 %";
            OpenMap();
            yield return capture("29-double-suite");
            CloseMap();

            // Deux rencontres peuvent partager un round. Recréer la partie pour chaque trajet.
            foreach (var kind in new[] { RoomKind.Mystery, RoomKind.Rest, RoomKind.Merchant, RoomKind.Treasure })
            {
                CreateRun(ReferenceSeed, 2);
                _lesson = Lesson.Off;
                var column = _session.Run.Engine.Map(State).Act(1).First(c => c.Doors.Take(2).Contains(kind));
                int index = column.Doors[0] == kind ? 0 : 1;
                State.Round = column.Round - 1;
                State.Route = new string('0', 8) + new string((char)('0' + index), State.Round - 8);
                _session.Run.Engine.AdvanceRival(State, column.Round);
                for (int i = 0; i < State.Rival.Votes.Length; i++) State.Rival.Votes[i] = index;
                ClearPage();
                OpenMap();
                yield return capture("128-acte2-" + RoomName(kind).ToLowerInvariant());
                if (kind == RoomKind.Merchant)
                {
                    if (!_mobile && Screen.width == 1280 && Screen.height == 720)
                        yield return capture("169-3-ui-lot3-carte-marchand-720");
                    yield return capture("169-3-ui-lot3-carte-accord-duo");
                    int balance = Player.Lueurs;
                    var order = _mapOverlay.Q<Button>(className: "routeOrder");
                    order.Focus();
                    using (var submit = NavigationSubmitEvent.GetPooled()) order.SendEvent(submit);
                    yield return capture("169-3-ui-lot3-carte-achat-prevu");
                    if (order.text != UiText.T("ui.route.cancel") || Player.BuyAtMerchant || Player.Lueurs != balance)
                        throw new InvalidOperationException("La prévision doit rester locale et sans débit.");
                }
                var texture = _mapOverlay.Q(className: "roomScene").resolvedStyle.backgroundImage.texture;
                if (texture == null || texture != ManorPlan.Scene(kind))
                    throw new InvalidOperationException("Scène absente pour " + RoomName(kind));
                CloseMap();
            }

            // #164b · Graine 3, R3 combat vers repos puis R4 repos vers combat.
            foreach (int round in new[] { 3, 4 })
            {
                CreateRun(3, 1);
                _lesson = Lesson.Off;
                State.Round = round;
                State.Route = "01232".Substring(0, round);
                _session.Run.Engine.AdvanceRival(State, round + 1);
                State.Rival.Votes[0] = "01232"[round] - '0';
                Prepare();
                string expected = round == 3 ? UiText.T("ui.ready.button") : "Continuer vers Combat";
                if (_guide.Q<Label>(className: "readyCaption")?.text != expected)
                    throw new InvalidOperationException("Action attendue : " + expected);
                yield return capture(round == 3 ? "164b-bouton-combattre" : "164b-bouton-continuer");
            }

            // Capture #132 : Plan du manoir organique en Acte 2 (Bibliothèque, trajet coudé).
            CreateRun(ReferenceSeed, 1);
            _lesson = Lesson.Off;
            var act2Map = _session.Run.Engine.Map(State);
            var act2Route = new char[10];
            for (int r = 0; r < 8; r++) act2Route[r] = '0';
            var r8Exits = act2Map[8].Exits(0);
            int curRoom = r8Exits[r8Exits.Count - 1];
            act2Route[8] = (char)('0' + curRoom);
            var r9Exits = act2Map[9].Exits(curRoom);
            curRoom = r9Exits[0];
            act2Route[9] = (char)('0' + curRoom);
            State.Round = 10;
            State.Route = new string(act2Route);
            _session.Run.Engine.AdvanceRival(State, 11);
            Prepare();
            OpenMap();
            yield return capture("132-plan-acte2");
            CloseMap();
        }

        private RunUnit GiveUnit(string id, bool bench, BoardRow row, int column)
        {
            var unit = new RunUnit { InstanceId = State.NextUnitId++, Id = id, OnBench = bench, Row = row, Column = column };
            Player.Units.Add(unit);
            return unit;
        }

        private static void Fail(string reason)
        {
            Boot("Échec autoshot / " + reason);
            Debug.LogError("autoshot : " + reason);
            Application.Quit(1);
        }

        /// <summary>Synergies (02g, 02h) et confirmation de vente (02f) : plateau Terre et Néant, un gobelin au banc.</summary>
        private IEnumerator SynergyShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Player.Rank = 4;
            Player.Lueurs = 12;
            GiveUnit("thierry", false, BoardRow.Front, 1);
            GiveUnit("brok", false, BoardRow.Front, 2);
            GiveUnit("nox", false, BoardRow.Front, 3);
            GiveUnit("dorchadas", false, BoardRow.Back, 2);
            var goblin = GiveUnit("crocs", true, BoardRow.Front, 0);
            Prepare();
            yield return null;
            if (!_options.ShowOrder) ToggleOrder();
            yield return capture("02h-frise-prevue");
            ToggleOrder();
            yield return new WaitForSecondsRealtime(.55f);
            yield return capture("02l-idle");
            var lines = SynergyView.Lines(Synergies, DeployedDefinitions(), RuneMembers());
            if (lines.Count == 0 || !_familyTips.TryGetValue(lines[0].Data, out var open)) { Fail("synergies absentes"); yield break; }
            open();
            LightFamily(lines[0].Data, true);
            yield return capture("02g-synergies");
            HideTip();
            LightFamily(lines[0].Data, false);
            var hourglass = new ItemInstance { Id = "sablier", InstanceId = State.NextItemId++ };
            Player.Chest.Add(hourglass);
            Player.Chest.Add(new ItemInstance { Id = "cotte", InstanceId = State.NextItemId++ });
            RefreshPreparation(false);
            yield return capture("02i-malle");
            var target = _unitCells.First(x => x.unit.Id == "thierry");
            PickItem(hourglass);
            DragItem(target.cell.worldBound.center);
            yield return capture("02j-equiper");
            DropItem(target.cell.worldBound.center);
            if (!target.unit.Items.Contains(hourglass)) { Fail("équipement absent"); yield break; }
            var equipped = _unitCells.First(x => x.unit == target.unit);
            Inspect(equipped.cell, _session.Run.Engine.DefinitionOf(target.unit, 0), bearer: target.unit)();
            yield return capture("02k-fiche-equipement");
            HideTip();
            // Le gobelin du banc rejoint le plateau : le palier « Peuple gobelin » s'allume (animation et son).
            Send(Command.Move(0, State.Round, goblin.InstanceId, 4, BoardRow.Back, false));
            yield return new WaitForSecondsRealtime(.12f);
            yield return capture("02h-palier");
            var bench = GiveUnit("haraald", true, BoardRow.Front, 0);
            RefreshPreparation(true);
            Sell(bench);
            yield return capture("02f-vente");
            _session.Page.parent.Q(className: "veil")?.RemoveFromHierarchy();
            _session.Page.SetEnabled(true);
        }

        // Attendre un pas visible au lieu de photographier l'instant exact du départ.
        private bool MidStep() => _living.Any(a => a.Walking &&
            Vector2.Distance(a.Pos, a.Goal) > HexWidth * .2f && Vector2.Distance(a.Pos, a.Goal) < HexWidth * .46f);

        private bool RangedShot()
        {
            foreach (var strike in _strikes)
            {
                if (strike.Slot != SkillSlot.Offensive || strike.Age < strike.Wind * .5f || strike.Age > strike.Wind ||
                    !_actors.TryGetValue(strike.Caster, out var a) || a.Melee || a.Walking) continue;
                foreach (int id in strike.Targets)
                    if (_actors.TryGetValue(id, out var b) && b.Piece.Side != a.Piece.Side &&
                        a.Piece.Hex.Distance(b.Piece.Hex) > 1 && a.Piece.Hex.Distance(b.Piece.Hex) <= a.Piece.Unit.Range)
                        return true;
            }
            return false;
        }

        private bool ArenaContact()
        {
            bool melee = false, shooting = false;
            foreach (var a in _living)
            {
                if (a.Walking) continue;
                foreach (var b in _living)
                {
                    if (a.Piece.Side == b.Piece.Side || b.Walking) continue;
                    int distance = a.Piece.Hex.Distance(b.Piece.Hex);
                    if (a.Melee && distance == 1 && Mathf.Abs(a.Pos.x - 640) <= HexWidth) melee = true;
                    if (!a.Melee && distance > 1 && distance <= a.Piece.Unit.Range) shooting = true;
                }
            }
            return melee && shooting;
        }

        private void CheckMelee(string name)
        {
            float scale = Screen.height / _session.Page.panel.visualTree.layout.height;
            int count = 0;
            foreach (var a in _living)
            {
                if (!a.Connecting || a.Opponent == null) continue;
                var b = a.Opponent;
                if (_living.Any(other => other.Connecting && other.Opponent == b && other.Piece.Id < a.Piece.Id)) continue;
                Rect Body(CombatActor actor) => VisibleSprite(actor.Content.Q<Image>(className: "unitSprite"));
                var target = Body(b);
                // Un renfort encore en marche n'est pas au contact.
                foreach (var c in _living.Where(c => c.Opponent == b && (c.Connecting || c.Approach == 1)))
                {
                    var r = Body(c);
                    var overlap = Vector2.Min(r.max, target.max) - Vector2.Max(r.min, target.min);
                    float gap = Vector2.Max(Vector2.zero, -overlap).magnitude * scale;
                    if (gap > 6 || Covered(r, target) > .25f ||
                        _living.Any(d => d != c && d.Opponent == b && Covered(r, Body(d)) > .25f))
                        throw new InvalidOperationException($"{name} · {c.Piece.Unit.Id} / {b.Piece.Unit.Id} · {gap:F2} px · {r} / {target}");
                    File.AppendAllText(Path.Combine(_shotFolder, "197-contact.txt"),
                        $"{name} · {c.Piece.Unit.Id} / {b.Piece.Unit.Id} · {gap:F2} px · {Covered(r, target):P1}\n");
                    count++;
                }
            }
            if (count < (name == "197-encerclement" ? 2 : 1))
                throw new InvalidOperationException($"{name} · contact absent");

            static float Covered(Rect a, Rect b)
            {
                var size = Vector2.Max(Vector2.zero, Vector2.Min(a.max, b.max) - Vector2.Max(a.min, b.min));
                return size.x * size.y / Mathf.Min(a.width * a.height, b.width * b.height);
            }
        }

        private void CheckFloor()
        {
            void Check(Vector2 foot)
            {
                if (!(foot.y >= BackEdge - 1 && foot.y <= FrontEdge + 1 &&
                    Mathf.Abs(foot.x - 640) <= FloorHalf(foot.y) + 1))
                    throw new InvalidOperationException($"Pieds hors sol · {_scene} duo={_duo} · {foot}");
            }
            for (int row = 0; row < (_duo ? 6 : 5); row++)
            for (int col = 0; col < (_duo ? 8 : 6); col++)
                Check(HexFeet(HexCoord.At(col, row)));
            if (_preparingBoard)
            {
                foreach (var tile in _stage.Query<RuneSlot>().ToList()) Check(tile.BoardFeet);
                return;
            }
            foreach (var actor in _living)
            {
                Check(actor.Root.BoardFeet + actor.Root.Offset);
                if (!actor.Boss && Vector2.Distance(actor.Head, new Vector2(actor.Plate.center.x, actor.Plate.yMax)) > 32)
                    throw new InvalidOperationException($"Plaque éloignée · {actor.Piece.Unit.Id}");
            }
        }

        private IEnumerator PlateShots(Func<string, IEnumerator> capture)
        {
            foreach (int players in new[] { 1, 2 })
            foreach (int round in new[] { 1, 8, 15 })
            {
                CreateRun(ReferenceSeed, players);
                var engine = Data.PrototypeManor.CreateEngine(_database, 22, hero: 0, partner: players == 2 ? 1 : null);
                string[] ids = { "thierry", "elise", "brok", "fee", "tavernier" };
                _session.Run = new SoloRun(engine, ReferenceSeed, _ => Enumerable.Range(0, 10).Select(i =>
                    new RunEnemy(new UnitPlacement(DataFor(ids[i % 5]).ToDefinition(), CombatSide.Enemy,
                        players == 1 && i >= 5 ? BoardRow.Back : BoardRow.Front, i % (5 * players)), 1)), players);
                State.Round = round;
                State.Route = new string('0', round);
                _lesson = Lesson.Off;
                for (int seat = 0; seat < players; seat++)
                {
                    var player = State.Players[seat];
                    player.Rank = 5;
                    var hero = player.Units.First(u => u.Hero);
                    hero.Row = BoardRow.Front;
                    hero.Column = seat * 5;
                    for (int i = 1; i < 10 / players; i++)
                        player.Units.Add(new RunUnit { Id = ids[i % 5], Row = i >= 5 ? BoardRow.Back : BoardRow.Front,
                            Column = seat * 5 + i % 5, InstanceId = State.NextUnitId++ });
                }
                PrepareAt(CurrentScene);
                CheckFloor();
                if (players == 2) _session.Run.Send(Command.Ready(0, State.Round));
                _livingShot = true;
                Send(Command.Ready(players - 1, State.Round));
                _livingShot = false;
                if (_living.Count != 20) throw new InvalidOperationException($"10v10 incomplet · {_living.Count}");
                yield return null;
                yield return new WaitForEndOfFrame();
                if (_scene != CurrentScene || _duo != (players == 2))
                    throw new InvalidOperationException("Salle ou format incorrect");
                CheckFloor();
                yield return capture($"204-arene-haut-{_scene}-{players}");
                if (round != 1) { Title(); continue; }
                yield return capture(players == 1 ? "200-plaques-solo" : "200-plaques-duo");
                if (players == 1)
                {
                    _options.HealthNumbers = true;
                    DrawFrame();
                    PreviewPlate(_living.First(a => _replay.IsHero(a.Piece.Id)).Root);
                    yield return capture("200-survol");
                    _options.HealthNumbers = false;
                    if (_plateHint.resolvedStyle.display == DisplayStyle.None || _plateHint.isElided ||
                        _platesLayer.Query<Label>(className: "hpValue").ToList().Count != 20)
                        throw new InvalidOperationException("Étiquette de survol absente ou tronquée");
                    var inspected = _actors[_previewId];
                    if (!HandleUnitRightClick(inspected.Gauge.worldBound.center) || _activeBubble?.ActorId != inspected.Piece.Id)
                        throw new InvalidOperationException("Clic droit sur la mauvaise plaque");
                    HideUnitBubble();
                }
                _previewId = -1;
                for (int i = 0; i < 180 && !TickCombat(1f / 60); i++)
                {
                    if (i % 15 != 0) continue;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    CheckFloor();
                    CheckZones(_living.Select(a => a.Gauge).ToArray());
                }
                Title();
            }
        }

        private IEnumerator HexTerrainShots(Func<string, IEnumerator> capture)
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                CreateRun(seed);
                _lesson = Lesson.Off;
                Player.Rank = 2;
                GiveUnit("nalthevos", false, BoardRow.Front, 1);
                State.Events.Mana[0] = 90;
                Prepare();
                _livingShot = true;
                Send(Command.Ready(0, State.Round));
                _livingShot = false;
                SetPlaybackSpeed(1);
                var fight = _session.Run.Combat;
                var center = fight.Terrain.First(t => t.Column == -1).Hex.Value;
                var push = fight.Events.FirstOrDefault(e => e.Type == CombatEventType.PositionChanged &&
                    fight.Units[e.Actor].Definition.Id == "nalthevos");
                if (push.Type == CombatEventType.PositionChanged && fight.Events.Any(e =>
                    e.Type == CombatEventType.UnitMoved && e.Hex.Distance(center) == 0))
                {
                    int index = fight.Events.ToList().IndexOf(push);
                    bool claimed = false, pushed = false;
                    yield return null;
                    while (!TickCombat(1f / 60))
                    {
                        if (!claimed && _living.Any(a => a.Piece.Hex.Distance(center) == 0 &&
                            Vector2.Distance(a.Pos, HexFeet(center)) < 22))
                        {
                            claimed = true;
                            yield return capture("198-conquete");
                            for (int i = 0; i < 6; i++) TickCombat(1f / 60);
                            AnimateGround();
                            if (!_floors.Children().OfType<GroundMark>().Any(m => m.Cell.Column == -1 && m.Wave < 1))
                                throw new InvalidOperationException("Onde de conquête absente");
                            yield return capture("214-terrain-conquis");
                        }
                        if (!pushed && _replay.Cursor > index)
                        {
                            pushed = true;
                            for (int i = 0; i < 8; i++) TickCombat(1f / 60);
                            yield return capture("198-poussee");
                        }
                        if (claimed && pushed) break;
                    }
                    if (!claimed || !pushed) throw new InvalidOperationException("Terrain ou poussée absent");
                    ClearMotion();
                    Title();
                    yield break;
                }
                ClearMotion();
                Title();
            }
            throw new InvalidOperationException("Rencontre sans poussée ou conquête");
        }

        private IEnumerator DuelShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Player.Rank = 2;
            GiveUnit("brok", false, BoardRow.Front, 1);
            Prepare();
            _livingShot = true;
            Send(Command.Ready(0, State.Round));
            _livingShot = false;
            SetPlaybackSpeed(1);
            yield return null;
            bool duel = false, death = false;
            while (!TickCombat(1f / 60))
            {
                if (!duel && _living.Any(a => a.Connecting && a.Opponent?.Opponent == a && a.Attack.Age >= a.Attack.Wind + .04f))
                {
                    yield return capture("197-duel");
                    duel = true;
                }
                if (duel && _actors.Values.Any(a => a.Piece.Dead && a.DeathAge > .16f && a.DeathAge < .2f))
                {
                    yield return capture("197-mort");
                    death = true;
                    break;
                }
            }
            if (!duel || !death) throw new InvalidOperationException("Duel ou mort absent");
            ClearMotion();
            Title();
        }

        private IEnumerator LivingShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Player.Rank = 2;
            GiveUnit("thierry", false, BoardRow.Front, 1);
            GiveUnit("dagslys", false, BoardRow.Back, 3);
            Prepare();
            _livingShot = true;
            Send(Command.Ready(0, State.Round));
            _livingShot = false;
            SetPlaybackSpeed(1);
            yield return capture("195-solo-repos");
            yield return capture("204-arene-haut");
            CombatActor walker = null;
            Vector2 previous = default;
            int samples = 0, still = 0, longest = 0;
            float peak = 0;
            bool shot = false, advance = false, contact = false, returning = false, surround = false;
            float elapsed = 0, next = 0;
            int frame = 0, tick = 0;
            _overlapSince.Clear();
            while (!TickCombat(1f / 60))
            {
                elapsed += 1f / 60;
                if (walker == null)
                    walker = _living.FirstOrDefault(a => a.Walking && a.Duration - a.Elapsed > .51f);
                if (walker != null && samples <= 30)
                {
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    CheckFloor();
                    var foot = walker.Home + walker.Root.Offset;
                    float delta = Vector2.Distance(previous, foot) * _stage.style.scale.value.value.x * _pixels;
                    still = delta < .01f ? still + 1 : 0;
                    if (samples > 0 && (delta > 6 || still > 2))
                        throw new InvalidOperationException($"Marche {walker.Piece.Unit.Id} · image {samples} · {delta:F2} px · arrêt {still}");
                    if (samples > 0) peak = Mathf.Max(peak, delta);
                    longest = Mathf.Max(longest, still);
                    previous = foot;
                    if (samples % 10 == 0) yield return capture($"204-marche-{samples / 10 + 1}");
                    samples++;
                }
                if (++tick % 6 == 0)
                {
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    try { CheckUnitVisibility("193-trajet", true); }
                    catch (Exception error) { Fail(error.Message); yield break; }
                    yield return null;
                }
                if (!advance && MidStep())
                {
                    yield return capture("193-avance");
                    yield return capture("195-solo-avance");
                    advance = true;
                }
                if (!shot && RangedShot())
                {
                    yield return capture("195-solo-tir");
                    shot = true;
                }
                if (!contact && ArenaContact())
                {
                    yield return capture("193-contact");
                    yield return capture("195-solo-contact");
                    contact = true;
                }
                if (!surround && _living.Any(a => a.Connecting && a.Attack.Age >= a.Attack.Wind + .04f && a.Opponent != null &&
                    _living.Any(c => c != a && c.Opponent == a.Opponent && c.Approach == 1)))
                {
                    yield return capture("197-encerclement");
                    surround = true;
                }
                if (!returning && _ending >= PresentationMath.Settle + .25f)
                {
                    // Les survivants de ce R1 sont des tireurs (portée 2 ou 3).
                    yield return null;
                    if (!_living.Any(a => a.Walking && a.Root.Offset.magnitude > 15))
                        throw new InvalidOperationException("Retour absent");
                    yield return capture("193-retour");
                    returning = true;
                }
                if (elapsed >= next)
                {
                    yield return capture($"193-serie-{frame++:00}");
                    next += _previousSeconds / 16;
                }
            }
            yield return null;
            if (samples != 31) throw new InvalidOperationException("Marche de 0,5 s absente");
            File.WriteAllText(Path.Combine(_shotFolder, "204-marche.txt"),
                $"{walker.Piece.Unit.Id} · 30 intervalles à 60 i/s · maximum {peak:F2} px · arrêt maximal {longest} images");
            if (!surround || !shot || !advance || !contact || !returning || elapsed < .7f * _previousSeconds || elapsed > 1.15f * _previousSeconds ||
                _living.Any(a => a.Root.Offset.magnitude > 1))
                throw new InvalidOperationException($"Combat vivant · avance {advance}, contact {contact}, retour {returning}, {elapsed}/{_previousSeconds}");
            File.WriteAllText(Path.Combine(_shotFolder, "193-duree.txt"), $"R1 x1 · {elapsed:F2} s / {_previousSeconds:F2} s");
            ClearMotion();
            Title();
        }

        /// <summary>
        /// Attaques visibles : un projectile en vol (04c), la concentration (04e), la frappe (04b) puis son souffle sur les cases
        /// touchées (04d). Combat réel du round 1 avec une lanceuse de bombes et une lanceuse de sorts à l'arrière.
        /// </summary>
        private IEnumerator StrikeShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Player.Rank = 2;
            GiveUnit("crocs", false, BoardRow.Back, 1);
            GiveUnit("dagslys", false, BoardRow.Back, 3);
            Prepare();
            _speed = 1;
            Send(Command.Ready(0, State.Round));
            if (_replay == null) { Fail("combat absent"); yield break; }
            bool Seek(Func<bool> found)
            {
                _replay = new CombatReplay(_session.Run.Combat);
                int limit = _session.Run.Combat.Events.Count;
                for (int step = 0; step < limit && _replay.Step(); step++)
                    if (found()) return true;
                if (_replay.Cursor < limit) Fail("recherche bloquée dans le replay");
                return false;
            }
            void Pose(float strike, float age)
            {
                DrawFrame();
                BeginStrike();
                _strikeAge = strike;
                _age = _elapsed = age;
                _animate?.Invoke();
                UpdateStrike();
            }
            bool Aurun(SkillSlot slot) => _replay.Casting && _replay.CastSlot == slot &&
                _session.Run.Combat.Units[_replay.Caster].Definition.Id == "auron";
            bool Thrown()
            {
                if (!_replay.Casting || _replay.CastTargets.Count == 0) return false;
                var kind = StrikeStyle.Of(_session.Run.Combat.Units[_replay.Caster].Definition, _replay.CastSlot);
                return kind != StrikeKind.Melee && kind != StrikeKind.Support;
            }
            // Les recrues du scénario ont 0 % de critique. Marquer uniquement la pièce du
            // replay visuel, puis le reconstruire via Seek sans écrire dans le journal.
            if (!Seek(() => _replay.Pieces.Any(p => p.DamageTaken > 0 && !p.Dying)))
            {
                Fail("Aucun impact pour la capture critique");
                yield break;
            }
            var victim = _replay.Pieces.First(p => p.DamageTaken > 0 && !p.Dying);
            victim.Critical = true;
            bool numbers = _options.Numbers;
            _options.Numbers = true;
            _flash = true;
            Pose(.42f, .04f);
            _options.Numbers = numbers;
            yield return capture("164-coup-critique");
            _flash = false;
            if (!Seek(() => _replay.Level == 1 && _replay.Pieces.Any(p => p.DamageTaken > 0)))
                throw new InvalidOperationException("Aucune frappe ordinaire");
            _options.Numbers = true;
            Pose(.42f, .04f);
            _options.Numbers = numbers;
            yield return capture("177-impact-local");
            if (AnimationsFor("auron") == null || !Seek(() => Aurun(SkillSlot.Offensive)))
            {
                Fail("Animation ou attaque d’Aurun absente");
                yield break;
            }
            Pose(.265f, .265f);
            yield return capture("15-auron-attaque");
            SetPlaybackSpeed(2);
            if (!Seek(() => CombatReplay.Upcoming(_session.Run.Combat.Events, _replay.Cursor, 2)
                .Any(t => t.slot == SkillSlot.Ultimate && _session.Run.Combat.Units[t.actor].Definition.Id == "auron")))
                throw new InvalidOperationException("Ultime d’Aurun non annoncée");
            DrawFrame();
            yield return capture("174-ultime-heros-x2");
            SetPlaybackSpeed(1);
            if (!Seek(() => Aurun(SkillSlot.Ultimate))) { Fail("Ultime d’Aurun absente"); yield break; }
            Pose(.56f, .56f);
            yield return capture("16-auron-ultime");
            if (!Seek(Thrown)) { Fail("aucun projectile"); yield break; }
            Pose(.4f, .4f);
            yield return capture("04c-projectile");
            if (!Seek(() => _replay.Casting && _replay.CastSlot == SkillSlot.Ultimate)) { Fail("aucune Ultime"); yield break; }
            Pose(.22f, .22f);
            yield return capture("04e-ultime-concentration");
            yield return capture("169-3-ui-lot3-combat-ultime"); // pendant la concentration : repères lanceur/cible actifs
            _strikeAge = _age = .65f;
            UpdateStrike();
            if (_strike?.Slot != SkillSlot.Ultimate || UltHit < .99f ||
                !_bodies.ContainsKey(_strike.Caster) || PresentationMath.Flight(EffectAge) < 0)
            {
                Fail("pose de frappe de l’Ultime absente");
                yield break;
            }
            yield return capture("04b-ultime");
            if (_replay.Step())
            {
                _flash = true;
                Pose(UltImpactTime + .12f, .03f);
                yield return capture("04d-ultime-zone");
            }
            SetPlaybackSpeed(2);
            if (!Seek(() => CombatReplay.Upcoming(_session.Run.Combat.Events, _replay.Cursor, 2)
                .Any(t => t.slot == SkillSlot.Ultimate && _session.Run.Combat.Units[t.actor].Definition.Id == "auron")))
                throw new InvalidOperationException("Ultime absente");
            _ultimateNotice?.RemoveFromHierarchy();
            _ultimateNotice = null;

            _strike = null;
            DrawFrame();
            yield return capture("175-imminente-x2");
            yield return capture("177-imminente-x2");
            RequestHold(0);
            yield return capture("175-programmee");
            SetPlaybackSpeed(4);
            if (!Seek(() => _replay.Pieces.Any(p => p.Reserved) && Aurun(SkillSlot.Offensive)))
                throw new InvalidOperationException("Attaque ordinaire absente");
            Pose(.2f, .2f);
            yield return capture("175-reserve-x4");
            if (!Seek(() => _replay.ReleaseThisStep)) throw new InvalidOperationException("Libération absente");
            Pose(.22f, .22f);
            yield return capture("175-liberee");
            yield return capture("177-liberee-x4");
            int veil = State.Veil;
            bool reduced = _reduced;
            try
            {
                State.Veil = 1;
                _reduced = true;
                CombatScreen.Show(this, _replay.Cursor);
                yield return capture("177-voile-bas");
            }
            finally
            {
                State.Veil = veil;
                _reduced = reduced;
            }
            SetPlaybackSpeed(1);
            FinishReplay();
        }

        private IEnumerator DuoCombatShot(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed, 2);
            _lesson = Lesson.Off;
            for (int i = 0; i < 2; i++)
            {
                var player = State.Players[i];
                player.Rank = 5;
                int col = 5 * i;
                foreach (string id in new[] { "thierry", "elise", "brok", "fee", "tavernier" })
                {
                    State.Reserve.First(s => s.Id == id).Remaining--;
                    player.Units.Add(new RunUnit { Id = id, Column = col++, Row = BoardRow.Back, InstanceId = State.NextUnitId++ });
                }
            }
            Prepare();
            _session.Run.Send(Command.Ready(0, State.Round));
            Send(Command.Ready(1, State.Round));
            if (_replay == null || !_duo) throw new InvalidOperationException("Combat duo absent");
            yield return capture("174-duo");
            RequestHold(1);
            if (State.Players[1].HoldFrom == 0 || State.Players[0].HoldFrom != 0)
                throw new InvalidOperationException("Retenue J2 incorrecte");
            yield return capture("175-duo");
            _continuous = true;
            _actors.Clear();
            _platesLayer.Clear();
            foreach (var slot in _slots) slot.Actor = null;
            DrawFrame();
            MoveActors(0);
            yield return capture("195-duo-repos");
            _overlapSince.Clear();
            bool shot = false, advance = false, contact = false;
            bool measured = false;
            for (int i = 0; i < 2400 && (!contact || !shot || !measured); i++)
            {
                if (TickCombat(1f / 60)) break;
                if (!advance && MidStep())
                {
                    yield return capture("195-duo-avance");
                    advance = true;
                }
                if (!shot && RangedShot())
                {
                    yield return capture("195-duo-tir");
                    shot = true;
                }
                if (!contact && advance && ArenaContact())
                {
                    yield return capture("195-duo-contact");
                    contact = true;
                }
                if (!measured && _living.Any(a => a.Connecting && a.Opponent != null))
                {
                    yield return capture("197-duo");
                    measured = true;
                }
                if (i % 6 != 5) continue;
                yield return null;
                yield return new WaitForEndOfFrame();
                try { CheckUnitVisibility("193-duo-trajet", true); }
                catch (Exception error) { Fail(error.Message); yield break; }
                yield return null;
            }
            if (!contact || !shot) throw new InvalidOperationException($"Duo · contact {contact}, tir {shot}");
            if (!measured) throw new InvalidOperationException("Contact duo absent");
            yield return capture("193-duo");
            FinishReplay();
        }

        private IEnumerator ReadabilityShots(Func<string, IEnumerator> capture)
        {
            // États limites sur les seules pièces de présentation, puis relecture du journal réel.
            var casters = _replay.Pieces.Where(p => p.Unit.MaxMana > 0 && p.CurrentUltimate != null)
                .OrderByDescending(p => p.Side == CombatSide.Player && p.Unit.Principal).Take(2).ToArray();
            var blocked = casters[0];
            foreach (var p in casters) p.Mana = p.Unit.MaxMana;
            blocked.Until.Clear();
            Array.Clear(blocked.Counters, 0, blocked.Counters.Length);
            blocked.Health = 1;
            blocked.Shield = 15;
            blocked.Counters[(int)EffectKind.Mute] = 2;
            blocked.Counters[(int)EffectKind.Poison] = 3;
            blocked.Counters[(int)EffectKind.Regeneration] = 1;
            blocked.Counters[(int)EffectKind.Haste] = 1;
            blocked.Revision++;
            DrawFrame();
            yield return capture("174-mana-statuts");
            if (!OpenUnitBubbleForActor(blocked.Id)) throw new InvalidOperationException("Inspection de combat absente");
            yield return null;
            UpdateUnitBubble();
            yield return capture("174-inspection");
            HideUnitBubble();
            bool reduced = _reduced;
            _reduced = true;
            SetPlaybackSpeed(4);
            _replay = new CombatReplay(_session.Run.Combat);
            bool threat = false, application = false, tick = false;
            while (_replay.Step())
            {
                bool danger = !threat && CombatReplay.Upcoming(_session.Run.Combat.Events, _replay.Cursor, 3)
                    .Any(t => t.slot == SkillSlot.Ultimate && _session.Run.Combat.Units[t.actor].Side == CombatSide.Enemy);
                bool applied = !application && _replay.Headline.Contains("applique");
                bool triggered = !tick && _replay.Headline.Contains("perd") && _replay.StepEffect.HasValue;
                if (!danger && !applied && !triggered) continue;
                DrawFrame();
                if (danger && _threat.text.Contains("Ultime imminente"))
                {
                    threat = true;
                    yield return capture("174-menace-x4");
                }
                if (applied) { application = true; yield return capture("174-application"); }
                if (triggered) { tick = true; yield return capture("174-declenchement"); }
                if (threat && application && tick) break;
            }
            SetPlaybackSpeed(1);
            _reduced = reduced;
            if (!threat || !application || !tick)
                throw new InvalidOperationException($"Scénarios incomplets · menace {threat}, application {application}, effet {tick}");
        }

        /// <summary>Icônes d'effets sur la durée (04f-effets) : combat réel contre le Chandelier-mère avec poseurs d'effets.</summary>
        private IEnumerator EffectShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            _session.Run.Engine.AdvanceRival(State, 8);
            State.Round = 7;
            Player.Rank = 5;
            GiveUnit("thierry", false, BoardRow.Front, 1);
            GiveUnit("tavernier", false, BoardRow.Front, 2);
            GiveUnit("fee", false, BoardRow.Back, 1);
            GiveUnit("elise", false, BoardRow.Back, 2);
            GiveUnit("herdoick", false, BoardRow.Back, 3);
            GiveUnit("peikko", false, BoardRow.Back, 4);
            Prepare();
            _speed = 1;
            Send(Command.Ready(0, State.Round));
            if (_replay == null) { Fail("combat d’effets absent"); yield break; }
            if (!_mobile && Screen.width == 1920 && Screen.height == 1080)
                yield return capture("169-3-ui-lot3-combat-dense-1080");
            if (!_mobile && Screen.width == 1280 && Screen.height == 720)
                yield return capture("169-3-ui-lot3-combat-dense-720");
            var boss = _replay.Pieces.Single(p => p.Id == _bossId);
            var original = (boss.Health, boss.Shield);
            var counters = (int[])boss.Counters.Clone();
            boss.Health = boss.Maximum * 3 / 4;
            boss.Shield = 60;
            foreach (var effect in new[] { EffectKind.Poison, EffectKind.Bleed, EffectKind.Burn,
                EffectKind.Slow, EffectKind.Mark, EffectKind.Regeneration }) boss.Counters[(int)effect] = 2;
            DrawFrame();
            yield return null;
            yield return capture("200-boss");
            if (_bossHud.Q(className: "phaseNotch") == null || _bossHud.Q(className: "shieldFill") == null ||
                _bossHud.Query(className: "effectChip").ToList().Count != 6 ||
                _bossHud.Query<Label>().ToList().Any(l => l.isElided))
                throw new InvalidOperationException("Plaque de boss incomplète");
            (boss.Health, boss.Shield) = original;
            counters.CopyTo(boss.Counters, 0);
            DrawFrame();
            yield return capture("174-solo");
            yield return capture("175-solo");
            yield return ReadabilityShots(capture);
            int bestCursor = -1, bestCount = 0;
            var probe = new CombatReplay(_session.Run.Combat);
            int limit = _session.Run.Combat.Events.Count;
            for (int step = 0; step < limit && probe.Step(); step++)
            {
                int active = 0;
                foreach (var p in probe.Pieces)
                {
                    if (p.Dead) continue;
                    for (var kind = EffectKind.Poison; kind <= EffectKind.FrostWard; kind++)
                        if (p.Counters[(int)kind] > 0) active++;
                }
                if (active > bestCount)
                {
                    bestCount = active;
                    bestCursor = probe.Cursor;
                }
            }
            if (bestCursor < 0 || bestCount == 0) { Fail("aucun effet sur la durée déclenché pour 04f-effets"); yield break; }
            _replay = new CombatReplay(_session.Run.Combat);
            while (_replay.Cursor < bestCursor && _replay.Step()) { }
            _age = _elapsed = .15f;
            DrawFrame();
            _animate?.Invoke();
            yield return capture("04f-effets");
            if (!_mobile)
            {
                var afflicted = _replay.Pieces.FirstOrDefault(p => !p.Dead &&
                    Enumerable.Range((int)EffectKind.Poison, (int)EffectKind.FrostWard - (int)EffectKind.Poison + 1)
                        .Any(k => p.Counters[k] > 0));
                if (afflicted == null || !OpenUnitBubbleForActor(afflicted.Id))
                {
                    Fail("bulle de combat avec effets impossible");
                    yield break;
                }
                yield return null;
                UpdateUnitBubble();
                yield return capture("04g-bulle-combat");
                HideUnitBubble();
            }
            FinishReplay();
        }

        /// <summary>Récompense de l'élite au round 7 : cartes et confirmation (05b), porteur (05c), relique portée (05d).</summary>
        private IEnumerator RelicShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            _session.Run.Engine.AdvanceRival(State, 8);
            State.Round = 7;
            Player.Rank = 3;
            Player.RelicPending = true;
            Player.Loot.AddRange(new[] { "razolnilas", "sceau", "orbe" });
            var thierry = GiveUnit("thierry", false, BoardRow.Front, 1);
            GiveUnit("haraald", false, BoardRow.Front, 2);
            GiveUnit("dagslys", false, BoardRow.Back, 2);
            Prepare();
            ShowRelicChoice();
            if (_relicOverlay == null) { Fail("relique absente"); yield break; }
            _pickRelic(0);
            yield return capture("05b-relique");
            yield return capture("169-3-ui-lot3-recompense-objet");
            yield return capture("05c-porteur");
            yield return capture("169-3-ui-lot3-recompense-porteur");
            _confirmRelic(thierry);
            if (_relicOverlay != null || !thierry.Items.Any(x => x.Id == "razolnilas"))
                throw new InvalidOperationException("Butin non équipé en une fenêtre.");
            yield return capture("05d-relique-portee");
        }

        private IEnumerator ResultShots(Func<string, IEnumerator> capture)
        {
            foreach (bool win in new[] { true, false })
            {
                CreateRun(ReferenceSeed);
                _lesson = Lesson.Off;
                if (win)
                {
                    Player.Rank = 3;
                    GiveUnit("thierry", false, BoardRow.Front, 1).Stars = 3;
                    GiveUnit("dagslys", false, BoardRow.Back, 2).Stars = 3;
                }
                else
                {
                    _session.Run.Engine.AdvanceRival(State, 8);
                    State.Round = 7;
                    State.Route = "0000000";
                }
                Prepare();
                Send(Command.Ready(0, State.Round));
                if (_replay == null || _session.Run.Combat.Outcome != (win ? CombatOutcome.Victory : CombatOutcome.Defeat))
                    throw new InvalidOperationException("Résultat de combat inattendu.");
                FinishReplay();
                yield return capture(win ? "169-3-ui-lot3-resultat-victoire" : "169-3-ui-lot3-resultat-defaite");
            }
        }

        // Les scénarios de fin sautent directement au boss. Préparer les rounds précédents.
        private void EarlierRounds()
        {
            var history = State.History;
            int limit = _session.Run.Engine.VeilLimit(State.Threat);
            for (int i = 1; i < State.Round; i++)
            {
                int veil = limit - (limit - State.Veil) * (i / 3) / ((State.Round - 1) / 3);
                history.Rounds.Add(new RunHistory.RoundEntry { Round = i, Veil = veil,
                    Fight = true, Room = i == 7 ? RoomKind.MiniBoss : RoomKind.Combat,
                    Actions = 10 + i, Loss = (i == 1 ? limit : history.Rounds.Last().Veil) - veil });
            }
            history.Held = 4;
            history.Combos.Add(new RunHistory.Combination { Kind = UltimateCombo.Brasier, Uses = 6, Wins = 4 });
            history.ReversalRound = 7;
            history.Allies = 1;
            history.Enemies = 3;
        }

        private IEnumerator LegendaryShots(Func<string, IEnumerator> capture)
        {
            string[] ids = { "dalleva", "don-gabriel", "maitre-brumes" };
            for (ulong seed = 1; seed <= 128; seed++)
            {
                CreateRun(seed, forceDiscovery: false);
                if (ids.All(id => State.Roster.Contains(id))) break;
            }
            _lesson = Lesson.Off;
            Player.Rank = 6;
            GiveUnit(ids[0], false, BoardRow.Front, 1);
            GiveUnit(ids[1], false, BoardRow.Front, 2);
            GiveUnit(ids[2], false, BoardRow.Back, 2);
            Prepare();
            OathSheet();
            yield return capture("182-serments");
            CloseRelic();
            foreach (var oath in State.Oaths.Where(o => ids.Contains(o.Id))) oath.Progress = oath.Target;
            _session.Run.Engine.AdvanceRival(State, 8);
            State.Round = 7;
            State.Route = new string('0', State.Round);
            var bench = Player.Units.Select(u => (unit: u, column: u.Column)).ToArray();
            for (int i = 0; i < bench.Length; i++)
            {
                bench[i].unit.OnBench = true;
                bench[i].unit.Column = i;
            }
            string[] offers = { "kobold", "cultiste", "faconneur", "canon", "maitre-brumes", "don-gabriel" };
            var original = Player.Offers.ToArray();
            offers.CopyTo(Player.Offers, 0);
            PrepareAt(ManorScenes.SceneFor(State.Round, 22));
            yield return capture("183-banc");
            foreach (var (unit, column) in bench)
            {
                unit.OnBench = false;
                unit.Column = column;
            }
            original.CopyTo(Player.Offers, 0);
            ids.CopyTo(Player.Offers, 0);
            PrepareAt(ManorScenes.SceneFor(State.Round, 22));
            _ultimateNotice?.RemoveFromHierarchy();
            _ultimateNotice = null;
            yield return capture("182-plateau");
            yield return capture("185-pieds-libres");
            // Approcher les trois jauges du plafond pour observer chaque lancement dans le même combat.
            State.Events.Mana[0] = 90;
            _speed = 1;
            Send(Command.Ready(0, State.Round));
            yield return capture("183-combat");
            yield return LegendaryCasts(capture, ids, "182-");
            Title();
            CreateRun(ReferenceSeed, 2, forceDiscovery: false);
            _lesson = Lesson.Off;
            foreach (var player in State.Players)
            {
                player.Rank = 6;
                int start = player == Player ? 0 : 5;
                for (int i = 0; i < ids.Length; i++)
                    player.Units.Add(new RunUnit { Id = ids[i], InstanceId = State.NextUnitId++,
                        Row = i == 2 ? BoardRow.Back : BoardRow.Front, Column = start + (i == 0 ? 1 : 2) });
            }
            Prepare();
            yield return capture("184-duo");
            var master = Player.Units.First(u => u.Id == "maitre-brumes");
            Send(Command.Move(0, State.Round, master.InstanceId, 3, BoardRow.Front, false));
            if (master.Column != 3 || master.Row != BoardRow.Front)
                throw new InvalidOperationException("Placement du Maître des brumes refusé");
            yield return capture("184-placement-duo");
            _session.Run.Send(Command.Ready(0, State.Round));
            Send(Command.Ready(1, State.Round));
            if (_replay == null || !_duo) throw new InvalidOperationException("Combat duo absent");
            yield return capture("184-combat-duo");
            Title();
        }

        private IEnumerator LegendaryPlateau(Func<string, IEnumerator> capture, string prefix, params string[] ids)
        {
            for (ulong seed = 1; seed <= 512; seed++)
            {
                CreateRun(seed, forceDiscovery: false);
                if (ids.All(id => State.Roster.Contains(id))) break;
            }
            if (!ids.All(id => State.Roster.Contains(id))) throw new InvalidOperationException("Rotation absente · " + prefix);
            _lesson = Lesson.Off;
            Player.Rank = 6;
            GiveUnit(ids[0], false, BoardRow.Front, 2);
            GiveUnit(ids[1], false, BoardRow.Back, 2);
            if (ids.Length > 2)
            {
                var row = DataFor(ids[2]).RecommendedRow;
                GiveUnit(ids[2], false, row, row == BoardRow.Front ? 3 : 1);
            }
            foreach (var oath in State.Oaths.Where(o => ids.Contains(o.Id))) oath.Progress = oath.Target;
            _session.Run.Engine.AdvanceRival(State, 8);
            State.Round = 7;
            State.Route = new string('0', State.Round);
            ids.CopyTo(Player.Offers, 0);
            PrepareAt(ManorScenes.SceneFor(State.Round, 22));
            _ultimateNotice?.RemoveFromHierarchy();
            _ultimateNotice = null;
            yield return capture(prefix + "plateau");
            State.Events.Mana[0] = 90;
            _speed = 1;
            Send(Command.Ready(0, State.Round));
            yield return null;
            yield return LegendaryCasts(capture, ids, prefix);
            Title();
        }

        private IEnumerator LegendaryCasts(Func<string, IEnumerator> capture, string[] ids, string prefix)
        {
            foreach (string id in ids)
            {
                _replay = new CombatReplay(_session.Run.Combat);
                while (_replay.Step())
                    if (_replay.Casting && _replay.CastSlot == SkillSlot.Ultimate &&
                        _session.Run.Combat.Units[_replay.Caster].Definition.Id == id) break;
                if (!_replay.Casting || _replay.CastSlot != SkillSlot.Ultimate ||
                    _session.Run.Combat.Units[_replay.Caster].Definition.Id != id || _replay.Level != (id is "don-gabriel" or "maitre-brumes" ? 4 : 3))
                    throw new InvalidOperationException("Ultime absente ou niveau incorrect · " + id);
                _strike = null;
                UpdateStrike();
                DrawFrame();
                BeginStrike();
                _strikeAge = _age = id is "don-gabriel" or "mere-braisiere" ? .73f : .69f;
                _animate?.Invoke();
                UpdateStrike();
                yield return capture(prefix + id);
            }
        }

        private IEnumerator OathShots(Func<string, IEnumerator> capture)
        {
            for (ulong seed = 1; seed <= 64; seed++)
            {
                CreateRun(seed);
                if (Player.Offers.Contains("thierry") && State.Oaths.Any(o => o.Goal == OathGoal.Actions)) break;
            }
            _lesson = Lesson.Off;
            Prepare();
            OathSheet();
            yield return capture("180-codex");
            CloseRelic();
            Send(Command.Buy(0, State.Round, Array.IndexOf(Player.Offers, "thierry"), "thierry"));
            if (_ultimateNotice == null || !Player.OathRoll) throw new InvalidOperationException("Serment de Thierry absent.");
            yield return capture("180-deblocage");
            if (!_session.Run.Send(Command.Ready(0, State.Round)).Success || !_session.Run.Finish().Success)
                throw new InvalidOperationException("Combat des Serments impossible.");
            PrepareAt(CurrentScene, true);
            OathSheet();
            yield return capture("180-progression");
            CloseRelic();
            CreateRun(ReferenceSeed + 1);
            _lesson = Lesson.Off;
            Prepare();
            OathSheet();
            yield return capture("180-secret");
            CloseRelic();
            Title();
        }

        private IEnumerator RosterShots(Func<string, IEnumerator> capture)
        {
            var veteran = CampProfile.New();
            veteran.Archives = 100;
            Camp(veteran, CampPlace.Gate);
            yield return null;
            yield return null;
            var title = _session.Page.Q<Label>("rosterTitle");
            if (title == null || _session.Page.Query<Button>(className: "heroPick").ToList().Count != 3)
                throw new InvalidOperationException("Roster ou sélection des héros absent.");
            if (_mobile) title.GetFirstAncestorOfType<ScrollView>().scrollOffset = new Vector2(0, title.layout.y);
            yield return capture("179-portail");
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Prepare();
            RosterSheet();
            if (RelicModal.Q<Label>("rosterTitle")?.text != title.text)
                throw new InvalidOperationException("Roster différent du Portail.");
            yield return capture("179-roster");
            CloseRelic();
            Title();
        }

        private IEnumerator SpeedShot(Func<string, IEnumerator> capture)
        {
            int speed = _options.Speed;
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Prepare();
            Send(Command.Ready(0, State.Round));
            SetPlaybackSpeed(4);
            FinishReplay();
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Prepare();
            Send(Command.Ready(0, State.Round));
            yield return capture("178-vitesse-conservee");
            SetPlaybackSpeed(speed);
            FinishReplay();
        }

        private IEnumerator DemoEndShot(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed, demoShot: true);
            _lesson = Lesson.Off;
            _session.Run.Engine.AdvanceRival(State, 14);
            State.Round = 14;
            State.HeroXp = RunState.MaxHeroXp;
            State.MiniBossWins = 1;
            State.EliteWins = 2;
            State.Veil = 17;
            EarlierRounds();
            Player.Rank = _session.Run.Engine.MaxRank;
            GiveUnit("thierry", false, BoardRow.Front, 1).Stars = 3;
            GiveUnit("brok", false, BoardRow.Front, 2).Stars = 3;
            GiveUnit("dagslys", false, BoardRow.Back, 1).Stars = 3;
            GiveUnit("elise", false, BoardRow.Back, 2).Stars = 3;
            GiveUnit("peikko", false, BoardRow.Back, 3).Stars = 3;
            SelectDecor(CurrentScene);
            Send(Command.Ready(0, State.Round));
            if (_replay != null) FinishReplay();
            if (State.Phase != RunPhase.Won || State.Round != 14 ||
                _session.Page.Q<Label>("campReceipt") == null ||
                !_session.Page.Query<Label>().ToList().Any(l => l.text == UiText.T("ui.end.demo")) ||
                !_session.Page.Query<Button>().ToList().Any(b => b.text == UiText.T("ui.end.copy")))
            {
                Fail("Fin de démo incomplète");
                yield break;
            }
            yield return capture("163-fin-demo");
            yield return capture("164-victoire");
            yield return capture("178-bilan-victoire");
            yield return capture("169-3-ui-lot3-victoire-demo");
        }

        /// <summary>Fin de partie (06-fin) : Aurun seul au dernier round avec un point de Voile.</summary>
        private IEnumerator EndShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            _session.Run.Engine.AdvanceRival(State, _session.Run.Engine.FinalRound);
            State.Round = _session.Run.Engine.FinalRound;
            State.MiniBossWins = 2;
            State.EliteWins = 2;
            State.Veil = 1;
            EarlierRounds();
            SelectDecor(CurrentScene);
            Send(Command.Ready(0, State.Round));
            if (_replay != null) FinishReplay();
            if (State.Phase != RunPhase.Lost) { Fail("fin de partie absente"); yield break; }
            yield return capture("06-fin");
            yield return capture("178-bilan-defaite");
            yield return capture("156-fin-domaine");
            var demo = CampProfile.New();
            Camp(demo);
            yield return capture("34a-campement-base");
            demo.Discover(Heroes.Id(0));
            Camp(demo, CampPlace.Bestiary);
            yield return capture("153-bestiaire");
            _showBestiaryDetail();
            yield return capture("153-bestiaire-detail");
            _showBestiaryDetail = null;
            demo.Settle("demo", State);
            demo.Archives = 32;
            demo.UnlockTier(1, 1);
            demo.UnlockTier(2, 2);
            demo.UnlockTier(3, 1);
            demo.MaxThreat = 4;
            demo.ChooseThreat(3);
            var badged = CampProfile.New();
            badged.Archives = 12;
            Camp(badged);
            yield return capture("157-domaine-badges");
            Camp(demo);
            yield return capture("34b-campement-ameliore");
            Camp(demo, walkDirection: 2, walkFrame: 0, startFeet: DomainPaths.Node((int)CampPlace.Workshop));
            yield return capture("34e-domaine-marche");
            Camp(CampProfile.New(), CampPlace.Fire);
            yield return capture("135c-reliques-domaine");
            Camp(demo, CampPlace.Workshop);
            yield return capture("34-campement");
            Camp(demo, CampPlace.Tent);
            yield return capture("34c-arbre");
            yield return capture("165-arbre-talents");
            Camp(demo, CampPlace.Gate);
            yield return capture("34d-menace");
            demo.Archives = 80;
            demo.UnlockTier(4, 2);
            Camp(demo, CampPlace.Gate);
            yield return capture("137-choix-heros");
            yield return capture("138-portail");
            for (int index = 0; index < Heroes.Count; index++)
            {
                demo.SelectHero(index);
                for (int tier = 1; tier <= 4; tier++) demo.SelectOption(tier, tier % 2 + 1);
                Camp(demo, CampPlace.Tent);
                yield return capture((index < 4 ? "137-arbre-" : "138-arbre-") + Heroes.Id(index));
            }
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            Player.Rank = 4;
            GiveUnit("fab", false, BoardRow.Front, 1);
            GiveUnit("lysanne", false, BoardRow.Back, 1);
            GiveUnit("yunnah", false, BoardRow.Back, 3);
            Prepare();
            yield return null;
            yield return capture("138-recrues");
            RunEngine.ApplyTree(State, 0, HeroTree.WithChoices(3, c3: 1));
            RefreshPreparation(false);
            yield return null;
            var principal = _unitCells.First(x => x.unit.Hero);
            var definition = _session.Run.Engine.PreparedDefinition(State, principal.unit, 0);
            Inspect(principal.cell, definition, bearer: principal.unit)();
            yield return capture("165-familles-heros");
            HideTip();

            // Duel d’exposition : les deux sièges coop ne peuvent pas choisir le même héros.
            CreateRun(ReferenceSeed);
            var engine = Data.PrototypeManor.CreateEngine(_database, 22, hero: 2);
            var poison = new HeroTree { Hero = 2, Unlocked = 1, Choice1 = 1 };
            var rival = RunEngine.HeroDefinition(DataFor("peikko").ToDefinition(), poison);
            _session.Run = new SoloRun(engine, ReferenceSeed, _ => new[]
            {
                new RunEnemy(new UnitPlacement(rival, CombatSide.Enemy, BoardRow.Back, 2), 1)
            });
            RunEngine.ApplyTree(State, 0, new HeroTree { Hero = 2, Unlocked = 1, Choice1 = 2 });
            _lesson = Lesson.Off;
            Prepare();
            Send(Command.Ready(0, State.Round));
            bool Visible(string id) => _replay.Pieces.Any(p => !p.Dead && p.Unit.Id == id);
            if (_replay == null) { Fail("duel de Peikko absent"); yield break; }
            while (!Visible("tourelle-feu") || !Visible("tourelle-poison"))
                if (!_replay.Step()) { Fail("tourelles de Peikko absentes"); yield break; }
            _age = _elapsed = .15f;
            DrawFrame();
            _animate?.Invoke();
            yield return capture("166-peikko-tourelles");
        }

        /// <summary>
        /// Scénario forcé et déterministe (graine 17) : deux copies d'une offre déjà possédées, l'achat de la troisième
        /// déclenche la fusion, puis la fenêtre d'Éveil (02c-eveil). L'état est préparé directement, comme une sauvegarde.
        /// </summary>
        private IEnumerator FusionShots(Func<string, IEnumerator> capture)
        {
            CreateRun(ReferenceSeed);
            _lesson = Lesson.Off;
            int slot = Array.FindIndex(Player.Offers, id => !string.IsNullOrEmpty(id) && _session.Run.Engine.AwakeningOptions(id).Count == 2);
            if (slot < 0) { Application.Quit(1); yield break; }
            string unitId = Player.Offers[slot];
            string otherId = Player.Offers.FirstOrDefault(id => !string.IsNullOrEmpty(id) && id != unitId);
            RunUnit Give(string id, bool bench, BoardRow row, int column) => GiveUnit(id, bench, row, column);
            BoardRow Other(BoardRow row) => row == BoardRow.Front ? BoardRow.Back : BoardRow.Front;
            Player.Lueurs = 20;
            Give(unitId, false, DataFor(unitId).RecommendedRow, 2);
            Give(unitId, true, BoardRow.Front, 0);
            Give(unitId, true, BoardRow.Front, 1).Stars = 2;
            Give(unitId, true, BoardRow.Front, 2).Stars = 2;
            var misplaced = otherId == null ? null : Give(otherId, false, Other(DataFor(otherId).RecommendedRow), 3);
            Prepare();
            foreach (var (unit, cell) in _unitCells)
                if (unit.Id == unitId) cell.AddToClassList("kin");
            yield return capture("02b2-fusion-boutique");
            yield return capture("160-fusion-compteur");
            Send(Command.ToggleLock(0, State.Round, slot));
            yield return capture("169-2-ui-lot2-boutique-fusion-verrouillage");
            Send(Command.ToggleLock(0, State.Round, slot));
            Send(Command.Buy(0, State.Round, slot, unitId));
            if (_fusionOverlay == null) { Application.Quit(1); yield break; }
            _holdFusionShot = true;
            yield return new WaitForSecondsRealtime(.5f);
            yield return capture("164-fusion-celebree");
            yield return capture("02b3-fusion");
            _holdFusionShot = false;
            float limit = Time.realtimeSinceStartup + 3;
            while (_fusionOverlay != null && Time.realtimeSinceStartup < limit) yield return null;
            if (_fusionOverlay != null) { Fail("Fusion toujours active après 3 s"); yield break; }
            if (_awakeningOverlay == null) { Application.Quit(1); yield break; }
            yield return capture("02c-eveil");
            var awakened = RunEngine.PendingAwakenings(Player).FirstOrDefault();
            CloseAwakening();
            if (awakened == null) { Application.Quit(1); yield break; }
            Send(Command.ChooseAwakening(0, State.Round, awakened.InstanceId, 0));
            if (misplaced != null)
            {
                // Glissement simulé : teinte des cases, ligne de pénalité et flèche vers la première cible.
                var tile = _allyTiles.FirstOrDefault(x => x.Unit == null && x.Row != DataFor(otherId).RecommendedRow) ??
                    _allyTiles.FirstOrDefault(x => x.Unit == null);
                var ghost = DragGhost(misplaced, out var line);
                // Laisser passer deux mises en page : les cases viennent d’être recréées par ChooseAwakening.
                var timeout = StartCoroutine(FrameTimeout("glissement"));
                yield return null;
                yield return new WaitForEndOfFrame();
                yield return null;
                StopCoroutine(timeout);
                if (tile != null)
                {
                    var local = _session.Page.WorldToLocal(tile.Cell.worldBound.center);
                    SetPosition(ghost, local.x, local.y);
                    UpdateRoleHints(misplaced, tile.Cell, line);
                }
                yield return capture("02d-eveil-plateau");
                ghost.RemoveFromHierarchy();
                EndRoleHints();
                // Rappel sur Prêt : une place se libère (rang 2) et une unité attend au banc.
                Player.Rank = 2;
                Give(otherId, true, BoardRow.Front, 1);
                RefreshPreparation(true);
                PressReady();
                yield return capture("02e-rappel-pret");
            }
            CloseRelic();
            var rayat = Give("rayat", true, BoardRow.Back, 2);
            rayat.Stars = 3;
            rayat.PendingAwakening = true;
            ShowAwakening(rayat);
            yield return capture("157-eveil-3etoiles");
            CloseAwakening();
            CreateRun(ReferenceSeed);
            State.HeroXp = 10;
            Prepare();
            yield return capture("157-heros-niveau");
        }
    }
}
