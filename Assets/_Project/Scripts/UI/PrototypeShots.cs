using System;
using System.Collections;
using System.IO;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;
using UnityEngine.UIElements;

namespace RogueLikeGame.UI
{
    public sealed partial class PrototypeGameController
    {
        private bool _shooting;
        private Action _showOffer;

        private void StartShots()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-autoshot");
            if (index < 0 || index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1])) return;
            _shooting = true;
            StartCoroutine(Shots(args[index + 1]));
        }

        private IEnumerator Shots(string folder)
        {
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
                yield return null;
                // Les cases viennent d’être mises en page : recalculer la ruée et les effets avant la capture.
                if (_replay != null) { UpdateStrike(); _animate?.Invoke(); }
                yield return new WaitForEndOfFrame();
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error);
                    Application.Quit(1);
                }
                finally { Destroy(texture); }
            }

            // Le fondu du splash est composé après l'UI, même en fin de trame.
            while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
            yield return Capture("01-titre");
            bool hadPreference = PlayerPrefs.HasKey(TutorialKey);
            int previous = PlayerPrefs.GetInt(TutorialKey);
            try
            {
                PlayerPrefs.DeleteKey(TutorialKey);
                CreateRun(17);
                Prepare();
            }
            finally
            {
                if (hadPreference) PlayerPrefs.SetInt(TutorialKey, previous);
                else PlayerPrefs.DeleteKey(TutorialKey);
            }
            yield return Capture("02a-peikko");
            _lesson = Lesson.Off;
            Prepare();
            yield return Capture("02-preparation");
            if (_showOffer == null) { Application.Quit(1); yield break; }
            _showOffer();
            yield return Capture("02b-info-unite");
            HideTip();
            int slot = Array.FindIndex(Player.Offers, id => !string.IsNullOrEmpty(id) && DataFor(id).Cost <= Player.Lueurs);
            if (slot < 0) { Application.Quit(1); yield break; }
            Send(Command.Buy(0, State.Round, slot, Player.Offers[slot]));
            if (_selected == null) { Application.Quit(1); yield break; }
            Send(Command.Move(0, State.Round, _selected.InstanceId, 1, BoardRow.Front, false));
            if (Deployed == 0) { Application.Quit(1); yield break; }
            yield return Capture("03-placement");
            Send(Command.Ready(0, State.Round));
            if (_replay == null) { Application.Quit(1); yield break; }
            while (_replay.Cursor < _run.Combat.Events.Count / 2 && _replay.Step()) { }
            _age = _elapsed = .15f;
            DrawFrame();
            _animate?.Invoke();
            yield return Capture("04-combat");
            FinishReplay();
            yield return Capture("05-resultat");
            bool reduced = _reduced;
            _reduced = false;
            try
            {
                yield return FusionShots(Capture);
                yield return SynergyShots(Capture);
                yield return StrikeShots(Capture);
                yield return RelicShots(Capture);
                yield return EndShots(Capture);
            }
            finally { _reduced = reduced; }
            Application.Quit();
        }

        private RunUnit GiveUnit(string id, bool bench, BoardRow row, int column)
        {
            var unit = new RunUnit { InstanceId = State.NextUnitId++, Id = id, OnBench = bench, Row = row, Column = column };
            Player.Units.Add(unit);
            return unit;
        }

        private static void Fail(string reason)
        {
            Console.Error.WriteLine("autoshot : " + reason);
            Application.Quit(1);
        }

        /// <summary>Synergies (02g, 02h) et confirmation de vente (02f) : plateau Terre et Néant, un gobelin au banc.</summary>
        private IEnumerator SynergyShots(Func<string, IEnumerator> capture)
        {
            CreateRun(17);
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
            yield return capture("02h-frise-prevue");
            var lines = SynergyView.Lines(Synergies, DeployedDefinitions());
            if (lines.Count == 0 || !_familyTips.TryGetValue(lines[0].Data, out var open)) { Fail("synergies absentes"); yield break; }
            open();
            LightFamily(lines[0].Data, true);
            yield return capture("02g-synergies");
            HideTip();
            LightFamily(lines[0].Data, false);
            // Le gobelin du banc rejoint le plateau : le palier « Peuple gobelin » s'allume (animation et son).
            Send(Command.Move(0, State.Round, goblin.InstanceId, 4, BoardRow.Back, false));
            yield return new WaitForSecondsRealtime(.12f);
            yield return capture("02h-palier");
            var bench = GiveUnit("haraald", true, BoardRow.Front, 0);
            RefreshPreparation(true);
            Sell(bench);
            yield return capture("02f-vente");
            _page.parent.Q(className: "veil")?.RemoveFromHierarchy();
            _page.SetEnabled(true);
        }

        /// <summary>
        /// Attaques visibles : un projectile en vol (04c), le cut-in d'une Ultime (04b) puis son souffle sur les cases
        /// touchées (04d). Combat réel du round 1 avec une lanceuse de bombes et une lanceuse de sorts à l'arrière.
        /// </summary>
        private IEnumerator StrikeShots(Func<string, IEnumerator> capture)
        {
            CreateRun(17);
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
                _replay = new CombatReplay(_run.Combat);
                while (_replay.Step())
                    if (found()) return true;
                return false;
            }
            void Pose(float strike, float age)
            {
                DrawFrame();
                BeginStrike();
                CloseCutIn();
                _strikeAge = strike;
                _age = _elapsed = age;
                _animate?.Invoke();
                UpdateStrike();
            }
            bool Thrown()
            {
                if (!_replay.Casting || _replay.CastTargets.Count == 0) return false;
                var kind = StrikeStyle.Of(_run.Combat.Units[_replay.Caster].Definition, _replay.CastSlot);
                return kind != StrikeKind.Melee && kind != StrikeKind.Support;
            }
            if (!Seek(Thrown)) { Fail("aucun projectile"); yield break; }
            Pose(.4f, .4f);
            yield return capture("04c-projectile");
            if (!Seek(() => _replay.Casting && _replay.CastSlot == SkillSlot.Ultimate)) { Fail("aucune Ultime"); yield break; }
            Pose(0, 0);
            var caster = _run.Combat.Units[_replay.Caster];
            OpenCutIn(caster.Definition);
            DrawCutIn(.45f);
            yield return capture("04b-ultime");
            CloseCutIn();
            if (_replay.Step())
            {
                _flash = true;
                Pose(PresentationMath.Wind + .12f, .03f);
                yield return capture("04d-ultime-zone");
            }
            FinishReplay();
        }

        /// <summary>Récompense de l'élite au round 7 : cartes et confirmation (05b), porteur (05c), relique portée (05d).</summary>
        private IEnumerator RelicShots(Func<string, IEnumerator> capture)
        {
            CreateRun(17);
            _lesson = Lesson.Off;
            State.Round = 7;
            Player.Rank = 3;
            Player.RelicPending = true;
            var thierry = GiveUnit("thierry", false, BoardRow.Front, 1);
            GiveUnit("haraald", false, BoardRow.Front, 2);
            GiveUnit("dagslys", false, BoardRow.Back, 2);
            Prepare();
            ShowRelicChoice();
            if (_relicOverlay == null) { Fail("relique absente"); yield break; }
            _pickRelic(Relic.Razolnilas);
            yield return capture("05b-relique");
            _confirmRelic();
            if (_relicOverlay == null || Player.Relics.Count == 0) { Fail("porteur absent"); yield break; }
            yield return capture("05c-porteur");
            CloseRelic();
            Send(Command.EquipRelic(0, State.Round, thierry.InstanceId));
            yield return capture("05d-relique-portee");
        }

        /// <summary>Fin de partie (06-fin) : la graine 17 jouée avec Auron seul jusqu'à la chute du Voile.</summary>
        private IEnumerator EndShots(Func<string, IEnumerator> capture)
        {
            CreateRun(17);
            _lesson = Lesson.Off;
            for (int guard = 0; guard < 20 && State.Phase == RunPhase.Preparation; guard++)
            {
                if (Player.RelicPending) _run.Send(Command.ChooseRelic(0, State.Round, Relic.ControlSeal));
                Send(Command.Ready(0, State.Round));
                if (_replay == null) break;
                FinishReplay();
            }
            if (State.Phase == RunPhase.Preparation) { Fail("fin de partie absente"); yield break; }
            yield return capture("06-fin");
        }

        /// <summary>
        /// Scénario forcé et déterministe (graine 17) : deux copies d'une offre déjà possédées, l'achat de la troisième
        /// déclenche la fusion, puis la fenêtre d'Éveil (02c-eveil). L'état est préparé directement, comme une sauvegarde.
        /// </summary>
        private IEnumerator FusionShots(Func<string, IEnumerator> capture)
        {
            CreateRun(17);
            _lesson = Lesson.Off;
            int slot = Array.FindIndex(Player.Offers, id => !string.IsNullOrEmpty(id) && _run.Engine.AwakeningOptions(id).Count == 2);
            if (slot < 0) { Application.Quit(1); yield break; }
            string unitId = Player.Offers[slot];
            string otherId = Player.Offers.FirstOrDefault(id => !string.IsNullOrEmpty(id) && id != unitId);
            RunUnit Give(string id, bool bench, BoardRow row, int column) => GiveUnit(id, bench, row, column);
            BoardRow Other(BoardRow row) => row == BoardRow.Front ? BoardRow.Back : BoardRow.Front;
            Player.Lueurs = 20;
            Give(unitId, false, DataFor(unitId).RecommendedRow, 2);
            Give(unitId, true, BoardRow.Front, 0);
            var misplaced = otherId == null ? null : Give(otherId, false, Other(DataFor(otherId).RecommendedRow), 3);
            Prepare();
            foreach (var (unit, cell) in _unitCells)
                if (unit.Id == unitId) cell.AddToClassList("kin");
            yield return capture("02b2-fusion-boutique");
            Send(Command.Buy(0, State.Round, slot, unitId));
            if (_fusionOverlay == null) { Application.Quit(1); yield break; }
            yield return new WaitForSecondsRealtime(.5f);
            yield return capture("02b3-fusion");
            float limit = Time.realtimeSinceStartup + 3;
            while (_fusionOverlay != null && Time.realtimeSinceStartup < limit) yield return null;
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
                BeginRoleHints(misplaced);
                var ghost = Box(_page, "ghost");
                Portrait(ghost, misplaced.Id);
                var line = Text(ghost, "", "roleLine");
                // Laisser passer deux mises en page : les cases viennent d’être recréées par ChooseAwakening.
                yield return null;
                yield return new WaitForEndOfFrame();
                yield return null;
                if (tile != null)
                {
                    var local = _page.WorldToLocal(tile.Cell.worldBound.center);
                    ghost.style.left = local.x + 10;
                    ghost.style.top = local.y + 10;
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
        }
    }
}
