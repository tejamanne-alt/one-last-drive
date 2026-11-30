// DIAG (diag-grass-capture only, not for art): a Linux player built with this project's default (untracked) graphics
// settings, to see whether a player build, which strips shader variants as the iOS build does, loses the leaf cards.
//   -executeMethod OneLastDrive.EditorTools.DiagLinuxBuild.Run
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OneLastDrive.EditorTools
{
    public static class DiagLinuxBuild
    {
        public static void Run()
        {
            ProjectSetup.EnsureBuildScenes();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            Debug.Log("[DiagBuild] scenes: " + string.Join(", ", scenes) + "; m_InstancingStripping=" + gs.FindProperty("m_InstancingStripping")?.intValue);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/DiagLinux/OneLastDrive.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None,
            });
            Debug.Log("[DiagBuild] result " + report.summary.result + ", " + report.summary.totalErrors + " errors, " + report.summary.totalSize + " bytes");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
