using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpookyTreats.EditorTools
{
    /// <summary>
    /// One-time project setup when the package is imported: creates the game scene, adds it to the
    /// build, and sets orientation (portrait on phones, any way on tablets) and product name. Also adds a "Spooky Treats" menu.
    /// The game itself needs no scene objects: it builds itself at runtime (see GameBootstrap).
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/SpookyTreats/Scenes/SpookyTreats.unity";
        const string DoneKey = "SpookyTreats.SetupDone.v1";

        static ProjectSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorPrefs.GetBool(DoneKey + "." + Application.dataPath, false) && File.Exists(ScenePath)) return;
            Setup(false);
            EditorPrefs.SetBool(DoneKey + "." + Application.dataPath, true);
        }

        [MenuItem("Spooky Treats/Set Up Project", false, 0)]
        static void SetupMenu()
        {
            Setup(true);
            EditorUtility.DisplayDialog("Spooky Treats", "Scene created, added to Build Settings and portrait mode set.\nOpen the scene and press Play.", "OK");
        }

        static void Setup(bool openScene)
        {
            if (!File.Exists(ScenePath)) CreateScene();
            AddSceneToBuild();
            PlayerSettings.productName = "Spooky Treats";
            // Auto-rotation is allowed here; at runtime GameApp keeps phones in portrait and lets tablets turn sideways.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;

            // Open the game scene automatically when the current scene is an empty, unsaved one.
            Scene active = SceneManager.GetActiveScene();
            bool emptyUntitled = string.IsNullOrEmpty(active.path) && !active.isDirty;
            if (openScene || emptyUntitled)
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Spooky Treats] Project set up. Open " + ScenePath + " and press Play.");
        }

        static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            GameObject cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            Camera c = cam.AddComponent<Camera>();
            c.orthographic = true;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.06f, 0.04f, 0.13f);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.AddComponent<AudioListener>();
            SceneManager.MoveGameObjectToScene(cam, scene);

            GameObject app = new GameObject("SpookyTreats");
            app.AddComponent<SpookyTreats.Game.GameApp>();
            SceneManager.MoveGameObjectToScene(app, scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
        }

        static void AddSceneToBuild()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int index = scenes.FindIndex(s => s.path == ScenePath);
            if (index >= 0) scenes.RemoveAt(index);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        [MenuItem("Spooky Treats/Open Game Scene", false, 1)]
        static void OpenScene()
        {
            if (!File.Exists(ScenePath)) Setup(false);
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        /// <summary>Enters Play mode and runs the end-to-end PLAY button test (results in the Console).</summary>
        [MenuItem("Spooky Treats/Test Play Button", false, 2)]
        static void TestPlayButton()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Spooky Treats", "Stop Play mode first, then run the test again.", "OK");
                return;
            }
            if (!File.Exists(ScenePath)) Setup(false);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SpookyTreats.Game.PlayButtonSelfTest.Request();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Spooky Treats/Reset Saved Progress", false, 20)]
        static void ResetProgress()
        {
            PlayerPrefs.DeleteKey("spooky_treats_progress_v1");
            PlayerPrefs.Save();
            Debug.Log("[Spooky Treats] Saved progress cleared.");
        }

        [MenuItem("Spooky Treats/Unlock All Levels (testing)", false, 21)]
        static void UnlockAll()
        {
            SpookyTreats.Core.ProgressData p = SpookyTreats.Core.ProgressData.Deserialize(PlayerPrefs.GetString("spooky_treats_progress_v1", ""));
            p.UnlockedLevel = SpookyTreats.Core.ProgressData.LevelCount;
            PlayerPrefs.SetString("spooky_treats_progress_v1", p.Serialize());
            PlayerPrefs.Save();
            Debug.Log("[Spooky Treats] All 50 levels unlocked.");
        }
    }
}
