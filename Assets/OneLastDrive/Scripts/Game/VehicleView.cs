using System.Collections.Generic;
using OneLastDrive.Core;
using OneLastDrive.Game.Rendering;
using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Shows a simulated car: interpolated pose, rolling and steering wheels, a little visual
    /// suspension (pitch under braking, roll in turns), swap-in damaged panels, smoke and fire,
    /// headlights at night, bolted-on upgrades and the people inside.
    /// </summary>
    public sealed class VehicleView : MonoBehaviour
    {
        // Headlight strength, linear (SkyRig sets lights linear): 2.4 in the old gamma mode, the same light.
        private const float Headlight = 6.9f;
        private const float BeamAngle = 62f;     // the spot's cone, degrees across
        private const float BeamPitch = 6f;      // aimed this far down, degrees

        public VehicleSpec Spec { get; private set; }
        public Transform Body { get; private set; }       // the model, pitched and rolled
        public CharacterPuppet Driver, Passenger;

        private readonly List<Transform> _frontWheels = new List<Transform>();
        private readonly List<Transform> _wheels = new List<Transform>();
        private readonly List<Quaternion> _wheelRest = new List<Quaternion>();
        // A wheel's brake caliper (Caliper.FL...), where the model has one: it steers with its wheel but does not spin.
        private readonly List<(Transform caliper, Quaternion rest, bool front)> _calipers = new List<(Transform, Quaternion, bool)>();
        private float _wheelRadius = 0.36f;
        private float _spin;
        private Vector3 _prevPos;
        private Vector3 _accelSmooth;
        private float _slope;          // the road's slope the car is posed on, degrees, eased
        private float _pitch, _roll, _pitchVel, _rollVel;

        private readonly Dictionary<string, (Transform ok, Transform bad)> _swaps = new Dictionary<string, (Transform, Transform)>();
        private Transform _roof, _hook, _tankL, _tankR, _winch, _hood, _exhaust;
        private Transform _blade, _ripper;                  // a grader's
        private Vector3 _bladePos;
        private Quaternion _bladeRot, _ripperRot;
        private ParticleSystem _bladeDust, _spoil;
        private Light _headL, _headR;
        private ParticleSystem _smoke, _fire, _boost;
        private readonly List<GameObject> _upgradeObjects = new List<GameObject>();
        private Color _paint;
        private float _wreckDarken;

        public static VehicleView Create(VehicleSpec spec, Transform parent, Color paint)
        {
            var root = new GameObject("Vehicle_" + spec.Id);
            root.transform.SetParent(parent, false);
            var v = root.AddComponent<VehicleView>();
            v.Build(spec, paint);
            return v;
        }

        private void Build(VehicleSpec spec, Color paint)
        {
            Spec = spec;
            _paint = paint;
            var model = ModelLibrary.Spawn("cars", spec.Model, transform, new Vector3(spec.Width, spec.Height, spec.Length));
            Body = model.transform;
            ModelLibrary.Paint(model, paint, Color.white, Color.white);

            // The wheels hang from the car itself, not from the body: they follow the road's slope and the car's heading,
            // and only the shell squats and leans on its springs. As the body's children they went with it, pivoting on
            // the ground under the car's middle, so squat lifted the front wheels off the road and a drift's lean one
            // side's (owner, 2 Dec 2026: "the car seems lifted up in the front ... Even when the drifting is performed
            // the car is being lifted on one side"). A bike's lean is the whole bike's, so its wheels stay with it.
            bool bike = spec.Class == VehicleClass.GangBike;
            foreach (var n in new[] { "Wheel.FL", "Wheel.FR", "Wheel.RL", "Wheel.RR", "Wheel.RL2", "Wheel.RR2" })
            {
                var w = ModelLibrary.Find(Body, n);
                if (w == null) continue;
                if (!bike) w.SetParent(transform, true);
                _wheels.Add(w);
                _wheelRest.Add(w.localRotation);
                if (n == "Wheel.FL" || n == "Wheel.FR") _frontWheels.Add(w);
                var r = w.GetComponentInChildren<Renderer>();
                if (r != null && n == "Wheel.FL") _wheelRadius = Mathf.Max(0.2f, r.bounds.extents.y);
                var c = ModelLibrary.Find(Body, "Caliper." + n.Substring(6));
                if (c != null)
                {
                    if (!bike) c.SetParent(transform, true);
                    _calipers.Add((c, c.localRotation, n == "Wheel.FL" || n == "Wheel.FR"));
                }
            }
            foreach (var part in new[] { "Hood", "Windshield", "Door.L", "Door.R", "Bumper.F" })
            {
                var ok = ModelLibrary.Find(Body, part);
                var bad = ModelLibrary.Find(Body, part == "Windshield" ? "Windshield.Cracked" : part + ".Damaged");
                if (ok != null || bad != null) _swaps[part] = (ok, bad);
            }
            _roof = ModelLibrary.Find(Body, "Roof");
            _hook = ModelLibrary.Find(Body, "Hook");
            _tankL = ModelLibrary.Find(Body, "WeakPoint.TankL");
            _tankR = ModelLibrary.Find(Body, "WeakPoint.TankR");
            _winch = ModelLibrary.Find(Body, "WeakPoint.Winch");
            _blade = ModelLibrary.Find(Body, "Blade");
            _ripper = ModelLibrary.Find(Body, "Ripper");
            if (_blade != null) { _bladePos = _blade.localPosition; _bladeRot = _blade.localRotation; }
            if (_ripper != null) _ripperRot = _ripper.localRotation;
            _hood = ModelLibrary.Find(Body, "Attach.Hood") ?? Body;
            _exhaust = ModelLibrary.Find(Body, "Attach.Exhaust") ?? Body;
            _prevPos = transform.position;
        }

        public Transform Node(string name) => ModelLibrary.Find(Body, name);

        // ------------------------------------------------------------ people

        /// <summary>Seats Cal at the wheel and June beside or behind him.</summary>
        public void SeatHeroes(bool juneFront)
        {
            var driverSeat = Node("Attach.Seat.Driver");
            var passSeat = Node("Attach.Seat.Passenger");
            if (driverSeat != null)
            {
                Driver = CharacterPuppet.Build("cal", driverSeat);
                Seat(Driver);
                Driver.Pose = PuppetPose.Drive;
            }
            if (passSeat != null)
            {
                Passenger = CharacterPuppet.Build("june", passSeat);
                Seat(Passenger);
                if (!juneFront)
                {
                    // The back seat: behind the passenger seat, nearer the middle, at the same hip
                    // height Seat() set (dropping it put her feet on the seat and her head through the roof).
                    float hipY = Passenger.transform.localPosition.y;
                    Passenger.transform.localPosition = new Vector3(-passSeat.localPosition.x * 0.35f, hipY, -0.95f);
                }
                Passenger.Pose = PuppetPose.Passenger;
                Passenger.ShowProp(false);
            }
        }

        public void SeatRider(string model = "gang_rider")
        {
            var seat = Node("Attach.Seat.Driver");
            if (seat == null) return;
            Driver = CharacterPuppet.Build(model, seat);
            Seat(Driver);
            Driver.Pose = Spec.Class == VehicleClass.GangBike ? PuppetPose.Ride : PuppetPose.Drive;
            // A bike's handlebar grips and foot pegs: its rider's hands close on them and its feet rest on them.
            Driver.GripL = Node("Attach.Grip.L");
            Driver.GripR = Node("Attach.Grip.R");
            Driver.PegL = Node("Attach.Peg.L");
            Driver.PegR = Node("Attach.Peg.R");
        }

        private static void Seat(CharacterPuppet puppet)
        {
            // Seat nodes mark the hip point; characters have their origin at the feet.
            var t = puppet.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localPosition = -new Vector3(0f, puppet.HipHeight, 0f);
        }

        // ------------------------------------------------------------ upgrades

        /// <summary>
        /// Bolts the upgrades on, each at its Attach.* point. The door armour, the window bars and the windscreen guard
        /// are built for one car and sized to this one by its manifest's "fit", measured off the body at export
        /// (kit_lib.upgrade_fit): one size on every car ran the Stratos's plates from wheel to wheel and left its cage
        /// inside the roof (Unity check, 3 Dec 2026).
        /// </summary>
        public void SetUpgrades(IEnumerable<string> ids)
        {
            foreach (var go in _upgradeObjects) if (go != null) Destroy(go);
            _upgradeObjects.Clear();
            var fit = ModelLibrary.MetaOf("cars", Spec.Model).fit;
            foreach (var id in ids)
            {
                var u = UpgradeCatalog.Get(id);
                if (u == null || u.Model == null) continue;
                if (id == "armor_plates")
                {
                    Bolt("armor_plate_l", "Attach.ArmorL", fit?.armor);
                    Bolt("armor_plate_r", "Attach.ArmorR", fit?.armor);
                }
                else if (id == "cage_windows")
                {
                    // a frame over each side window, from the sill up the glass, leaning in with it (the left one is the
                    // model; the right one mirrors it), and the guard over the windscreen
                    var c = fit?.cage;
                    if (c != null && c.Length == 3 && c[2] > 0f)
                        foreach (float side in new[] { -1f, 1f })
                        {
                            var go = Bolt(u.Model, u.AttachNode, new[] { 0f, c[1], c[2] });
                            if (go == null) continue;
                            go.transform.localPosition = new Vector3(side * c[0] / 2f, 0f, 0f);
                            go.transform.localRotation = Quaternion.Euler(0f, 0f, side * fit.cage_lean);
                            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(-side, 1f, 1f));
                        }
                    var w = fit?.windshield;
                    if (w != null && w.Length == 3 && w[2] > 0f) Bolt("cage_windshield", "Attach.Windshield", w);
                }
                else Bolt(u.Model, u.AttachNode);
            }
        }

        /// <summary>
        /// An upgrade at <paramref name="node"/>, unturned; with <paramref name="size"/>, scaled axis by axis from the
        /// spans in its manifest to it (0 on either keeps that axis).
        /// </summary>
        private GameObject Bolt(string model, string node, float[] size = null)
        {
            var at = Node(node);
            if (at == null) return null;
            var go = ModelLibrary.Spawn("upgrades", model, at, new Vector3(0.5f, 0.4f, 0.5f));
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var spans = ModelLibrary.MetaOf("upgrades", model).spans;
            if (size != null && spans != null && size.Length == 3 && spans.Length == 3)
            {
                var s = Vector3.one;
                for (int i = 0; i < 3; i++)
                    if (size[i] > 0f && spans[i] > 0f) s[i] = size[i] / spans[i];
                go.transform.localScale = s;
            }
            ModelLibrary.Paint(go, new Color(0.55f, 0.55f, 0.58f), Color.white, Color.white);
            _upgradeObjects.Add(go);
            return go;
        }

        // ------------------------------------------------------------ per frame

        public void SetRoofDown(bool down)
        {
            if (_roof != null) _roof.gameObject.SetActive(!down);
        }

        /// <summary>Places the car from the simulation, interpolated between the last two steps.</summary>
        public void Pose(VehicleBody prev, VehicleBody cur, float alpha, float dt)
        {
            Vector3 p0 = Conv.V(prev.Position), p1 = Conv.V(cur.Position);
            Vector3 pos = Vector3.Lerp(p0, p1, alpha);
            float yaw = Mathf.LerpAngle(prev.Yaw * Mathf.Rad2Deg, cur.Yaw * Mathf.Rad2Deg, alpha);
            float pitch = Mathf.Lerp(prev.Pitch, cur.Pitch, alpha) * Mathf.Rad2Deg;
            PoseRaw(pos, yaw, cur, dt, pitch);
        }

        /// <param name="pitchDeg">The road's slope under the car, nose up positive (VehicleBody.Pitch).</param>
        public void PoseRaw(Vector3 pos, float yawDeg, VehicleBody body, float dt, float pitchDeg = 0f)
        {
            // In the air the whole car follows its arc, nose up rising and down falling, wheels and all: only the shell
            // tipped, so the wheels hung half a metre out of the arches at one end and sank into the other (owner,
            // 10 Dec 2026: "The tyres are going out of the banner when car jumping of the high road"). The slope eases in
            // (a landing onto a steeper or gentler road than the one it left, a crest's top).
            float air = body.Grounded ? 0f : Mathf.Clamp(body.VerticalVelocity * 1.5f, -12f, 12f);
            _slope = dt > 0f ? Mathf.Lerp(_slope, pitchDeg + air, 1f - Mathf.Exp(-14f * dt)) : pitchDeg + air;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(-_slope, yawDeg, 0f));
            if (dt <= 0f) return;

            // Visual suspension: spring the body toward the felt acceleration.
            Vector3 vel = (pos - _prevPos) / dt;
            _prevPos = pos;
            Vector3 localAccel = transform.InverseTransformDirection(vel - _lastVel) / dt;
            _lastVel = vel;
            _accelSmooth = Vector3.Lerp(_accelSmooth, localAccel, 1f - Mathf.Exp(-8f * dt));
            float massK = Mathf.Clamp(1600f / Mathf.Max(300f, Spec.Mass), 0.35f, 1.6f);
            // (Half what it was, 2.5 and 3 degrees: even with the wheels planted, 5 and 6 read as a car lifted; 2 Dec 2026.)
            float targetPitch = Mathf.Clamp(-_accelSmooth.z * 0.35f * massK, -2.5f, 2.5f);
            float targetRoll = Mathf.Clamp(_accelSmooth.x * 0.45f * massK, -3f, 3f);
            if (Spec.Class == VehicleClass.GangBike) targetRoll = Mathf.Clamp(-body.YawRate * body.Speed * 1.6f, -35f, 35f);
            Spring(ref _pitch, ref _pitchVel, targetPitch, dt);
            Spring(ref _roll, ref _rollVel, targetRoll, dt);
            float spin = body.SpinTimer > 0f ? Mathf.Sin(Time.time * 30f) * 1.5f : 0f;
            Body.localRotation = Quaternion.Euler(_pitch, 0f, _roll + spin);

            // Wheels.
            float fwd = body.ForwardSpeed;
            _spin += fwd / Mathf.Max(0.2f, _wheelRadius) * Mathf.Rad2Deg * dt;
            float steerDeg = body.Steer * Spec.SteerMaxDeg * Mathf.Lerp(1f, Spec.HighSpeedSteer, Mathf.Clamp01(Mathf.Abs(fwd) / 55f));
            for (int i = 0; i < _wheels.Count; i++)
            {
                var w = _wheels[i];
                bool front = _frontWheels.Contains(w);
                w.localRotation = (front ? Quaternion.Euler(0f, steerDeg, 0f) : Quaternion.identity) * _wheelRest[i] * Quaternion.Euler(_spin, 0f, 0f);
            }
            foreach (var (c, rest, front) in _calipers) c.localRotation = (front ? Quaternion.Euler(0f, steerDeg, 0f) : Quaternion.identity) * rest;

            // Boost flame.
            if (_boost != null)
            {
                var em = _boost.emission;
                em.enabled = body.Boosting;
            }
        }

        private Vector3 _lastVel;

        /// <summary>
        /// A blow on the body at a world point (a fist, a brute's slam): the body rocks away from it on its springs, so a
        /// crowd beating on the car sets it rocking. <paramref name="strength"/> 1 tips it about a degree.
        /// </summary>
        public void Knock(Vector3 at, float strength)
        {
            Vector3 l = transform.InverseTransformPoint(at);
            float side = Mathf.Abs(l.x) > Spec.Width * 0.3f ? Mathf.Sign(l.x) : 0f;
            float end = Mathf.Abs(l.z) > Spec.Length * 0.35f ? Mathf.Sign(l.z) : 0f;
            float k = strength * 24f * Mathf.Clamp(1600f / Mathf.Max(300f, Spec.Mass), 0.35f, 1.6f);
            _rollVel -= side * k;    // struck on the left, the left side dips
            _pitchVel += end * k;    // struck on the bonnet, the nose dips
            if (side == 0f && end == 0f) _pitchVel += k * 0.5f;
        }

        private static void Spring(ref float x, ref float v, float target, float dt)
        {
            const float k = 90f, d = 13f;
            v += ((target - x) * k - v * d) * dt;
            x += v * dt;
        }

        /// <summary>Damage shows on the model: dented panels, cracked glass, a smoking hood, fire.</summary>
        public void ShowDamage(CarDamage d)
        {
            Swap("Hood", d.DentFront > 0.4f || d.Engine < 0.45f);
            Swap("Bumper.F", d.DentFront > 0.2f);
            Swap("Windshield", d.Lights < 0.6f);
            Swap("Door.L", d.DentLeft > 0.3f || d.Armor < 0.25f);
            Swap("Door.R", d.DentRight > 0.3f || d.Armor < 0.25f);
            EnsureFx();
            SetEmit(_smoke, d.EngineSmoking ? Mathf.Lerp(18f, 4f, d.Engine / 0.4f) : 0f);
            if (_smoke != null)
            {
                var main = _smoke.main;
                main.startColor = d.EngineOnFire ? new Color(0.12f, 0.1f, 0.12f, 0.85f) : new Color(0.55f, 0.55f, 0.58f, 0.6f);
            }
            SetEmit(_fire, d.EngineOnFire ? 14f : 0f);
            if (_headL != null)
            {
                float k = d.LightReach;
                _headL.intensity = _headR.intensity = Headlight * k;
                _headL.range = _headR.range = 40f * k;
            }
        }

        private void Swap(string part, bool damaged)
        {
            if (!_swaps.TryGetValue(part, out var s)) return;
            if (s.ok != null) s.ok.gameObject.SetActive(!damaged || s.bad == null);
            if (s.bad != null) s.bad.gameObject.SetActive(damaged);
        }

        public void SetHeadlights(bool on, float rangeMul = 1f)
        {
            if (on && _headL == null)
            {
                _headL = MakeHeadlight("Attach.Headlight.L");
                _headR = MakeHeadlight("Attach.Headlight.R");
            }
            if (_headL != null) { _headL.enabled = on; _headR.enabled = on; _headL.range = _headR.range = 40f * rangeMul; }
        }

        private Light MakeHeadlight(string node)
        {
            var at = Node(node) ?? Body;
            var go = new GameObject("Headlight");
            go.transform.SetParent(at, false);
            go.transform.localRotation = Quaternion.Euler(BeamPitch, 0f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = BeamAngle;
            l.range = 40f;
            l.intensity = Headlight;
            l.cookie = LowBeam();
            l.color = new Color(1f, 0.93f, 0.78f);
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        // A dipped headlight's beam, as the spot's cookie (its alpha), shared by every headlight. A round spot lit all
        // it met alike, and Unity's falloff gives a car 5 m ahead five times the light of the road 20 m on: at night the
        // raiders ahead were lit cream, and a gang car's lamps behind washed the player's blue Coronet white up to its
        // seats (the owner, 14 Dec 2026: "the enemy cars tyres are also too bad"; their video at night, page 7). A real
        // low beam is cut off level with the lamp, with very little above it (the European rules allow 0.4 lux just
        // over the cut-off, and a good lamp is 30 lux or more at its brightest), so a car just ahead is lit below its
        // bumper line; and it is strongest just under the cut-off, toward the road far ahead, less down at the road close
        // in. Measured in degrees above level, the lamp aimed BeamPitch down. Above the cut-off it is half a percent: the
        // screen's gamma shows a little light as a lot, and at 1.5% the Unity check of 14 Dec 2026 saw a dome on a wall
        // 5.6 m ahead at a quarter to a third of the beam's brightness. Row 0 is the foot of the cone and column 0 the
        // car's left: a test cookie in Unity (14 Dec 2026) lit only the lower half of a wall when its rows 0-63 were on,
        // and a notch in its columns 0-31 fell on the left. Drawn the other way up, the beam lit everything above the
        // lamps and a gang car's lamps behind lit the player's boot and seats.
        private static Texture2D _lowBeam;
        private static Texture2D LowBeam()
        {
            if (_lowBeam != null) return _lowBeam;
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp, name = "LowBeam" };
            float tanHalf = Mathf.Tan(BeamAngle * 0.5f * Mathf.Deg2Rad);
            var px = new Color[n * n];
            for (int j = 0; j < n; j++)
            {
                float v = (j + 0.5f) / n * 2f - 1f;                                   // -1 to 1 up the cone (row 0 its foot)
                float up = Mathf.Atan(v * tanHalf) * Mathf.Rad2Deg - BeamPitch;
                float beam = Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(-1.5f, -12f, up));
                beam = Mathf.Lerp(beam, 0.005f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.5f, -0.3f, up)));
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n * 2f - 1f;
                    float rim = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, Mathf.Sqrt(u * u + v * v)));
                    px[j * n + i] = new Color(1f, 1f, 1f, beam * rim);
                }
            }
            t.SetPixels(px);
            t.Apply(false, true);
            return _lowBeam = t;
        }

        public void EnableBoostFlame()
        {
            if (_boost != null) return;
            _boost = MakeParticles("Boost", _exhaust, ComicMaterials.FXAdditive, new Color(1f, 0.55f, 0.15f, 0.9f), 0.25f, 0.18f, -6f);
            var em = _boost.emission;
            em.rateOverTime = 60f;
            em.enabled = false;
        }

        private void EnsureFx()
        {
            if (_smoke != null) return;
            _smoke = MakeParticles("Smoke", _hood, ComicMaterials.FX, new Color(0.5f, 0.5f, 0.55f, 0.6f), 1.6f, 0.6f, 2.2f);
            _fire = MakeParticles("Fire", _hood, ComicMaterials.FXAdditive, new Color(1f, 0.45f, 0.1f, 0.9f), 0.5f, 0.35f, 2.6f);
            SetEmit(_smoke, 0f);
            SetEmit(_fire, 0f);
        }

        private ParticleSystem MakeParticles(string name, Transform at, Material mat, Color color, float life, float size, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(at, false);
            go.transform.localRotation = speed < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = life;
            main.startSize = size;
            main.startSpeed = Mathf.Abs(speed);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);     // each puff its own way round
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.1f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            // (A quarter of the screen at most: smoke trailing past the chase camera never fills it.)
            ComicMaterials.UseEffect(ps.GetComponent<ParticleSystemRenderer>(), mat, 0.25f);
            return ps;
        }

        private static void SetEmit(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = rate;
            if (rate > 0f && !ps.isPlaying) ps.Play();
        }

        // ------------------------------------------------------------ gangs and the boss

        public void ShowWrecked(float t)
        {
            _wreckDarken = Mathf.Clamp01(t);
            // Painted parts darken through the paint; textured (Meshy) bodies through their texture tint.
            Color paint = Color.Lerp(_paint, new Color(0.12f, 0.1f, 0.1f), _wreckDarken * 0.8f);
            Color tint = Color.Lerp(Color.white, new Color(0.16f, 0.13f, 0.12f), _wreckDarken * 0.85f);
            ModelLibrary.Paint(Body.gameObject, paint, Color.white, Color.white, 1f - _wreckDarken, tint);
            foreach (var w in _wheels) if (!w.IsChildOf(Body)) ModelLibrary.Paint(w.gameObject, paint, Color.white, Color.white, 1f - _wreckDarken, tint);
            foreach (var (c, _, _) in _calipers) if (!c.IsChildOf(Body)) ModelLibrary.Paint(c.gameObject, paint, Color.white, Color.white, 1f - _wreckDarken, tint);
            EnsureFx();
            SetEmit(_smoke, 20f);
            SetEmit(_fire, 10f * (1f - _wreckDarken * 0.5f));
        }

        public void ShowBoss(BossUnit b)
        {
            if (_hook != null) _hook.localRotation = Quaternion.Euler(-35f * b.HookAngle - (b.HookDisabled ? 25f : 0f), 0f, 0f);
            WeakPoint(_tankL, b.TankL, b.Def.TankHp, b.LastHitTime);
            WeakPoint(_tankR, b.TankR, b.Def.TankHp, b.LastHitTime);
            WeakPoint(_winch, b.Winch, b.Def.WinchHp, b.LastHitTime);
            if (_blade != null || _ripper != null) GraderTools(b);
        }

        /// <summary>
        /// A grader's blade and ripper, as the sim swings them (BossSystem.GraderTools; owner, 3 Dec 2026: "the heavy
        /// vehicle's wheels, attacking parts are not functioning"): the blade slides 1 m out to the car's side and turns
        /// 20 degrees, its far end ahead, and drags up dust; the ripper swings down 12 degrees on its hinge, its claws
        /// down to the road, and throws the tarmac back. It only turns: dropped 18 cm as well, it pulled away from the
        /// frame and opened a black gap under the grille (Unity check, 3 Dec 2026); turned about the hinge, its seam
        /// with the frame moves 7 cm at most (Blender check, 4 Dec 2026).
        /// </summary>
        private void GraderTools(BossUnit b)
        {
            if (_blade != null)
            {
                _blade.localPosition = _bladePos + Vector3.right * b.Blade;
                _blade.localRotation = Quaternion.Euler(0f, -20f * b.Blade, 0f) * _bladeRot;
                // All along the blade's bottom edge (3.7 m across, level with its back), out to either side.
                if (_bladeDust == null) _bladeDust = Dust("BladeDust", _blade, _bladePos, _bladeRot, new Vector3(0f, 0.1f, 0.2f), 3.6f, 1.1f);
                SetEmit(_bladeDust, b.Defeated ? 0f : Mathf.Max(0f, Mathf.Abs(b.Blade) - 0.3f) * 110f);
            }
            if (_ripper != null)
            {
                _ripper.localRotation = Quaternion.Euler(-12f * b.Ripper, 0f, 0f) * _ripperRot;
                // Across the claws' tips. (The ripper only turns, so where it is now is where it rests.) A quarter less
                // than the blade's: at 1.6 m and 45 puffs a second it stood as a wall 2 m high behind the claws, over
                // the road the player sees while following the grader to whip its back wheels (Unity check, 4 Dec 2026).
                if (_spoil == null) _spoil = Dust("Spoil", _ripper, _ripper.localPosition, _ripperRot, new Vector3(0f, 0.15f, -4f), 1.6f, 1.2f);
                SetEmit(_spoil, b.Defeated ? 0f : Mathf.Max(0f, b.Ripper - 0.5f) * 70f);
            }
        }

        /// <summary>
        /// Road dust thrown up and back from a strip across a part: its middle given in the model's own space (+Z ahead)
        /// with the part at rest, and its width. It's simulated in the vehicle's own space, so the cloud stays with the
        /// part. Dropped on the road as the grader drove on at 18 m/s, the blade's dust fell 20 m behind within a second,
        /// thinned as it went, and while it was still thick it was inside the car the blade was ramming, so it never
        /// showed (Unity check, 4 Dec 2026). Pale and billowing up: mid brown, and thrown more back than up, it showed
        /// only as a faint haze under the drawbar and beside the rammed car, darker than the sunlit road (Unity check,
        /// 4 Dec 2026).
        /// </summary>
        private ParticleSystem Dust(string name, Transform part, Vector3 restPos, Quaternion restRot, Vector3 at, float width, float size)
        {
            var ps = MakeParticles(name, part, ComicMaterials.FX, new Color(0.82f, 0.74f, 0.6f, 1f), 1.2f, size, 4f);
            var unrest = Quaternion.Inverse(restRot);
            ps.transform.localPosition = unrest * (at - restPos);
            ps.transform.localRotation = unrest * Quaternion.LookRotation(new Vector3(0f, 0.8f, -1f));
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Custom;
            main.customSimulationSpace = transform;     // the vehicle: it moves and turns with it, not with the shell's lean
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 0.1f, 0.2f);
            shape.randomDirectionAmount = 0.3f;
            SetEmit(ps, 0f);
            return ps;
        }

        private readonly Dictionary<Transform, ParticleSystem> _weakFire = new Dictionary<Transform, ParticleSystem>();

        private void WeakPoint(Transform t, float hp, float max, float lastHit)
        {
            if (t == null) return;
            var r = t.GetComponentInChildren<MeshRenderer>();     // the part's mesh, not the fire burning on it
            float k = Mathf.Clamp01(hp / max);
            // Atlas-coloured weak points go from yellow to burnt; textured ones keep their paint job and redden.
            if (r != null) ComicMaterials.Apply(r, Color.Lerp(new Color(0.15f, 0.12f, 0.1f), new Color(0.95f, 0.75f, 0.2f), k), Color.white, Color.white, 1f,
                                                Color.Lerp(new Color(0.35f, 0.12f, 0.08f), Color.white, k));
            if (hp <= 0f && !_weakFire.ContainsKey(t))
            {
                var fire = MakeParticles("WeakFire", t, ComicMaterials.FXAdditive, new Color(1f, 0.5f, 0.1f, 0.9f), 0.7f, 0.6f, 3f);
                SetEmit(fire, 25f);
                _weakFire[t] = fire;
                t.localScale = new Vector3(1f, 0.6f, 1f);
            }
        }
    }
}
