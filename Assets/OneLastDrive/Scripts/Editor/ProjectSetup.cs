using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneLastDrive.EditorTools
{
    /// <summary>
    /// Project setup. On every editor load it makes sure the boot scene is first in the build scene
    /// list (so Unity's Build button never asks to save an Untitled scene), that Active Input
    /// Handling matches the installed input package, and opens the boot scene when the editor starts
    /// on an empty Untitled scene. The first time, it also applies player settings for iOS, Android,
    /// Mac and Windows. The game builds its whole world at runtime, so the boot scene itself is empty.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string MainScene = "Assets/OneLastDrive/Scenes/Boot.unity";
        private const string Marker = "Library/OneLastDrive.setup";

        // Project identity, signing and the landscape-only orientation. These are enforced: re-applied
        // on every editor load and before every build, and written into the generated Xcode project,
        // so a Build Profile override or an appended Xcode project can't lose them. Change them here.
        // SetupVersion only re-runs the one-time defaults in Run (version, backends, ...).
        public const string SetupVersion = "2";
        public const string CompanyName = "Astradite";
        public const string ProductName = "One Last Drive";
        public const string BundleId = "com.astradite.onelastdrive";
        public const string AppleTeamId = "JYC5MKYDS7";
        public const string Version = "0.1.0";

        private static bool SetUpCurrent => File.Exists(Marker) && File.ReadAllText(Marker).Trim() == "v" + SetupVersion;

        /// <summary>Applies the project defaults if this checkout hasn't had the current version yet.</summary>
        public static void EnsureSetUp()
        {
            if (!SetUpCurrent) Run(true);
        }

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EnsureBuildScenes();
                if (!SetUpCurrent) Run(false);
                EnsureEnforced();
                CheckInputHandling(true);
                OpenBootSceneIfUntitled();
            };
        }

        [MenuItem("One Last Drive/Set Up Project")]
        public static void RunFromMenu() => Run(false);

        [MenuItem("One Last Drive/Open Boot Scene")]
        public static void OpenBootScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MainScene);
        }

        public static void Run(bool quiet)
        {
            ApplyIdentity();
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;

#if UNITY_2021_2_OR_NEWER
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.macOS.buildNumber = "1";

            CheckInputHandling(false);
            EnsureBuildScenes();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Library");
            File.WriteAllText(Marker, "v" + SetupVersion);
            if (!quiet) Debug.Log("[OneLastDrive] Project set up (" + BundleId + ", team " + AppleTeamId + "). Press Play in the Boot scene: the game boots itself.");
        }

#if UNITY_2021_2_OR_NEWER
        private static string GetId(NamedBuildTarget t) => PlayerSettings.GetApplicationIdentifier(t);
        private static void SetId(NamedBuildTarget t) => PlayerSettings.SetApplicationIdentifier(t, BundleId);
        private static readonly NamedBuildTarget[] IdTargets = { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone };
#else
        private static string GetId(BuildTargetGroup t) => PlayerSettings.GetApplicationIdentifier(t);
        private static void SetId(BuildTargetGroup t) => PlayerSettings.SetApplicationIdentifier(t, BundleId);
        private static readonly BuildTargetGroup[] IdTargets = { BuildTargetGroup.Android, BuildTargetGroup.iOS, BuildTargetGroup.Standalone };
#endif

        /// <summary>True when the names, the package name / bundle identifier and iOS signing match the constants.</summary>
        public static bool IdentityCurrent()
        {
            if (PlayerSettings.companyName != CompanyName || PlayerSettings.productName != ProductName) return false;
            foreach (var t in IdTargets) if (GetId(t) != BundleId) return false;
            return PlayerSettings.iOS.appleDeveloperTeamID == AppleTeamId && PlayerSettings.iOS.appleEnableAutomaticSigning;
        }

        /// <summary>
        /// Sets the company and product names, the package name / bundle identifier on Android,
        /// iOS and Mac/Windows, and iOS automatic signing with the Apple team.
        /// </summary>
        public static void ApplyIdentity()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            foreach (var t in IdTargets) SetId(t);
            PlayerSettings.iOS.appleDeveloperTeamID = AppleTeamId;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            TickOverrideIdentifierBoxes();
        }

        /// <summary>
        /// Landscape only, either way round (owner, 29 Nov 2026: "The game should always open in landscape mode when
        /// phone orientation is locked in portrait mode"). A phone's rotation lock only holds apps that allow
        /// portrait, so an app that declares no portrait orientation opens in landscape whatever the lock says.
        /// iPad honours that list only for a full-screen app, so the game is full screen there too.
        /// </summary>
        public static bool LandscapeCurrent() =>
            PlayerSettings.defaultInterfaceOrientation == UIOrientation.AutoRotation &&
            PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight &&
            !PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown &&
            PlayerSettings.iOS.requiresFullScreen;

        public static void ApplyLandscape()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.iOS.requiresFullScreen = true;
        }

        /// <summary>Applies the identity and the landscape-only orientation where they differ; true if it changed something.</summary>
        public static bool EnsureEnforced()
        {
            bool identity = !IdentityCurrent(), landscape = !LandscapeCurrent();
            if (!identity && !landscape) return false;
            if (identity) ApplyIdentity();
            if (landscape) ApplyLandscape();
            AssetDatabase.SaveAssets();
            if (identity) Debug.Log("[OneLastDrive] Package name / bundle identifier set to " + BundleId + ", iOS automatic signing with team " + AppleTeamId + ".");
            if (landscape) Debug.Log("[OneLastDrive] Orientation set to landscape only, either way round (full screen on iPad).");
            return true;
        }

        /// <summary>
        /// Newer Unity versions have "Override Default Package Name / Bundle Identifier" boxes that,
        /// left unticked, build with a name made from the company and product names instead. Tick
        /// any such box so the identifier above is the one used. Matched by name, since the
        /// serialized names aren't documented; does nothing on versions without them.
        /// </summary>
        private static void TickOverrideIdentifierBoxes()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var it = so.GetIterator();
            bool changed = false;
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.Boolean) continue;
                string n = it.name;
                if (n.IndexOf("override", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n.IndexOf("Identifier", System.StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("PackageName", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!it.boolValue) { it.boolValue = true; changed = true; }
            }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Player Settings > Active Input Handling, as stored in ProjectSettings.asset.
        private const int InputManagerOnly = 0, InputSystemOnly = 1;

        /// <summary>
        /// The game reads every device, and every click and tap on its buttons, through RawInput.
        /// With the Input System package installed (it's in Packages/manifest.json) Active Input
        /// Handling should be "Input System Package (New)": the old Input Manager is deprecated in
        /// Unity 6.3, and with it switched off the package stops asking to enable its backends.
        /// Without the package, fall back to the Input Manager. Unity applies the change on restart.
        /// </summary>
        private static void CheckInputHandling(bool offerRestart)
        {
#if OLD_INPUTSYSTEM_PACKAGE
            const int want = InputSystemOnly;
            const string label = "Input System Package (New)";
#else
            const int want = InputManagerOnly;
            const string label = "Input Manager (Old)";
#endif
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == want) return;
            prop.intValue = want;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            const string msg = "Active Input Handling is now \"" + label + "\". Unity applies it after a restart.";
            if (offerRestart && !Application.isBatchMode && EditorUtility.DisplayDialog("One Last Drive", msg, "Restart now", "Later"))
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            else
                Debug.LogWarning("[OneLastDrive] " + msg);
        }

        /// <summary>Puts the boot scene first and enabled in the build scene list; keeps any others.</summary>
        public static void EnsureBuildScenes()
        {
            if (!File.Exists(MainScene))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MainScene));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, MainScene);
            }
            var current = EditorBuildSettings.scenes;
            if (current.Length > 0 && current[0].path == MainScene && current[0].enabled) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MainScene, true) };
            // Keep the user's own scenes; drop the empty Main.unity an older setup created.
            foreach (var s in current) if (s.path != MainScene && s.path != "Assets/OneLastDrive/Scenes/Main.unity") list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[OneLastDrive] Added " + MainScene + " to the build scene list.");
        }

        /// <summary>Opens the boot scene when the editor starts on an empty, unsaved Untitled scene.</summary>
        private static void OpenBootSceneIfUntitled()
        {
            if (EditorSceneManager.sceneCount != 1) return;
            var active = EditorSceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path) || active.isDirty) return;
            EditorSceneManager.OpenScene(MainScene);
        }
    }

    /// <summary>
    /// Import rules for the Blender-built models, the textured models' colour maps and the shared atlas
    /// (docs/ASSET_CONTRACT.md). Every character imports with a legacy rig, so its skin follows the bones the game poses.
    /// </summary>
    public sealed class OneLastDriveImport : AssetPostprocessor
    {
        // Raised whenever the rules change, so Unity imports the models again under them (2: the heroes' and riders' rig;
        // 3: the cars' maps at high quality; 4: only Cal's cars' maps at high quality).
        public override uint GetVersion() => 4;

        // Cal's cars, the ones the camera follows close: their maps at the high compression quality.
        private static readonly string[] CalsCars =
            { "vance_stallion_gt", "meridian_kestrel", "coronet_skyliner", "stratos_r9", "vance_thoroughbred" };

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
            // Every character has a rig, so it imports as a skinned mesh whose skin follows the bones CharacterPuppet
            // poses. With no rig type Cal, June and the gang rider came in as rigid meshes standing in their rest pose:
            // seated in the car, their legs hung through its floor, which the side-on camera showed (found in the Linux
            // player, 30 Nov 2026: their renderers were MeshRenderers, the feet 0.62 m under the car).
            if (p.Contains("/Models/characters/") && !p.Contains("characters_kit"))
                mi.animationType = ModelImporterAnimationType.Legacy;
            // The infected also carry their clips (WalkSlow, Walk, Run, Hit, Thrown, Fall, Attack; manifest "clips"):
            // legacy animation, so the game plays them by name on the model's Animation component with no
            // controller asset (CharacterPuppet sets their time each frame).
            if (p.Contains("/Models/characters/zombie_"))
            {
                mi.importAnimation = true;
                mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
                mi.resampleCurves = true;
            }
        }

        // The voiced lines (tools/voices): about 500 short mono clips. Kept compressed in memory and decoded as they play,
        // so all of them together cost a few MB, not the tens a decompressed load would.
        private void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("OneLastDrive/Resources/Voices/")) return;
            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.loadInBackground = false;
            ai.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = AudioClipLoadType.CompressedInMemory,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.6f,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            };
        }

        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (p.Contains("OneLastDrive/Resources/Models/"))
            {
                // A textured model's maps (<name>_color, _normal, _surface: the Meshy models): mipmapped, clamped, at
                // most 2048. The normal and surface maps are data, read as they are (not sRGB); the normal map stays a
                // plain texture (ComicToon unpacks it itself, as the cloud preview does).
                var mt = (TextureImporter)assetImporter;
                mt.textureType = TextureImporterType.Default;
                mt.sRGBTexture = !(p.Contains("_normal.") || p.Contains("_surface."));
                mt.mipmapEnabled = true;
                mt.wrapMode = TextureWrapMode.Clamp;
                mt.filterMode = FilterMode.Bilinear;
                mt.anisoLevel = 2;
                mt.maxTextureSize = 2048;
                mt.textureCompression = TextureImporterCompression.Compressed;
                if (p.Contains("/Models/cars/"))
                {
                    // The cars are often seen side on at a glancing angle: trilinear, with more anisotropy, so the paint,
                    // badges and rims stay sharp (owner, 2 Dec 2026: the cars should be "as clear and realistic as
                    // possible"). Cal's cars, always close, also at the high compression quality: for all 53 car maps it
                    // doubled them to 257 MB in the build (the checker, 2 Dec 2026), so not for traffic and wrecks.
                    mt.filterMode = FilterMode.Trilinear;
                    mt.anisoLevel = 8;
                    if (System.Array.Exists(CalsCars, n => p.Contains("/" + n + "_")))
                        mt.textureCompression = TextureImporterCompression.CompressedHQ;
                }
                if (p.EndsWith(".png"))
                {
                    // Leaf and corn cards (r66_trees.py) are cut out by alpha at 0.5: keep each mip's coverage, so a far
                    // crown or field doesn't thin to nothing as its leaves are averaged with the gaps.
                    mt.alphaSource = TextureImporterAlphaSource.FromInput;
                    mt.alphaIsTransparency = false;      // the gaps' colour is the leaves' own already (bleed)
                    mt.mipMapsPreserveCoverage = true;
                    mt.alphaTestReferenceValue = 0.5f;
                }
                return;
            }
            if (p.Contains("OneLastDrive/Resources/Ground/"))
            {
                // The ground's photo tiles (tools/textures/ground_tiles.py), built into texture arrays at run time
                // (GroundPhotos): repeating, mipmapped, the relief maps as data; all of one size and format.
                var gt = (TextureImporter)assetImporter;
                gt.textureType = TextureImporterType.Default;
                gt.sRGBTexture = !p.Contains("_normal.");
                gt.mipmapEnabled = true;
                gt.wrapMode = TextureWrapMode.Repeat;
                gt.filterMode = FilterMode.Trilinear;
                gt.anisoLevel = 4;
                gt.maxTextureSize = 1024;
                gt.textureCompression = TextureImporterCompression.Compressed;
                gt.isReadable = false;
                return;
            }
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
            // The one-time defaults if this checkout hasn't had them; identity, signing and the
            // orientation are applied again by IdentityBuildStep.
            ProjectSetup.EnsureSetUp();
            ProjectSetup.EnsureBuildScenes();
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

    /// <summary>
    /// Every build, from any menu or Build Profile: re-applies the package name / bundle identifier,
    /// signing and the landscape-only orientation before it starts, and for iOS writes them into the
    /// generated Xcode project, including one Unity appended to rather than replaced.
    /// </summary>
    public sealed class IdentityBuildStep : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => ProjectSetup.EnsureEnforced();

        public void OnPostprocessBuild(BuildReport report)
        {
#if UNITY_IOS
            if (report.summary.platform == BuildTarget.iOS) XcodeProject.Apply(report.summary.outputPath);
#endif
        }
    }
}
