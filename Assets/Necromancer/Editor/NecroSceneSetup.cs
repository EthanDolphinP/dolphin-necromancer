using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Necro.EditorTools
{
    /// <summary>Creates and opens the game scene the first time the project loads, so pressing Play just works.</summary>
    [InitializeOnLoad]
    public static class NecroSceneSetup
    {
        public const string ScenePath = "Assets/Necromancer/Scenes/Necromancer.unity";

        static NecroSceneSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(ScenePath)) return;
                var active = EditorSceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty) CreateScene();
                else Debug.Log("Necromancer: use the menu Dolphin Necromancer > Create Game Scene to set up the game scene.");
            };
        }

        public static void EnsureSceneExists()
        {
            if (!File.Exists(ScenePath)) CreateScene();
        }

        [MenuItem("Dolphin Necromancer/Create Game Scene")]
        public static void CreateSceneMenu() => CreateScene();

        [MenuItem("Dolphin Necromancer/Open Game Scene")]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Dolphin Necromancer/Delete Save (Phylactery and Codex)")]
        public static void DeleteSave()
        {
            var p = Path.Combine(Application.persistentDataPath, "necro_meta.json");
            if (File.Exists(p)) File.Delete(p);
            Debug.Log("Necromancer save deleted: " + p);
        }

        static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7;
            cam.transform.position = new Vector3(0, 0.4f, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.03f, 0.04f);
            new GameObject("NecroGame").AddComponent<NecroBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            AssetDatabase.Refresh();
            Debug.Log("Necromancer: game scene ready at " + ScenePath + ". Press Play.");
        }
    }
}
