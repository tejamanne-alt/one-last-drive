using System;
using System.IO;
using OneLastDrive.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneLastDrive.EditorTools
{
    /// <summary>
    /// The look test's frames from the game itself, in the editor (LookCapture; tools/look/look_test.sh runs this and then
    /// measures the frames against the look references).
    ///
    /// Batch: <c>Unity -batchmode -projectPath . -executeMethod OneLastDrive.EditorTools.LookCaptureRunner.Run
    /// -lookCapture &lt;folder&gt; [-lookShots 3:700,8:900] [-lookSize 2868x1320] [-lookTier 2]</c>, with graphics (not
    /// -nographics: the frames are drawn). It opens the boot scene and plays it; the game, seeing -lookCapture, takes its
    /// frames and quits the editor (0 when every frame was taken).
    /// By hand: One Last Drive > Look Test > Capture Frames, into Builds/LookTest/frames-&lt;time&gt;; then run
    /// <c>tools/look/look_test.sh --source frames &lt;that folder&gt;</c>.
    /// </summary>
    public static class LookCaptureRunner
    {
        private const string BootScene = "Assets/OneLastDrive/Scenes/Boot.unity";

        public static void Run()
        {
            if (!LookCapture.Requested)
            {
                Debug.LogError("[LookCapture] -lookCapture <folder> is missing from the command line.");
                EditorApplication.Exit(2);
                return;
            }
            Play();
        }

        [MenuItem("One Last Drive/Look Test/Capture Frames")]
        public static void CaptureFromMenu()
        {
            string dir = Path.GetFullPath(Path.Combine("Builds", "LookTest", "frames-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
            Environment.SetEnvironmentVariable("OLD_LOOK_CAPTURE", dir);
            Debug.Log("[LookCapture] frames into " + dir + "; then: tools/look/look_test.sh --source frames \"" + dir + "\"");
            EditorApplication.playModeStateChanged += Clear;
            Play();
        }

        private static void Clear(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.EnteredEditMode) return;
            Environment.SetEnvironmentVariable("OLD_LOOK_CAPTURE", null);
            EditorApplication.playModeStateChanged -= Clear;
        }

        private static void Play()
        {
            if (File.Exists(BootScene)) EditorSceneManager.OpenScene(BootScene);
            EditorApplication.EnterPlaymode();
        }
    }
}
