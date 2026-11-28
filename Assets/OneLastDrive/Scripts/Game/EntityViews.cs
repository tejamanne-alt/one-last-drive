using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Views for everything the level spawns: the dead (pooled puppets), Rust Saints bikes and
    /// raiders, the war-rig, pickups, oil, caltrops and smoke, plus little bursts of debris.
    /// </summary>
    public sealed class EntityViews : MonoBehaviour
    {
        private LevelSim _sim;
        private Transform _root;
        private readonly Dictionary<int, CharacterPuppet> _zombies = new Dictionary<int, CharacterPuppet>();
        private readonly Dictionary<string, Stack<CharacterPuppet>> _pool = new Dictionary<string, Stack<CharacterPuppet>>();
        private readonly Dictionary<int, VehicleView> _gangs = new Dictionary<int, VehicleView>();
        private readonly Dictionary<int, (VehicleBody prev, float wreck)> _gangPrev = new Dictionary<int, (VehicleBody, float)>();
        private readonly Dictionary<int, GameObject> _pickups = new Dictionary<int, GameObject>();
        private readonly Dictionary<Hazard, GameObject> _hazards = new Dictionary<Hazard, GameObject>();
        private VehicleView _boss;
        private BossUnit _bossUnit;
        private readonly List<int> _scratch = new List<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private ParticleSystem _debris;
        private bool _night;

        public VehicleView BossView => _boss;

        public void Init(Transform parent, bool night)
        {
            _root = new GameObject("Entities").transform;
            _root.SetParent(parent, false);
            _night = night;
            _debris = MakeBurst();
        }

        public void Bind(LevelSim sim)
        {
            _sim = sim;
            // A checkpoint restart replaces the simulation: clear everything spawned by the old one.
            foreach (var kv in _zombies) Release(kv.Value);
            _zombies.Clear();
            foreach (var kv in _gangs) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _gangs.Clear();
            _gangPrev.Clear();
            if (_boss != null) Destroy(_boss.gameObject);
            _boss = null;
            _bossUnit = null;
            foreach (var kv in _pickups) if (kv.Value != null) Destroy(kv.Value);
            _pickups.Clear();
            foreach (var kv in _hazards) if (kv.Value != null) Destroy(kv.Value);
            _hazards.Clear();
        }

        /// <summary>Snapshot of gang bodies before a sim step, for interpolation.</summary>
        public void BeforeStep()
        {
            if (_sim == null) return;
            foreach (var u in _sim.Gangs.Units)
            {
                if (u.Removed) continue;
                var copy = new VehicleBody(u.Body.Spec) { Position = u.Body.Position, Yaw = u.Body.Yaw };
                _gangPrev[u.Id] = (copy, _gangPrev.TryGetValue(u.Id, out var o) ? o.wreck : 0f);
            }
        }

        public void Render(float alpha, float dt)
        {
            if (_sim == null) return;
            RenderZombies();
            RenderGangs(alpha, dt);
            RenderBoss(alpha, dt);
            RenderPickups();
            RenderHazards();
        }

        // ------------------------------------------------------------ the dead

        /// <summary>
        /// The model for one of the dead. Shamblers and runners come as men and women: odd outfit variants are the
        /// waitress (a shambler) and the student (a runner); outfit 4 of the shamblers is the gas station attendant.
        /// </summary>
        private static string ModelOf(Zombie z)
        {
            bool woman = (z.Variant & 1) == 1;
            switch (z.Type)
            {
                case ZombieType.Runner: return woman ? "zombie_student" : "zombie_runner";
                case ZombieType.Bloater: return "zombie_bloater";
                case ZombieType.Brute: return "zombie_brute";
                default: return woman ? "zombie_waitress" : (z.Variant == 4 ? "zombie_attendant" : "zombie_shambler");
            }
        }

        private CharacterPuppet Acquire(Zombie z)
        {
            string model = ModelOf(z);
            if (_pool.TryGetValue(model, out var stack) && stack.Count > 0)
            {
                var p = stack.Pop();
                p.gameObject.SetActive(true);
                p.ResetClips();
                return p;
            }
            return CharacterPuppet.Build(model, _root);
        }

        /// <summary>Back to the pool for its model (a puppet's root is named after its model).</summary>
        private void Release(CharacterPuppet p)
        {
            if (p == null) return;
            p.gameObject.SetActive(false);
            if (!_pool.TryGetValue(p.name, out var stack)) _pool[p.name] = stack = new Stack<CharacterPuppet>();
            stack.Push(p);
        }

        private void RenderZombies()
        {
            _seen.Clear();
            foreach (var z in _sim.Zombies.All)
            {
                if (z.Removed) continue;
                _seen.Add(z.Id);
                if (!_zombies.TryGetValue(z.Id, out var p))
                {
                    p = Acquire(z);
                    _zombies[z.Id] = p;
                    Color skin = _night ? Palette.ZombieSkinNight : Palette.ZombieSkin;
                    Color cloth = Palette.ZombieCloth[z.Variant % Palette.ZombieCloth.Length];
                    ModelLibrary.Paint(p.gameObject, Color.white, skin, cloth, _night ? 1.6f : 1f);
                    p.Seed = z.AnimSeed;
                }
                var tr = p.transform;
                Vector3 pos = Conv.V(z.Position);
                Quaternion rot = Quaternion.Euler(0f, z.Yaw * Mathf.Rad2Deg, 0f);
                // Models with clips play them (the falls fall, the hit staggers); the rest are posed by code and
                // turned here to fake the same.
                SetClip(p, z);
                bool clip = p.HasClip(p.Clip);
                switch (z.State)
                {
                    case ZombieState.Flung:
                        p.Pose = PuppetPose.Flung;
                        if (!clip) rot *= Quaternion.Euler(Time.time * z.Spin * 40f, 0f, Time.time * z.Spin * 25f);
                        break;
                    case ZombieState.Down:
                        p.Pose = PuppetPose.Down;
                        if (!clip)
                        {
                            rot *= Quaternion.Euler(-90f, 0f, 0f);
                            pos.y += 0.25f;
                        }
                        break;
                    case ZombieState.Latched:
                        p.Pose = PuppetPose.Latched;
                        break;
                    case ZombieState.Staggered:
                        p.Pose = PuppetPose.Stand;
                        if (!clip) rot *= Quaternion.Euler(-14f, 0f, Mathf.Sin(Time.time * 20f) * 6f);
                        break;
                    case ZombieState.Attacking:
                        p.Pose = PuppetPose.Latched;   // arms out at the car, if there's no clip
                        break;
                    default:
                        p.Pose = z.Type == ZombieType.Runner && z.Velocity.LengthSquared() > 4f ? PuppetPose.Run
                               : z.Type == ZombieType.Bloater ? PuppetPose.Waddle
                               : z.Type == ZombieType.Brute ? PuppetPose.Stomp
                               : PuppetPose.Shamble;
                        p.Speed = z.Blinded ? 0.55f : 1f;
                        break;
                }
                tr.SetPositionAndRotation(pos, rot);
            }
            _scratch.Clear();
            foreach (var kv in _zombies) if (!_seen.Contains(kv.Key)) _scratch.Add(kv.Key);
            foreach (int id in _scratch) { Release(_zombies[id]); _zombies.Remove(id); }
        }

        /// <summary>
        /// The clip for what one of the dead is doing: the slow walk for shamblers (and anyone dawdling), a walk for
        /// bloaters and brutes, a run for runners on the chase and a charging brute, the hit while staggered, the
        /// scream-and-lunge at the car while a brute attacks it, thrown through the air (and lying where it lands),
        /// or a brute's fall where it stood. Latched riders keep their posed grip. The speed follows their pace.
        /// </summary>
        private static void SetClip(CharacterPuppet p, Zombie z)
        {
            float v = z.Velocity.Length();
            float slow = z.Blinded ? 0.55f : 1f;
            string clip;
            float speed = 1f;
            switch (z.State)
            {
                case ZombieState.Flung: clip = "Thrown"; break;
                case ZombieState.Down: clip = z.Collapsed ? "Fall" : "Thrown"; break;
                case ZombieState.Latched: clip = null; break;
                case ZombieState.Staggered: clip = "Hit"; break;
                case ZombieState.Attacking: clip = "Attack"; break;
                default:
                    switch (z.Type)
                    {
                        case ZombieType.Runner:
                            if (v > 2f) { clip = "Run"; speed = Mathf.Clamp(v / 6.5f, 0.6f, 1.4f); }
                            else { clip = "WalkSlow"; speed = Mathf.Clamp(v / 0.9f, 0.5f, 1.5f); }
                            break;
                        case ZombieType.Brute:
                            if (v > 3.5f) { clip = "Run"; speed = Mathf.Clamp(v / 6f, 0.6f, 1.2f); }
                            else { clip = "Walk"; speed = Mathf.Clamp(v / 2.3f, 0.45f, 1.2f); }
                            break;
                        case ZombieType.Bloater:
                            clip = "Walk"; speed = Mathf.Clamp(v / 1.4f, 0.4f, 0.9f);
                            break;
                        default:
                            clip = "WalkSlow"; speed = Mathf.Clamp(v / 0.9f, 0.5f, 1.6f);
                            break;
                    }
                    speed *= slow;
                    break;
            }
            p.Clip = clip;
            p.ClipSpeed = speed;
        }

        // ------------------------------------------------------------ gangs and the boss

        private void RenderGangs(float alpha, float dt)
        {
            _seen.Clear();
            foreach (var u in _sim.Gangs.Units)
            {
                if (u.Removed) continue;
                _seen.Add(u.Id);
                if (!_gangs.TryGetValue(u.Id, out var v))
                {
                    v = VehicleView.Create(u.Body.Spec, _root, Palette.Hex(u.Body.Spec.PaintHex));
                    v.SeatRider();
                    if (_night) v.SetHeadlights(true);
                    _gangs[u.Id] = v;
                }
                if (_gangPrev.TryGetValue(u.Id, out var prev)) v.Pose(prev.prev, u.Body, alpha, dt);
                else v.PoseRaw(Conv.V(u.Body.Position), u.Body.Yaw * Mathf.Rad2Deg, u.Body, dt);
                if (u.Destroyed)
                {
                    float w = Mathf.MoveTowards(prev.wreck, 1f, dt * 0.7f);
                    if (Mathf.Abs(w - prev.wreck) > 0.02f || prev.wreck == 0f) v.ShowWrecked(w);
                    _gangPrev[u.Id] = (prev.prev, w);
                    if (v.Driver != null) v.Driver.Pose = PuppetPose.Flung;
                }
            }
            _scratch.Clear();
            foreach (var kv in _gangs) if (!_seen.Contains(kv.Key)) _scratch.Add(kv.Key);
            foreach (int id in _scratch) { if (_gangs[id] != null) Destroy(_gangs[id].gameObject); _gangs.Remove(id); _gangPrev.Remove(id); }
        }

        private VehicleBody _bossPrev;

        public void BeforeStepBoss()
        {
            var b = _sim?.Boss;
            if (b == null) return;
            _bossPrev = new VehicleBody(b.Body.Spec) { Position = b.Body.Position, Yaw = b.Body.Yaw };
        }

        private void RenderBoss(float alpha, float dt)
        {
            var b = _sim.Boss;
            if (b == null || b.Removed)
            {
                if (_boss != null) { Destroy(_boss.gameObject); _boss = null; }
                return;
            }
            if (_boss == null || _bossUnit != b)
            {
                if (_boss != null) Destroy(_boss.gameObject);
                _boss = VehicleView.Create(b.Body.Spec, _root, Palette.Hex(b.Body.Spec.PaintHex));
                _boss.SeatRider();
                if (_night) _boss.SetHeadlights(true);
                _bossUnit = b;
            }
            if (_bossPrev != null) _boss.Pose(_bossPrev, b.Body, alpha, dt);
            else _boss.PoseRaw(Conv.V(b.Body.Position), b.Body.Yaw * Mathf.Rad2Deg, b.Body, dt);
            _boss.ShowBoss(b);
            if (b.Defeated) _boss.ShowWrecked(Mathf.Clamp01(b.DefeatTimer / 3f));
        }

        // ------------------------------------------------------------ pickups and hazards

        private static string PickupModel(PickupKind k)
        {
            switch (k)
            {
                case PickupKind.Scrap: return "pickup_scrap";
                case PickupKind.Battery: case PickupKind.FuelLine: return "pickup_part_battery";
                case PickupKind.SpareTire: return "tire_pile";
                default: return "pickup_fuel_can";
            }
        }

        private void RenderPickups()
        {
            float t = Time.time;
            float ps = _sim.Player.Loc.MainS;
            foreach (var k in _sim.Pickups)
            {
                bool show = !k.Collected && Mathf.Abs(k.MainS - ps) < 500f && (!k.Hidden || k.Spotted || Mathf.Abs(k.MainS - ps) < 45f);
                _pickups.TryGetValue(k.Id, out var go);
                if (!show)
                {
                    if (go != null) go.SetActive(false);
                    continue;
                }
                if (go == null)
                {
                    go = ModelLibrary.Spawn("route66", PickupModel(k.Kind), _root, new Vector3(0.5f, 0.5f, 0.5f));
                    float scale = k.Kind == PickupKind.SpareTire ? 0.45f : (k.Kind == PickupKind.FuelCache ? 2.2f : 1.6f);
                    go.transform.localScale = Vector3.one * scale;
                    // A glowing ring so pickups read at speed.
                    var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(ring.GetComponent<Collider>());
                    ring.transform.SetParent(go.transform, false);
                    ring.transform.localScale = new Vector3(1.4f / scale, 0.01f, 1.4f / scale) * 1.6f;
                    ring.transform.localPosition = new Vector3(0f, -0.2f, 0f);
                    ring.GetComponent<Renderer>().sharedMaterial = ComicMaterials.FXAdditive;
                    ring.name = "Ring";
                    _pickups[k.Id] = go;
                }
                go.SetActive(true);
                Vector3 pos = Conv.V(k.Position) + Vector3.up * (0.25f + Mathf.Sin(t * 3f + k.Id) * 0.15f);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, t * 90f + k.Id * 40f, 0f));
            }
        }

        private void RenderHazards()
        {
            foreach (var h in _sim.Hazards)
            {
                if (_hazards.ContainsKey(h)) continue;
                GameObject go;
                switch (h.Kind)
                {
                    case HazardKind.OilSlick:
                        go = ModelLibrary.Spawn("route66", "oil_slick_decal", _root, new Vector3(3f, 0.02f, 3f));
                        go.transform.localScale = Vector3.one * (h.Radius / 1.5f);
                        break;
                    case HazardKind.Caltrops:
                        go = ModelLibrary.Spawn("route66", "caltrops", _root, new Vector3(2f, 0.1f, 2f));
                        go.transform.localScale = Vector3.one * (h.Radius / 1f);
                        break;
                    default:
                        go = new GameObject("Smoke");
                        go.transform.SetParent(_root, false);
                        var ps = go.AddComponent<ParticleSystem>();
                        var main = ps.main;
                        main.startLifetime = 3.5f;
                        main.startSize = 6f;
                        main.startSpeed = 2f;
                        main.startColor = new Color(0.85f, 0.85f, 0.9f, 0.75f);
                        main.maxParticles = 60;
                        var em = ps.emission;
                        em.rateOverTime = 0f;
                        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
                        var shape = ps.shape;
                        shape.shapeType = ParticleSystemShapeType.Sphere;
                        shape.radius = h.Radius * 0.5f;
                        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ComicMaterials.FX;
                        break;
                }
                go.transform.position = Conv.V(h.Position) + Vector3.up * 0.03f;
                _hazards[h] = go;
            }
            var dead = new List<Hazard>();
            foreach (var kv in _hazards)
            {
                if (!_sim.Hazards.Contains(kv.Key)) { dead.Add(kv.Key); continue; }
                if (kv.Key.Kind == HazardKind.Smoke) kv.Value.transform.position = Conv.V(kv.Key.Position) + Vector3.up;
            }
            foreach (var h in dead) { var go = _hazards[h]; if (go != null) Destroy(go, h.Kind == HazardKind.Smoke ? 3f : 0f); _hazards.Remove(h); }
        }

        // ------------------------------------------------------------ bursts

        private ParticleSystem MakeBurst()
        {
            var go = new GameObject("Debris");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.9f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
            main.gravityModifier = 1.6f;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.4f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ComicMaterials.FX;
            return ps;
        }

        public void Burst(Vector3 pos, Color color, int count)
        {
            if (_debris == null) return;
            var p = new ParticleSystem.EmitParams { position = pos, startColor = color, applyShapeToPosition = true };
            _debris.Emit(p, count);
        }
    }
}
