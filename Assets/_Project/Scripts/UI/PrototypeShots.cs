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
            yield return FusionShots(Capture);
            Application.Quit();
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
            RunUnit Give(string id, bool bench, BoardRow row, int column)
            {
                var unit = new RunUnit { InstanceId = State.NextUnitId++, Id = id, OnBench = bench, Row = row, Column = column };
                Player.Units.Add(unit);
                return unit;
            }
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
