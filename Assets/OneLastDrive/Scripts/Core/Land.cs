using System;
using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>The kind of country a level runs through, off the road.</summary>
    public enum LandStyle
    {
        Cornbelt,   // Illinois: flat to gently rolling corn and soybean ground on the section-line grid
        RedPlains,  // western Oklahoma: red soil, wheat and pasture, rolling, with red buttes off toward Texas
        // Arizona and New Mexico (pages 7 and 8): open desert, no fields, farms or section roads. Red dirt, caliche and
        // creosote flats in patches, red rock near the road and cliffs behind it. In the owner's recording of
        // 1 Dec 2026 page 8 was planted as Oklahoma (hay bales, prairie grass, farmhouses): "the look doesn't match with
        // the look art references".
        Desert,
        // Southern California (page 9): Los Angeles's basin, its hills and its coast. Open like the desert (no fields,
        // farms or section roads) but golden dry grass and dark chaparral, live oaks, no red rock; the towns on pale
        // concrete with watered lawns. (Page 9 stood in the desert's red dirt until 14 Dec 2026, its town lots orange:
        // "Improve the landscape art for all the levels. Game should be an artful escape".)
        Coast,
    }

    /// <summary>What grows in a field (the view picks the colours for the style and the hour).</summary>
    public enum Crop { Corn, Soy, Stubble, Plowed, Pasture, Fallow, Wheat, Scrub, RedDirt }

    /// <summary>A town along the road: blocks of streets and buildings either side between two distances.</summary>
    public sealed class TownZone
    {
        public string Name;
        public float S0, S1;          // along the main road
        public float Depth = 240f;    // how far back from the road the town reaches
        public bool Downtown;         // brick blocks two and three floors high near the road (else a strip)
        public bool Adobe;            // built in adobe, flat roofs and blue doors (page 7's Old Town, Albuquerque)
        public bool Coastal;          // stucco under red tile, palms in the yards (page 9's Los Angeles and Santa Monica)
        /// <summary>
        /// Where the cross streets meet the main road (its metres), when the level lays them out: page 7's lanes leave
        /// their mouths open between the walls. Else the town lays one every 90 m or so.
        /// </summary>
        public List<float> Streets;
    }

    /// <summary>
    /// What a level's land is like beyond the road (owner, 29 Nov 2026: "build the world for the two levels we have
    /// built ... it should be artificial scape and give great experience"; after drive-2099's island). The road and
    /// what is placed beside it are the level's own; this is everything past them, to the horizon.
    /// </summary>
    public sealed class LandDef
    {
        public LandStyle Style;
        public int Seed = 1;
        /// <summary>
        /// The section-line grid's turn from world north, degrees. Farm roads in the Midwest run on the survey's
        /// mile lines, north-south and east-west; Route 66 crossed Illinois's grid on the slant and ran with Oklahoma's.
        /// </summary>
        public float GridAngleDeg;
        public float Relief = 3f;          // metres of swell in the fields
        public float FarmChance = 0.55f;   // a farmstead on a half-mile of section road
        public float TreeLines = 0.3f;     // share of field edges with a hedge of trees
        public bool WindFarm;              // rows of wind turbines on the high ground
        public float ButteHeight;          // red buttes and mesas far off the road (0: none)
        public float ButteFrom = 700f;     // metres off the road where they start to rise (page 8's red cliffs are nearer)
        public bool Saguaros;              // the Sonoran desert's saguaros through the scrub (page 8); else junipers (page 7)
        /// <summary>
        /// In a side-on level, the side of the road the camera stands on (1 right, -1 left, 0 none): no corn, trees or
        /// tall grass grow there by the road, so nothing stands between the camera and the car, and the country behind
        /// the road is the picture, as in the L2 colour script's frames.
        /// </summary>
        public int OpenSide;
        public readonly List<TownZone> Towns = new List<TownZone>();
        /// <summary>Rivers through the country (RiverDef): the land carved down to their beds, water drawn on them (WaterView).</summary>
        public readonly List<RiverDef> Rivers = new List<RiverDef>();
        /// <summary>
        /// A city's skyline on the horizon (page 1's Chicago, until it has a model of its own; docs/MODELS_NEEDED.md):
        /// towers in silhouette across SkylineFrom to SkylineTo degrees of bearing (from north toward east), at the
        /// horizon's own distance, so it stands at that bearing wherever the car is. Both 0: none.
        /// </summary>
        public float SkylineFrom, SkylineTo;
        /// <summary>
        /// A city's streets (page 1's Chicago) from CityFrom to CityTo metres off the road: its grid of blocks laid with
        /// whole block sides of flats and bungalows, works and tanks by the rivers (TownPlan.LayCity), its ground town
        /// ground (TownAt), and on the horizon low roofs, not trees. Both 0: none. (Frame 1 has streets of brick from
        /// the Skyway to the towers, where the panel showed green fields: review of 14 Dec 2026.)
        /// </summary>
        public float CityFrom, CityTo;
        // Steel mills on the horizon between these bearings, degrees: halls, furnaces and stacks (page 1's Calumet).
        public float MillsFrom, MillsTo;
        // The sea (page 9's Pacific): between these bearings, degrees, the horizon is the water's flat line, no hills.
        public float SeaFrom, SeaTo;
        // Two great mesas on the horizon between these bearings, degrees, one near each end (page 6's frame 5: the
        // two mesa silhouettes under the Milky Way).
        public float MesasFrom, MesasTo;
        // The red plains' far country as eroded breaks, long ridges with rounded crests and no cliffs, as page 5's frame 6
        // has it east of the caprock; else caprock mesas (pages 4 and 6). Owner, 14 Dec 2026, of page 5's start: "the
        // starting point background isn't realistic" (it stood a flat band of striped mesas 120 m high behind Shamrock).
        public bool Breaks;
        // A mountain range on the horizon between these bearings, degrees (page 7's Sandias east of Old Town), its crest
        // RangeHeight metres high at the horizon's distance, tapering at both ends.
        public float RangeFrom, RangeTo, RangeHeight = 600f;
        // Canyon walls (page 8's Black Canyon): along the main road between CanyonFrom and CanyonTo, metres, red rock walls
        // CanyonHeight high both sides, rising from 140 m off the road (clear of the verge and of everything the land's
        // no-walls rule covers, TheLandNeverStandsInWalls) and falling back to the desert behind them by 300 m.
        public float CanyonFrom, CanyonTo, CanyonHeight = 70f;
        // An escarpment (page 6's caprock): the high plain on one side of a line, the low plain on the other, the land
        // falling from the main road's height at ScarpFrom (the rim) to its height at ScarpTo (the foot). The line runs
        // midway between those two points of the road, square to ScarpFacing (degrees from north toward east, the way
        // the slope faces). Near the road the land still follows the road (Landscape.Lie).
        public float ScarpFrom, ScarpTo, ScarpFacing;
        // A concrete flood channel the main road runs down between ChannelFrom and ChannelTo, metres (page 9's Los Angeles
        // River): its banks at ChannelTop, metres, the city's own level, and wherever the road is below them a level
        // concrete bed beside it and concrete walls up to the banks (Landscape.ChannelDepth). Both 0: none.
        public float ChannelFrom, ChannelTo, ChannelTop;
        // The desert's dry washes (pages 7 and 8): sand beds a few metres wide meandering across the flats about
        // WashSpacing metres apart, running WashAngleDeg from the grid's u axis (across the road), the brush thick along
        // their banks (Landscape.Wash). 0: none.
        public float WashSpacing, WashAngleDeg;
    }

    /// <summary>
    /// A river through the country: page 2's Vermilion under the third hairpin, page 3's Mississippi under the bridge
    /// (docs/NINE_LEVELS.md). The land is carved down to it (Landscape.Height): a shallow bed under the water, and
    /// banks sloping down to just under the water's edge, never under a road or its verge. Its banks are rough ground,
    /// so no corn or farm stands in it (Landscape.Wild). The view draws the water at <see cref="Level"/> (WaterView).
    /// </summary>
    public sealed class RiverDef
    {
        public List<Vector2> Points = new List<Vector2>();   // its line, world x and z, a point every 50 m or so
        public float Width = 24f;     // the water, bank to bank, metres
        public float Level;           // the water's surface, metres
        public float Depth = 2.5f;    // the bed's deepest, below the surface
        public float Banks = 12f;     // rough ground beside the water each side, where nothing is planted; the sea's beach
        public bool Sea;              // open sea (page 9's Pacific): blue, its waves the same every way, not a river's run
        /// <summary>Wooded bluffs along one bank (page 3's Missouri shore: frame 3's wooded hills over the river), metres high; 0 none.</summary>
        public float Bluffs;
        /// <summary>The bank the bluffs stand on: 1 the left of the line as it runs from its first point (x east, z north), -1 the right.</summary>
        public int BluffSide = 1;
        /// <summary>How steeply the banks fall to the water, metres a metre: they reach as far out as the land's height needs.</summary>
        public const float BankSlope = 0.45f;
        /// <summary>How high the back of the sea's beach stands over the water, metres (ComicGroundPaint.cginc's sand: keep in step).</summary>
        public const float BeachRise = 3f;
        /// <summary>
        /// How steeply the bluff behind the sea's beach rises, metres a metre, and how far its foot wanders in and out
        /// (ShoreRise): Santa Monica's palisades are a steep, rilled face, bayed and spurred, not a river's even bank
        /// (page 9's bluff stood as a smooth, straight 0.45 ramp: review of 14 Dec 2026). 0.7, under the 0.8 that stands in
        /// walls near a road (CoreTests.TheLandNeverStandsInWalls), steep enough for the ground's rilled talus paint.
        /// </summary>
        public const float BluffSlope = 0.7f, BluffWander = 12f;

        /// <summary>
        /// How high the land is cut to <paramref name="x"/> metres past the water's edge, over the edge: a river's banks
        /// rise at BankSlope; the sea's beach (Banks wide) rises 1 in 13 from the water and flattens to BeachRise at its
        /// back, then its bluff rises at BluffSlope from a foot <paramref name="wander"/> metres further out (-1 to 1 of
        /// BluffWander). (Page 9's golden grass and cottonwoods ran down to the Pacific's edge, where Santa Monica has a
        /// beach 180 m wide: review of 14 Dec 2026.)
        /// </summary>
        public float ShoreRise(float x, float wander = 0f) => Sea
            ? BeachRise * (1f - MathX.Exp(-x / 40f)) + BluffSlope * MathX.Max(0f, x - Banks - wander * BluffWander)
            : BankSlope * x;

        /// <summary>How far past the water's edge the land may be cut where it stands <paramref name="h"/> metres over the edge.</summary>
        public float ShoreReach(float h) => Sea ? Banks + BluffWander + MathX.Max(0f, h - BeachRise) / BluffSlope : MathX.Max(0f, h) / BankSlope;
        public float Half => Width * 0.5f;
        /// <summary>How far past the water the bluffs reach before they have fallen back to the land (Bluff).</summary>
        public const float BluffReach = 1400f;

        private Vector2 _min, _max;
        private int _boxed = -1;

        /// <summary>Metres from a point to the river's line (a long way, cheaply, outside its box: the land asks for every vertex).</summary>
        public float Distance(float x, float z)
        {
            Box();
            if (x < _min.X || z < _min.Y || x > _max.X || z > _max.Y) return 1e6f;
            float best = float.MaxValue;
            for (int i = 0; i + 1 < Points.Count; i++)
            {
                Vector2 a = Points[i], d = Points[i + 1] - a, p = new Vector2(x, z) - a;
                float t = MathX.Clamp01(Vector2.Dot(p, d) / MathX.Max(1e-4f, d.LengthSquared()));
                best = MathX.Min(best, (p - d * t).LengthSquared());
            }
            return MathX.Sqrt(best);
        }

        /// <summary>
        /// How high the bluffs (<see cref="Bluffs"/>) hold the land at a point, 0..1, as the Missouri shore stands over the
        /// Mississippi above St. Louis: past a low bench by the water 40 to 120 m wide, a wooded face cut by ravines and
        /// spurs every 150 m or so, rising over about 250 m to a rolling crest; the upland behind it falls back to the
        /// land's own height by <see cref="BluffReach"/> metres past the water. Until 14 Dec 2026 page 3's far bank was
        /// the floodplain's fields, flat to the horizon, where frame 3 has the river between wooded hills (owner: "Don't
        /// miss the details of each asset").
        /// </summary>
        public float Bluff(float x, float z) => Bluff(x, z, out _);

        /// <summary>As Bluff, and how wooded the ground is there, 0..1: the bench, the face and the crest, to 850 m past the water.</summary>
        public float Bluff(float x, float z, out float woods) => Bluff(x, z, out woods, out _);

        /// <summary>As Bluff, and how far into a ravine the point lies: 0 on a spur between two, 1 down in one.</summary>
        public float Bluff(float x, float z, out float woods, out float ravine)
        {
            woods = ravine = 0f;
            if (Bluffs <= 0f || Points.Count < 2) return 0f;
            float d = SignedDistance(x, z, out float along) * BluffSide - Half;
            if (d <= 0f || d >= BluffReach) return 0f;
            woods = 1f - MathX.SmoothStep(850f, 1000f, d);
            float cut = Noise.Value2D(along / 160f, d / 300f, 72);                      // the ravines, the spurs between
            ravine = MathX.SmoothStep(0.45f, -0.15f, cut);
            float t = d - 40f - 40f * (1f + Noise.Value2D(along / 900f, 3.1f, 71))     // the bench widens and narrows
                    + 60f * cut;
            float rise = 0.55f * MathX.SmoothStep(0f, 90f, t) + 0.45f * MathX.SmoothStep(60f, 280f, t);
            return rise * (0.78f + 0.22f * Noise.Value2D(along / 650f, d / 500f, 73)) * (1f - MathX.SmoothStep(650f, BluffReach - 50f, d));
        }

        /// <summary>
        /// Metres from a point to the line, negative right of it as it runs (x east, z north), and how far along the line
        /// its nearest point is. Far past the water (to <see cref="BluffReach"/>), unlike Distance's box.
        /// </summary>
        private float SignedDistance(float x, float z, out float along)
        {
            along = 0f;
            Box();
            float pad = BluffReach - Banks - 45f;
            if (x < _min.X - pad || z < _min.Y - pad || x > _max.X + pad || z > _max.Y + pad) return 1e6f;
            float best = float.MaxValue, side = 1f, run = 0f;
            for (int i = 0; i + 1 < Points.Count; i++)
            {
                Vector2 a = Points[i], d = Points[i + 1] - a, p = new Vector2(x, z) - a;
                float len = MathX.Max(1e-2f, d.Length());
                float t = MathX.Clamp01(Vector2.Dot(p, d) / (len * len));
                float q = (p - d * t).LengthSquared();
                if (q < best) { best = q; side = d.X * p.Y - d.Y * p.X >= 0f ? 1f : -1f; along = run + t * len; }
                run += len;
            }
            return MathX.Sqrt(best) * side;
        }

        /// <summary>The line's box, padded by the water and its banks (Distance's quick answer for points far off).</summary>
        private void Box()
        {
            if (_boxed == Points.Count) return;
            _boxed = Points.Count;
            _min = new Vector2(float.MaxValue);
            _max = new Vector2(float.MinValue);
            foreach (var q in Points) { _min = Vector2.Min(_min, q); _max = Vector2.Max(_max, q); }
            float pad = Half + Banks + 45f;
            _min -= new Vector2(pad);
            _max += new Vector2(pad);
        }

        /// <summary>
        /// The water's surface (WaterView meshes it, the look preview draws it): pairs of corners across the line, smoothed
        /// through its points (Catmull-Rom, a pair every <paramref name="step"/> metres), 1.5 m wider than the water each
        /// side so it runs under the carved banks' edges, and how far along the line each pair is, metres.
        /// </summary>
        public List<(Vector2 Left, Vector2 Right, float Along)> Surface(float step = 6f)
        {
            var line = new List<Vector2>();
            Vector2 P(int i) => Points[Math.Max(0, Math.Min(Points.Count - 1, i))];
            for (int i = 0; i + 1 < Points.Count; i++)
            {
                Vector2 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
                int n = Math.Max(1, (int)Math.Ceiling(Vector2.Distance(p1, p2) / step));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    line.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                }
            }
            if (Points.Count > 0) line.Add(P(Points.Count - 1));
            var o = new List<(Vector2, Vector2, float)>(line.Count);
            float along = 0f, half = Half + 1.5f;
            for (int i = 0; i < line.Count; i++)
            {
                var d = (i + 1 < line.Count ? line[i + 1] : line[i]) - (i > 0 ? line[i - 1] : line[i]);
                var side = Vector2.Normalize(new Vector2(d.Y, -d.X)) * half;
                if (i > 0) along += Vector2.Distance(line[i - 1], line[i]);
                o.Add((line[i] - side, line[i] + side, along));
            }
            return o;
        }
    }

    /// <summary>The field at a point: its crop, which way its rows run, and how near its edge and a farm road are.</summary>
    public struct FieldInfo
    {
        public Crop Crop;
        public bool RowsAlongU;     // rows run along the grid's u axis (else v)
        public float EdgeDist;      // metres to the field's edge
        public float RoadDist;      // metres to the nearest section road's centreline
        public float Id;            // 0..1, the field's own number
    }

    /// <summary>The land at a point: its height, and the masks the ground shader lays over the fields.</summary>
    public struct LandSample
    {
        public float Height;
        public Vector4 Mask;        // x the highway's verge, y a lawn (farmyard), z town ground, w rough country
        public RoadNear Road;
    }

    /// <summary>The nearest stretch of drivable road to a point.</summary>
    public struct RoadNear
    {
        public bool Found;
        public float Dist;          // metres from the centreline
        public float Y;             // the road's elevation there
        public float Half, Shoulder, Bounds;
        public int Path;
        public float MainS;         // progress along the main road there
    }

    /// <summary>
    /// A level's land off the road, as pure functions of position, so the view, the previews and the tests agree:
    /// the height of the ground (meeting the road's own ground inside the drivable corridor and rising into the
    /// level's relief beyond it), and the fields on the section-line grid with their farm roads. The shader paints
    /// the same fields per pixel from the same numbers (ComicGroundPaint.cginc: keep the two in step).
    /// </summary>
    public sealed class Landscape
    {
        public const float Section = 402.336f;     // a quarter mile: the grid's cell (a quarter-quarter section)
        public const int MileCells = 4;            // section roads run every fourth cell line, on the mile lines
        public const float FarmRoadHalf = 3.2f;     // a gravel section road's half width
        public readonly LandDef Def;
        public readonly float BaseY;
        public readonly float Cos, Sin;            // the grid's turn
        public readonly Vector2 Min, Max;          // the road's extent in x and z
        private readonly TrackNetwork _track;
        private readonly RoadIndex _roads;
        private readonly List<Vector2[]> _townLines = new List<Vector2[]>();

        /// <summary>Lawns round farmsteads and houses: x, z and radius (laid by the scenery plan).</summary>
        public readonly List<Vector3> Yards = new List<Vector3>();

        /// <summary>Gravel and cinder ground off the fields (a pumpjack's pad): x, z and radius, painted as town ground.</summary>
        public readonly List<Vector3> Lots = new List<Vector3>();

        /// <summary>Where the level's own farms stand (LevelKit.Farmstead), so the scenery's farms keep away from them.</summary>
        public readonly List<Vector2> LevelFarms = new List<Vector2>();
        private readonly List<Vector2> _levelBuildings = new List<Vector2>();
        private static readonly HashSet<string> Buildings = new HashSet<string>
        {
            "farmhouse", "barn", "machine_shed", "house_bungalow", "house_foursquare", "store_brick", "store_buff", "store_corner",
            "store_low", "gas_station", "diner", "motel_block", "garage", "church", "grain_elevator", "water_tower",
        };

        public TrackNetwork Track => _track;

        /// <summary>True within r metres of one of the level's own buildings.</summary>
        public bool NearLevelBuilding(float x, float z, float r)
        {
            foreach (var b in _levelBuildings) if ((b.X - x) * (b.X - x) + (b.Y - z) * (b.Y - z) < r * r) return true;
            return false;
        }

        private readonly List<BridgeDef> _bridges;

        public Landscape(LevelDef level)
        {
            Def = level.Land ?? new LandDef();
            _track = level.Track;
            _bridges = level.Bridges ?? new List<BridgeDef>();
            float a = Def.GridAngleDeg * MathX.Pi / 180f;
            Cos = MathX.Cos(a);
            Sin = MathX.Sin(a);
            _roads = new RoadIndex(_track, false, BankY);
            BaseY = _roads.MeanY;
            Min = _roads.Min;
            Max = _roads.Max;
            if (Def.ScarpTo > Def.ScarpFrom)
            {
                Vector3 rim = _track.Main.Sample(Def.ScarpFrom).Position, foot = _track.Main.Sample(Def.ScarpTo).Position;
                _scarpMid = new Vector2((rim.X + foot.X) * 0.5f, (rim.Z + foot.Z) * 0.5f);
                float f = Def.ScarpFacing * MathX.Pi / 180f;
                _scarpDown = new Vector2(MathX.Sin(f), MathX.Cos(f));
                _scarpHi = rim.Y;
                _scarpLo = foot.Y;
                _scarp = true;
            }
            MeasureChannel();
            BuildLie();
            foreach (var t in Def.Towns)
            {
                var line = new List<Vector2>();
                for (float ms = t.S0; ms <= t.S1 + 0.1f; ms += 20f)
                {
                    var f = _track.Main.Sample(MathX.Clamp(ms, 0f, _track.Main.Length));
                    line.Add(new Vector2(f.Position.X, f.Position.Z));
                }
                _townLines.Add(line.ToArray());
            }
            foreach (var p in level.Props)
            {
                if (!Buildings.Contains(p.Model)) continue;
                var w = _track.Paths[p.Path].WorldAt(p.S, p.D);
                _levelBuildings.Add(new Vector2(w.X, w.Z));
            }
            // The level's own farmyards: their lawns, drives and barnyards.
            foreach (var y in level.Farmyards)
            {
                var w = _track.Paths[y.Path].WorldAt(y.S, y.D);
                (y.Lawn ? Yards : Lots).Add(new Vector3(w.X, w.Z, y.Radius));
                if (y.Lawn) LevelFarms.Add(new Vector2(w.X, w.Z));
            }
        }

        /// <summary>A farm's lawn, drive or yard: no crop, verge grass or bush grows there.</summary>
        public bool Cleared(float x, float z) => YardAt(x, z) > 0.3f || LotAt(x, z) > 0.3f;

        // ------------------------------------------------------------------ the grid

        /// <summary>World xz to grid (u along the grid's east, v its north).</summary>
        public Vector2 ToGrid(float x, float z) => new Vector2(x * Cos - z * Sin, x * Sin + z * Cos);

        public Vector2 FromGrid(float u, float v) => new Vector2(u * Cos + v * Sin, -u * Sin + v * Cos);

        private static float Frac(float x) => x - (float)Math.Floor(x);

        /// <summary>Dave Hoskins' hash without sine, float maths only, so the shader gets the same numbers.</summary>
        public static float Hash12(float x, float y)
        {
            float px = Frac(x * 0.1031f), py = Frac(y * 0.1031f), pz = Frac(x * 0.1031f);
            float d = px * (py + 33.33f) + py * (pz + 33.33f) + pz * (px + 33.33f);
            px += d; py += d; pz += d;
            return Frac((px + py) * pz);
        }

        private float H(float a, float b, float salt) => Hash12(a + Def.Seed * 17.13f + salt * 3.7f, b - Def.Seed * 7.71f + salt * 11.3f);

        /// <summary>Smooth value noise, 0..1, on Hash12: the shader's OLD_ValueNoise, number for number.</summary>
        public static float ValueNoise(float x, float y)
        {
            float ix = (float)Math.Floor(x), iy = (float)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            float ux = fx * fx * (3f - 2f * fx), uy = fy * fy * (3f - 2f * fy);
            float a = Hash12(ix, iy), b = Hash12(ix + 1f, iy), c = Hash12(ix, iy + 1f), d = Hash12(ix + 1f, iy + 1f);
            float ab = a + (b - a) * ux, cd = c + (d - c) * ux;
            return ab + (cd - ab) * uy;
        }

        /// <summary>Open country: no fields, farm roads or farms (the desert, the coast's hills).</summary>
        public bool Open => Def.Style == LandStyle.Desert || Def.Style == LandStyle.Coast;

        /// <summary>The ground shader's open-land kind (_OLD_LandDetail.w): 0 fields, 1 the desert's bare ground, 2 the coast's grass.</summary>
        public float OpenKind => !Open ? 0f : Def.Style == LandStyle.Coast ? 2f : 1f;

        /// <summary>Red rock country: the swells, buttes and rough ground of the plains and the desert.</summary>
        public bool RedRock => Def.Style == LandStyle.RedPlains || Def.Style == LandStyle.Desert;

        /// <summary>
        /// Whether the rough ground (Wild) is rock and scrub country (the red plains, the desert, the coast), whose ground
        /// the shader dots with scrub; in the corn belt it is only a river's banks and bluffs, weeds and mud.
        /// </summary>
        public bool WildScrub => Def.Style != LandStyle.Cornbelt;

        /// <summary>The desert's buttes, mesas with sheer cliffs (Relief): pages 7 and 8.</summary>
        public bool Mesas => Def.Style == LandStyle.Desert && Def.ButteHeight > 0f;

        /// <summary>
        /// Open country's patch number at a grid point (FieldAt; ComicGroundPaint.cginc's OLD_OpenPatch is the same sum):
        /// patches of ground a few hundred metres across, no field edges or section roads. The noise is pushed about
        /// by two finer ones, 75 and 19 m across, so a patch's edge wanders and frays as chaparral thins into grass.
        /// (Unwarped, its edges were smooth curves, and from page 9's high camera the land read as a map of ovals; 15 Dec
        /// 2026.) A warp keeps the noise's spread of values, so the crop tables' shares hold.
        /// </summary>
        public float OpenPatch(Vector2 g)
        {
            float wx = (ValueNoise(g.X / 75f + 3.1f, g.Y / 75f) - 0.5f) * 0.44f + (ValueNoise(g.X / 19f, g.Y / 19f + 7.7f) - 0.5f) * 0.12f;
            float wy = (ValueNoise(g.X / 75f, g.Y / 75f + 5.3f) - 0.5f) * 0.44f + (ValueNoise(g.X / 19f + 1.9f, g.Y / 19f) - 0.5f) * 0.12f;
            return ValueNoise(g.X / 230f + Def.Seed * 1.7f + wx, g.Y / 230f - Def.Seed * 2.3f + wy);
        }

        /// <summary>
        /// The field at a point. Each quarter-mile cell of the grid is one field or is cut into two or three strips,
        /// all one way; rows run the long way of the strip. Section roads (gravel) run on every mile line both ways.
        /// </summary>
        public FieldInfo FieldAt(float x, float z)
        {
            Vector2 g = ToGrid(x, z);
            if (Open)
            {
                float pid = OpenPatch(g);
                return new FieldInfo { Crop = CropFor(pid), EdgeDist = 1000f, RoadDist = 1000f, Id = pid };
            }
            float cu = (float)Math.Floor(g.X / Section), cv = (float)Math.Floor(g.Y / Section);
            float lu = g.X - cu * Section, lv = g.Y - cv * Section;
            bool stackV = H(cu, cv, 0f) < 0.5f;
            int n = 1 + (int)(H(cu, cv, 1f) * 2.999f);
            float w = Section / n;
            float across = stackV ? lv : lu;
            float k = (float)Math.Floor(across / w);
            float inStrip = across - k * w;
            float edge = MathX.Min(MathX.Min(lu, Section - lu), MathX.Min(lv, Section - lv));
            edge = MathX.Min(edge, MathX.Min(inStrip, w - inStrip));
            float id = H(cu * 4f + (stackV ? 0f : k), cv * 4f + (stackV ? k : 0f), 2f);
            float mile = MileCells * Section;
            float ru = MathX.Abs(g.X - (float)Math.Round(g.X / mile) * mile);
            float rv = MathX.Abs(g.Y - (float)Math.Round(g.Y / mile) * mile);
            return new FieldInfo
            {
                Crop = CropFor(id),
                RowsAlongU = stackV,
                EdgeDist = edge,
                RoadDist = MathX.Min(ru, rv),
                Id = id,
            };
        }

        /// <summary>The crops of the land and how common each is, as (crop, running total) pairs ending at 1.</summary>
        public static (Crop crop, float upTo)[] CropTable(LandDef def)
        {
            switch (def.Style)
            {
                case LandStyle.RedPlains:
                    return new[]
                    {
                        (Crop.Wheat, 0.34f), (Crop.Pasture, 0.56f), (Crop.RedDirt, 0.72f), (Crop.Plowed, 0.82f),
                        (Crop.Scrub, 0.94f), (Crop.Stubble, 1f),
                    };
                case LandStyle.Desert:
                    // Picked by a smooth noise, not a field's number (FieldAt), which sits near 0.5 more than at the
                    // ends: about two thirds creosote flats, a fifth bare red ground, the rest pale caliche.
                    return new[] { (Crop.Scrub, 0.56f), (Crop.RedDirt, 0.7f), (Crop.Fallow, 1f) };
                case LandStyle.Coast:
                    // Chaparral on the slopes, golden grass between, now and then a bare brown patch.
                    return new[] { (Crop.Scrub, 0.42f), (Crop.Fallow, 0.9f), (Crop.RedDirt, 1f) };
                default:
                    // A city on the Corn Belt's land (page 1's Chicago) grows nothing: the ground between the highway
                    // and its streets is mown embankment and weedy lots. Its corn, soy and ploughed rows striped the
                    // strip beside the Skyway from the drone (diag/frontage, 15 Dec 2026).
                    if (def.CityTo > def.CityFrom) return new[] { (Crop.Pasture, 0.55f), (Crop.Fallow, 1f) };
                    return new[]
                    {
                        (Crop.Corn, 0.36f), (Crop.Soy, 0.66f), (Crop.Stubble, 0.77f), (Crop.Plowed, 0.85f),
                        (Crop.Pasture, 0.95f), (Crop.Fallow, 1f),
                    };
            }
        }

        private Crop CropFor(float id)
        {
            var table = CropTable(Def);
            for (int i = 0; i < table.Length; i++) if (id < table[i].upTo) return table[i].crop;
            return table[table.Length - 1].crop;
        }

        // ------------------------------------------------------------------ height

        /// <summary>
        /// The ground's height. Inside the drivable corridor it is the simulation's own ground (the road and its
        /// verge bumps), so the car sits on what is drawn; from the corridor's edge it rises over 90 m into the land's
        /// relief, which stands on the road's mean height.
        /// </summary>
        public float Height(float x, float z) => HeightNear(_roads.Nearest(x, z, 140f), x, z);

        /// <summary>
        /// Height and masks in one look-up of the road: the highway's verge where the fields stop short of it, farmyard
        /// lawns, town ground, and rough country. A gravel lot runs to the road's edge with no verge: the ground shader
        /// paves a verge in town ground as a sidewalk, in its slabs, which laid page 2's car park out as a tiled floor
        /// (Unity check, 30 Nov 2026).
        /// </summary>
        public LandSample Sample(float x, float z)
        {
            var n = _roads.Nearest(x, z, 140f);
            float lot = LotAt(x, z);
            var mask = new Vector4(
                n.Found ? (1f - MathX.SmoothStep(n.Bounds + 2f, n.Bounds + 14f, n.Dist)) * (1f - lot) : 0f,
                YardAt(x, z),
                MathX.Max(TownAt(x, z), lot),
                Wild(x, z));
            return new LandSample { Height = HeightNear(n, x, z), Mask = mask, Road = n };
        }

        private float HeightNear(RoadNear n, float x, float z)
        {
            n.Y = GroundY(n);
            float h = HeightNearRoad(n, x, z);
            return Def.Rivers.Count > 0 && (!n.Found || n.Dist > n.Half + n.Shoulder || OnBridge(n)) ? Carve(n, x, z, h) : h;
        }

        /// <summary>The bridge on the main road at mainS, if there is one (its ends' approaches included).</summary>
        public BridgeDef BridgeAt(float mainS)
        {
            foreach (var b in _bridges) if (mainS >= b.S0 - 2f && mainS <= b.S1 + 2f) return b;
            return null;
        }

        private bool OnBridge(RoadNear n) => n.Found && n.Path == 0 && BridgeAt(n.MainS) != null;

        /// <summary>
        /// The height the land takes from a road: the road's own, or under a bridge the ground the bridge spans, at its
        /// ends' height or its own (BridgeDef.Ground; the deck may climb over it), so nothing is held up to the deck.
        /// </summary>
        private float GroundY(RoadNear n) => n.Found && n.Path == 0 ? GroundAt(n.MainS, n.Y) : n.Y;

        /// <summary>
        /// The ground under the main road at s whose own height is roadY. Under a bridge it falls from the road at each end
        /// to the ground the bridge spans, over at least 40 m and four times the drop (an abutment's slope; page 3's 9 m
        /// over 30 m stood at 0.95 m a metre), and stays there between.
        /// </summary>
        private float GroundAt(float s, float roadY)
        {
            var b = BridgeAt(s);
            if (b == null) return roadY;
            var main = _track.Main;
            float y0 = main.Sample(MathX.Max(0f, b.S0)).Position.Y, y1 = main.Sample(MathX.Min(main.Length, b.S1)).Position.Y;
            float t = MathX.Clamp01((s - b.S0) / MathX.Max(1f, b.S1 - b.S0));
            float under = float.IsNaN(b.Ground) ? MathX.Lerp(y0, y1, t) - b.Deck - 0.5f : b.Ground;
            float l0 = MathX.Max(40f, 4f * MathX.Abs(y0 - under)), l1 = MathX.Max(40f, 4f * MathX.Abs(y1 - under));
            // (A bridge running off either end of the road, as page 1's does into its panel, has no abutment there.)
            float ramp = (b.S0 <= 1f ? 1f : MathX.SmoothStep(b.S0, b.S0 + l0, s))
                       * (b.S1 >= main.Length - 1f ? 1f : 1f - MathX.SmoothStep(b.S1 - l1, b.S1, s));
            return MathX.Lerp(roadY - 0.05f, MathX.Min(roadY - b.Deck - 0.5f, under), ramp);
        }

        /// <summary>
        /// The land cut down to a river (RiverDef): a shallow bed under the water, the banks down to just under its edge.
        /// Only ever lower. By a road it falls from the road's edge at most half a metre a metre, so the third hairpin
        /// stands on a bluff over the Vermilion, not a wall (fading the cut in by distance from the road stacked two
        /// ramps there into slopes of 1.5 m a metre).
        /// </summary>
        private float Carve(RoadNear n, float x, float z, float h)
        {
            foreach (var r in Def.Rivers)
            {
                float d = r.Distance(x, z);
                float edge = r.Level - 0.3f;
                if (d > r.Half + r.ShoreReach(h - edge) + 2f) continue;
                float u = d / MathX.Max(0.1f, r.Half);
                // The bed under the water; the banks up from just under its edge (RiverDef.ShoreRise), as far out as the
                // land's height needs (a bank of fixed width stood in walls where the land is 8 m over the water), meeting
                // the land in a soft crest.
                // The sea's bluff in bays and spurs some 150 m apart, smaller gullies between (RiverDef.BluffSlope); straight
                // where a road meets it, so the bluff's top stays where the level put it (page 9's pier leaves from it).
                float wander = r.Sea ? (ValueNoise(x / 160f, z / 160f) * 1.3f + ValueNoise(x / 55f + 9.1f, z / 55f) * 0.7f - 1f)
                                       * MathX.SmoothStep(40f, 100f, n.Found ? n.Dist : 1e4f) : 0f;
                float cut = d <= r.Half ? r.Level - r.Depth * (1f - u * u) - 0.3f : SoftMin(h, edge + r.ShoreRise(d - r.Half, wander), 1.5f);
                if (n.Found && !OnBridge(n)) cut = MathX.Max(cut, n.Y - 0.05f - 0.5f * MathX.Max(0f, n.Dist - n.Half - n.Shoulder - 1f));
                h = MathX.Min(h, cut);
            }
            return h;
        }

        private static float SoftMin(float a, float b, float k)
        {
            float g = MathX.Max(k - MathX.Abs(a - b), 0f) / k;
            return MathX.Min(a, b) - g * g * k * 0.25f;
        }

        private float HeightNearRoad(RoadNear n, float x, float z)
        {
            float land = Lie(x, z) + Relief(x, z);
            if (!n.Found) return land;
            float bump = _track.OffroadBumpiness * Noise.Value2D(x * 0.35f, z * 0.35f, _track.TerrainSeed) - 0.15f;
            float edge = n.Half + n.Shoulder;
            if (n.Dist <= edge) return n.Y - 0.05f;
            // Right by the road its own height (what the car drives on off the tarmac, the simulation's terrain); from 4 m
            // past the shoulder the roads' height carried out into the land (RoadIndex.BlendY), smooth between stretches.
            float roadY = OnBridge(n) ? n.Y : MathX.Lerp(n.Y, _roads.BlendY(x, z, n.Y), MathX.SmoothStep(edge + 4f, edge + 18f, n.Dist));
            float verge = roadY + MathX.SmoothStep(edge, edge + 4f, n.Dist) * bump;
            float w = MathX.SmoothStep(n.Bounds + 6f, n.Bounds + 96f, n.Dist);
            float h = MathX.LerpUnclamped(verge, land, w);
            // In a channel (LandDef.ChannelFrom) the bed level with the road out to ChannelBed past its shoulder, then the
            // wall straight up at ChannelSlope to the banks, which stand at the channel's top (BankY): never below it
            // along the rim, where the ground's paint tells the wall from the bank by height (OLD_PaintChannel), and the
            // land's own lie and relief from 20 m past the rim.
            if (n.Path != 0 || ChannelDepth(n.MainS, n.Y) <= 0f) return h;
            float cut = n.Y - 0.05f + ChannelSlope * MathX.Max(0f, n.Dist - edge - ChannelBed);
            float banks = Def.ChannelTop - ChannelSlope * MathX.Max(0f, n.Dist - ChannelRim - 20f);
            return n.Dist - edge < ChannelBed ? cut : MathX.Min(MathX.Max(h, banks), cut);
        }

        // ------------------------------------------------------------------ the channel (LandDef.ChannelFrom)

        /// <summary>
        /// A channel's bed past the road's shoulder, metres: out past the drivable corridor, so the car is on level
        /// concrete wherever it can go. Its walls' slope, metres a metre: Los Angeles lays its channel walls at 2 to 1,
        /// and the 7 m of page 9's at 0.5 run from 10 to 24 m past the shoulder, two of the roadside strip's columns
        /// (RoadStrip.Across), so the toe and the rim are crisp lines, not rounded off between rows.
        /// </summary>
        public const float ChannelBed = 10f, ChannelSlope = 0.5f;

        /// <summary>
        /// Along a channel's banks, metres past its rim where deepest (ChannelRim): the path along the top (Los Angeles'
        /// river path) from PathFrom, PathWidth wide, and the town from TownFrom (TownPlan.Lay); OLD_PaintChannel paints
        /// them from Landscape.ChannelBank.
        /// </summary>
        public const float ChannelPathFrom = 1f, ChannelPathWidth = 3.6f, ChannelTownFrom = 9f;

        /// <summary>Whether the main road runs down the channel at mainS.</summary>
        public bool InChannel(float mainS) => Def.ChannelTo > Def.ChannelFrom && mainS >= Def.ChannelFrom && mainS <= Def.ChannelTo;

        /// <summary>How deep the channel is beside the main road at mainS, where the road is roadY high (0: none there).</summary>
        public float ChannelDepth(float mainS, float roadY) => InChannel(mainS) ? MathX.Max(0f, Def.ChannelTop - roadY) : 0f;

        /// <summary>
        /// Metres from the main road's centre line to the channel's rim where it's deepest (0: no channel). The path and
        /// the town stand back from this line its whole length, where the bed rises to the ends too.
        /// </summary>
        public float ChannelRim { get; private set; }

        /// <summary>The channel for the ground shader (_OLD_Channel): x, y from and to along the main road, z its walls'
        /// toe, metres from the centre line, w its banks' height.</summary>
        public Vector4 Channel()
        {
            var main = _track.Main;
            return new Vector4(Def.ChannelFrom, Def.ChannelTo, main.HalfWidth + main.Shoulder + ChannelBed, Def.ChannelTop);
        }

        /// <summary>Its banks for the ground shader (_OLD_ChannelBank), metres from the centre line: x the rim where deepest,
        /// y and z the path's edges, w where the town begins.</summary>
        public Vector4 ChannelBank() => new Vector4(ChannelRim, ChannelRim + ChannelPathFrom,
            ChannelRim + ChannelPathFrom + ChannelPathWidth, ChannelRim + ChannelTownFrom);

        private void MeasureChannel()
        {
            if (Def.ChannelTo <= Def.ChannelFrom) return;
            var main = _track.Main;
            float low = float.MaxValue;
            for (float s = Def.ChannelFrom; s <= Def.ChannelTo; s += 4f) low = MathX.Min(low, main.Sample(MathX.Clamp(s, 0f, main.Length)).Position.Y);
            ChannelRim = main.HalfWidth + main.Shoulder + ChannelBed + MathX.Max(0f, Def.ChannelTop - low) / ChannelSlope;
        }

        /// <summary>
        /// The height the land round the main road takes from it at mainS (the lie, BlendY): the road's own, or in a channel
        /// its banks', so the city stands level round the channel and doesn't sink into it.
        /// </summary>
        private float BankY(float mainS, float roadY) => roadY + ChannelDepth(mainS, roadY);

        // ------------------------------------------------------------------ the lie of the land

        // The road's climbs and descents carried out into the country round it, so a hill the road goes over is a hill
        // in the fields too, not an embankment (owner, 30 Nov 2026: "Instead have some steep corners, uphill, downhill").
        // A grid of the main road's heights every 16 m, each weighted by nearness out to LieReach, fading to the land's
        // own height where little road is near (Far: BaseY, or an escarpment's high and low plains); the land's relief
        // rides on it. With an escarpment the grid also keeps how open each point is (little road near) and the
        // escarpment's height there, so its rim stays sharp far from the road (Lie) where 64 m cells would round it off.
        private const float LieCell = 64f, LieReach = 320f;
        private float[] _lie, _lieOpen, _lieFar;
        private int _lieW, _lieH;
        private Vector2 _lieMin;

        private void BuildLie()
        {
            var main = _track.Main;
            var pts = new List<Vector3>();
            for (float s = 0f; s <= main.Length; s += 16f)
            {
                var p = main.Sample(s).Position;
                pts.Add(new Vector3(p.X, BankY(s, GroundAt(s, p.Y)), p.Z));   // (under a bridge, the ground it spans, not its deck)
            }
            if (pts.Count == 0) return;
            _lieMin = Min - new Vector2(LieReach + LieCell);
            _lieW = (int)Math.Ceiling((Max.X - Min.X + 2f * (LieReach + LieCell)) / LieCell) + 1;
            _lieH = (int)Math.Ceiling((Max.Y - Min.Y + 2f * (LieReach + LieCell)) / LieCell) + 1;
            _lie = new float[_lieW * _lieH];
            if (_scarp)
            {
                _lieOpen = new float[_lie.Length];
                _lieFar = new float[_lie.Length];
            }
            // Beside a straight road the weights add up to about (16/15) * LieReach / 16; most of that counts as "near".
            float full = 0.75f * (16f / 15f) * LieReach / 16f, r2 = LieReach * LieReach;
            for (int j = 0; j < _lieH; j++)
                for (int i = 0; i < _lieW; i++)
                {
                    float x = _lieMin.X + i * LieCell, z = _lieMin.Y + j * LieCell, sw = 0f, sy = 0f, far = Far(x, z);
                    foreach (var p in pts)
                    {
                        float dx = p.X - x, dz = p.Z - z, d2 = dx * dx + dz * dz;
                        if (d2 >= r2) continue;
                        float k = 1f - d2 / r2;
                        k *= k;
                        sw += k;
                        sy += k * (p.Y - far);
                    }
                    _lie[j * _lieW + i] = far + sy / Math.Max(sw, full);
                    if (_scarp)
                    {
                        _lieOpen[j * _lieW + i] = 1f - MathX.Min(sw / full, 1f);
                        _lieFar[j * _lieW + i] = far;
                    }
                }
        }

        /// <summary>The land's base height at a point: the road's rises and falls nearby, the land's own height far off (Far).</summary>
        public float Lie(float x, float z)
        {
            if (_lie == null) return BaseY;
            float u = (x - _lieMin.X) / LieCell, v = (z - _lieMin.Y) / LieCell;
            if (u < 0f || v < 0f || u >= _lieW - 1 || v >= _lieH - 1) return Far(x, z);
            float lie = Grid(_lie, u, v);
            // The escarpment's own height where little road is near, in place of the grid's rounded copy of it.
            return _scarp ? lie + Grid(_lieOpen, u, v) * (Far(x, z) - Grid(_lieFar, u, v)) : lie;
        }

        private float Grid(float[] g, float u, float v)
        {
            // Catmull-Rom both ways (bilinear left 64 m facets with creases between them, which raking moonlight showed
            // as flat slabs; 30 Nov 2026).
            int i = (int)u, j = (int)v;
            float fu = u - i, fv = v - j;
            float Row(int jj)
            {
                jj = Math.Max(0, Math.Min(_lieH - 1, jj));
                float L(int ii) => g[jj * _lieW + Math.Max(0, Math.Min(_lieW - 1, ii))];
                return CatmullRom(L(i - 1), L(i), L(i + 1), L(i + 2), fu);
            }
            return CatmullRom(Row(j - 1), Row(j), Row(j + 1), Row(j + 2), fv);
        }

        private static float CatmullRom(float a, float b, float c, float d, float t) =>
            b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));

        private bool _scarp;
        private Vector2 _scarpMid, _scarpDown;
        private float _scarpHi, _scarpLo;

        /// <summary>The land's height where no road is near: the roads' mean height, or an escarpment's plains.</summary>
        private float Far(float x, float z) => _scarp ? _scarpLo + (_scarpHi - _scarpLo) * Scarp(x, z) : BaseY;

        /// <summary>
        /// How high an escarpment (LandDef.ScarpFrom) holds the land at a point, 0 (the low plain) to 1 (the high plain),
        /// as the caprock's edge stands over the plain below it in eastern New Mexico and the Texas panhandle: a level
        /// rim, a sheer band of cap rock a quarter of the height, steep red slopes ribbed with gullies, a narrow bench,
        /// lower slopes, and a long foot easing out into the plain. Its line wanders in headlands and bays by up to
        /// 175 m. Until 14 Dec 2026 the land far from page 6's road rose to the road's mean height, and the panel looked
        /// at a dark red bank where frame 5 has the plain and its mesas (owner: "Analyze each and every level").
        /// </summary>
        public float Scarp(float x, float z)
        {
            if (!_scarp) return 0f;
            int seed = Def.Seed * 13 + 17;
            float dx = x - _scarpMid.X, dz = z - _scarpMid.Y;
            float along = -dx * _scarpDown.Y + dz * _scarpDown.X;
            float t = dx * _scarpDown.X + dz * _scarpDown.Y                   // metres out past the line, downhill
                    + 130f * Noise.Value2D(x / 900f, z / 900f, seed) + 45f * Noise.Value2D(x / 260f, z / 260f, seed + 1);
            t += 6f * Noise.Value2D(along / 28f, t / 90f, seed + 2) * MathX.SmoothStep(8f, 20f, t);   // the gullies
            float fall = CapBand * MathX.SmoothStep(0f, 12f, t)
                       + 0.35f * MathX.SmoothStep(12f, 52f, t)
                       + 0.05f * MathX.SmoothStep(52f, 82f, t)
                       + 0.25f * MathX.SmoothStep(82f, 142f, t)
                       + 0.10f * MathX.SmoothStep(142f, 292f, t);
            return 1f - fall;
        }

        /// <summary>The cap rock's share of an escarpment's height: the sheer band at its rim (Scarp).</summary>
        private const float CapBand = 0.25f;

        /// <summary>
        /// An escarpment's cap rock for the ground shader (_OLD_LandCap, OLD_PaintRock): x the high plain's level, the
        /// bed's top; y its depth (0: no escarpment); z the low plain's level; w the way the face looks, radians from
        /// north (LandDef.ScarpFacing), which its gullies run down. A bed, it lies at the one height wherever the face
        /// is, the profile's own or the banks between the switchbacks, which face the same way.
        /// </summary>
        public Vector4 Cap() => _scarp
            ? new Vector4(_scarpHi, CapBand * (_scarpHi - _scarpLo), _scarpLo, Def.ScarpFacing * MathX.Pi / 180f) : Vector4.Zero;

        /// <summary>
        /// The desert's dry washes (LandDef.WashSpacing): sand beds 1 to 14 m wide, meandering across the flats a few
        /// hundred metres apart, each running a kilometre or so before it sinks into the flat; none on the rock. How much
        /// of a bed is at a point, 0..1, and in <paramref name="bank"/> how near its banks are, 0..1, where the brush grows
        /// thick (Scenery.DesertPlants) and the ground's painted scrub too. ComicGroundPaint.cginc's OLD_Wash is the same
        /// sum. (From page 8's high camera the floor was one even orange sheet dotted evenly with bushes, preview, 16 Dec
        /// 2026: the owner, 14 Dec 2026, "Don't miss the details of each asset".)
        /// </summary>
        public float Wash(float x, float z, out float bank)
        {
            bank = 0f;
            if (Def.WashSpacing <= 0f) return 0f;
            var w = WashAt(ToGrid(x, z), Def.WashSpacing, Def.WashAngleDeg * MathX.Deg2Rad, Def.Seed);
            float rock = 1f - MathX.SmoothStep(0.2f, 0.6f, Rock(x, z));
            bank = w.Y * rock;
            return w.X * rock;
        }

        /// <summary>The ground shader's washes (_OLD_LandWash): x, y their run's direction on the grid, z the spacing
        /// (0: none), w the seed.</summary>
        public Vector4 WashParams()
        {
            float a = Def.WashAngleDeg * MathX.Deg2Rad;
            return Def.WashSpacing > 0f ? new Vector4(MathF.Cos(a), MathF.Sin(a), Def.WashSpacing, Def.Seed) : Vector4.Zero;
        }

        /// <summary>
        /// A wash at grid point <paramref name="g"/> (OLD_Wash): x the bed, y the banks, z metres from its middle across
        /// (signed), w its bed's half width. Across the washes they lie a spacing apart, swayed together by a noise 600 m
        /// long, then each meanders on its own (noises 150 m and 40 m long, salted by which wash it is), its banks ragged
        /// every few metres, each side its own. Along each, its width (1 to 14 m) and whether it runs at all change by
        /// noises of its own. (With one sway for all, 260 m long, they ran side by side, smooth and even in width: from page 8's high
        /// camera they read as dirt roads; preview, 16 Dec 2026.)
        /// </summary>
        public static Vector4 WashAt(Vector2 g, float spacing, float angle, float seed)
        {
            float ca = MathF.Cos(angle), sa = MathF.Sin(angle);
            float u = (-g.X * sa + g.Y * ca) / spacing, v = g.X * ca + g.Y * sa;      // across them in spacings, along them in metres
            float t0 = u + 0.7f * (ValueNoise(v / 600f + seed * 1.3f, u * 0.3f) - 0.5f);
            float idx = MathF.Floor(t0 + 0.5f);
            // Its own meanders: at most 0.27 of a spacing, so the bank never reaches where the next wash takes over.
            float wig = 0.44f * (ValueNoise(v / 150f + 5.1f, idx * 3.7f) - 0.5f) + 0.1f * (ValueNoise(v / 40f + 9.2f, idx * 5.3f) - 0.5f);
            float across = (t0 - idx - wig) * spacing;
            float run = MathX.SmoothStep(0.3f, 0.5f, ValueNoise(v / 900f + 7.3f, idx * 2.1f + 3.9f));
            float side = across > 0f ? 7f : 0f;
            float rag = 1.6f * (ValueNoise(v / 14f + 4.4f, idx * 2.9f + side) - 0.5f) + 0.6f * (ValueNoise(v / 4.5f + 2.2f, idx * 3.1f + side) - 0.5f);
            // (Its noises sharpened: plain, they sat near their middles, and every bed was 6 or 7 m wide all along.)
            float hw = (0.8f + 4.5f * MathX.SmoothStep(0.3f, 0.7f, ValueNoise(v / 380f + 2.7f, idx * 1.7f + 0.5f))
                      + 2.5f * MathX.SmoothStep(0.3f, 0.7f, ValueNoise(v / 110f + 6.1f, idx * 4.3f)) + rag) * run;
            float a = MathF.Abs(across);
            float bed = (1f - MathX.SmoothStep(hw - 0.5f, hw + 0.5f, a)) * MathX.SmoothStep(0.2f, 0.6f, run);
            float bank = run * (1f - MathX.SmoothStep(hw + 1f, hw + 14f, a)) * (1f - bed);
            return new Vector4(bed, bank, across, hw);
        }

        /// <summary>The wash nearest grid point <paramref name="g"/>: the point on its middle line straight across from
        /// it, and that wash (WashAt) there. Two steps across, as the meanders turn it off the run.</summary>
        public Vector4 WashMiddle(ref Vector2 g)
        {
            float a = Def.WashAngleDeg * MathX.Deg2Rad;
            var acrossD = new Vector2(-MathF.Sin(a), MathF.Cos(a));
            var w = WashAt(g, Def.WashSpacing, a, Def.Seed);
            for (int i = 0; i < 2; i++)
            {
                g -= acrossD * w.Z;
                w = WashAt(g, Def.WashSpacing, a, Def.Seed);
            }
            return w;
        }

        /// <summary>
        /// An escarpment's face, 0..1: from its rim to the foot of its lower slopes, rough ground and rock. It is wherever
        /// the land lies between the two plains (Lie): out from the road that is the face's own profile (Scarp), and where
        /// the switchbacks come down it, the slopes between their legs and up to the rim. (Until 15 Dec 2026 it was the
        /// profile alone, whose line passes 100 m from the switchbacks: the banks the road cuts down through the face
        /// were the high plain's pasture, and page 6's descent ran between smooth green hills; preview, 6:3800.)
        /// </summary>
        public float ScarpFace(float x, float z)
        {
            if (!_scarp) return 0f;
            // Only within reach of the line (it wanders 175 m either way, and the face runs 292 m out from it): the high
            // plain's road dips a few metres here and there, and its banks are not the escarpment's.
            float t = (x - _scarpMid.X) * _scarpDown.X + (z - _scarpMid.Y) * _scarpDown.Y;
            if (t < -195f || t > 490f) return 0f;
            float h = (Lie(x, z) - _scarpLo) / (_scarpHi - _scarpLo);
            return MathX.SmoothStep(0.995f, 0.97f, h) * MathX.SmoothStep(0.04f, 0.12f, h);
        }

        /// <summary>The land's own rise and fall, metres about <see cref="Lie"/>.</summary>
        public float Relief(float x, float z)
        {
            int seed = Def.Seed * 13 + 5;
            float r = Def.Relief * (0.62f * Noise.Value2D(x / 610f, z / 610f, seed) + 0.38f * Noise.Value2D(x / 230f, z / 230f, seed + 1));
            foreach (var river in Def.Rivers) if (river.Bluffs > 0f) r += river.Bluffs * river.Bluff(x, z);   // a river's wooded bluffs
            // The canyon's walls (Canyon): a level rim, rising and falling a few metres over half a kilometre.
            r += Canyon(x, z) * Def.CanyonHeight * (0.94f + 0.06f * Noise.Value2D(x / 420f, z / 420f, seed + 9));
            if (RedRock)
            {
                // Long low swells, and far out the red buttes: flat tops on stepped sides, where the noise runs high.
                r += Def.Relief * 0.8f * Noise.Value2D(x / 1300f, z / 1300f, seed + 2);
                if (Def.ButteHeight > 0f)
                {
                    // (Under an escarpment, out on the low plain only: the high plain is the caprock's level top.)
                    float low = 1f - Scarp(x, z);
                    if (low > 0f)
                    {
                        float m = ButteNoise(x, z), step = 0f;
                        if (!Open) step = MathX.SmoothStep(0.58f, 0.64f, m) * 0.6f + MathX.SmoothStep(0.7f, 0.74f, m) * 0.4f;
                        else if (m > 0.45f)
                        {
                            // The desert's are mesas as frame 8's: a talus slope, sheer cliffs and a level top, and on
                            // the highest a second tier the same, laid out in metres in from the rims (MesaTiers): laid
                            // out in the noise, a top where it barely crossed a rim rose as a cone (preview, page 8, 15
                            // Dec 2026). The plains' are gentle rises.
                            float g = ButteSlope(x, z);
                            foreach (var t in MesaTiers)
                            {
                                float d = (m - t.Rim) / g;
                                step += t.TalusRise * MathX.SmoothStep(t.Talus, t.Foot, d) + t.CliffRise * MathX.SmoothStep(t.Foot, 0f, d);
                            }
                        }
                        r += low * step * Def.ButteHeight * (1f + 0.15f * Noise.Value2D(x / 1500f, z / 1500f, seed + 41));
                    }
                }
            }
            return r;
        }

        /// <summary>
        /// Where the land is too rough to farm, 0..1, wet (Wet) or rock (Rock): the fields stop at its edge instead of
        /// running up and over it.
        /// </summary>
        public float Wild(float x, float z) => MathX.Max(Wet(x, z), Rock(x, z));

        /// <summary>The sea's shore and a river's banks and bed, and the bluffs' woods, 0..1: nothing is planted in it.</summary>
        public float Wet(float x, float z)
        {
            float wet = SeaShore(x, z);
            foreach (var r in Def.Rivers)
            {
                if (r.Sea) continue;
                wet = MathX.Max(wet, 1f - MathX.SmoothStep(r.Half + r.Banks * 0.6f, r.Half + r.Banks + 8f, r.Distance(x, z)));
                if (r.Bluffs > 0f) { r.Bluff(x, z, out float woods); wet = MathX.Max(wet, woods); }
            }
            return wet;
        }

        /// <summary>
        /// The rock, 0..1: a canyon's talus and walls, an escarpment's face, the buttes' sides and tops. No field, but
        /// the desert's own plants grow on it where it isn't sheer (Scenery.DesertPlants, Steep).
        /// </summary>
        public float Rock(float x, float z)
        {
            float rock = MathX.Max(MathX.SmoothStep(0f, 0.06f, Canyon(x, z)), ScarpFace(x, z));
            if (!RedRock || Def.ButteHeight <= 0f) return rock;
            return MathX.Max(rock, (1f - Scarp(x, z)) * MathX.SmoothStep(0.5f, 0.57f, ButteNoise(x, z)));
        }

        /// <summary>How steep the land is at a point: metres of rise a metre across, over 2 m each way.</summary>
        public float Steep(float x, float z)
        {
            float sx = Height(x + 2f, z) - Height(x - 2f, z), sz = Height(x, z + 2f) - Height(x, z - 2f);
            return MathF.Sqrt(sx * sx + sz * sz) / 4f;
        }

        /// <summary>
        /// Where the red buttes stand (LandDef.ButteHeight): a noise that runs high under them (the desert's rims at
        /// 0.585 and 0.7, the plains' rises from 0.58 and 0.7), held down by 0.6 within ButteFrom of the road and less
        /// out to 400 m past it, so no butte stands nearer, and each stands whole and level-topped as far in as the noise
        /// lets it. (Their height ramped up from ButteFrom over 400 m until 15 Dec 2026, and a butte across that band
        /// rose as one long smooth bank: page 8's panel looked at a bare red ridge where frame 8 has mesas.)
        /// </summary>
        private float ButteNoise(float x, float z)
        {
            float near = 1f - MathX.SmoothStep(Def.ButteFrom, Def.ButteFrom + 400f, OffRoad(x, z));
            int seed = Def.Seed * 13 + 8;
            return Noise.Value2D(x / 520f, z / 520f, seed) * 0.5f + 0.5f + 0.05f * Noise.Value2D(x / 170f, z / 170f, seed + 40)
                 - 0.6f * near;
        }

        /// <summary>Which way and how fast ButteNoise rises, a metre: up a mesa's sides, in to its middle.</summary>
        private Vector2 ButteRise(float x, float z) =>
            new Vector2(ButteNoise(x + 2f, z) - ButteNoise(x - 2f, z), ButteNoise(x, z + 2f) - ButteNoise(x, z - 2f)) * 0.25f;

        private float ButteSlope(float x, float z) => MathF.Max(1e-5f, ButteRise(x, z).Length());

        /// <summary>
        /// The desert's mesas' two tiers (Relief), each where ButteNoise crosses its rim, laid out in metres in from the
        /// rim: a talus slope from Talus to Foot rising TalusRise of ButteHeight, then a sheer cliff from Foot to the rim
        /// rising CliffRise of it, to a level top.
        /// </summary>
        private static readonly (float Rim, float Talus, float Foot, float TalusRise, float CliffRise)[] MesaTiers =
            { (0.585f, -45f, -8f, 0.2f, 0.4f), (0.7f, -28f, -5f, 0.12f, 0.28f) };

        /// <summary>
        /// How high a canyon's wall (LandDef.CanyonFrom) stands at a point, 0..1 of its height, as frame 8's mesas
        /// stand: a talus slope from 100 m off the road, ribbed with gullies, a ledge part way up, then the cap rock,
        /// a sheer band a third of the height, and a level rim; the foot wanders in and out by up to 27 m, buttresses
        /// standing forward and bays cut back. At its ends it turns the corner as a mesa's end does, the same talus,
        /// ledge and cap rock across the road's way (CanyonP), and it falls away again from 250 m off. Until 14 Dec
        /// 2026 the wall rose as one smooth bank with its height in noise, and the walls read as rounded orange humps
        /// (owner: "Improve the landscape art for all the levels ... Don't miss the details of each asset").
        /// </summary>
        public float Canyon(float x, float z)
        {
            float p = CanyonP(x, z, out var n);
            if (float.IsNaN(p)) return 0f;
            int seed = Def.Seed * 13 + 11;
            // Gullies straight down the talus, 30 m or so apart along the wall (the far side's differ by the offset).
            float s = n.MainS + 60f * Noise.Value2D(x / 700f, z / 700f, seed + 2);
            float rib = Noise.Value2D(s / 26f, p / 90f, seed + 3);
            float talus = MathX.Clamp01((p - 100f) / 62f);
            float h = 0.42f * (float)Math.Pow(talus, 1.6) * (1f + 0.14f * rib)
                    + 0.12f * MathX.SmoothStep(144f, 150f, p)
                    + 0.13f * MathX.Clamp01((p - 156f) / 16f)
                    + 0.33f * MathX.SmoothStep(171f, 177f, p);
            return h * (1f - MathX.SmoothStep(250f, 310f, n.Dist));
        }

        /// <summary>
        /// Where a canyon's wall stands across the road (Canyon), as its p: metres in from its foot plus 100, the foot
        /// 100 m off the main road along the canyon and across the road's way at its ends (CanyonEnd), the corner
        /// rounded, less the foot's wander. NaN where there is no wall (well past its ends, or nearer another road).
        /// Until 15 Dec 2026 the wall's height eased in over 150 m of road instead, and from page 8's chase at 1,500 m
        /// its end ran down to the plain as one smooth orange ramp, a dune's, half the length of the cliff.
        /// </summary>
        private float CanyonP(float x, float z, out RoadNear n)
        {
            n = default;
            if (Def.CanyonTo <= Def.CanyonFrom) return float.NaN;
            n = _roads.Nearest(x, z, 300f);
            if (!n.Found || n.Path != 0) return float.NaN;
            float e = CanyonEnd(n.MainS);
            if (e <= -40f) return float.NaN;   // (out there p is under 87 whatever the wander: the plain)
            return SoftMin(n.Dist, 100f + e, CanyonCorner) - CanyonWander(x, z);
        }

        /// <summary>Metres along the main road in from the foot of the canyon's nearer end, 90 m outside its stretch, so
        /// its cap rock's rim stands about where the stretch begins.</summary>
        private float CanyonEnd(float mainS) => MathF.Min(mainS - (Def.CanyonFrom - 90f), Def.CanyonTo + 90f - mainS);

        private const float CanyonCorner = 40f;   // metres over which the end's foot rounds into the wall's

        /// <summary>
        /// Which way a canyon's p rises at a point (CanyonP), near a unit length: away from the road where the wall runs
        /// along it, along the road into the canyon across its ends, between the two round the corner, less the foot's
        /// wander. (Taken across a few metres, it fell to nothing where two stretches of a bend lie equally near, and a
        /// vertex there was left on the face lit as flat ground, a pale spike up the cap rock: page 8 at 3100 m.)
        /// </summary>
        private Vector2 CanyonUp(float x, float z, RoadNear n)
        {
            var f = Track.Main.Sample(n.MainS);
            var away = Vector2.Normalize(new Vector2(x - f.Position.X, z - f.Position.Z));
            float e = CanyonEnd(n.MainS), a = n.Dist, b = 100f + e;
            // SoftMin's slope: the nearer measure's weight 1 - w/2, the other's w/2.
            float w = MathX.Max(CanyonCorner - MathX.Abs(a - b), 0f) / CanyonCorner, wa = a < b ? 1f - w * 0.5f : w * 0.5f;
            var into = f.Tangent * (n.MainS - Def.CanyonFrom < Def.CanyonTo - n.MainS ? 1f : -1f);
            const float d = 0.5f;
            return away * wa + into * (1f - wa)
                 - new Vector2(CanyonWander(x + d, z) - CanyonWander(x - d, z), CanyonWander(x, z + d) - CanyonWander(x, z - d)) / (2f * d);
        }

        /// <summary>How far a canyon's wall's foot stands out from its line, metres (CanyonP).</summary>
        private float CanyonWander(float x, float z)
        {
            int seed = Def.Seed * 13 + 11;
            return 20f * Noise.Value2D(x / 170f, z / 170f, seed) + 7f * Noise.Value2D(x / 52f, z / 52f, seed + 1);
        }

        private float CanyonP(float x, float z) => CanyonP(x, z, out _);

        /// <summary>The canyon's sheer steps (Canyon), metres of its p: the ledge, and the cap rock's foot to its rim.</summary>
        private static readonly (float Lo, float Hi)[] CanyonSteps = { (144f, 150f), (171f, 177f) };

        /// <summary>
        /// Moves a vertex of the land's grid (LandTiles), <paramref name="cell"/> metres apart, that lies on one of the
        /// land's sheer steps (the canyon's ledge and cap rock, a desert mesa's cliffs) or within half a cell of it, onto
        /// the step's nearer edge (its foot or its rim): up or down the wall, or along its tile's edge where it lies on
        /// one (<paramref name="lockX"/>: an edge at fixed x; the same rule in every tile, so neighbours agree), and no
        /// further than a cell (half of one along a tile's edge, so its vertices keep their order). True if it moved.
        /// <paramref name="face"/> is then the step's face's normal, so the face between its foot and rim is lit as one;
        /// and so it is for a vertex left on the face. The canyon's cap rock rises 23 m over 6 m: a 4 or 8 m grid cut it
        /// across, and its face stood as a row of teeth along the rim (preview, page 8 at 2600 m, 15 Dec 2026). A mesa's
        /// cliff rises up to 52 m over 8 m, 400 m and more off the road, where the grid's cells are 16 to 64 m: cut
        /// across, its face zigzagged up and down like an accordion and a narrow top tier rose as a tent (preview, page
        /// 8 at 900 m, 15 Dec 2026; owner, 14 Dec 2026: "Don't miss the details of each asset").
        /// </summary>
        public bool SnapToCliff(ref float x, ref float z, float cell, bool lockX, bool lockZ, out Vector3 face)
        {
            face = Vector3.Zero;
            // (Only near the canyon: the nearest road is costly to find, and the mesas' tiles are many.)
            var near = default(RoadNear);
            float p = NearCanyon(x - cell, z - cell, 2f * cell) ? CanyonP(x, z, out near) : float.NaN;
            if (!float.IsNaN(p))
            {
                float lo = 0f, hi = 0f;
                bool on = false;
                foreach (var st in CanyonSteps)
                    if (p > st.Lo - cell * 0.5f && p < st.Hi + cell * 0.5f) { lo = st.Lo; hi = st.Hi; on = true; }
                if (!on) return false;
                return SnapOnto(-1, p, CanyonUp(x, z, near), lo, hi, ref x, ref z, cell, lockX, lockZ, out face);
            }
            if (!Mesas || Scarp(x, z) > 0.5f) return false;
            // A mesa's tiers, metres in from each rim (Relief): the nearer cliff whose foot or rim lies within half a cell.
            var rise = ButteRise(x, z);
            float slope = MathF.Max(1e-5f, rise.Length()), m = ButteNoise(x, z);
            int tier = -1;
            float best = float.MaxValue, q = 0f;
            for (int t = 0; t < MesaTiers.Length; t++)
            {
                float qt = (m - MesaTiers[t].Rim) / slope, off = MathF.Max(MesaTiers[t].Foot - qt, qt);   // metres off the cliff
                if (off < cell * 0.5f && off < best) { best = off; tier = t; q = qt; }
            }
            if (tier < 0) return false;
            return SnapOnto(tier, q, rise / slope, MesaTiers[tier].Foot, 0f, ref x, ref z, cell, lockX, lockZ, out face);
        }

        /// <summary>A sheer step's measure at a point, metres up its way: the canyon's p (<paramref name="step"/> -1), or
        /// metres in from a mesa tier's rim (MesaTiers[step]).</summary>
        private float StepAt(int step, float x, float z) =>
            step < 0 ? CanyonP(x, z) : (ButteNoise(x, z) - MesaTiers[step].Rim) / ButteSlope(x, z);

        /// <summary>SnapToCliff's move: the vertex at (x, z), <paramref name="q"/> up a step from <paramref name="lo"/>
        /// (its foot) to <paramref name="hi"/> (its rim), q rising along <paramref name="g"/> (near a unit length).</summary>
        private bool SnapOnto(int step, float q, Vector2 g, float lo, float hi, ref float x, ref float z, float cell, bool lockX, bool lockZ,
                              out Vector3 face)
        {
            face = Vector3.Zero;
            float g2 = g.LengthSquared();
            if (float.IsNaN(g2) || g2 < 0.25f) return false;
            float edge = q < (lo + hi) * 0.5f ? lo : hi;
            bool onFace = q > lo && q < hi;
            float sx = x, sz = z, sq = q;
            var move = new Vector2(lockX ? 0f : g.X, lockZ ? 0f : g.Y);
            float m2 = move.LengthSquared();
            if (m2 >= 0.25f)   // (not where a tile's edge runs nearly along the wall)
                for (int it = 0; it < 2 && !float.IsNaN(q); it++)
                {
                    float k = (edge - q) / m2;
                    x += move.X * k;
                    z += move.Y * k;
                    q = StepAt(step, x, z);
                }
            // Where the canyon's foot wanders across the road's line, p changes slowly and the edge can lie cells away.
            float reach = cell * (lockX || lockZ ? 0.45f : 1f);
            bool moved = m2 >= 0.25f && !float.IsNaN(q) && (x - sx) * (x - sx) + (z - sz) * (z - sz) <= reach * reach;
            if (!moved)
            {
                x = sx;
                z = sz;
                q = sq;
                if (!onFace) return false;
            }
            // The face's slope: the ground at its foot and at its rim, straight across the wall from here.
            var across = g / g2;
            float h0 = Height(x + across.X * (lo - q), z + across.Y * (lo - q));
            float h1 = Height(x + across.X * (hi - q), z + across.Y * (hi - q));
            float slope = (h1 - h0) / ((hi - lo) / MathX.Sqrt(g2));
            var up = g / MathX.Sqrt(g2);
            face = Vector3.Normalize(new Vector3(-slope * up.X, 1f, -slope * up.Y));
            return moved;
        }

        /// <summary>
        /// Whether a square of ground may hold a canyon's wall, so the land's tiles there are cut fine enough to keep
        /// its cliffs sheer (LandTiles): from 90 to 210 m off the main road along the canyon, to 310 m across its ends,
        /// in 32 m cells.
        /// </summary>
        public bool NearCanyon(float x0, float z0, float size)
        {
            if (Def.CanyonTo <= Def.CanyonFrom) return false;
            var cells = _canyonCells ?? (_canyonCells = CanyonCells());
            const float c = 32f;
            int i0 = (int)Math.Floor(x0 / c), i1 = (int)Math.Floor((x0 + size) / c);
            int j0 = (int)Math.Floor(z0 / c), j1 = (int)Math.Floor((z0 + size) / c);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    if (cells.Contains(CellKey(i, j))) return true;
            return false;
        }

        private HashSet<long> _canyonCells;

        /// <summary>
        /// Whether a square of ground may hold a desert mesa's cliff (MesaTiers), so the land's tiles there are cut fine
        /// enough to keep it sheer (LandTiles), judged in 32 m cells as they are first asked for. A cliff rises up to 52 m
        /// over 8 m; in the 32 and 64 m cells the land had from 800 m out, at most one vertex lay on its foot or rim, and
        /// page 8's buttes stood as pointed tents and its mesas' ledges as smudges (preview, page 8 at 700 m, 15 Dec
        /// 2026; owner, 14 Dec 2026: "Don't miss the details of each asset").
        /// </summary>
        public bool NearMesaCliff(float x0, float z0, float size)
        {
            if (!Mesas) return false;
            int i0 = (int)Math.Floor(x0 / MesaCell), i1 = (int)Math.Floor((x0 + size - 0.01f) / MesaCell);
            int j0 = (int)Math.Floor(z0 / MesaCell), j1 = (int)Math.Floor((z0 + size - 0.01f) / MesaCell);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    if (MesaCliffCell(i, j)) return true;
            return false;
        }

        private const float MesaCell = 32f;
        private readonly Dictionary<long, bool> _mesaCells = new Dictionary<long, bool>();
        private readonly Dictionary<long, float> _butteCorners = new Dictionary<long, float>();

        /// <summary>A 32 m cell on or near a mesa tier's cliff: ButteNoise at its corners, widened by their spread (a
        /// cell's breadth of rise each way, for the cliff's band and the noise bending inside), brackets a tier's rim;
        /// out on the low plain (SnapToCliff's own rule). (Its corners are shared with its neighbours: the noise costs a
        /// search for the nearest road.)</summary>
        private bool MesaCliffCell(int i, int j)
        {
            long key = CellKey(i, j);
            if (_mesaCells.TryGetValue(key, out bool cliff)) return cliff;
            float a = ButteCorner(i, j), b = ButteCorner(i + 1, j), c = ButteCorner(i, j + 1), d = ButteCorner(i + 1, j + 1);
            float lo = MathX.Min(MathX.Min(a, b), MathX.Min(c, d)), hi = MathX.Max(MathX.Max(a, b), MathX.Max(c, d));
            float w = MathX.Max(hi - lo, 0.002f);
            if (Scarp((i + 0.5f) * MesaCell, (j + 0.5f) * MesaCell) <= 0.5f)
                foreach (var t in MesaTiers) cliff |= lo - w <= t.Rim && hi + w >= t.Rim;
            return _mesaCells[key] = cliff;
        }

        private float ButteCorner(int i, int j)
        {
            long key = CellKey(i, j);
            if (!_butteCorners.TryGetValue(key, out float m)) _butteCorners[key] = m = ButteNoise(i * MesaCell, j * MesaCell);
            return m;
        }

        private static long CellKey(int i, int j) => ((long)i << 32) ^ (uint)j;

        private HashSet<long> CanyonCells()
        {
            var cells = new HashSet<long>();
            var main = Track.Main;
            for (float s = MathX.Max(0f, Def.CanyonFrom - 150f); s <= MathX.Min(main.Length, Def.CanyonTo + 150f); s += 8f)
            {
                RoadFrame f = main.Sample(s);
                float far = CanyonEnd(s) < 130f ? 310f : 210f;   // (across its ends, the cliffs run back to where it falls away)
                for (int side = -1; side <= 1; side += 2)
                    for (float d = 90f; d <= far; d += 8f)
                    {
                        float x = f.Position.X + f.Right.X * side * d, z = f.Position.Z + f.Right.Y * side * d;
                        cells.Add(CellKey((int)Math.Floor(x / 32f), (int)Math.Floor(z / 32f)));
                    }
            }
            return cells;
        }

        /// <summary>True in a river's water, or within <paramref name="margin"/> metres of its edge.</summary>
        /// <summary>On the sea's beach or in the sea (RiverDef.Sea): sand, where nothing stands.</summary>
        public bool OnBeach(float x, float z)
        {
            foreach (var r in Def.Rivers) if (r.Sea && r.Distance(x, z) < r.Half + r.Banks + 8f) return true;
            return false;
        }

        public bool InWater(float x, float z, float margin = 0f)
        {
            foreach (var r in Def.Rivers) if (r.Distance(x, z) < r.Half + margin) return true;
            return false;
        }

        /// <summary>Roughly how far a point is from the main road's line (fine to a few metres near it, coarse far off).</summary>
        public float OffRoad(float x, float z)
        {
            var n = _roads.Nearest(x, z, 300f);
            return n.Found ? n.Dist : _roads.CoarseDistance(x, z);
        }

        public RoadNear NearestRoad(float x, float z, float radius) => _roads.Nearest(x, z, radius);

        /// <summary>True on the camera's side of the main road (LandDef.OpenSide) within <paramref name="reach"/> metres of it.</summary>
        public bool OnOpenSide(float x, float z, float reach)
        {
            if (Def.OpenSide == 0) return false;
            var loc = _track.Locate(new Vector2(x, z), default);
            return loc.Valid && loc.Path == 0 && Math.Sign(loc.D) == Def.OpenSide && Math.Abs(loc.D) < reach;
        }

        /// <summary>The town a point on the main road is in, or null.</summary>
        public TownZone TownAt(float mainS)
        {
            foreach (var t in Def.Towns) if (mainS >= t.S0 && mainS <= t.S1) return t;
            return null;
        }

        /// <summary>
        /// A town's frontage on the main road, for the ground shader (_OLD_Frontage, OLD_PaintFrontage): x the
        /// shoulder's outer edge, where the curb is, and y the line of the front row (TownPlan.Lay), metres from the
        /// centre line; z the towns' style, 0 the Midwest's, 1 adobe, 2 the coast's; w 0 no towns, 1 towns, 2 a
        /// downtown (the walk out to the shop fronts). The page's first town sets it.
        /// </summary>
        public Vector4 Frontage()
        {
            var main = _track.Main;
            var t = Def.Towns.Count > 0 ? Def.Towns[0] : null;
            float style = t == null ? 0f : t.Adobe ? 1f : t.Coastal ? 2f : 0f;
            return new Vector4(main.HalfWidth + main.Shoulder, main.BoundsHalfWidth + TownPlan.FrontSetback, style, t == null ? 0f : t.Downtown ? 2f : 1f);
        }

        /// <summary>
        /// Whether the main road runs between curbs at s: where the ground at its edge is a town's (over 0.9), the test
        /// the ground shader makes for the frontage (OLD_PaintFrontage), so the curb and the sidewalk end together.
        /// </summary>
        public bool KerbAt(float mainS)
        {
            var main = _track.Main;
            var w = main.WorldAt(MathX.Clamp(mainS, 0f, main.Length), main.HalfWidth + main.Shoulder);
            return Def.Towns.Count > 0 && StripAt(w.X, w.Z) > 0.9f && !InChannel(mainS);   // (no curb down a channel)
        }

        /// <summary>
        /// How much a point is town ground, 0..1: a town's (StripAt) or the city's (CityAt), never the sea's beach or its
        /// bluff (SeaShore). (Page 9's city, laid to 1.5 km off the road, painted its lots and streets over Santa Monica's
        /// beach to the water, the lifeguard towers standing on lawn: preview from the high camera, 15 Dec 2026.)
        /// </summary>
        public float TownAt(float x, float z) => MathX.Max(StripAt(x, z), CityAt(x, z)) * (1f - SeaShore(x, z));

        /// <summary>
        /// How much a point is the sea's shore, 0..1 (RiverDef.Sea): the water and the beach to its back, then its bluff,
        /// fading to the land over 45 m. Rough ground (Wild), where no town is. (A smooth grass bank there read as a dam's.)
        /// </summary>
        public float SeaShore(float x, float z)
        {
            float shore = 0f;
            foreach (var r in Def.Rivers)
                if (r.Sea) shore = MathX.Max(shore, 1f - MathX.SmoothStep(r.Half + r.Banks, r.Half + r.Banks + 45f, r.Distance(x, z)));
            return shore;
        }

        /// <summary>
        /// How much a point is the city's ground (LandDef.CityFrom), 0..1: from 15 m off the road, so no field or verge
        /// grass lies between the highway and its streets, out past the last blocks.
        /// </summary>
        public float CityAt(float x, float z)
        {
            if (Def.CityTo <= Def.CityFrom) return 0f;
            // (Far off, the road's 100 m points are near enough, and a fine search out to 300 m for every vertex of the
            // land isn't needed.)
            float off = _roads.CoarseDistance(x, z);
            if (off < 400f) off = OffRoad(x, z);
            return MathX.SmoothStep(15f, 45f, off) * (1f - MathX.SmoothStep(Def.CityTo + 150f, Def.CityTo + 350f, off));
        }

        /// <summary>
        /// How much a point is a town's ground, 0..1: within a town's depth of the road along its stretch. Past the ends
        /// the distance runs from the end points, so a town's ground rounds off there.
        /// </summary>
        public float StripAt(float x, float z)
        {
            float best = 0f;
            var p = new Vector2(x, z);
            for (int ti = 0; ti < _townLines.Count; ti++)
            {
                var line = _townLines[ti];
                float bestD = float.MaxValue;
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], ab = line[i + 1] - a;
                    float u = MathX.Clamp01(Vector2.Dot(p - a, ab) / MathX.Max(1e-4f, ab.LengthSquared()));
                    bestD = MathX.Min(bestD, Vector2.Distance(p, a + ab * u));
                }
                var town = Def.Towns[ti];
                float depth = town.Depth;
                float k = 1f - MathX.SmoothStep(depth - 40f, depth, bestD);
                if (k <= best) continue;
                // Only the town's own stretch of road: ground nearer another stretch (a switchback climbing to the town,
                // 30 Nov 2026, was paved over) isn't the town's. Past the town's ends it fades over 80 m.
                var n = _roads.Nearest(x, z, MathX.Min(bestD + 2f, 120f));
                if (n.Found && n.Path == 0) k *= 1f - MathX.SmoothStep(0f, 80f, MathX.Max(town.S0 - n.MainS, n.MainS - town.S1));
                best = MathX.Max(best, k);
            }
            return best;
        }

        /// <summary>How much a point is lawn, 0..1 (the yards laid by the scenery plan).</summary>
        public float YardAt(float x, float z) => Within(Yards, x, z);

        /// <summary>How much a point is a gravel lot, 0..1 (the pads laid by the scenery plan).</summary>
        public float LotAt(float x, float z) => Within(Lots, x, z);

        private static float Within(List<Vector3> discs, float x, float z)
        {
            float best = 0f;
            foreach (var y in discs)
            {
                float dx = x - y.X, dz = z - y.Y;
                float d2 = dx * dx + dz * dz;
                if (d2 > y.Z * y.Z) continue;
                best = MathX.Max(best, 1f - MathX.SmoothStep(y.Z - 8f, y.Z, MathX.Sqrt(d2)));
            }
            return best;
        }
    }

    /// <summary>
    /// Every drivable road's centreline, sampled every 4 m and bucketed in 32 m cells, for the nearest road to a point.
    /// </summary>
    public sealed class RoadIndex
    {
        private const float Bucket = 32f;
        public const float Step = 4f;
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
        private readonly List<Vector3> _pts = new List<Vector3>();
        private readonly List<int> _path = new List<int>();
        private readonly List<float> _mainS = new List<float>();
        private readonly List<Vector2> _coarse = new List<Vector2>();
        private readonly float _coarseReach;   // the furthest any road sample lies from its nearest coarse point
        private readonly TrackNetwork _track;
        private readonly Func<float, float, float> _bankY;
        public readonly float MeanY;
        public readonly Vector2 Min, Max;

        /// <param name="mainOnly">Just the main road (for <see cref="Across"/>): the detours left out.</param>
        /// <param name="bankY">The height the land takes from the main road at (s, its height) for BlendY (Landscape.BankY:
        /// a channel's banks); null, the road's own.</param>
        public RoadIndex(TrackNetwork track, bool mainOnly = false, Func<float, float, float> bankY = null)
        {
            _track = track;
            _bankY = bankY;
            float sumY = 0f;
            var min = new Vector2(float.MaxValue);
            var max = new Vector2(float.MinValue);
            for (int pi = 0; pi < (mainOnly ? Math.Min(1, track.Paths.Count) : track.Paths.Count); pi++)
            {
                var p = track.Paths[pi];
                for (float s = 0f; s <= p.Length; s += Step)
                {
                    var f = p.Sample(s);
                    int i = _pts.Count;
                    _pts.Add(f.Position);
                    _path.Add(pi);
                    _mainS.Add(p.MainSAt(s));
                    sumY += f.Position.Y;
                    min = Vector2.Min(min, new Vector2(f.Position.X, f.Position.Z));
                    max = Vector2.Max(max, new Vector2(f.Position.X, f.Position.Z));
                    long key = Key((int)Math.Floor(f.Position.X / Bucket), (int)Math.Floor(f.Position.Z / Bucket));
                    if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<int>();
                    list.Add(i);
                    if (pi == 0 && ((int)(s / Step)) % 25 == 0) _coarse.Add(new Vector2(f.Position.X, f.Position.Z));
                }
            }
            _coarseReach = _coarse.Count > 0 ? 0f : float.PositiveInfinity;
            foreach (var q in _pts) _coarseReach = MathX.Max(_coarseReach, CoarseDistance(q.X, q.Z));
            MeanY = _pts.Count > 0 ? sumY / _pts.Count : 0f;
            Min = min;
            Max = max;
            BuildBlend();
        }

        // The road's height carried out into the land round it (BlendY): on an 8 m grid out to 100 m past the drivable
        // corridor, every main-road sample within 130 m weighed by one over its distance past its shoulder, squared,
        // fading to nothing by 120 m. Near one stretch of road that's its own height; between a switchback's legs, or
        // across the inside of a climbing bend, it climbs smoothly from one to the other, where the nearest stretch's
        // height stood the land in walls (Level 8, 30 Nov 2026). Worked out once, read back bilinearly.
        private const float BlendReach = 130f, BlendCell = 8f;
        private float[] _blendY;
        private int _blendW, _blendH;
        private Vector2 _blendMin;

        private void BuildBlend()
        {
            if (_track.Paths.Count == 0 || _pts.Count == 0) return;
            var main = _track.Main;
            float edge = main.HalfWidth + main.Shoulder, band = main.BoundsHalfWidth + 100f;
            _blendMin = Min - new Vector2(band + BlendCell);
            _blendW = (int)Math.Ceiling((Max.X - Min.X + 2f * (band + BlendCell)) / BlendCell) + 1;
            _blendH = (int)Math.Ceiling((Max.Y - Min.Y + 2f * (band + BlendCell)) / BlendCell) + 1;
            _blendY = new float[_blendW * _blendH];
            for (int i = 0; i < _blendY.Length; i++) _blendY[i] = float.NaN;
            // The cells within the band of the road, then each one's weighed height.
            var want = new bool[_blendY.Length];
            int reach = (int)Math.Ceiling(band / BlendCell);
            for (int i = 0; i < _pts.Count; i += 2)
            {
                if (_path[i] != 0) continue;
                int ci = (int)((_pts[i].X - _blendMin.X) / BlendCell), cj = (int)((_pts[i].Z - _blendMin.Y) / BlendCell);
                for (int dj = -reach; dj <= reach; dj++)
                    for (int di = -reach; di <= reach; di++)
                    {
                        int a = ci + di, b = cj + dj;
                        if (a >= 0 && b >= 0 && a < _blendW && b < _blendH) want[b * _blendW + a] = true;
                    }
            }
            var near = new List<int>();
            for (int j = 0; j < _blendH; j++)
                for (int i = 0; i < _blendW; i++)
                {
                    if (!want[j * _blendW + i]) continue;
                    float x = _blendMin.X + i * BlendCell, z = _blendMin.Y + j * BlendCell;
                    near.Clear();
                    Gather(x, z, BlendReach, near);
                    float sw = 0f, sy = 0f;
                    foreach (int k in near)
                    {
                        float dx = _pts[k].X - x, dz = _pts[k].Z - z;
                        float past = MathX.Max(0.5f, MathX.Sqrt(dx * dx + dz * dz) - edge);
                        if (past >= 120f) continue;
                        float fade = 1f - (past / 120f) * (past / 120f);
                        float w = fade * fade / (past * past);
                        sw += w;
                        sy += w * (_bankY == null ? _pts[k].Y : _bankY(_mainS[k], _pts[k].Y));
                    }
                    if (sw > 0f) _blendY[j * _blendW + i] = sy / sw;
                }
        }

        /// <summary>The main road's samples within <paramref name="radius"/> of a point.</summary>
        private void Gather(float x, float z, float radius, List<int> into)
        {
            int cx = (int)Math.Floor(x / Bucket), cz = (int)Math.Floor(z / Bucket);
            int rings = (int)Math.Ceiling(radius / Bucket);
            float r2 = radius * radius;
            for (int ix = -rings; ix <= rings; ix++)
                for (int iz = -rings; iz <= rings; iz++)
                {
                    if (!_cells.TryGetValue(Key(cx + ix, cz + iz), out var list)) continue;
                    foreach (int i in list)
                    {
                        if (_path[i] != 0) continue;
                        float dx = _pts[i].X - x, dz = _pts[i].Z - z;
                        if (dx * dx + dz * dz <= r2) into.Add(i);
                    }
                }
        }

        /// <summary>
        /// The roads' height round a point off the road (above): smooth from one stretch to another, where the land
        /// takes it from; <paramref name="nearestY"/> where the grid doesn't reach.
        /// </summary>
        public float BlendY(float x, float z, float nearestY)
        {
            if (_blendY == null) return nearestY;
            float u = (x - _blendMin.X) / BlendCell, v = (z - _blendMin.Y) / BlendCell;
            if (u < 0f || v < 0f || u >= _blendW - 1 || v >= _blendH - 1) return nearestY;
            int i = (int)u, j = (int)v;
            float a = _blendY[j * _blendW + i], b = _blendY[j * _blendW + i + 1];
            float c = _blendY[(j + 1) * _blendW + i], d = _blendY[(j + 1) * _blendW + i + 1];
            if (float.IsNaN(a) || float.IsNaN(b) || float.IsNaN(c) || float.IsNaN(d)) return nearestY;
            float fu = u - i, fv = v - j;
            return MathX.Lerp(MathX.Lerp(a, b, fu), MathX.Lerp(c, d, fu), fv);
        }

        private static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

        /// <summary>The nearest road sample within <paramref name="radius"/>, searching rings of buckets outward.</summary>
        public RoadNear Nearest(float x, float z, float radius)
        {
            int cx = (int)Math.Floor(x / Bucket), cz = (int)Math.Floor(z / Bucket);
            int rings = (int)Math.Ceiling(radius / Bucket);
            // Far from the road a wide search looks in every bucket and finds nothing (441 of them at 300 m: each of the
            // desert mesas' land vertices asked several times, LandTiles, 15 Dec 2026). No road sample lies nearer than
            // the coarse points' distance less their reach, so that rules it out first.
            if (rings > 3 && CoarseDistance(x, z) - _coarseReach > radius + 1f) return default;
            float best = radius * radius;
            int bi = -1;
            for (int r = 0; r <= rings; r++)
            {
                // Everything in ring r is at least (r - 1) buckets away: stop once that's past the best found.
                float ringMin = MathX.Max(0f, (r - 1) * Bucket);
                if (bi >= 0 && ringMin * ringMin > best) break;
                for (int ix = -r; ix <= r; ix++)
                    for (int iz = -r; iz <= r; iz++)
                    {
                        if (Math.Abs(ix) != r && Math.Abs(iz) != r) continue;
                        if (!_cells.TryGetValue(Key(cx + ix, cz + iz), out var list)) continue;
                        foreach (int i in list)
                        {
                            float dx = _pts[i].X - x, dz = _pts[i].Z - z;
                            float d2 = dx * dx + dz * dz;
                            if (d2 < best) { best = d2; bi = i; }
                        }
                    }
            }
            if (bi < 0) return default;
            var path = _track.Paths[_path[bi]];
            return new RoadNear
            {
                Found = true,
                Dist = MathX.Sqrt(best),
                Y = _pts[bi].Y,
                Half = path.HalfWidth,
                Shoulder = path.Shoulder,
                Bounds = path.BoundsHalfWidth,
                Path = _path[bi],
                MainS = _mainS[bi],
            };
        }

        /// <summary>
        /// True when a point laid out <paramref name="d"/> metres off the road (beside one stretch of it) has come onto
        /// or beside another stretch: past a tight bend's centre, on the road's other leg (owner, 30 Nov 2026: "steep
        /// corners"). Its own stretch is never nearer than |d|, so a road sample 2 m nearer than that, within 40 m of
        /// the point, is another stretch. (Only within 40 m: a whole search out to |d| cost Level 8's verges and corn
        /// ten times their time to lay.)
        /// </summary>
        public bool Across(float x, float z, float d)
        {
            float r = Math.Abs(d);
            if (r < 6f) return false;
            var n = Nearest(x, z, Math.Min(r - 2f, 40f));
            return n.Found && n.Dist < r - 2f;
        }

        /// <summary>Distance to the main road from points every 100 m along it: for the far country.</summary>
        public float CoarseDistance(float x, float z)
        {
            float best = float.MaxValue;
            foreach (var p in _coarse)
            {
                float dx = p.X - x, dz = p.Y - z;
                best = MathX.Min(best, dx * dx + dz * dz);
            }
            return MathX.Sqrt(best);
        }
    }
}
