using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Lumenvale.EditorTools
{
    /// <summary>
    /// Sets the whole project up by itself the first time it is opened in Unity:
    /// the URP render settings, the placeholder materials, the art-slot asset and the
    /// level scene. It only ever creates what is missing, so it never overwrites your work.
    /// You can run it again from the menu:  Lumenvale > Set Up Project.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string Root = "Assets/Lumenvale";
        const string SettingsFolder = Root + "/Settings";
        const string MaterialFolder = Root + "/Materials";
        const string SceneFolder = Root + "/Scenes";

        public const string ScenePath = SceneFolder + "/Level01.unity";
        const string ThemePath = SettingsFolder + "/LevelTheme.asset";
        const string RendererPath = SettingsFolder + "/Lumenvale_Renderer.asset";
        const string PipelinePath = SettingsFolder + "/Lumenvale_URP.asset";
        const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        static ProjectSetup()
        {
            if (Application.isBatchMode) return; // build machines call Run() themselves
            EditorApplication.delayCall += FirstOpen;
        }

        static void FirstOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) return;

            Run();
            EditorUtility.DisplayDialog("Lumenvale is ready",
                "The level scene has been created and opened.\n\nPress the Play button (the triangle at the top of the window) to try it.",
                "OK");
        }

        [MenuItem("Lumenvale/Set Up Project (keeps your changes)", priority = 0)]
        public static void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Run();
        }

        [MenuItem("Lumenvale/Open Level 01", priority = 1)]
        public static void OpenLevel()
        {
            if (!File.Exists(ScenePath)) { RunFromMenu(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Lumenvale/Rebuild Placeholder Materials (resets their colours)", priority = 20)]
        public static void RebuildMaterials()
        {
            var theme = AssetDatabase.LoadAssetAtPath<LevelTheme>(ThemePath);
            if (theme)
            {
                // Empty the placeholder material slots, delete the old files, then make fresh ones.
                foreach (FieldInfo field in typeof(LevelTheme).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (field.FieldType != typeof(Material)) continue;
                    string path = AssetDatabase.GetAssetPath(field.GetValue(theme) as Material);
                    if (!string.IsNullOrEmpty(path) && path.StartsWith(MaterialFolder)) field.SetValue(theme, null);
                }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));

            EnsureFolder(MaterialFolder);
            EnsureFolder(SettingsFolder);
            EnsureTheme();
            AssetDatabase.SaveAssets();
            Debug.Log("[Lumenvale] Placeholder materials rebuilt.");
        }

        public static void Run()
        {
            EnsureFolder(SettingsFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(SceneFolder);

            ApplyPlayerSettings();
            EnsureRenderPipeline();
            LevelTheme theme = EnsureTheme();
            EnsureScene(theme);

            AssetDatabase.SaveAssets();
            Debug.Log("[Lumenvale] Project set up. Open " + ScenePath + " and press Play.");
        }

        // ------------------------------------------------------------------ player settings

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Rinimini Games";
            PlayerSettings.productName = "Lumenvale";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.rinimini.lumenvale");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.rinimini.lumenvale");

            // Landscape only (joystick left, buttons right).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }

        // ------------------------------------------------------------------ URP

        static void EnsureRenderPipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset) return;

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                // The renderer needs this data file from the URP package for bloom & co. to work.
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
                AssetDatabase.CreateAsset(renderer, RendererPath);

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = true;      // needed for glow
                pipeline.msaaSampleCount = 4;     // smooth edges
                pipeline.shadowDistance = 45f;
                pipeline.maxAdditionalLightsCount = 8;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;

            // Make every quality level use the same pipeline.
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        // ------------------------------------------------------------------ theme + materials

        static LevelTheme EnsureTheme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<LevelTheme>(ThemePath);
            if (!theme)
            {
                theme = ScriptableObject.CreateInstance<LevelTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            // Create simple materials for empty slots and save each one as a file,
            // so they can be tweaked in the Inspector and are included in builds.
            theme.FillMissingMaterials();
            foreach (FieldInfo field in typeof(LevelTheme).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(Material)) continue;
                var material = field.GetValue(theme) as Material;
                if (!material || AssetDatabase.Contains(material)) continue;

                string path = MaterialFolder + "/" + material.name + ".mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing)
                {
                    field.SetValue(theme, existing);
                    Object.DestroyImmediate(material);
                }
                else
                {
                    AssetDatabase.CreateAsset(material, path);
                }
            }

            EditorUtility.SetDirty(theme);
            return theme;
        }

        // ------------------------------------------------------------------ scene

        static void EnsureScene(LevelTheme theme)
        {
            if (!File.Exists(ScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
                var rig = cameraObject.AddComponent<IsoCameraRig>();
                SceneLook.SetUpCamera(camera);
                // Roughly where the camera will be in play, so the edit view is not empty-looking.
                Quaternion look = Quaternion.Euler(rig.pitch, rig.yaw, 0f);
                cameraObject.transform.SetPositionAndRotation(look * Vector3.back * rig.distance, look);

                var sun = new GameObject("Sun").AddComponent<Light>();
                SceneLook.SetUpSun(sun);
                RenderSettings.sun = sun;
                SceneLook.ApplyEnvironment();

                var game = new GameObject("Game").AddComponent<GameManager>();
                game.theme = theme;
                game.viewCamera = camera;
                game.sun = sun;

                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            else if (SceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath);
            }

            // Builds need to know which scene to start with.
            bool listed = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.path == ScenePath) listed = true;
            if (!listed)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
