using System;

namespace OneLastDrive.Core
{
    /// <summary>
    /// Which of the owner's ground photographs lies where (owner, 29 Nov 2026: "added images for all items under Ground:
    /// soil, gravel and grass ... use them effectively in the demo levels"). tools/textures/ground_tiles.py bakes each
    /// into a seamless tile (Resources/Ground/&lt;name&gt;_color, _normal); Game/Rendering/GroundPhotos.cs binds them for
    /// the ground and road shaders, and the cloud preview reads the same plan. No Unity here, so both can share it.
    /// </summary>
    public static class GroundPlan
    {
        /// <summary>A photo tile: its size on the ground in metres (as its prompt asked: 2 m; the gravels and asphalt
        /// 1 m; the corn stubble three rows of 0.76 m), how much of its own colour shows over the painted colour (at the
        /// paint's brightness, so the level's palette and grade hold), whether its rows (along its x) follow the
        /// field's rows, and whether it's stained: blotches half a metre across (the town lot's oil) that repeat with
        /// the tile in a grid of dots seen from a height even close by, so the ground shader takes them out there too
        /// (other photos lose theirs only far off: OLD_GroundPhoto).</summary>
        public readonly struct Tile
        {
            public readonly string Name;
            public readonly float Size, Pull;
            public readonly bool Rows, Stained;
            public Tile(string name, float size, float pull, bool rows = false, bool stained = false)
            {
                Name = name; Size = size; Pull = pull; Rows = rows; Stained = stained;
            }
        }

        /// <summary>The layers of the game's texture array, in its order (16 at most: the shaders' table).</summary>
        public static readonly Tile[] Layers =
        {
            new Tile("ground_soil_cornrows", 2f, 0.65f), new Tile("ground_soil_disked", 2f, 0.65f),
            new Tile("ground_corn_stubble", 2.28f, 0.6f, true), new Tile("ground_verge_mown", 2f, 0.5f),
            new Tile("ground_lawn_farmyard", 2f, 0.5f), new Tile("ground_gravel_county", 1f, 0.6f),
            new Tile("ground_shoulder_gravel", 1f, 0.55f), new Tile("ground_asphalt_old", 1f, 0.35f),
            new Tile("ground_town_lot", 2f, 0.55f, stained: true), new Tile("ground_red_dirt", 2f, 0.45f),
            new Tile("ground_red_plowed", 2f, 0.5f, true), new Tile("ground_wheat_stubble", 2f, 0.55f, true),
            new Tile("ground_shortgrass", 2f, 0.5f),
        };

        public static int Layer(string name) => Array.FindIndex(Layers, t => t.Name == name);

        /// <summary>The photo under a crop, by style: what the ground of that field looks like close up; -1 none.</summary>
        public static int ForCrop(Crop crop, LandStyle style)
        {
            bool corn = style == LandStyle.Cornbelt;
            if (style == LandStyle.Desert)
                return Layer(crop == Crop.Fallow ? "ground_gravel_county" : "ground_red_dirt");   // caliche flats; red dirt
            if (style == LandStyle.Coast)
                return Layer(crop == Crop.RedDirt ? "ground_red_dirt" : "ground_shortgrass");     // dry grass; bare patches
            switch (crop)
            {
                case Crop.Corn: case Crop.Soy: return Layer("ground_soil_cornrows");
                case Crop.Stubble: return Layer(corn ? "ground_corn_stubble" : "ground_wheat_stubble");
                case Crop.Plowed: return Layer(corn ? "ground_soil_disked" : "ground_red_plowed");
                case Crop.Wheat: return Layer("ground_wheat_stubble");          // late September: cut and drilled again
                case Crop.RedDirt: return Layer("ground_red_dirt");
                case Crop.Pasture: case Crop.Fallow: case Crop.Scrub: return Verge(style);
                default: return -1;
            }
        }

        /// <summary>The ground of the verges and field margins: mown Illinois grass, Oklahoma's and the coast's shortgrass, the desert's red dirt.</summary>
        public static int Verge(LandStyle style) => Layer(style == LandStyle.Cornbelt ? "ground_verge_mown" : style == LandStyle.Desert ? "ground_red_dirt" : "ground_shortgrass");
        public static int Lawn => Layer("ground_lawn_farmyard");
        public static int TownLot => Layer("ground_town_lot");
        public static int Gravel => Layer("ground_gravel_county");
        public static int Asphalt => Layer("ground_asphalt_old");
        public static int Shoulder => Layer("ground_shoulder_gravel");
    }
}
