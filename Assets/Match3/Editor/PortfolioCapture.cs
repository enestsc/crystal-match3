using System;
using System.IO;
using Match3Workshop.Tests;
using Match3Workshop.Unity;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Match3Workshop.Editor
{
    // Both the editor menu and the development player use the same runtime smoke runner.
    [InitializeOnLoad]
    public static class PortfolioCapture
    {
        private const string Pending = "Match3Workshop.PortfolioCapture";
        static PortfolioCapture() { EditorApplication.playModeStateChanged += OnPlayMode; }

        public static void BuildCapturePlayer()
        {
            CoreRuleTestMenu.Run();
            Directory.CreateDirectory("Builds/Portfolio");
            BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Match3/Scenes/Match3.unity" },
                locationPathName = "Builds/Portfolio/CrystalMatch3.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Capture player build failed: " + result.summary.result);
            Debug.Log("PASS: Windows development player build.");
        }

        [MenuItem("Tools/Match3 Workshop/Capture Portfolio Screenshots")]
        public static void StartSession()
        {
            // executeMethod can run before the editor finishes loading its initial scene.
            double readyAt = EditorApplication.timeSinceStartup + 4;
            EditorApplication.CallbackFunction begin = null;
            begin = () =>
            {
                if (EditorApplication.timeSinceStartup < readyAt || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                EditorApplication.update -= begin;
                BeginCapture();
            };
            EditorApplication.update += begin;
        }

        private static void BeginCapture()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Capture requires a graphical editor outside Play Mode.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save the current scene before starting a capture session.");
            CoreRuleTestMenu.Run();
            EditorSceneManager.OpenScene("Assets/Match3/Scenes/Match3.unity");
            SessionState.SetBool(Pending, true);
            EditorWindow gameWindow = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            gameWindow.maximized = true;
            gameWindow.Focus();
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.SetBool(Pending, false);
            EditorApplication.delayCall += () => PortfolioSmokeRunner.Begin(
                Environment.GetEnvironmentVariable("MATCH3_CAPTURE_OUTPUT") ?? Path.GetFullPath("Docs/Screenshots"));
        }
    }
}
