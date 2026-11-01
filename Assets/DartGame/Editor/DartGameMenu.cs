using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DartGame.Editor
{
    /// <summary>Editor helpers: open the dart scene, put it first in the build list, reset saved darts.</summary>
    [InitializeOnLoad]
    public static class DartGameMenu
    {
        public const string ScenePath = "Assets/DartGame/Scenes/DartGame.unity";
        const string OpenedKey = "DartGame.SceneOpenedOnce";

        static DartGameMenu()
        {
            // The first time the project is opened, jump straight into the dart scene.
            EditorApplication.delayCall += () =>
            {
                if (EditorPrefs.GetBool(OpenedKey, false) || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                EditorPrefs.SetBool(OpenedKey, true);
                var active = EditorSceneManager.GetActiveScene();
                if (active.path == ScenePath || active.isDirty || !File.Exists(ScenePath)) return;
                EditorSceneManager.OpenScene(ScenePath);
            };
        }

        [MenuItem("DARTFORGE/Dart-Szene öffnen", priority = 20)]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("DARTFORGE/Im Editor spielen", priority = 21)]
        public static void OpenAndPlay()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("DARTFORGE/Dart-Szene als Start-Szene für Builds setzen", priority = 40)]
        public static void MakeFirstBuildScene()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("DARTFORGE: " + ScenePath + " ist jetzt die erste Szene in den Build-Einstellungen.");
        }

        [MenuItem("DARTFORGE/Gespeicherte Darts zurücksetzen", priority = 60)]
        public static void ResetDarts()
        {
            string path = Path.Combine(Application.persistentDataPath, "dart_designs.json");
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("DARTFORGE", "Es sind keine gespeicherten Darts vorhanden.", "OK");
                return;
            }
            if (EditorUtility.DisplayDialog("DARTFORGE", "Alle selbst gebauten Darts löschen und die Vorlagen wiederherstellen?", "Zurücksetzen", "Abbrechen"))
            {
                File.Delete(path);
                Debug.Log("DARTFORGE: gespeicherte Darts gelöscht (" + path + ").");
            }
        }

        [MenuItem("DARTFORGE/Speicherordner öffnen", priority = 61)]
        public static void RevealSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }
    }
}
