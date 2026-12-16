using OneLastDrive.Core;
using UnityEngine;

namespace OneLastDrive.Game.Rendering
{
    /// <summary>
    /// The owner's ground photographs as the ground's close-up texture (owner, 29 Nov 2026: "added images for all items
    /// under Ground: soil, gravel and grass ... use them effectively in the demo levels"). Core's GroundPlan says which
    /// photo lies where; here its tiles (Resources/Ground/&lt;name&gt;_color, _normal, from tools/textures/ground_tiles.py)
    /// become two texture arrays, and each crop, the verges, lawns, town lots, gravel roads, the asphalt and the shoulder
    /// are told which layer is theirs. ComicGroundPaint.cginc and ComicRoadPaint.cginc lay a layer at its real size near
    /// the car, over the painted ground (ComicGroundPhoto.cginc).
    /// </summary>
    public static class GroundPhotos
    {
        private static readonly int ColourId = Shader.PropertyToID("_OLD_GroundTex");
        private static readonly int NormalId = Shader.PropertyToID("_OLD_GroundNrm");
        private static readonly int TileId = Shader.PropertyToID("_OLD_GroundTile");
        private static readonly int OnId = Shader.PropertyToID("_OLD_GroundOn");
        private static readonly int CropLayerId = Shader.PropertyToID("_OLD_CropLayer");
        private static readonly int LandLayersId = Shader.PropertyToID("_OLD_LandLayers");
        private static readonly int RoadLayersId = Shader.PropertyToID("_OLD_RoadLayers");
        private static Texture2DArray _colour, _normal;
        private static bool _tried;

        /// <summary>Binds the photos and the land's choice of them (cropLayers: x each crop's layer, as the land's crop
        /// table orders them, y how much of it stands up, Crops.Stands, which the painted ground needs too); with none to
        /// bind the ground stays painted.</summary>
        public static void Bind(LandStyle style, Vector4[] cropLayers)
        {
            Shader.SetGlobalVectorArray(CropLayerId, cropLayers);
            if (!_tried)
            {
                _tried = true;
                _colour = Build("_color", false);
                _normal = _colour != null ? Build("_normal", true) : null;
            }
            bool on = _colour != null && _normal != null;
            Shader.SetGlobalVector(OnId, new Vector4(on ? 1f : 0f, 0f, 0f, 0f));
            if (!on) return;
            Shader.SetGlobalTexture(ColourId, _colour);
            Shader.SetGlobalTexture(NormalId, _normal);
            var tiles = new Vector4[16];
            for (int i = 0; i < GroundPlan.Layers.Length; i++)
                tiles[i] = new Vector4(GroundPlan.Layers[i].Size, GroundPlan.Layers[i].Pull, GroundPlan.Layers[i].Rows ? 1f : 0f,
                                       GroundPlan.Layers[i].Stained ? 1f : 0f);
            Shader.SetGlobalVectorArray(TileId, tiles);
            Shader.SetGlobalVector(LandLayersId, new Vector4(GroundPlan.Verge(style), GroundPlan.Lawn, GroundPlan.TownLot, GroundPlan.Gravel));
            Shader.SetGlobalVector(RoadLayersId, new Vector4(GroundPlan.Asphalt, GroundPlan.Shoulder, 0f, 0f));
        }

        /// <summary>The layers as one array, copied on the GPU (the tiles aren't readable); null if any is missing.</summary>
        private static Texture2DArray Build(string suffix, bool linear)
        {
            if (SystemInfo.copyTextureSupport == UnityEngine.Rendering.CopyTextureSupport.None) return null;
            var layers = GroundPlan.Layers;
            Texture2DArray array = null;
            for (int i = 0; i < layers.Length; i++)
            {
                var t = Resources.Load<Texture2D>("Ground/" + layers[i].Name + suffix);
                if (t == null)
                {
                    Debug.LogWarning("[OneLastDrive] Ground photo " + layers[i].Name + suffix + " is missing; the ground stays painted.");
                    return null;
                }
                if (array == null)
                    array = new Texture2DArray(t.width, t.height, layers.Length, t.format, t.mipmapCount > 1, linear)
                    {
                        name = "Ground photos" + suffix, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4,
                    };
                if (t.width != array.width || t.height != array.height || t.format != array.format || t.mipmapCount != array.mipmapCount)
                {
                    Debug.LogWarning("[OneLastDrive] Ground photo " + layers[i].Name + suffix + " doesn't match the others; the ground stays painted.");
                    return null;
                }
                Graphics.CopyTexture(t, 0, array, i);
                Resources.UnloadAsset(t);
            }
            return array;
        }
    }
}
