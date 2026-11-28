using System.Collections.Generic;
using UnityEngine;

namespace OneLastDrive.Game
{
    public enum PuppetPose
    {
        Stand, Drive, Passenger, PassengerPoint, PassengerSketch, PassengerSleep, LookUp,
        Shamble, Run, Waddle, Stomp, Latched, Flung, Down, Ride, Cheer,
        Cling,   // lying face down on a panel (the root is laid flat by the caller), clawing at the glass ahead
        Hang,    // hanging off a car's door, leaning in (the caller leans the root), hands over the roof line
    }

    /// <summary>
    /// A character posed procedurally. Poses update "on twos" (12 fps) for the hand-made look while the car and
    /// camera run at full frame rate. Two kinds of model take the same poses:
    /// <list type="bullet">
    /// <item>segmented puppets (Torso, Head, Arm.L/R, Leg.L/R from the Blender build): each part turns at its joint;</item>
    /// <item>skinned humanoids (the Meshy models: Hips, Head, LeftUpperArm, LeftUpperLeg...): the same turns go to
    /// the bones, measured from a rest pose with the arms hanging down like the puppet's, and the knees bend so a
    /// raised thigh sits instead of sticking its leg out straight.</item>
    /// </list>
    /// Models that carry clips (the infected: WalkSlow, Walk, Run, Hit, Thrown, Fall, Attack, from Meshy) play
    /// them instead while <see cref="Clip"/> names one, stepped on twos like the poses and cross-faded on a change;
    /// with no clip named, the poses take the bones back.
    /// </summary>
    public sealed class CharacterPuppet : MonoBehaviour
    {
        public const float OnTwos = 12f;

        public PuppetPose Pose = PuppetPose.Stand;
        public float Seed;
        public float Speed = 1f;      // animation speed multiplier
        public Vector3 LookTarget;    // world point for the head, when HasLook
        public bool HasLook;

        private Transform _torso, _head, _armL, _armR, _legL, _legR, _prop;
        private Vector3 _torsoRest;

        // Skinned humanoids: bones, and each one's rest rotation relative to this root (arms hanging down).
        private bool _skinned;
        private Transform _hips, _shinL, _shinR;
        private Quaternion _rHips, _rHead, _rArmL, _rArmR, _rLegL, _rLegR, _rShinL, _rShinR;
        private Vector3 _hipsRest;
        // Seated in a low car: shins angled well forward into the footwell and the back reclined a little, so the feet
        // stay above the floor and the head under the roof (a straight-down shin put the feet through the floor).
        private const float ShinForward = 72f;   // seated shin angle off vertical, degrees
        private const float SeatRecline = 14f;   // seated lean back, degrees
        private const float SeatedThigh = 70f;   // a thigh this far forward means sitting
        private int _lastFrame = -1;
        private float _time;

        /// <summary>The clip to play (see the class notes), or null to pose by code.</summary>
        public string Clip;
        public float ClipSpeed = 1f;
        private Animation _anim;
        private readonly Dictionary<string, AnimationState> _clips = new Dictionary<string, AnimationState>();
        private string _clip, _prevClip;
        private float _clipTime, _prevTime, _blend = 1f;
        private const float ClipFade = 0.18f;   // seconds to cross-fade between clips

        public float ArmClear = 7f;   // skinned: degrees out from straight down that the arms hang (manifest arm_clear)

        public static CharacterPuppet Build(string model, Transform parent)
        {
            var meta = ModelLibrary.MetaOf("characters", model);
            float h = meta.height > 0.1f ? meta.height : (model == "zombie_brute" ? 2.6f : (model == "june" ? 1.4f : 1.8f));
            var go = ModelLibrary.Spawn("characters", model, parent, new Vector3(0.6f, h, 0.4f));
            var p = go.AddComponent<CharacterPuppet>();
            p.ArmClear = meta.arm_clear;
            p.Bind();
            return p;
        }

        public void Bind()
        {
            var t = transform;
            _torso = ModelLibrary.Find(t, "Torso");
            _head = ModelLibrary.Find(t, "Head");
            _armL = ModelLibrary.Find(t, "Arm.L");
            _armR = ModelLibrary.Find(t, "Arm.R");
            _legL = ModelLibrary.Find(t, "Leg.L");
            _legR = ModelLibrary.Find(t, "Leg.R");
            _prop = ModelLibrary.Find(t, "Prop.Sketchbook");
            if (_torso == null) BindSkinned(t);
            BindClips();
            if (_torso != null)
            {
                // Parts arrive flat under the root; hang head and arms off the torso so a lean carries them.
                if (_head != null) _head.SetParent(_torso, true);
                if (_armL != null) _armL.SetParent(_torso, true);
                if (_armR != null) _armR.SetParent(_torso, true);
                if (_prop != null && _armR != null) _prop.SetParent(_armR, true);
                _torsoRest = _torso.localPosition;
            }
            Seed = Random.value * 10f;
        }

        private void BindSkinned(Transform t)
        {
            _hips = ModelLibrary.Find(t, "Hips");
            if (_hips == null) return;
            _skinned = true;
            _head = ModelLibrary.Find(t, "Head");
            _armL = ModelLibrary.Find(t, "LeftUpperArm");
            _armR = ModelLibrary.Find(t, "RightUpperArm");
            _legL = ModelLibrary.Find(t, "LeftUpperLeg");
            _legR = ModelLibrary.Find(t, "RightUpperLeg");
            _shinL = ModelLibrary.Find(t, "LeftLowerLeg");
            _shinR = ModelLibrary.Find(t, "RightLowerLeg");
            _rHips = Rest(_hips);
            _rHead = Rest(_head);
            _rLegL = Rest(_legL);
            _rLegR = Rest(_legR);
            _rShinL = Rest(_shinL);
            _rShinR = Rest(_shinR);
            _rArmL = HangDown(_armL, ModelLibrary.Find(t, "LeftLowerArm"));
            _rArmR = HangDown(_armR, ModelLibrary.Find(t, "RightLowerArm"));
            _hipsRest = _hips.localPosition;
        }

        /// <summary>The model's clips by their short name ("Armature|Walk" plays as "Walk"); none for most models.</summary>
        private void BindClips()
        {
            _anim = GetComponentInChildren<Animation>();
            if (_anim == null) return;
            _anim.playAutomatically = false;
            _anim.cullingType = AnimationCullingType.BasedOnRenderers;   // off screen, no work
            foreach (AnimationState st in _anim)
            {
                string n = st.name;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                bool loop = n != "Hit" && n != "Thrown" && n != "Fall";
                st.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
                st.speed = 0f;      // time is set here, on twos
                st.weight = 0f;
                st.enabled = false;
                _clips[n] = st;
            }
            _anim.Stop();
            if (_clips.Count == 0) _anim = null;
        }

        public bool HasClip(string name) => name != null && _clips.ContainsKey(name);

        /// <summary>Forget the clip in play (a pooled character taking a new part starts clean, with no fade).</summary>
        public void ResetClips()
        {
            if (_anim != null) _anim.Stop();
            _clip = _prevClip = null;
            Clip = null;
            _lastFrame = -1;
        }

        /// <summary>
        /// Runs the named clip, stepped on twos; returns false when the poses should have the bones instead.
        /// Loops start at a point set by <see cref="Seed"/>, so a crowd doesn't walk in step.
        /// </summary>
        private bool UpdateClips(float dt)
        {
            if (_anim == null) return false;
            string want = HasClip(Clip) ? Clip : null;
            if (want == null)
            {
                if (_clip != null) ResetClips();
                return false;
            }
            if (want != _clip)
            {
                _prevClip = _clip;
                _prevTime = _clipTime;
                _blend = _clip == null ? 1f : 0f;
                _clip = want;
                var st = _clips[want];
                _clipTime = st.wrapMode == WrapMode.Loop ? Mathf.Repeat(Seed * 0.37f, 1f) * st.length : 0f;
            }
            _clipTime += dt * ClipSpeed;
            _prevTime += dt * ClipSpeed;
            _blend = Mathf.MoveTowards(_blend, 1f, dt / ClipFade);
            if (_blend >= 1f) _prevClip = null;
            float w = Mathf.Floor(_blend * 4f) / 4f;
            foreach (var kv in _clips)
            {
                var st = kv.Value;
                if (kv.Key == _clip) Step(st, _clipTime, _prevClip == null ? 1f : Mathf.Max(0.25f, w));
                else if (kv.Key == _prevClip) Step(st, _prevTime, 1f - Mathf.Max(0.25f, w));
                else if (st.enabled) { st.enabled = false; st.weight = 0f; }
            }
            return true;
        }

        private static void Step(AnimationState st, float t, float weight)
        {
            t = Mathf.Floor(t * OnTwos) / OnTwos;
            st.enabled = true;
            st.weight = weight;
            st.time = st.wrapMode == WrapMode.Loop ? Mathf.Repeat(t, st.length) : Mathf.Min(t, st.length);
        }

        private Quaternion Rest(Transform bone) => bone == null ? Quaternion.identity : Quaternion.Inverse(transform.rotation) * bone.rotation;

        /// <summary>
        /// Meshy rigs stand in a relaxed A-pose; the poses assume arms hanging down, ArmClear degrees out so the
        /// hands clear the body (a few degrees for most; wide round the bloater's belly and the brute's bulk).
        /// The rest rotation that turns the upper arm that way.
        /// </summary>
        private Quaternion HangDown(Transform upper, Transform lower)
        {
            if (upper == null) return Quaternion.identity;
            if (lower == null) return Rest(upper);
            var inv = Quaternion.Inverse(transform.rotation);
            Vector3 dir = inv * (lower.position - upper.position);
            float side = Mathf.Sign(transform.InverseTransformPoint(upper.position).x);
            float a = Mathf.Clamp(ArmClear, 0f, 60f) * Mathf.Deg2Rad;
            Vector3 down = new Vector3(side * Mathf.Sin(a), -Mathf.Cos(a), 0f);
            return Quaternion.FromToRotation(dir, down) * Rest(upper);
        }

        /// <summary>Hip height above the model's feet, at rest: where a seat node puts the character.</summary>
        public float HipHeight
        {
            get
            {
                var hip = _skinned ? _hips : _torso;
                return hip != null ? transform.InverseTransformPoint(hip.position).y : 0f;
            }
        }

        public bool HasProp => _prop != null;

        public void ShowProp(bool on)
        {
            if (_prop != null) _prop.gameObject.SetActive(on);
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime * Speed;
            if (UpdateClips(Time.deltaTime)) return;
            int frame = Mathf.FloorToInt(_time * OnTwos);
            if (frame == _lastFrame) return;
            _lastFrame = frame;
            Apply(frame / OnTwos + Seed);
        }

        /// <summary>Forces the pose to update now (used when snapping a cutscene panel).</summary>
        public void Refresh() { _lastFrame = -1; Apply(_time + Seed); }

        private static Quaternion X(float deg) => Quaternion.Euler(deg, 0f, 0f);
        private static Quaternion XYZ(float x, float y, float z) => Quaternion.Euler(x, y, z);

        private void Set(Transform t, Quaternion q) { if (t != null) t.localRotation = q; }

        private void Apply(float t)
        {
            float s = Mathf.Sin(t * 6.3f), c = Mathf.Cos(t * 6.3f);
            Vector3 torsoOff = Vector3.zero;
            Quaternion torso = Quaternion.identity, head = Quaternion.identity;
            Quaternion armL = Quaternion.identity, armR = Quaternion.identity, legL = Quaternion.identity, legR = Quaternion.identity;

            switch (Pose)
            {
                case PuppetPose.Drive:
                    legL = X(-85f); legR = X(-80f);
                    armL = XYZ(-62f + s * 2f, 0f, 8f); armR = XYZ(-64f - s * 2f, 0f, -8f);
                    head = X(4f + Mathf.Sin(t * 1.3f) * 2f);
                    break;
                case PuppetPose.Passenger:
                    legL = X(-82f); legR = X(-86f);
                    armL = XYZ(-25f, 0f, 6f); armR = XYZ(-30f, 0f, -6f);
                    head = XYZ(Mathf.Sin(t * 0.7f) * 4f, Mathf.Sin(t * 0.4f) * 20f, 0f);
                    break;
                case PuppetPose.PassengerSketch:
                    legL = X(-82f); legR = X(-86f);
                    armL = XYZ(-55f, 0f, 14f); armR = XYZ(-60f + Mathf.Sin(t * 9f) * 6f, 0f, -18f);
                    head = X(22f);
                    break;
                case PuppetPose.PassengerPoint:
                    legL = X(-82f); legR = X(-86f);
                    armL = XYZ(-30f, 0f, 6f); armR = XYZ(-150f + s * 6f, 0f, -10f);
                    head = X(-6f);
                    torsoOff = new Vector3(0f, 0.03f * Mathf.Abs(s), 0f);
                    break;
                case PuppetPose.PassengerSleep:
                    legL = X(-82f); legR = X(-84f);
                    armL = XYZ(-35f, 0f, 20f); armR = XYZ(-35f, 0f, -20f);
                    head = XYZ(18f, 0f, 24f);
                    torso = XYZ(0f, 0f, 6f);
                    break;
                case PuppetPose.LookUp:
                    legL = X(-82f); legR = X(-86f);
                    armL = XYZ(-20f, 0f, 10f); armR = XYZ(-140f + s * 4f, 0f, -10f);
                    head = X(-38f);
                    torso = X(-8f);
                    break;
                case PuppetPose.Cheer:
                    legL = X(-82f); legR = X(-86f);
                    armL = XYZ(-170f + s * 10f, 0f, 20f); armR = XYZ(-170f - s * 10f, 0f, -20f);
                    head = X(-10f);
                    torsoOff = new Vector3(0f, 0.05f * Mathf.Abs(s), 0f);
                    break;
                case PuppetPose.Ride:
                    legL = XYZ(-60f, 0f, 12f); legR = XYZ(-60f, 0f, -12f);
                    armL = XYZ(-70f, 0f, 18f); armR = XYZ(-70f, 0f, -18f);
                    torso = X(14f);
                    head = X(-10f);
                    break;
                case PuppetPose.Shamble:
                    torso = XYZ(18f, 0f, s * 5f);
                    head = XYZ(10f + c * 6f, 0f, 14f);
                    armL = XYZ(-78f + s * 10f, 0f, 6f); armR = XYZ(-70f - s * 12f, 0f, -6f);
                    legL = X(s * 22f); legR = X(-s * 22f);
                    torsoOff = new Vector3(0f, 0.04f * Mathf.Abs(s), 0f);
                    break;
                case PuppetPose.Run:
                {
                    float rs = Mathf.Sin(t * 14f);
                    torso = X(26f);
                    head = X(-12f);
                    armL = X(-rs * 55f - 20f); armR = X(rs * 55f - 20f);
                    legL = X(rs * 48f); legR = X(-rs * 48f);
                    torsoOff = new Vector3(0f, 0.07f * Mathf.Abs(rs), 0f);
                    break;
                }
                case PuppetPose.Waddle:
                    torso = XYZ(0f, 0f, s * 9f);
                    head = XYZ(6f, 0f, -s * 6f);
                    armL = XYZ(-30f, 0f, 40f + s * 6f); armR = XYZ(-30f, 0f, -40f - s * 6f);
                    legL = XYZ(s * 12f, 0f, 8f); legR = XYZ(-s * 12f, 0f, -8f);
                    break;
                case PuppetPose.Stomp:
                {
                    float st = Mathf.Sin(t * 4.2f);
                    torso = XYZ(22f, st * 8f, 0f);
                    head = X(8f);
                    armL = XYZ(-40f + st * 30f, 0f, 14f); armR = XYZ(-40f - st * 30f, 0f, -14f);
                    legL = X(st * 26f); legR = X(-st * 26f);
                    torsoOff = new Vector3(0f, 0.06f * Mathf.Abs(st), 0f);
                    break;
                }
                case PuppetPose.Latched:
                    torso = X(-50f);
                    head = X(20f + s * 8f);
                    armL = XYZ(-160f + s * 12f, 0f, 18f); armR = XYZ(-160f - s * 12f, 0f, -18f);
                    legL = X(30f + c * 25f); legR = X(30f - c * 25f);
                    break;
                case PuppetPose.Cling:
                {
                    // Body frame: "up" runs along the panel to the glass. Arms reach past the head and claw at it in
                    // turn, the head is lifted to look in, the back arches and the legs kick for a hold.
                    float claw = t * 8.5f;
                    armL = XYZ(-168f + Mathf.Sin(claw) * 20f, 0f, 30f + Mathf.Cos(claw) * 6f);
                    armR = XYZ(-168f + Mathf.Sin(claw + 2.2f) * 20f, 0f, -30f - Mathf.Cos(claw + 2.2f) * 6f);
                    head = X(-52f + Mathf.Sin(t * 3.1f) * 6f);
                    torso = XYZ(-10f, 0f, Mathf.Sin(t * 2.3f) * 4f);
                    // Thighs swung toward the face, which is down: the legs hang over the end of the car, kicking.
                    legL = XYZ(-48f + Mathf.Sin(t * 5.3f) * 12f, 0f, 9f);
                    legR = XYZ(-48f - Mathf.Sin(t * 4.7f) * 12f, 0f, -9f);
                    break;
                }
                case PuppetPose.Hang:
                {
                    // Hands up over the roof line, one gripping, one clawing; feet scrabbling at the road.
                    float claw = t * 7.5f;
                    armL = XYZ(-128f + Mathf.Sin(claw) * 16f, 0f, 14f);
                    armR = XYZ(-138f + Mathf.Sin(claw + 2.6f) * 6f, 0f, -14f);
                    head = X(-14f + Mathf.Sin(t * 2.7f) * 5f);
                    torso = XYZ(4f, 0f, Mathf.Sin(t * 3.3f) * 5f);
                    legL = X(18f + Mathf.Sin(t * 9f) * 22f);
                    legR = X(18f - Mathf.Sin(t * 9f) * 22f);
                    break;
                }
                case PuppetPose.Flung:
                {
                    float f = t * 3f;
                    armL = XYZ(-120f + Mathf.Sin(f * 2.1f) * 60f, 0f, 60f); armR = XYZ(-110f + Mathf.Sin(f * 1.7f) * 60f, 0f, -60f);
                    legL = X(-40f + Mathf.Sin(f * 2.6f) * 40f); legR = X(-20f + Mathf.Sin(f * 2.2f) * 40f);
                    head = X(-30f);
                    break;
                }
                case PuppetPose.Down:
                    armL = XYZ(-170f, 0f, 30f); armR = XYZ(-20f, 0f, -40f);
                    legL = XYZ(0f, 0f, 12f); legR = XYZ(10f, 0f, -8f);
                    head = XYZ(0f, 40f, 0f);
                    break;
                default:
                    head = XYZ(Mathf.Sin(t * 0.8f) * 3f, Mathf.Sin(t * 0.5f) * 10f, 0f);
                    armL = XYZ(s * 3f, 0f, 4f); armR = XYZ(-s * 3f, 0f, -4f);
                    break;
            }

            if (HasLook && _head != null)
            {
                Vector3 to = transform.InverseTransformPoint(LookTarget) - transform.InverseTransformPoint(_head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -70f, 70f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -50f, 30f);
                head = Quaternion.Euler(pitch, yaw, 0f);
            }

            if (_skinned)
            {
                ApplySkinned(torso, head, armL, armR, legL, legR, torsoOff);
                return;
            }
            Set(_torso, torso); Set(_head, head);
            Set(_armL, armL); Set(_armR, armR); Set(_legL, legL); Set(_legR, legR);
            if (_torso != null) _torso.localPosition = _torsoRest + torsoOff;
        }

        /// <summary>The puppet's turns on the bones: torso at the hips; head and arms ride the torso; legs from the root.</summary>
        private void ApplySkinned(Quaternion torso, Quaternion head, Quaternion armL, Quaternion armR, Quaternion legL, Quaternion legR, Vector3 torsoOff)
        {
            Quaternion root = transform.rotation;
            if (Forward(legL) > SeatedThigh && Forward(legR) > SeatedThigh) torso = torso * Quaternion.Euler(-SeatRecline, 0f, 0f);
            _hips.rotation = root * torso * _rHips;
            var parent = _hips.parent;
            _hips.localPosition = _hipsRest + (parent != null ? parent.InverseTransformVector(transform.TransformVector(torsoOff)) : torsoOff);
            if (_head != null) _head.rotation = root * torso * head * _rHead;
            if (_armL != null) _armL.rotation = root * torso * armL * _rArmL;
            if (_armR != null) _armR.rotation = root * torso * armR * _rArmR;
            Leg(_legL, _shinL, legL, _rLegL, _rShinL, root);
            Leg(_legR, _shinR, legR, _rLegR, _rShinR, root);
        }

        /// <summary>How far a pose swings a leg forward of hanging straight down, degrees.</summary>
        private static float Forward(Quaternion q)
        {
            Vector3 v = q * Vector3.down;
            return Mathf.Atan2(v.z, -v.y) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// A thigh swung forward bends its knee so seated legs sit like a driver's: the shin angled forward and down into
        /// the footwell, ShinForward degrees off vertical. Straight down would push the feet through the car's floor.
        /// </summary>
        private static void Leg(Transform thigh, Transform shin, Quaternion q, Quaternion restThigh, Quaternion restShin, Quaternion root)
        {
            if (thigh == null) return;
            thigh.rotation = root * q * restThigh;
            if (shin == null) return;
            float bend = Mathf.Clamp(Forward(q) - ShinForward, 0f, 95f);
            shin.rotation = root * q * Quaternion.Euler(bend, 0f, 0f) * restShin;
        }
    }
}
