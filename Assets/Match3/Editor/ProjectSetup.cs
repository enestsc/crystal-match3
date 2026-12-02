using System.Collections.Generic;
using System.IO;
using Match3Workshop.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Match3Workshop.Editor
{
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Match3/Scenes/Match3.unity";

        static ProjectSetup() { EditorApplication.delayCall += EnsureScene; }

        private static void EnsureScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureScene;
                return;
            }
            Scene current = SceneManager.GetActiveScene();
            // Unity rejects additive scene creation beside an unsaved Untitled scene.
            // Keep user edits intact; only replace an untouched default scene automatically.
            if (current.IsValid() && string.IsNullOrEmpty(current.path) && current.isDirty) return;
            CreateScene();
        }

        [MenuItem("Tools/Match3 Workshop/Open Playable Scene")]
        public static void OpenPlayableScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) CreateScene(true);
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static void CreateScene(bool allowDiscardUntitled = false)
        {
            Directory.CreateDirectory("Assets/Match3/Scenes");
            AssetDatabase.Refresh();
            Scene previous = SceneManager.GetActiveScene();
            bool replaceUntitled = previous.IsValid() && string.IsNullOrEmpty(previous.path);
            if (replaceUntitled && previous.isDirty && !allowDiscardUntitled) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                replaceUntitled ? NewSceneMode.Single : NewSceneMode.Additive);
            GameObject root = new GameObject("Match3 Workshop");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<Match3View>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!replaceUntitled && previous.IsValid() && previous.isLoaded)
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(entry => entry.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            Debug.Log("Match3 Workshop ready. Open Tools > Match3 Workshop > Open Playable Scene, then press Play.");
        }
    }
}
