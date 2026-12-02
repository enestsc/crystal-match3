#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Match3Workshop.Core;
using UnityEngine;

namespace Match3Workshop.Unity
{
    // Development-only engine capture/smoke tool; excluded from release players.
    public sealed class PortfolioSmokeRunner : MonoBehaviour
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private string outputFolder;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Application.isEditor) return;
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--portfolio-output");
            if (index < 0 || index + 1 >= args.Length) return;
            Begin(args[index + 1]);
        }
        public static void Begin(string folder)
        {
            var runner = new GameObject("Portfolio Smoke Capture").AddComponent<PortfolioSmokeRunner>();
            runner.outputFolder = folder;
        }
        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Screen.SetResolution(1100, 920, false);
            yield return null;
            Match3View view = UnityEngine.Object.FindFirstObjectByType<Match3View>();
            if (view == null) throw new InvalidOperationException("No game view to capture.");
            yield return Capture(view);
        }
        private static void Set(Match3View view, string field, object value)
        { typeof(Match3View).GetField(field, Private).SetValue(view, value); }
        private static T Get<T>(Match3View view, string field)
        { return (T)typeof(Match3View).GetField(field, Private).GetValue(view); }
        private static void Call(Match3View view, string method, params object[] args)
        { typeof(Match3View).GetMethod(method, Private).Invoke(view, args); }

        private IEnumerator Capture(Match3View view)
        {
            Application.runInBackground = true;
            Debug.Log("Portfolio capture coroutine started.");
            string folder = outputFolder;
            Directory.CreateDirectory(folder);
            Set(view, "levelIndex", 0);
            Set(view, "seed", 41);
            Call(view, "Restart");
            yield return new WaitForSecondsRealtime(2);
            Debug.Log("Portfolio capture waiting for rendered frame.");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "01-gameplay.png"));
            yield return new WaitForSecondsRealtime(.5f);
            for (int move = 0; move < 3; move++)
            {
                Match3Game game = Get<Match3Game>(view, "game");
                Cell from, to;
                if (!BoardRules.TryFindLegalMove(game.Snapshot(), out from, out to))
                    throw new InvalidOperationException("No legal move in capture game.");
                int movesBefore = game.MovesLeft;
                Call(view, "Select", from); Call(view, "Select", to);
                if (move == 0)
                {
                    yield return null;
                    Set(view, "settingsOpen", true);
                    float progress = Get<float>(view, "animationProgress");
                    yield return new WaitForSecondsRealtime(.4f);
                    if (Math.Abs(progress - Get<float>(view, "animationProgress")) > .0001f)
                        throw new InvalidOperationException("Resolution advanced while paused.");
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "03-pause-settings.png"));
                    yield return new WaitForSecondsRealtime(.4f);
                    Set(view, "settingsOpen", false);
                }
                float deadline = Time.realtimeSinceStartup + 25;
                while (Get<bool>(view, "busy") && Time.realtimeSinceStartup < deadline) yield return null;
                if (Get<bool>(view, "busy") || game.MovesLeft != movesBefore - 1 || BoardRules.FindMatches(game.Snapshot()).Count != 0)
                    throw new InvalidOperationException("Play Mode move failed to settle correctly.");
            }
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "02-special-crystal.png"));
            yield return new WaitForSecondsRealtime(1);
            Match3Game final = Get<Match3Game>(view, "game");
            string report = "PASS: Unity rendered runtime startup; three seeded legal moves through view selection; " +
                "one move charged per swap; stable settled boards; pause freezes resolution. " +
                "Final moves=" + final.MovesLeft + ", collected=" + final.Collected + ", score=" + final.Score + ". " +
                "ScreenCapture PNGs are actual Game view output. OS pointer/keyboard and audio listening are separate checks.";
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Path.Combine(folder, "capture-report.txt"), report);
            Debug.Log(report);
            if (!Application.isEditor) Application.Quit(0);
        }
    }
}

#endif
