using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneLastDrive.EditorTools
{
    /// <summary>
    /// One-click project setup (runs once automatically the first time the project is opened):
    /// player settings for iOS, Android, Mac and Windows, linear colour, the legacy input manager
    /// enabled, and the boot scene in the build list. The game builds its whole world at runtime,
    /// so the scene itself is empty.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string MainScene = "Assets/OneLastDrive/Scenes/Main.unity";
        private const string Marker = "Library/OneLastDrive.setup";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Marker)) Run(false);
            };
        }

        [MenuItem("One Last Drive/Set Up Project")]
        public static void RunFromMenu() => Run(false);

        public static void Run(bool quiet)
        {
            PlayerSettings.companyName = "One Last Drive";
            PlayerSettings.productName = "One Last Drive";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.runInBackground = false;

            const string id = "com.onelastdrive.game";
#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, id);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, id);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, id);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, id);
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, id);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.macOS.buildNumber = "1";

            EnableLegacyInput();
            EnsureScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Library");
            File.WriteAllText(Marker, "done");
            if (!quiet) Debug.Log("[OneLastDrive] Project set up. Press Play in any scene: the game boots itself.");
        }

        /// <summary>
        /// The game reads input through UnityEngine.Input. Unity 6 templates sometimes ship with only
        /// the new Input System enabled, which makes that API throw, so switch to "Both".
        /// </summary>
        private static void EnableLegacyInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 0 || prop.intValue == 2) return;
            prop.intValue = 2;
            so.ApplyModifiedProperties();
            Debug.LogWarning("[OneLastDrive] Active Input Handling set to 'Both'. Restart the editor for it to take effect.");
        }

        private static void EnsureScene()
        {
            if (File.Exists(MainScene)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(MainScene));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, MainScene);
        }
    }

    /// <summary>Import rules for the Blender-built models and the shared atlas (docs/ASSET_CONTRACT.md).</summary>
    public sealed class OneLastDriveImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("OneLastDrive/Resources/Models/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.generateSecondaryUV = false; // UV2 carries the part index
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.importNormals = ModelImporterNormals.Import;
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.preserveHierarchy = true;   // keep named nodes (Wheel.FL, Attach.*) even on single-mesh props
            mi.addCollider = false;
        }

        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("OneLastDrive/Resources/Atlases/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.mipmapEnabled = false;        // cells are tiny; mips would bleed neighbours together
            ti.sRGBTexture = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }

    /// <summary>Build menu, and entry points for batch builds: -executeMethod OneLastDrive.EditorTools.Builds.All</summary>
    public static class Builds
    {
        [MenuItem("One Last Drive/Build/Windows")] public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/OneLastDrive.exe");
        [MenuItem("One Last Drive/Build/macOS")] public static void Mac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/OneLastDrive.app");
        [MenuItem("One Last Drive/Build/Android")] public static void Android() => Build(BuildTarget.Android, "Builds/Android/OneLastDrive.apk");
        [MenuItem("One Last Drive/Build/iOS (Xcode project)")] public static void IOS() => Build(BuildTarget.iOS, "Builds/iOS");

        public static void All()
        {
            Windows(); Mac(); Android(); IOS();
        }

        private static void Build(BuildTarget target, string path)
        {
            ProjectSetup.Run(true);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.MainScene },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("[OneLastDrive] " + target + ": " + s.result + " (" + s.totalSize / (1024 * 1024) + " MB, " + s.totalErrors + " errors)");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
