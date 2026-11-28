using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The colour map of a textured model (the Meshy models), on each of its renderers. ComicMaterials binds it to
    /// ComicToon's _BaseMap whenever it sets the renderer's colours; faces with UV2.y = 1 read it through UV0.
    /// </summary>
    public sealed class ModelTexture : MonoBehaviour
    {
        public Texture Texture;
    }
}
