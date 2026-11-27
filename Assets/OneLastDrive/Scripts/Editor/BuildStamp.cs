using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace OneLastDrive.EditorTools
{
    /// <summary>
    /// Writes Assets/OneLastDrive/Resources/BuildStamp.txt with the checked-out git commit, so the game
    /// can show which version is running (BuildInfo). Refreshed on every editor load (for Play mode)
    /// and before every build, with the build time. Reads .git directly, so git needn't be on the
    /// PATH. The file is git-ignored.
    /// </summary>
    public sealed class BuildStamp : IPreprocessBuildWithReport
    {
        public const string Path = "Assets/OneLastDrive/Resources/BuildStamp.txt";

        public int callbackOrder => -10;

        public void OnPreprocessBuild(BuildReport report) => Write(Commit() + " · " + DateTime.Now.ToString("d MMM HH:mm"));

        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                string want = Commit() + " · editor";
                if (!File.Exists(Path) || File.ReadAllText(Path).Trim() != want) Write(want);
            };
        }

        private static void Write(string stamp)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            File.WriteAllText(Path, stamp);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>The short hash of HEAD, read from .git (handles a detached HEAD and packed refs).</summary>
        public static string Commit()
        {
            try
            {
                string git = ".git";
                if (File.Exists(git))
                {
                    // A worktree: ".git" is a file pointing at the real git directory.
                    string line = File.ReadAllText(git).Trim();
                    if (line.StartsWith("gitdir:")) git = line.Substring(7).Trim();
                }
                string head = File.ReadAllText(System.IO.Path.Combine(git, "HEAD")).Trim();
                string hash = head;
                if (head.StartsWith("ref:"))
                {
                    string refName = head.Substring(4).Trim();
                    string loose = System.IO.Path.Combine(git, refName);
                    hash = null;
                    if (File.Exists(loose)) hash = File.ReadAllText(loose).Trim();
                    else
                    {
                        string packed = System.IO.Path.Combine(git, "packed-refs");
                        if (File.Exists(packed))
                            foreach (string l in File.ReadAllLines(packed))
                                if (l.EndsWith(" " + refName)) { hash = l.Substring(0, l.IndexOf(' ')); break; }
                    }
                }
                return string.IsNullOrEmpty(hash) ? "unknown" : hash.Substring(0, Math.Min(7, hash.Length));
            }
            catch (Exception)
            {
                return "unknown";
            }
        }
    }
}
