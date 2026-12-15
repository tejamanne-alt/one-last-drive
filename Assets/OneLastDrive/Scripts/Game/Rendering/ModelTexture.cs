using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// A textured model's maps (the Meshy models), saved beside it by tools/blender/meshy_import.py: its colour
    /// (&lt;name&gt;_color), and its normal map (&lt;name&gt;_normal) and surface map (&lt;name&gt;_surface: green roughness,
    /// blue metal) where Meshy made them. Faces with UV2.y = 1 read them through UV0 (ComicToon). Until 29 Nov 2026 the
    /// game kept only the colour (owner: "I have provided you model right? make use of them for great texture").
    /// A vehicle's surface map also marks its lamps' lenses in red (Lenses; meshy_import.lamp_mask), which glow.
    /// </summary>
    public sealed class ModelMaps
    {
        public static readonly int NormalMapId = Shader.PropertyToID("_NormalMap");
        public static readonly int SurfaceMapId = Shader.PropertyToID("_SurfaceMap");
        public static readonly int SurfaceOnId = Shader.PropertyToID("_SurfaceOn");
        public static readonly int LensesOnId = Shader.PropertyToID("_LensesOn");
        public static readonly int BaseMapTexelId = Shader.PropertyToID("_BaseMap_TexelSize");

        public Texture2D Color, Normal, Surface;
        public bool Lenses;     // the surface map's red marks the lamps' lenses (the manifest's "lenses")

        /// <summary>Sets the maps on a block (ComicToon's _BaseMap, _NormalMap, _SurfaceMap, _SurfaceOn and _LensesOn), and
        /// the colour map's size, which a block doesn't set by itself (ComicFoliage cuts a card's lone strands by it).</summary>
        public void BindTo(MaterialPropertyBlock block)
        {
            if (Color != null)
            {
                block.SetTexture(ComicMaterials.BaseMapId, Color);
                block.SetVector(BaseMapTexelId, new Vector4(1f / Color.width, 1f / Color.height, Color.width, Color.height));
            }
            if (Normal != null) block.SetTexture(NormalMapId, Normal);
            if (Surface != null)
            {
                block.SetTexture(SurfaceMapId, Surface);
                block.SetFloat(SurfaceOnId, 1f);
                if (Lenses) block.SetFloat(LensesOnId, 1f);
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
