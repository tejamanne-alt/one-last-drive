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
        private readonly Dictionary<int, (System.Numerics.Vector3 pos, float yaw)> _zPrev = new Dictionary<int, (System.Numerics.Vector3, float)>();
        private readonly Dictionary<int, GameObject> _pickups = new Dictionary<int, GameObject>();
        private readonly Dictionary<Hazard, GameObject> _hazards = new Dictionary<Hazard, GameObject>();
        private VehicleView _boss;
        private BossUnit _bossUnit;
        private readonly List<int> _scratch = new List<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private ParticleSystem _debris, _fireball, _smokeBurst;
        private bool _night;

        /// <summary>The player car's body as drawn (pitched and rolled) and the top of it, for the dead riding on it.</summary>
        private Transform _car;
        private ModelLibrary.Deck _deck;

        /// <summary>How one of the dead was last drawn, so a change of state eases in rather than snapping.</summary>
        private sealed class ZView
        {
            public ZombieState State;
            public float Since;               // seconds drawn in this state
            public Vector3 Pos, FromLocal;    // last drawn root; where it was, on the car, when the state changed
            public Quaternion Rot, FromRot;
            public bool Drawn;
            public float AirTime;             // flung: how long the flight lasts, so the thrown clip lands with it
            public float VoiceAt;             // when it next makes a sound (0: not yet set)
        }
        private readonly Dictionary<int, ZView> _zv = new Dictionary<int, ZView>();

        // The dead are heard (owner, 29 Nov 2026: "The zombies are not attacking the car. They are just moving silently"):
        // each one near the car groans now and then, a runner snarls as it comes, and those at the car or on it snarl as
        // they go at it. The voices take turns (one new one each VoiceGap at most), so a crowd is a murmur.
        private const float VoiceRange = 34f, VoiceGap = 0.3f;
        private float _voiceFree;

        public VehicleView BossView => _boss;

        /// <summary>The car the dead can ride: its drawn body and its manifest's deck (null: none given).</summary>
        public void SetCar(Transform body, ModelLibrary.Deck deck)
        {
            _car = body;
            _deck = deck != null && deck.Valid ? deck : null;
        }

        public void Init(Transform parent, bool night)
        {
            _root = new GameObject("Entities").transform;
            _root.SetParent(parent, false);
            _night = night;
            _debris = MakeBurst();
            _fireball = MakeFireball();
            _smokeBurst = MakeSmokeBurst();
        }

        public void Bind(LevelSim sim)
        {
            _sim = sim;
            // A checkpoint restart replaces the simulation: clear everything spawned by the old one.
            foreach (var kv in _zombies) Release(kv.Value);
            _zombies.Clear();
            _zv.Clear();
            foreach (var kv in _gangs) if (kv.Value != null) Destroy(kv.Value.gameObject);
            _gangs.Clear();
            _gangPrev.Clear();
            _zPrev.Clear();
            if (_boss != null) Destroy(_boss.gameObject);
            _boss = null;
            _bossUnit = null;
            foreach (var kv in _pickups) if (kv.Value != null) Destroy(kv.Value);
            _pickups.Clear();
            foreach (var kv in _hazards) if (kv.Value != null) Destroy(kv.Value);
            _hazards.Clear();
        }

        /// <summary>Snapshot of the gangs and the dead before a sim step, for interpolation.</summary>
        public void BeforeStep()
        {
            if (_sim == null) return;
            _zPrev.Clear();
            foreach (var z in _sim.Zombies.All) if (!z.Removed) _zPrev[z.Id] = (z.Position, z.Yaw);
            foreach (var u in _sim.Gangs.Units)
            {
                if (u.Removed) continue;
                var copy = new VehicleBody(u.Body.Spec) { Position = u.Body.Position, Yaw = u.Body.Yaw, Pitch = u.Body.Pitch };
                _gangPrev[u.Id] = (copy, _gangPrev.TryGetValue(u.Id, out var o) ? o.wreck : 0f);
            }
        }

        public void Render(float alpha, float dt)
        {
            if (_sim == null) return;
            RenderZombies(alpha, dt);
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

        private void Voice(Zombie z, ZView v, Vector3 pos)
        {
            var a = Audio.AudioDirector.Instance;
            if (a == null || _car == null || !z.Alive) return;
            float now = Time.time;
            if (v.VoiceAt == 0f) v.VoiceAt = now + Random.Range(0.5f, 6f);
            if (now < v.VoiceAt || now < _voiceFree) return;
            bool at = z.State == ZombieState.Attacking || z.State == ZombieState.Latched;
            bool coming = z.State == ZombieState.Chase;
            v.VoiceAt = now + (at ? Random.Range(1.4f, 2.8f) : coming ? Random.Range(2.5f, 5.5f) : Random.Range(5f, 10f));
            if (z.State == ZombieState.Staggered || (pos - _car.position).sqrMagnitude > VoiceRange * VoiceRange) return;
            bool snarl = at || (coming && z.Type == ZombieType.Runner);
            float pitch = z.Type == ZombieType.Brute ? 0.68f : z.Type == ZombieType.Bloater ? 0.82f
                        : z.Type == ZombieType.Runner ? 1.12f : 0.9f + (z.AnimSeed % 1f) * 0.22f;
            a.SfxAt(snarl ? Audio.SfxKind.ZombieSnarl : Audio.SfxKind.ZombieGroan, pos + Vector3.up * 1.5f, at ? 1f : 0.85f, pitch);
            _voiceFree = now + VoiceGap;
        }

        private void RenderZombies(float alpha, float dt)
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
                if (!_zv.TryGetValue(z.Id, out var v)) _zv[z.Id] = v = new ZView { State = z.State };
                if (v.State != z.State)
                {
                    v.FromRot = v.Rot;
                    v.FromLocal = _car != null ? _car.InverseTransformPoint(v.Pos) : v.Pos;
                    v.Since = 0f;
                    v.State = z.State;
                    if (z.State == ZombieState.Flung) v.AirTime = FlightTime(z);
                }
                else v.Since += dt;

                var tr = p.transform;
                // Drawn between the last two steps, as the cars are: drawn where the latest step put them, the dead moved
                // in whole steps while the car and the camera moved by each frame's time, so a thrown body stuttered, most
                // of all in slow motion (a step every fourth or fifth frame; owner, 11 Dec 2026: "It should be smooth and
                // realistic"). A jump of over 5 m in a step is a body put somewhere new, drawn there at once.
                Vector3 pos = Conv.V(z.Position);
                float yaw = z.Yaw * Mathf.Rad2Deg;
                if (_zPrev.TryGetValue(z.Id, out var was) && (z.Position - was.pos).LengthSquared() < 25f)
                {
                    pos = Vector3.Lerp(Conv.V(was.pos), pos, alpha);
                    yaw = Mathf.LerpAngle(was.yaw * Mathf.Rad2Deg, yaw, alpha);
                }
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                // Models with clips play them (the falls fall, the hit staggers); the rest are posed by code and
                // turned here to fake the same.
                SetClip(p, z, v);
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
                        // The body sinks out of sight in its last moment rather than vanishing.
                        if (z.Timer < SinkTime) pos.y -= (SinkTime - z.Timer) / SinkTime * 0.5f;
                        break;
                    case ZombieState.Latched:
                        RiderPose(z, p, ref pos, ref rot);
                        break;
                    case ZombieState.Staggered:
                        p.Pose = PuppetPose.Stand;
                        if (!clip) rot *= Quaternion.Euler(-14f, 0f, Mathf.Sin(Time.time * 20f) * 6f);
                        break;
                    case ZombieState.Attacking:
                        AttackPose(z, p);
                        break;
                    default:
                        p.Pose = z.Type == ZombieType.Runner && z.Velocity.LengthSquared() > 4f ? PuppetPose.Run
                               : z.Type == ZombieType.Bloater ? PuppetPose.Waddle
                               : z.Type == ZombieType.Brute ? PuppetPose.Stomp
                               : PuppetPose.Shamble;
                        p.Speed = z.Blinded ? 0.55f : 1f;
                        break;
                }

                // Ease into a new state from the last pose: a leap up on to the car, carried with it (its position on
                // the car eases, so a car doing 30 m/s doesn't leave it behind), or a turn into a fall.
                if (v.Drawn)
                {
                    if (z.State == ZombieState.Latched && _car != null && v.Since < LeapTime)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, v.Since / LeapTime);
                        Vector3 local = Vector3.Lerp(v.FromLocal, _car.InverseTransformPoint(pos), k);
                        pos = _car.TransformPoint(local) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.6f);
                        rot = Quaternion.Slerp(v.FromRot, rot, k);
                    }
                    else if (v.Since < TurnTime)
                    {
                        rot = Quaternion.Slerp(v.FromRot, rot, Mathf.SmoothStep(0f, 1f, v.Since / TurnTime));
                    }
                }
                v.Pos = pos;
                v.Rot = rot;
                v.Drawn = true;
                tr.SetPositionAndRotation(pos, rot);
                Voice(z, v, pos);
            }
            _scratch.Clear();
            foreach (var kv in _zombies) if (!_seen.Contains(kv.Key)) _scratch.Add(kv.Key);
            foreach (int id in _scratch) { Release(_zombies[id]); _zombies.Remove(id); _zv.Remove(id); }
        }

        private const float LeapTime = 0.3f;   // seconds for a runner's leap on to the car
        private const float TurnTime = 0.15f;  // seconds to turn into a new state's pose
        private const float SinkTime = 0.8f;   // the dead sink into the road over their last this-many seconds

        /// <summary>How long a thrown body is in the air (it leaves the ground as it's thrown).</summary>
        private static float FlightTime(Zombie z) => Mathf.Max(0.3f, 2f * z.FlingVelocity.Y / MathX.Gravity);

        /// <summary>
        /// One of the dead riding the car, laid on the car as drawn (with its pitch and roll), on the top of the body
        /// its manifest gives (owner, 29 Nov 2026: "the zombie reactions are not good"; a rider used to stand
        /// upright on the bonnet). On the bonnet or the boot it lies flat along the panel, head at the glass, clawing
        /// at it; at a door it hangs off the roof line, leaning in, its feet scrabbling at the road.
        /// </summary>
        private void RiderPose(Zombie z, CharacterPuppet p, ref Vector3 pos, ref Quaternion rot)
        {
            if (_car == null)
            {
                p.Pose = PuppetPose.Latched;
                return;
            }
            var spec = _sim.Player.Spec;
            float hl = spec.Length * 0.5f, hw = spec.Width * 0.5f;
            float hip = Mathf.Max(0.5f, p.HipHeight);
            float front = _deck != null ? _deck.Front : hl, back = _deck != null ? _deck.z0 : -hl;
            float jitter = (z.Id & 1) == 0 ? 0.08f : -0.08f;   // two riders never lie in exactly the same line
            Quaternion local;
            Vector3 root;
            if (z.LatchSlot == 0 || z.LatchSlot == 3)
            {
                bool hood = z.LatchSlot == 0;
                // Hips 1.05 m in from the end, the head 0.75 m on toward the glass, each just clear of the panel; a body
                // is longer than a bonnet, so its legs hang down over the nose (the pose bends them).
                float zHips = hood ? front - 1.05f : back + 1.05f;
                float zHead = zHips + (hood ? -0.75f : 0.75f);
                float yHips = Top(zHips, spec) + 0.14f, yHead = Top(zHead, spec) + 0.12f;
                float rise = Mathf.Clamp(Mathf.Atan2(yHead - yHips, 0.75f) * Mathf.Rad2Deg, -10f, 50f);
                local = Quaternion.Euler(0f, hood ? 180f : 0f, 0f) * Quaternion.Euler(90f - rise, 0f, 0f);
                root = new Vector3(jitter, yHips, zHips) - local * new Vector3(0f, hip, 0f);
                p.Pose = PuppetPose.Cling;
            }
            else
            {
                float side = z.LatchSlot == 1 ? -1f : 1f;
                float zs = z.LatchSlot == 1 ? 0.25f : -0.25f;
                // Facing the car, feet on the road, leaning in over the door (the roof is below its shoulders).
                local = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f) * Quaternion.Euler(24f, 0f, 0f);
                root = new Vector3(side * (hw + 0.45f), 0f, zs + jitter);
                p.Pose = PuppetPose.Hang;
                // Dragged along, its legs trail behind it: the car's backward, across the rider (+ to its right).
                Vector3 trail = Quaternion.Inverse(local) * Vector3.back;
                p.Drag = trail.x * Mathf.Clamp01(_sim.Player.Speed / 12f);
            }
            pos = _car.TransformPoint(root);
            rot = _car.rotation * local;
        }

        /// <summary>
        /// One of the dead beating on the car (owner, 30 Nov 2026: "the attacks are not realistic": they stood at it playing
        /// Meshy's scream, the only attack clip the infected have). Posed by code, each blow landing as the simulation's
        /// does: over a bonnet or boot it leans in deep and beats down on it, at a door it hammers the window and roof.
        /// Some swing both fists together (and every brute, down onto the roof, it being taller than the car); the rest
        /// take turns, one hand braced on the car while the other comes down. One with no place at the car (the places
        /// all taken) is pressed in behind the others and reaches over them.
        /// </summary>
        private void AttackPose(Zombie z, CharacterPuppet p)
        {
            p.Pose = PuppetPose.Pound;
            p.Phase = z.AttackPhase;
            bool brute = z.Type == ZombieType.Brute;
            var body = _sim.Player;
            var local = body.ToLocal(z.Pos2);   // the car's frame: x right, y forward
            float hl = body.Spec.HalfLength;
            p.Reach = brute ? 0.4f : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hl - 0.5f, hl + 0.1f, Mathf.Abs(local.Y)));
            p.Behind = z.Place < 0 && !brute;
            bool both = brute || (z.Id % 3) == 0;
            p.Lead = both ? 0 : ((z.Blows & 1) == 0 ? 1 : -1);
        }

        /// <summary>Height of the car's top <paramref name="z"/> metres along it, from its deck, or a guess from its size.</summary>
        private float Top(float z, VehicleSpec spec)
        {
            if (_deck != null)
            {
                float y = _deck.At(z);
                if (y > 0.2f) return y;
            }
            return spec.Height * 0.75f;
        }

        /// <summary>
        /// The clip for what one of the dead is doing: the slow walk for shamblers (and anyone dawdling), a walk for
        /// bloaters and brutes, a run for runners on the chase and a charging brute, the hit while staggered, the
        /// scream-and-lunge at the car while a brute attacks it, thrown through the air (and lying where it lands),
        /// or a brute's fall where it stood. Latched riders keep their posed grip. The speed follows their pace.
        /// </summary>
        private static void SetClip(CharacterPuppet p, Zombie z, ZView view)
        {
            float v = z.Velocity.Length();
            float slow = z.Blinded ? 0.55f : 1f;
            string clip;
            float speed = 1f;
            switch (z.State)
            {
                case ZombieState.Flung:
                    // The clip lies flat about 1 s after the blow: timed to touch down as the body does.
                    clip = "Thrown";
                    speed = Mathf.Clamp(1f / view.AirTime, 0.6f, 1.6f);
                    break;
                case ZombieState.Down: clip = z.Collapsed ? "Fall" : "Thrown"; break;
                case ZombieState.Latched: clip = null; break;
                case ZombieState.Staggered: clip = "Hit"; break;
                case ZombieState.Attacking: clip = null; break;   // posed: the blows (AttackPose), not the clip's scream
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
                else v.PoseRaw(Conv.V(u.Body.Position), u.Body.Yaw * Mathf.Rad2Deg, u.Body, dt, u.Body.Pitch * Mathf.Rad2Deg);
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
            _bossPrev = new VehicleBody(b.Body.Spec) { Position = b.Body.Position, Yaw = b.Body.Yaw, Pitch = b.Body.Pitch };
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
            else _boss.PoseRaw(Conv.V(b.Body.Position), b.Body.Yaw * Mathf.Rad2Deg, b.Body, dt, b.Body.Pitch * Mathf.Rad2Deg);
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
                    ring.GetComponent<Renderer>().sharedMaterial = ComicMaterials.FXGlow;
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
                        ComicMaterials.UseOil(go);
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
                        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                        ComicMaterials.UseEffect(go.GetComponent<ParticleSystemRenderer>(), ComicMaterials.FX, 0.6f);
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

        /// <summary>A world-space particle system under the entities, emitted by hand.</summary>
        private ParticleSystem MakeSystem(string name, Material mat, int max, float maxScreen)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            ComicMaterials.UseEffect(go.GetComponent<ParticleSystemRenderer>(), mat, maxScreen);   // (nothing near the camera fills the screen)
            return ps;
        }

        /// <summary>A fireball: flame (ComicMaterials.FlameTexture) swelling out from the blast, white-yellow at its
        /// heart going orange, then deep red and gone in under a second.</summary>
        private ParticleSystem MakeFireball()
        {
            var ps = MakeSystem("Fireball", ComicMaterials.FXAdditive, 300, 0.45f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 6f);
            main.gravityModifier = -0.25f;
            var shape = ps.shape;
            shape.radius = 0.8f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.92f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.15f), 0.3f),
                              new GradientColorKey(new Color(0.75f, 0.18f, 0.05f), 0.7f), new GradientColorKey(new Color(0.25f, 0.06f, 0.02f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }

        /// <summary>The smoke after a blast: dark billows (ComicMaterials.SmokeTexture) rolling up and spreading.</summary>
        private ParticleSystem MakeSmokeBurst()
        {
            var ps = MakeSystem("BlastSmoke", ComicMaterials.FX, 200, 0.6f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 2f);
            main.gravityModifier = -0.12f;
            var shape = ps.shape;
            shape.radius = 1f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            return ps;
        }

        /// <summary>An explosion (a raider wrecked, the war-rig's tanks and the war-rig itself): a fireball, its smoke and
        /// a spray of dark debris, all scaled by `size` (1: a car).</summary>
        public void Explode(Vector3 pos, float size)
        {
            if (_fireball == null) return;
            var fire = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = true, startSize = 0f };
            int n = Mathf.RoundToInt(16f * size);
            for (int i = 0; i < n; i++)
            {
                fire.startSize = Random.Range(1.2f, 2.6f) * Mathf.Sqrt(size);
                _fireball.Emit(fire, 1);
            }
            var smoke = new ParticleSystem.EmitParams { position = pos + Vector3.up * 0.8f, applyShapeToPosition = true,
                                                        startColor = new Color(0.16f, 0.15f, 0.14f, 0.75f) };
            for (int i = 0; i < Mathf.RoundToInt(10f * size); i++)
            {
                smoke.startSize = Random.Range(1.8f, 3.6f) * Mathf.Sqrt(size);
                _smokeBurst.Emit(smoke, 1);
            }
            Burst(pos, new Color(0.14f, 0.12f, 0.1f), Mathf.RoundToInt(24f * size));
        }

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
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);       // chips, not puffs
            ComicMaterials.UseEffect(go.GetComponent<ParticleSystemRenderer>(), ComicMaterials.FXChip, 0.05f);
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
