using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>Something solid on or beside the road: a wreck, a barrier, a pole, a barricade.</summary>
    public sealed class Obstacle
    {
        public int Id;
        public ObstacleKind Kind;
        public string Model;
        public string Tag;
        public int Placement = -1;     // index into LevelDef.Props, -1 for spawned ones (boss barrels)
        public bool Circle;
        public float Radius;
        public float HalfX, HalfZ, Height;
        public float GroundY;
        public float MainS;
        public bool Breakable;
        public float BreakMomentum;
        public bool Broken;
        public bool Pushable;
        public VehicleBody Body;       // pushables get a body so impulses work the same as cars
        public float Life = -1f;       // spawned debris fades out
        public float Damage;           // damage dealt to whoever hits it (barrels)
        private Vector2 _center;
        private float _yaw;

        public Vector2 Center => Body != null ? Body.Pos2 : _center;
        public float Yaw => Body != null ? Body.Yaw : _yaw;
        public Obb Box => new Obb(Center, Yaw, HalfX, HalfZ);

        public Obstacle(Vector2 center, float yaw) { _center = center; _yaw = yaw; }
    }

    public sealed class Pickup
    {
        public int Id;
        public PickupKind Kind;
        public Vector3 Position;
        public float Amount;
        public bool Hidden;
        public bool Spotted;
        public bool Collected;
        public float MainS;
        public float Radius = 2.6f;
    }

    public enum HazardKind { OilSlick, Caltrops, Smoke, Fire }

    public sealed class Hazard
    {
        public HazardKind Kind;
        public Vector3 Position;
        public Vector2 Drift;
        public float Radius;
        public float Life;
        public float Age;
        public bool FromPlayer = true;
        public bool Dead => Age >= Life;
    }

    /// <summary>Collision footprints of the prop models, matching docs/ASSET_CONTRACT.md sizes.</summary>
    public static class PropCatalog
    {
        public struct Footprint
        {
            public float Width, Length, Height;
            public bool Circle;
            public ObstacleKind Kind;
            public float Mass;          // for pushables
            public Footprint(float w, float l, float h, ObstacleKind k, bool circle = false, float mass = 0f)
            { Width = w; Length = l; Height = h; Kind = k; Circle = circle; Mass = mass; }
        }

        private static readonly Dictionary<string, Footprint> _fp = new Dictionary<string, Footprint>
        {
            { "motel_block", new Footprint(24.8f, 6.0f, 4.7f, ObstacleKind.Building) },
            { "motel_sign", new Footprint(1.4f, 0.4f, 8.8f, ObstacleKind.Sign) },
            { "diner", new Footprint(16.7f, 14.1f, 5.8f, ObstacleKind.Building) },
            // The nine pages' Meshy models (owner, 2 Dec 2026), at the sizes tools/blender/meshy_import.py fits them to.
            { "diner_brick", new Footprint(17.0f, 11.3f, 8.9f, ObstacleKind.Building) },
            { "toll_booth", new Footprint(5.2f, 2.5f, 3.6f, ObstacleKind.Building) },
            { "chaser_garage", new Footprint(10.0f, 9.5f, 6.7f, ObstacleKind.Building) },
            { "adobe_house", new Footprint(10.5f, 6.3f, 5.7f, ObstacleKind.Building) },
            { "adobe_wall", new Footprint(10.0f, 1.2f, 2.6f, ObstacleKind.Building) },
            // Old Town's kit buildings (tools/blender/r66_town.py), at their built bounds.
            { "adobe_portal", new Footprint(17.7f, 14.6f, 5.6f, ObstacleKind.Building) },
            { "adobe_block", new Footprint(14.25f, 13.36f, 8.4f, ObstacleKind.Building) },
            { "adobe_casita", new Footprint(13.3f, 10.85f, 4.6f, ObstacleKind.Building) },
            { "adobe_casita_rose", new Footprint(12.3f, 9.0f, 4.4f, ObstacleKind.Building) },
            { "old_town_garage", new Footprint(9.0f, 1.5f, 4.5f, ObstacleKind.Building) },
            { "old_town_garage_back", new Footprint(10.2f, 9.53f, 4.85f, ObstacleKind.Building) },
            { "dealership", new Footprint(26.0f, 26.6f, 12.0f, ObstacleKind.Building) },
            { "palm_tree", new Footprint(0.7f, 0.7f, 16f, ObstacleKind.Tree, true) },
            { "diner_sign", new Footprint(1.9f, 0.45f, 5.4f, ObstacleKind.Sign) },
            { "gas_station", new Footprint(12.2f, 5.0f, 4.7f, ObstacleKind.Building) },
            { "gas_pump", new Footprint(0.8f, 0.6f, 1.8f, ObstacleKind.Pump) },
            { "garage", new Footprint(11.0f, 6.0f, 6.6f, ObstacleKind.Building) },
            { "grain_elevator", new Footprint(13.9f, 5.3f, 24.2f, ObstacleKind.Building) },
            { "water_tower", new Footprint(7.6f, 7.6f, 17.5f, ObstacleKind.Building, true) },
            { "billboard", new Footprint(7.5f, 0.6f, 6.9f, ObstacleKind.Sign) },
            { "route66_shield", new Footprint(0.3f, 0.3f, 2.5f, ObstacleKind.Pole, true) },
            { "telephone_pole", new Footprint(0.35f, 0.35f, 9, ObstacleKind.Pole, true) },
            { "fence_segment", new Footprint(4, 0.15f, 1.2f, ObstacleKind.Barrier) },
            { "jersey_barrier", new Footprint(3.05f, 0.61f, 0.81f, ObstacleKind.Barrier) },
            { "roadblock_junk", new Footprint(8, 2, 2.2f, ObstacleKind.Roadblock) },
            { "tire_pile", new Footprint(1.5f, 1.5f, 1, ObstacleKind.Barrel, true, 300) },
            { "oil_drum", new Footprint(0.62f, 0.62f, 0.98f, ObstacleKind.Barrel, true, 120) },
            { "tree_cottonwood", new Footprint(1.0f, 1.0f, 10, ObstacleKind.Tree, true) },
            { "tree_dead", new Footprint(0.6f, 0.6f, 6, ObstacleKind.Tree, true) },
            { "rock_large", new Footprint(4, 4, 3, ObstacleKind.Rock, true) },
            { "rock_small", new Footprint(1.5f, 1.5f, 1, ObstacleKind.Rock, true) },
            { "windmill", new Footprint(2.3f, 2.3f, 9.5f, ObstacleKind.Pole, true) },
            { "farmhouse", new Footprint(9.2f, 8.6f, 9.3f, ObstacleKind.Building) },
            { "barn", new Footprint(12.7f, 18.0f, 11.6f, ObstacleKind.Building) },
            { "overlook_sign", new Footprint(1.4f, 0.2f, 1.8f, ObstacleKind.Sign) },
            { "roadside_giant", new Footprint(3.35f, 2.24f, 9, ObstacleKind.Sign) },
            { "radio_tower", new Footprint(2, 2, 40, ObstacleKind.Pole) },
            { "street_light", new Footprint(0.3f, 0.3f, 7, ObstacleKind.Pole, true) },
            { "wreck_sedan", new Footprint(1.8f, 4.6f, 1.5f, ObstacleKind.Wreck, false, 1300) },
            { "wreck_van", new Footprint(2.0f, 4.1f, 2.0f, ObstacleKind.Wreck, false, 1600) },
            { "wreck_taxi", new Footprint(2.0f, 4.75f, 1.45f, ObstacleKind.Wreck, false, 1400) },
            { "wreck_compact", new Footprint(1.7f, 3.2f, 1.5f, ObstacleKind.Wreck, false, 900) },
            { "wreck_vintage", new Footprint(1.8f, 4.8f, 1.6f, ObstacleKind.Wreck, false, 1500) },
            { "halvorsen_trailer", new Footprint(2.6f, 13f, 4.2f, ObstacleKind.Wreck) },
        };

        public static bool TryGet(string model, out Footprint fp)
        {
            if (model != null && _fp.TryGetValue(model, out fp)) return true;
            // Abandoned player cars and gang cars parked as scenery.
            if (VehicleCatalog.Exists(model))
            {
                var spec = VehicleCatalog.Get(model);
                fp = new Footprint(spec.Width, spec.Length, spec.Height, ObstacleKind.Wreck, false, spec.Mass);
                return true;
            }
            fp = default;
            return false;
        }

        /// <summary>Building an obstacle for a placement (null if the prop is scenery only).</summary>
        public static Obstacle Build(PropPlacement p, TrackNetwork track, int id)
        {
            if (!p.Collides || !TryGet(p.Model, out var fp)) return null;
            RoadPath path = track.Paths[p.Path];
            RoadFrame f = path.Sample(p.S);
            Vector3 w = path.WorldAt(p.S, p.D);
            float yaw = f.Yaw + p.YawDeg * MathX.Deg2Rad;
            var o = new Obstacle(new Vector2(w.X, w.Z), yaw)
            {
                Id = id,
                Kind = p.Kind != ObstacleKind.Building ? p.Kind : fp.Kind,
                Model = p.Model,
                Tag = p.Tag,
                Circle = fp.Circle,
                Radius = fp.Width * 0.5f * p.Scale,
                HalfX = fp.Width * 0.5f * p.Scale,
                HalfZ = fp.Length * 0.5f * p.Scale,
                Height = fp.Height * p.Scale,
                GroundY = w.Y,
                MainS = path.MainSAt(p.S),
                Breakable = p.Breakable,
                BreakMomentum = p.BreakMomentum,
                Pushable = p.Pushable,
            };
            if (p.Pushable)
            {
                float mass = fp.Mass > 0 ? fp.Mass : 800f;
                var spec = new VehicleSpec { Id = "pushable", Mass = mass, Width = fp.Width * p.Scale, Length = fp.Length * p.Scale, Height = fp.Height };
                o.Body = new VehicleBody(spec) { Position = w, Yaw = yaw };
                o.Body.Loc = track.Locate(new Vector2(w.X, w.Z), default);
            }
            return o;
        }
    }
}
