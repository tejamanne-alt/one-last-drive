using System.Collections.Generic;
using System.Numerics;

namespace OneLastDrive.Core.Levels
{
    /// <summary>Helpers for dressing a stretch of Route 66 with props and the dead.</summary>
    public sealed class LevelKit
    {
        private readonly LevelDef _def;
        private readonly Rng _rng;
        private readonly int _seed;

        public LevelKit(LevelDef def, int seed) { _def = def; _seed = seed; _rng = new Rng(seed); }

        public Rng Rng => _rng;

        public PropPlacement Prop(string model, float s, float d, float yawDeg = 0f, bool collides = true, float scale = 1f, int path = 0)
        {
            var p = new PropPlacement { Model = model, S = s, D = d, YawDeg = yawDeg, Collides = collides, Scale = scale, Path = path };
            _def.Props.Add(p);
            return p;
        }

        /// <summary>A building set back from the road, facing it.</summary>
        public PropPlacement Building(string model, float s, float d, int path = 0)
        {
            // Facing the road: buildings on the right look left, and vice versa.
            float yaw = d > 0 ? -90f : 90f;
            return Prop(model, s, d, yaw, true, 1f, path);
        }

        public void Poles(float from, float to, float spacing, float d)
        {
            for (float s = from; s < to; s += spacing * _rng.Range(0.9f, 1.1f))
                Prop("telephone_pole", s, d + _rng.Range(-0.4f, 0.4f), _rng.Range(-4f, 4f));
        }

        /// <summary>
        /// A ranch fence d out beside the main road from from to to: post-and-rail bays end to end, in runs of a dozen
        /// or more with a bay down between them (now and then two), more of them down the higher gapChance (0.25 about
        /// one bay in twenty, 0.45 one in eleven).
        /// </summary>
        public void Fences(float from, float to, float d, float gapChance = 0.25f)
        {
            // The level's own random sequence is drawn as the first fences drew it (a 12 m gap on gapChance, else a
            // bay's yaw): the bot playthroughs and checkpoint tests are tuned to the wrecks and pickups drawn after.
            for (float s = from; s < to; s += 4.2f)
                if (_rng.Chance(gapChance)) s += 8f; else _rng.Range(-3f, 3f);
            // Those fences stood as one- and two-bay pieces scattered along the road, as many as two bays in five
            // skipped with 8 m more (page 6 at 2,000 m, preview, 16 Dec 2026). Laid now from a sequence of their own,
            // seeded by where they lie (as Crop), 4 m along the fence line apart, the rails' length, so the bays
            // meet; on a bend that is more or less than 4 m of road (κd: the inside of a bend is the shorter).
            var rng = new Rng(_seed * 7919 + (int)from * 37 + (int)(d * 10f));
            var road = _def.Track.Paths[0];
            for (float s = from + 2f; s < to; s += 4f / MathX.Clamp(1f - road.Sample(s).Curvature * d, 0.7f, 1.3f))
            {
                if (rng.Chance(gapChance * 0.2f)) { if (rng.Chance(0.3f)) s += 4f; continue; }   // a bay down, now and then two
                var f = Prop("fence_segment", s, d, 90f + rng.Range(-1f, 1f), true);
                f.Kind = ObstacleKind.Barrier;
                f.Breakable = true;
                f.BreakMomentum = 2500f;
            }
        }

        public void Field(string model, float from, float to, float dNear, float dFar, float spacing, float fill = 0.75f)
        {
            float sign = dNear < 0 ? -1f : 1f;
            float a = System.Math.Abs(dNear), b = System.Math.Abs(dFar);
            for (float s = from; s < to; s += spacing)
                for (float d = a; d < b; d += spacing)
                    if (_rng.Chance(fill))
                    {
                        // (All drawn first, so a farmyard in the way changes nothing else in the level.)
                        float ps = s + _rng.Range(-1f, 1f), pd = sign * (d + _rng.Range(-0.8f, 0.8f)), yaw = _rng.Range(-6f, 6f);
                        if (!InFarmyard(ps, pd, 0)) Prop(model, ps, pd, yaw, false);
                    }
        }

        /// <summary>
        /// More of a crop, planted thick (set dressing, nothing to hit), from a random sequence of its own seeded by
        /// where it lies, so adding it never moves the level's wrecks, pickups or anything else drawn after it: the
        /// bot playthroughs and the checkpoint tests are tuned to that layout. Added 29 Nov 2026 to stand the corn in
        /// walls by the road, as in the owner's key art (L1).
        /// </summary>
        /// <summary>A field of a crop beside the road, its patches every spacing metres, fill of them sown (all round its
        /// edges), scale their size. A field is sown to its edges and they run straight: with gaps along them, a missing
        /// patch showed the row behind, and from across page 2's hairpin the corn's foot stood in blocks a row up or down
        /// from the next (Unity batch82, 2391 m, 15 Dec 2026).</summary>
        public void Crop(string model, float from, float to, float dNear, float dFar, float spacing, float fill, float scale = 1f)
        {
            var rng = new Rng(_seed * 7919 + (int)from * 31 + (int)(dNear * 10f));
            float sign = dNear < 0 ? -1f : 1f;
            float a = System.Math.Abs(dNear), b = System.Math.Abs(dFar);
            float s0 = from + spacing * 0.5f, d0 = a + spacing * 0.5f;
            float sN = s0 + (float)System.Math.Ceiling((to - s0) / spacing - 1f) * spacing, dN = d0 + (float)System.Math.Ceiling((b - d0) / spacing - 1f) * spacing;
            for (float s = s0; s < to; s += spacing)
                for (float d = d0; d < b; d += spacing)
                {
                    bool edge = s == s0 || d == d0 || s >= sN - 0.01f || d >= dN - 0.01f;
                    if (!rng.Chance(fill) && !edge) continue;
                    float ps = s + rng.Range(-1f, 1f), pd = sign * (d + rng.Range(-0.8f, 0.8f) * (edge ? 0.2f : 1f)), yaw = rng.Range(-6f, 6f);
                    if (!InFarmyard(ps, pd, 0)) Prop(model, ps, pd, yaw, false, scale);
                }
        }

        /// <summary>
        /// A farm by the road (owner, 29 Nov 2026: "Even the farm houses are just placed randomly"), laid out as real ones
        /// are (Core.Farmstead): the house facing the road behind its lawn, the drive past it to the barnyard, the barn,
        /// shed and bins square round it, the windbreak behind. side: -1 left, 1 right. setback: from the road's edge to
        /// where the drive starts (the house stands 24 m further). The crops and bushes already planted on its ground
        /// are taken up, and none is planted there after. It draws from a random sequence of its own (seeded by where
        /// it stands), so it moves nothing else in the level. Returns the barnyard's middle, for the junk left in it.
        /// </summary>
        public (float S, float D) Farmstead(float s, int side, float setback = 0f, int path = 0)
        {
            var road = _def.Track.Paths[path];
            float edge = road.HalfWidth + road.Shoulder + setback;
            float sign = side < 0 ? -1f : 1f;
            var plan = Core.Farmstead.Layout(new Rng(_seed * 7919 + (int)s * 13 + side * 101), _def.Land == null || _def.Land.Style == LandStyle.Cornbelt);
            float face = sign > 0 ? -90f : 90f;     // facing the road
            foreach (var g in plan.Grounds)
                _def.Farmyards.Add(new FarmyardDef { Path = path, S = s + g.Along, D = sign * (edge + g.Out), Radius = g.Radius, Lawn = g.Lawn });
            _def.Props.RemoveAll(p => !p.Collides && p.Path == path && (p.Model == "corn_patch" || p.Model == "bush") && InFarmyard(p.S, p.D, path));
            // A gap in the roadside fence where the drive comes out, as at a farm gate.
            float driveS = s + plan.Grounds[plan.Grounds.Count - 2].Along;
            _def.Props.RemoveAll(p => p.Model == "fence_segment" && p.Path == path && System.Math.Sign(p.D) == (int)sign && System.Math.Abs(p.S - driveS) < 5f);
            foreach (var part in plan.Parts)
                Prop(part.Model, s + part.Along, sign * (edge + part.Out), face + part.Yaw, part.Solid && PropCatalog.TryGet(part.Model, out _), part.Scale, path);   // (solid where the catalogue has its footprint)
            var yard = plan.Grounds[plan.Grounds.Count - 1];
            return (s + yard.Along, sign * (edge + yard.Out));
        }

        private bool InFarmyard(float s, float d, int path)
        {
            foreach (var y in _def.Farmyards)
            {
                if (y.Path != path) continue;
                float ds = s - y.S, dd = d - y.D;
                if (ds * ds + dd * dd < (y.Radius - 2f) * (y.Radius - 2f)) return true;
            }
            return false;
        }

        public void Trees(float from, float to, float dNear, float dFar, int count, bool dead = false)
        {
            float sign = dNear < 0 ? -1f : 1f;
            for (int i = 0; i < count; i++)
            {
                float s = _rng.Range(from, to);
                float d = sign * _rng.Range(System.Math.Abs(dNear), System.Math.Abs(dFar));
                string m = dead || _rng.Chance(0.2f) ? "tree_dead" : "tree_cottonwood";
                float yaw = _rng.Range(0f, 360f), size = _rng.Range(0.8f, 1.25f);
                if (!InFarmyard(s, d, 0)) Prop(m, s, d, yaw, true, size);
                if (_rng.Chance(0.5f))
                {
                    float bs = s + _rng.Range(-4f, 4f), bd = d + _rng.Range(-3f, 3f), byaw = _rng.Range(0f, 360f), bsize = _rng.Range(0.7f, 1.3f);
                    if (!InFarmyard(bs, bd, 0)) Prop("bush", bs, bd, byaw, false, bsize);
                }
            }
        }

        /// <summary>The abandoned vehicles a stretch of road is strewn with, in turn: burnt-out sedans most often, with a
        /// rusted van, a rusting compact, a taxi and a graffiti-tagged 1940s sedan among them.</summary>
        private static readonly string[] WreckModels =
            { "wreck_sedan", "wreck_van", "wreck_compact", "wreck_sedan", "wreck_taxi", "wreck_vintage" };

        /// <summary>Abandoned cars on and beside the road. Some are pushable; one in three sits in a lane.</summary>
        public void Wrecks(float from, float to, int count, float laneChance = 0.35f, float pushChance = 0.4f, int path = 0)
        {
            var road = _def.Track.Paths[path];
            for (int i = 0; i < count; i++)
            {
                float s = _rng.Range(from, to);
                if (NearRamp(s, path) || InTightBend(s, path)) continue;
                bool inLane = _rng.Chance(laneChance);
                float side = _rng.Chance(0.5f) ? 1f : -1f;
                float d = inLane ? side * _rng.Range(1.5f, road.HalfWidth - 1f) : side * _rng.Range(road.HalfWidth + 1.5f, road.HalfWidth + road.Shoulder + 3f);
                // (the model goes by turn, not by a draw, so every other draw from the level's seed stays as it was)
                var p = Prop(WreckModels[i % WreckModels.Length], s, d, _rng.Range(-40f, 40f) + (_rng.Chance(0.3f) ? 180f : 0f), true, 1f, path);
                p.Kind = ObstacleKind.Wreck;
                p.Pushable = _rng.Chance(pushChance);
            }
        }

        public void Junk(float from, float to, int count, float dMax, int path = 0)
        {
            // Only pushable junk in the lanes: an immovable rock hiding in traffic is just unfair.
            string[] models = { "oil_drum", "tire_pile", "oil_drum" };
            for (int i = 0; i < count; i++)
            {
                string m = models[_rng.Range(0, models.Length)];
                float s = _rng.Range(from, to);
                if (NearRamp(s, path)) continue;
                var p = Prop(m, s, _rng.Range(-dMax, dMax), _rng.Range(0f, 360f), true, 1f, path);
                p.Pushable = true;
            }
        }

        /// <summary>
        /// A tight bend (under 100 m radius) within 25 m: wrecks are kept out of them, where the line is narrow and a car
        /// running wide has nowhere to go (Level 3's switchback, 30 Nov 2026: four wrecks in one bend, the robot wedged).
        /// </summary>
        private bool InTightBend(float s, int path)
        {
            var road = _def.Track.Paths[path];
            for (float x = s - 25f; x <= s + 25f; x += 5f)
                if (x >= 0f && x <= road.Length && MathX.Abs(road.Sample(x).Curvature) > 1f / 100f) return true;
            return false;
        }

        /// <summary>Keeps random clutter off the run-up and landing of jump ramps.</summary>
        private bool NearRamp(float s, int path)
        {
            foreach (var r in _def.Track.Ramps)
                if (r.Path == path && s > r.S - 25f && s < r.S + r.Length + 35f) return true;
            return false;
        }

        public void Shields(float from, float to, float spacing, float d)
        {
            for (float s = from; s < to; s += spacing) Prop("route66_shield", s, d, 0f);
        }

        public ZombieGroup Horde(ZombieType type, float s, float d, int count, float radius = 6f, bool onRoad = true, int path = 0)
        {
            var g = new ZombieGroup { Type = type, S = s, D = d, Count = count, Radius = radius, OnRoad = onRoad, Path = path };
            _def.Zombies.Add(g);
            return g;
        }

        public PickupDef Pickup(PickupKind kind, float s, float d, float amount, int path = 0, bool hidden = false)
        {
            var p = new PickupDef { Kind = kind, S = s, D = d, Amount = amount, Path = path, Hidden = hidden };
            _def.Pickups.Add(p);
            return p;
        }

        public void Ramp(float s, float d, float length = 7f, float height = 1.3f, int path = 0)
        {
            _def.Track.Ramps.Add(new Ramp { Path = path, S = s, D = d, Length = length, Height = height, HalfWidth = 1.6f });
        }

        public GangWave Wave(float trigger, bool fromAhead, float gap, params GangRole[] units)
        {
            var w = new GangWave { TriggerMainS = trigger, FromAhead = fromAhead, SpawnGap = gap };
            w.Units.AddRange(units);
            _def.Gangs.Add(w);
            return w;
        }

        /// <summary>
        /// A bridge on the main road from s0 to s1 (LevelDef.Bridges), the drivable width held to its deck. The view draws
        /// its deck, piers, and concrete parapets or a truss's girders (WorldView.BuildBridge).
        /// </summary>
        public BridgeDef Bridge(float s0, float s1, bool truss = false, string name = null)
        {
            var b = new BridgeDef { S0 = s0, S1 = s1, Truss = truss, Name = name };
            _def.Bridges.Add(b);
            var main = _def.Track.Main;
            main.Narrows.Add(new Vector3(s0 - 4f, s1 + 4f, main.HalfWidth + main.Shoulder + 0.3f));
            return b;
        }

        /// <summary>
        /// A town's cross street carried over the main road at s on a bridge, square to it (LevelDef.Crossings): over a
        /// channel (page 9's Los Angeles River) its deck level with the banks, the street running on into the town
        /// either side (TownPlan.Lay).
        /// </summary>
        public CrossingDef StreetBridge(float s, string name = null)
        {
            var c = new CrossingDef { S = s, Name = name };
            _def.Crossings.Add(c);
            return c;
        }

        /// <summary>
        /// Words painted on the road, big enough to read from the car ("words"; docs/NINE_LEVELS.md page 1: the survivors'
        /// own instructions, "BRAKE", "HANDBRAKE", "GO WEST"), reading along the road, size metres tall.
        /// </summary>
        public PropPlacement Words(float s, float d, string text, float size = 2.4f)
        {
            var p = Prop("words", s, d, 0f, false, size);
            p.Text = text;
            return p;
        }

        public void Checkpoint(float s, string name) => _def.Checkpoints.Add(new CheckpointDef { MainS = s, Name = name });

        public void Prompt(float s, string text, float duration = 5f) => _def.Prompts.Add(new PromptDef { MainS = s, Text = text, Duration = duration });

        public void At(float s, string conversation, float minBond = -1f, float maxBond = 999f) =>
            _def.Triggers.Add(new ScriptTrigger { Kind = TriggerKind.Distance, MainS = s, Conversation = conversation, MinBond = minBond, MaxBond = maxBond });

        public void On(TriggerKind kind, string conversation, string key = null, float minBond = -1f) =>
            _def.Triggers.Add(new ScriptTrigger { Kind = kind, Key = key, Conversation = conversation, MinBond = minBond });

        public Conversation Talk(string id)
        {
            var c = new Conversation(id);
            _def.Conversations[id] = c;
            return c;
        }

        /// <summary>
        /// Takes up what a tight bend has carried across the road: scenery laid out beside one stretch whose offset
        /// reaches past the bend's centre, onto or beside the road's other leg (RoadIndex.Across). Call it last.
        /// </summary>
        public void ClearBends()
        {
            var main = _def.Track.Main;
            var index = new RoadIndex(_def.Track, true);
            _def.Props.RemoveAll(p =>
            {
                if (p.Path != 0) return false;
                var w = main.WorldAt(p.S, p.D);
                return index.Across(w.X, w.Z, p.D);
            });
        }

        /// <summary>A row of barriers across the corridor (gates and barricade wings).</summary>
        /// <summary>
        /// A model laid section after section along the main road from s0 to s1, every <paramref name="length"/> metres,
        /// <paramref name="d"/> across, its length along the road (turned 90 degrees), leant to the road's grade from end
        /// to end and its origin a few centimetres under the road (page 9's pier: the deck's top under the road, its
        /// piles going down). Where the road sags below that line the section sits down by as much, so no plank stands
        /// through the tarmac (level sections on the ramp from the bluff stood a metre through it: 14 Dec 2026).
        /// </summary>
        public void Sections(string model, float s0, float s1, float length, float d = 0f, float yawDeg = 90f)
        {
            var main = _def.Track.Main;
            float H(float s) => main.Sample(MathX.Clamp(s, 0f, main.Length)).Position.Y;
            for (float s = s0 + length * 0.5f; s < s1 + length * 0.5f; s += length)
            {
                float a = H(s - length * 0.5f), b = H(s + length * 0.5f), over = 0f;
                for (int i = 1; i < 8; i++)
                    over = MathX.Max(over, a + (b - a) * i / 8f - H(s - length * 0.5f + length * i / 8f));
                var p = Prop(model, s, d, yawDeg, false);
                p.Y = (a + b) * 0.5f - over - 0.05f;
                p.PitchDeg = MathX.Atan2(a - b, length) * MathX.Rad2Deg;
            }
        }

        public void BarrierRow(float s, float dFrom, float dTo, string model = "jersey_barrier", float step = 3f)
        {
            for (float d = dFrom; d <= dTo + 0.01f; d += step) Prop(model, s, d, 0f);
        }
    }
}
