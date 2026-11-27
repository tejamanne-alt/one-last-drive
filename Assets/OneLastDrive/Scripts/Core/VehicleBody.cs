using System;
using System.Numerics;

namespace OneLastDrive.Core
{
    /// <summary>What a driver (player, AI or test bot) asks the car to do this tick.</summary>
    public struct DriveInput
    {
        public float Throttle;   // 0..1
        public float Brake;      // 0..1 (also reverse when slow)
        public float Steer;      // -1 left .. 1 right
        public bool Handbrake;
        public bool Boost;

        public static DriveInput Coast => default;
    }

    /// <summary>
    /// Arcade car physics on the road network: a bicycle model with weight, grip that can break
    /// into a handbrake drift, boost, and real airtime off ramps. Integrated by the simulation,
    /// not by Unity physics, so it plays identically in tests and on every platform.
    /// </summary>
    public sealed class VehicleBody
    {
        public VehicleSpec Spec;
        public Vector3 Position;          // y = height of the car's ground point
        public float Yaw;                 // radians
        public Vector2 Velocity;          // world xz, m/s
        public float YawRate;             // rad/s, positive = turning right
        public float VerticalVelocity;
        public bool Grounded = true;
        public float AirTime;
        public float LastLandingSpeed;
        public float Steer;               // smoothed -1..1
        public float Throttle;            // last applied, for audio
        public bool Drifting;
        public float DriftTime;
        public float SlipAngle;           // radians
        public bool Boosting;
        public Surface Surface;
        public TrackLocation Loc;

        // Per-tick modifiers fed in by the level (damage, upgrades, gum, latched zombies).
        public float AccelMul = 1f, TopSpeedMul = 1f, GripMul = 1f, SteerWobble, BoostMul = 1f, ExtraDrag;
        public float MassMul = 1f;

        // Loss of control.
        public float SpinTimer;           // PIT, oil: no control, yawing
        public float StallTimer;          // stopped dead (brute, hook)
        public float ControlLockTimer;    // hooked by the boss: no steering
        public float WallScrapeSpeed;     // set when grinding the corridor edge this tick

        private float _wobblePhase;
        private float _driftExitTimer;

        public VehicleBody(VehicleSpec spec) { Spec = spec; }

        public float Mass => Spec.Mass * MassMul;
        public float Inertia => Mass * (Spec.Length * Spec.Length + Spec.Width * Spec.Width) / 12f;
        public Vector2 Pos2 => new Vector2(Position.X, Position.Z);
        public Vector2 Forward => MathX.Forward(Yaw);
        public Vector2 Right => MathX.Right(Yaw);
        public float ForwardSpeed => Vector2.Dot(Velocity, Forward);
        public float LateralSpeed => Vector2.Dot(Velocity, Right);
        public float Speed => Velocity.Length();
        public float SpeedKmh => Speed * 3.6f;

        public Obb Box => new Obb(Pos2, Yaw, Spec.HalfWidth, Spec.HalfLength);

        /// <summary>Velocity of a world point on the body, including spin.</summary>
        public Vector2 PointVelocity(Vector2 worldPoint)
        {
            Vector2 r = worldPoint - Pos2;
            return Velocity + new Vector2(YawRate * r.Y, -YawRate * r.X);
        }

        public void ApplyImpulse(Vector2 impulse, Vector2 worldPoint)
        {
            Velocity += impulse / Mass;
            Vector2 r = worldPoint - Pos2;
            float torqueStd = MathX.Cross(r, impulse);
            YawRate -= torqueStd / Inertia;
        }

        public void PlaceOnTrack(TrackNetwork track, int path, float s, float d)
        {
            RoadPath p = track.Paths[path];
            RoadFrame f = p.Sample(s);
            Vector3 w = p.WorldAt(s, d);
            Position = w;
            Yaw = f.Yaw;
            Velocity = Vector2.Zero;
            YawRate = 0f;
            VerticalVelocity = 0f;
            Grounded = true;
            SpinTimer = StallTimer = ControlLockTimer = 0f;
            Loc = new TrackLocation { Path = path, S = s, D = d, Valid = true, MainS = p.MainSAt(s), Hint = p.IndexAt(s) };
            Position = new Vector3(w.X, track.GroundHeight(Pos2, Loc), w.Z);
        }

        public void Step(float dt, DriveInput input, TrackNetwork track)
        {
            WallScrapeSpeed = 0f;
            if (SpinTimer > 0f)
            {
                SpinTimer -= dt;
                input = new DriveInput { Brake = 0.25f };
                YawRate = MathX.Damp(YawRate, MathX.Sign(YawRate == 0 ? 1 : YawRate) * 4.5f, 2f, dt);
            }
            if (StallTimer > 0f)
            {
                StallTimer -= dt;
                input.Throttle *= 0.15f;
                input.Boost = false;
            }
            if (ControlLockTimer > 0f)
            {
                ControlLockTimer -= dt;
                input.Steer = 0f;
                input.Handbrake = false;
            }

            Throttle = input.Throttle;
            float targetSteer = MathX.Clamp(input.Steer, -1f, 1f);
            float rate = Spec.SteerRate * (MathX.Abs(targetSteer) < MathX.Abs(Steer) || targetSteer * Steer < 0f ? 1.8f : 1f);
            Steer = MathX.MoveTowards(Steer, targetSteer, rate * dt);
            if (SteerWobble > 0f)
            {
                _wobblePhase += dt * (3f + Speed * 0.1f);
                Steer += MathX.Sin(_wobblePhase) * SteerWobble * MathX.Clamp01(Speed / 20f);
            }

            Vector2 fwd = Forward, right = Right;
            float vf = Vector2.Dot(Velocity, fwd);
            float vr = Vector2.Dot(Velocity, right);
            Surface = track.SurfaceAt(Loc);

            if (Grounded)
            {
                float surfGrip = 1f, surfTop = 1f, surfDrag = 0f;
                if (Surface == Surface.Shoulder) { surfGrip = 0.88f; surfTop = 0.92f; surfDrag = Spec.OffroadDrag * 0.3f; }
                else if (Surface == Surface.Dirt) { surfGrip = 0.75f; surfTop = Spec.OffroadTopSpeed; surfDrag = Spec.OffroadDrag; }

                Boosting = input.Boost && input.Throttle > 0.1f;
                float top = Spec.TopSpeed * TopSpeedMul * surfTop * (Boosting ? 1f + (Spec.BoostTopSpeed - 1f) * BoostMul : 1f);

                // Longitudinal: engine, brakes, reverse, drag.
                if (input.Throttle > 0f && vf > -1f)
                {
                    float headroom = 1f - MathX.Pow(MathX.Clamp01(vf / MathX.Max(top, 1f)), 2.2f);
                    float a = Spec.Accel * AccelMul * input.Throttle * MathX.Max(0f, headroom);
                    if (Boosting) a += Spec.BoostAccel * BoostMul * MathX.Clamp01(1.15f - vf / MathX.Max(top, 1f));
                    vf += a * dt;
                }
                if (input.Brake > 0f)
                {
                    if (vf > 0.8f) vf = MathX.Max(0f, vf - Spec.Brake * input.Brake * dt);
                    else vf = MathX.Max(-Spec.ReverseSpeed, vf - Spec.Accel * 0.6f * input.Brake * dt);
                }
                else if (input.Throttle > 0f && vf < -0.5f)
                {
                    vf = MathX.Min(0f, vf + Spec.Brake * input.Throttle * dt); // throttle while rolling back brakes first
                }
                if (input.Handbrake) vf = MathX.MoveTowards(vf, 0f, 4.5f * dt);

                float rolling = 0.35f + (input.Throttle <= 0.01f ? 0.9f : 0f); // engine braking when off throttle
                float aero = 0.00045f * vf * vf;
                vf = MathX.MoveTowards(vf, 0f, (rolling + aero) * dt);
                vf -= vf * (surfDrag + ExtraDrag) * dt;
                if (Spec.RoughPenalty > 0f && Surface == Surface.Dirt) vf -= vf * 0.4f * Spec.RoughPenalty * dt;
                if (vf > top) vf = MathX.Damp(vf, top, 1.2f, dt);

                // Steering: bicycle model, with less lock at speed.
                float speedFrac = MathX.Clamp01(MathX.Abs(vf) / 55f);
                float steerScale = MathX.Lerp(1f, Spec.HighSpeedSteer, speedFrac);
                float steerAngle = Steer * Spec.SteerMaxDeg * MathX.Deg2Rad * steerScale;
                float desiredYawRate = vf * (float)Math.Tan(steerAngle) / Spec.Wheelbase;

                // Drift: the handbrake breaks rear grip; holding a big slip angle keeps it going.
                float slip = MathX.Atan2(vr, MathX.Max(3f, MathX.Abs(vf)));
                SlipAngle = slip;
                if (input.Handbrake && vf > 9f) { Drifting = true; _driftExitTimer = 0f; }
                if (Drifting)
                {
                    DriftTime += dt;
                    desiredYawRate *= Spec.DriftYawBoost;
                    if (input.Handbrake) desiredYawRate += Steer * 0.9f;
                    if (MathX.Abs(slip) < 0.1f && !input.Handbrake) _driftExitTimer += dt; else _driftExitTimer = 0f;
                    if (_driftExitTimer > 0.25f || vf < 6f) { Drifting = false; DriftTime = 0f; }
                }

                float yawResponse = Drifting ? 5f : 9f;
                YawRate = MathX.Damp(YawRate, desiredYawRate, yawResponse * surfGrip, dt);

                float grip = (Drifting ? Spec.DriftGrip : Spec.Grip) * GripMul * surfGrip;
                if (input.Handbrake) grip = MathX.Min(grip, Spec.DriftGrip * 0.8f);
                vr = MathX.Damp(vr, 0f, grip, dt);

                Velocity = fwd * vf + right * vr;
            }
            else
            {
                Boosting = false;
                AirTime += dt;
                YawRate = MathX.Damp(YawRate, Steer * 0.6f, 1.5f, dt); // a touch of air control
                Velocity *= 1f - 0.02f * dt;
            }

            // Integrate.
            Yaw = MathX.WrapAngle(Yaw + YawRate * dt);
            Vector2 p2 = Pos2 + Velocity * dt;
            Loc = track.Locate(p2, Loc);

            // Vertical: follow the ground, launch off crests and ramps, land with a thump.
            float ground = track.GroundHeight(p2, Loc);
            float y = Position.Y;
            if (Grounded)
            {
                float slopeVel = (ground - y) / dt;
                if (ground < y - 0.04f && VerticalVelocity > 1.2f)
                {
                    Grounded = false; // the road dropped away while we were rising: airtime
                    AirTime = 0f;
                    y += VerticalVelocity * dt;
                }
                else
                {
                    VerticalVelocity = MathX.Clamp(slopeVel, -20f, 20f);
                    y = ground;
                }
            }
            else
            {
                VerticalVelocity -= MathX.Gravity * dt;
                y += VerticalVelocity * dt;
                if (y <= ground)
                {
                    LastLandingSpeed = -VerticalVelocity;
                    y = ground;
                    VerticalVelocity = 0f;
                    Grounded = true;
                }
            }
            Position = new Vector3(p2.X, y, p2.Y);

            // The corridor edge: ditches, fences and rock walls push the car back.
            float pen = track.CorridorPenetration(p2, Loc, out Vector2 push);
            if (pen > 0f)
            {
                p2 += push * pen;
                Position = new Vector3(p2.X, Position.Y, p2.Y);
                float into = Vector2.Dot(Velocity, -push);
                if (into > 0f)
                {
                    Velocity += push * into * 1.25f;
                    WallScrapeSpeed = into;
                }
                Velocity *= 1f - MathX.Clamp01(1.5f * dt);
                YawRate *= 1f - MathX.Clamp01(3f * dt);
            }
        }

        /// <summary>Which zone of this car a world point is on (for damage routing and PIT checks).</summary>
        public HitZone ZoneOf(Vector2 worldPoint)
        {
            Vector2 r = worldPoint - Pos2;
            float lx = Vector2.Dot(r, Right) / MathX.Max(0.1f, Spec.HalfWidth);
            float lz = Vector2.Dot(r, Forward) / MathX.Max(0.1f, Spec.HalfLength);
            if (lz > 0.45f && MathX.Abs(lx) < 1.1f) return HitZone.Front;
            if (lz < -0.55f && MathX.Abs(lx) < 1.1f) return HitZone.Rear;
            return lx < 0f ? HitZone.Left : HitZone.Right;
        }

        /// <summary>Local coordinates (x right, z forward) of a world point, in metres.</summary>
        public Vector2 ToLocal(Vector2 worldPoint)
        {
            Vector2 r = worldPoint - Pos2;
            return new Vector2(Vector2.Dot(r, Right), Vector2.Dot(r, Forward));
        }

        public Vector2 ToWorld(Vector2 local) => Pos2 + Right * local.X + Forward * local.Y;
    }
}
