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

        public void Fences(float from, float to, float d, float gapChance = 0.25f)
        {
            for (float s = from; s < to; s += 4.2f)
            {
                if (_rng.Chance(gapChance)) { s += 8f; continue; }
                var f = Prop("fence_segment", s, d, 90f + _rng.Range(-3f, 3f), true);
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
                    if (_rng.Chance(fill)) Prop(model, s + _rng.Range(-1f, 1f), sign * (d + _rng.Range(-0.8f, 0.8f)), _rng.Range(-6f, 6f), false);
        }

        /// <summary>
        /// More of a crop, planted thick (set dressing, nothing to hit), from a random sequence of its own seeded by
        /// where it lies, so adding it never moves the level's wrecks, pickups or anything else drawn after it: the
        /// bot playthroughs and the checkpoint tests are tuned to that layout. Added 29 Nov 2026 to stand the corn in
        /// walls by the road, as in the owner's key art (L1).
        /// </summary>
        public void Crop(string model, float from, float to, float dNear, float dFar, float spacing, float fill)
        {
            var rng = new Rng(_seed * 7919 + (int)from * 31 + (int)(dNear * 10f));
            float sign = dNear < 0 ? -1f : 1f;
            float a = System.Math.Abs(dNear), b = System.Math.Abs(dFar);
            for (float s = from + spacing * 0.5f; s < to; s += spacing)
                for (float d = a + spacing * 0.5f; d < b; d += spacing)
                    if (rng.Chance(fill)) Prop(model, s + rng.Range(-1f, 1f), sign * (d + rng.Range(-0.8f, 0.8f)), rng.Range(-6f, 6f), false);
        }

        public void Trees(float from, float to, float dNear, float dFar, int count, bool dead = false)
        {
            float sign = dNear < 0 ? -1f : 1f;
            for (int i = 0; i < count; i++)
            {
                float s = _rng.Range(from, to);
                float d = sign * _rng.Range(System.Math.Abs(dNear), System.Math.Abs(dFar));
                string m = dead || _rng.Chance(0.2f) ? "tree_dead" : "tree_cottonwood";
                Prop(m, s, d, _rng.Range(0f, 360f), true, _rng.Range(0.8f, 1.25f));
                if (_rng.Chance(0.5f)) Prop("bush", s + _rng.Range(-4f, 4f), d + _rng.Range(-3f, 3f), _rng.Range(0f, 360f), false, _rng.Range(0.7f, 1.3f));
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
                if (NearRamp(s, path)) continue;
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

        /// <summary>A row of barriers across the corridor (gates and barricade wings).</summary>
        public void BarrierRow(float s, float dFrom, float dTo, string model = "jersey_barrier", float step = 3f)
        {
            for (float d = dFrom; d <= dTo + 0.01f; d += step) Prop(model, s, d, 0f);
        }
    }
}
