using System;
using System.Collections;
using System.IO;
using System.Linq;
using RogueLikeGame.Gameplay.Combat;
using RogueLikeGame.Gameplay.Run;
using UnityEngine;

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
            Application.Quit();
        }
    }
}
