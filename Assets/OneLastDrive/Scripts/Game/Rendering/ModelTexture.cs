using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// A textured model's maps (the Meshy models), saved beside it by tools/blender/meshy_import.py: its colour
    /// (&lt;name&gt;_color), and its normal map (&lt;name&gt;_normal) and surface map (&lt;name&gt;_surface: green roughness,
    /// blue metal) where Meshy made them. Faces with UV2.y = 1 read them through UV0 (ComicToon). Until 29 Nov 2026 the
    /// game kept only the colour (owner: "I have provided you model right? make use of them for great texture").
    /// </summary>
    public sealed class ModelMaps
    {
        public static readonly int NormalMapId = Shader.PropertyToID("_NormalMap");
        public static readonly int SurfaceMapId = Shader.PropertyToID("_SurfaceMap");
        public static readonly int SurfaceOnId = Shader.PropertyToID("_SurfaceOn");

        public Texture2D Color, Normal, Surface;

        /// <summary>Sets the maps on a block (ComicToon's _BaseMap, _NormalMap, _SurfaceMap and _SurfaceOn).</summary>
        public void BindTo(MaterialPropertyBlock block)
        {
            if (Color != null) block.SetTexture(ComicMaterials.BaseMapId, Color);
            if (Normal != null) block.SetTexture(NormalMapId, Normal);
            if (Surface != null)
            {
                block.SetTexture(SurfaceMapId, Surface);
                block.SetFloat(SurfaceOnId, 1f);
            }
        }
    }

    /// <summary>
    /// A textured model's maps on each of its renderers. ComicMaterials binds them whenever it sets the renderer's
    /// colours; their renderers don't instance with others, which they never could anyway (each map is its own).
    /// </summary>
    public sealed class ModelTexture : MonoBehaviour
    {
        public ModelMaps Maps;
    }
}
