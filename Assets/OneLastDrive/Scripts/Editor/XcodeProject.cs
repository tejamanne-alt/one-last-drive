#if UNITY_IOS
using System.IO;
using UnityEditor.iOS.Xcode;

namespace OneLastDrive.EditorTools
{
    /// <summary>
    /// Writes the project's fixed settings into the Xcode project Unity generates, so Xcode opens
    /// ready whatever an earlier export left behind: the bundle identifier, the Apple team and
    /// automatic signing, and the landscape-only orientation. Only compiled while iOS is the active
    /// build target (UnityEditor.iOS.Xcode ships with iOS build support).
    /// </summary>
    public static class XcodeProject
    {
        public static void Apply(string buildPath)
        {
            Sign(buildPath);
            Landscape(buildPath);
        }

        private static void Sign(string buildPath)
        {
            string path = PBXProject.GetPBXProjectPath(buildPath);
            var proj = new PBXProject();
            proj.ReadFromFile(path);
            string app = proj.GetUnityMainTargetGuid();
            string framework = proj.GetUnityFrameworkTargetGuid();
            proj.SetBuildProperty(app, "PRODUCT_BUNDLE_IDENTIFIER", ProjectSetup.BundleId);
            foreach (string target in new[] { app, framework })
            {
                proj.SetBuildProperty(target, "DEVELOPMENT_TEAM", ProjectSetup.AppleTeamId);
                proj.SetBuildProperty(target, "CODE_SIGN_STYLE", "Automatic");
                // Manual-signing leftovers would stop Xcode from managing the profile itself.
                proj.SetBuildProperty(target, "PROVISIONING_PROFILE_SPECIFIER", "");
                proj.SetBuildProperty(target, "PROVISIONING_PROFILE", "");
            }
            proj.WriteToFile(path);
            UnityEngine.Debug.Log("[OneLastDrive] Xcode project signed automatically with team " + ProjectSetup.AppleTeamId + " as " + ProjectSetup.BundleId + ".");
        }

        /// <summary>
        /// Landscape only, either way round, in Info.plist itself (owner, 29 Nov 2026: "The game should always open
        /// in landscape mode when phone orientation is locked in portrait mode"). iOS opens an app that lists no
        /// portrait orientation in landscape even with the rotation lock on. It starts the right way round for a game
        /// (UIInterfaceOrientationLandscapeRight, Unity's LandscapeLeft), and is full screen so iPad keeps to the list.
        /// </summary>
        private static void Landscape(string buildPath)
        {
            string path = Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            foreach (string key in new[] { "UISupportedInterfaceOrientations", "UISupportedInterfaceOrientations~ipad" })
            {
                var list = plist.root.CreateArray(key);
                list.AddString("UIInterfaceOrientationLandscapeRight");
                list.AddString("UIInterfaceOrientationLandscapeLeft");
            }
            plist.root.SetString("UIInterfaceOrientation", "UIInterfaceOrientationLandscapeRight");
            plist.root.SetBoolean("UIRequiresFullScreen", true);
            plist.WriteToFile(path);
            UnityEngine.Debug.Log("[OneLastDrive] Info.plist: landscape only, either way round, full screen.");
        }
    }
}
#endif
