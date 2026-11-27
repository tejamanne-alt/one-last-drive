#if UNITY_IOS
using UnityEditor.iOS.Xcode;

namespace OneLastDrive.EditorTools
{
    /// <summary>
    /// Writes the bundle identifier, the Apple team and automatic signing into the Xcode project
    /// Unity generates, so Xcode opens ready to sign whatever state an earlier export left behind.
    /// Only compiled while iOS is the active build target (UnityEditor.iOS.Xcode ships with iOS
    /// build support).
    /// </summary>
    public static class XcodeSigning
    {
        public static void Apply(string buildPath)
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
    }
}
#endif
