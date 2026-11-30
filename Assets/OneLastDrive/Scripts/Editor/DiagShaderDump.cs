// DIAG (diag-grass-capture only): ComicUnlit compiled for Metal (and GLCore, Vulkan) through the editor's own
// "Compile and show code", to read how the vertex inputs are bound.  -executeMethod OneLastDrive.EditorTools.DiagShaderDump.Run
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace OneLastDrive.EditorTools
{
    public static class DiagShaderDump
    {
        public static void Run()
        {
            var shader = Shader.Find("OneLastDrive/ComicUnlit");
            var mi = typeof(ShaderUtil).GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public)
                .Where(m => m.Name == "OpenCompiledShader").ToArray();
            foreach (var m in mi) Debug.Log("[ShaderDump] " + m);
            var asm = typeof(ShaderUtil).Assembly;
            var plat = asm.GetType("UnityEditor.Rendering.ShaderCompilerPlatform") ?? typeof(UnityEditor.Rendering.ShaderCompilerPlatform);
            int mask = 0;
            foreach (var n in new[] { "Metal", "OpenGLCore", "Vulkan" }) if (System.Enum.IsDefined(plat, n)) mask |= 1 << (int)System.Enum.Parse(plat, n);
            var open = mi.First();
            var ps = open.GetParameters();
            object[] args = ps.Length == 6 ? new object[] { shader, 3, mask, false, false, false }
                          : ps.Length == 5 ? new object[] { shader, 3, mask, false, false }
                          : new object[] { shader, 3, mask, false };
            try { open.Invoke(null, args); } catch (System.Exception e) { Debug.LogError("[ShaderDump] " + e); }
            foreach (var f in Directory.GetFiles("Temp", "Compiled-*")) { Directory.CreateDirectory("Builds/ShaderDump"); File.Copy(f, Path.Combine("Builds/ShaderDump", Path.GetFileName(f)), true); Debug.Log("[ShaderDump] wrote " + f); }
            EditorApplication.Exit(0);
        }
    }
}
