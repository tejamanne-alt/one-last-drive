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
        Pound,   // standing at a car beating on it, each blow landing as Phase comes round to 1
    }

    /// <summary>
    /// A character posed procedurally, every frame. (Poses and clips were stepped "on twos", 12 fps, for a hand-drawn
    /// look; at full rate they move like filmed people, owner 29 Nov 2026: "cinema realistic with a comic tone".)
    /// Two kinds of model take the same poses:
    /// <list type="bullet">
    /// <item>segmented puppets (Torso, Head, Arm.L/R, Leg.L/R from the Blender build): each part turns at its joint;</item>
    /// <item>skinned humanoids (the Meshy models: Hips, Head, LeftUpperArm, LeftUpperLeg...): the same turns go to
    /// the bones, measured from a rest pose with the arms hanging down like the puppet's, and the knees bend so a
    /// raised thigh sits instead of sticking its leg out straight.</item>
    /// </list>
    /// Models that carry clips (the infected: WalkSlow, Walk, Run, Hit, Thrown, Fall, Attack, from Meshy) play
    /// them instead while <see cref="Clip"/> names one, cross-faded on a change;
    /// with no clip named, the poses take the bones back.
    /// </summary>
    public sealed class CharacterPuppet : MonoBehaviour
    {
        public PuppetPose Pose = PuppetPose.Stand;
        public float Seed;
        public float Speed = 1f;      // animation speed multiplier
        public Vector3 LookTarget;    // world point for the head, when HasLook
        public bool HasLook;
        /// <summary>Pound: how far through the swing to the next blow, 0 just after one lands to 1 as the next lands.</summary>
        public float Phase;
        /// <summary>Pound: how high what it beats on stands, 0 a bonnet or boot lid at its hips, 1 a roof or window at its chest.</summary>
        public float Reach = 1f;
        /// <summary>Pound: the arm that swings, -1 the left, 1 the right (the other hand braced on the car), 0 both together.</summary>
        public int Lead;
        /// <summary>Pound: pressed in behind the ones at the car, reaching over them.</summary>
        public bool Behind;
        /// <summary>Hang: how hard its legs trail, dragged along by the car, -1 to 1 (to its left to its right).</summary>
        public float Drag;
        /// <summary>The hand that holds something modelled in it (manifest "holds": the attendant's fuel nozzle), -1 the left, 1 the right, 0 none: that arm stays low, or the hose stretches across the frame.</summary>
        public int Holds;
        /// <summary>
        /// Ride: the bike's handlebar grips and foot pegs (its Attach.Grip.L/R and Attach.Peg.L/R). The hands close on the
        /// grips, the rider leaning forward as far as it needs to reach them, and the balls of the feet rest on the pegs
        /// (owner, 3 Dec 2026: "the raiders' hands are hanging down instead of putting their hands on the bike handles").
        /// Skinned riders only.
        /// </summary>
        public Transform GripL, GripR, PegL, PegR;

        private Transform _torso, _head, _armL, _armR, _legL, _legR, _prop;
        private Vector3 _torsoRest;

        // Skinned humanoids: bones, and each one's rest rotation relative to this root (arms hanging down).
        private bool _skinned;
        private Transform _hips, _shinL, _shinR, _foreL, _foreR, _handL, _handR, _footL, _footR;
        private Quaternion _rHips, _rHead, _rArmL, _rArmR, _rLegL, _rLegR, _rShinL, _rShinR, _rForeL, _rForeR;
        private Vector3 _hipsRest;
        // At rest, in the root's space: each shoulder from the hips (the pivot a lean turns about), an arm's reach from
        // the shoulder to the middle of the palm, and each ankle from the ball of its foot (the toe joint); the feet's rest.
        private Vector3 _shoulderL, _shoulderR, _ballL, _ballR;
        private float _reach;
        private Quaternion _rFootL, _rFootR;
        // The whole skeleton and its rest: a pose turns only the main joints, so the rest (spine, neck, hands) go back to
        // rest when a clip hands the bones back; and what was drawn last, to fade into a new pose or clip from.
        private Transform[] _bones;
        private Quaternion[] _boneRest, _boneFrom;
        private Vector3 _hipsFrom;
        private float _fade = 1f;
        private PuppetPose _drawnPose;
        private bool _drawnClip, _drawn;
        private const float PoseFade = 0.2f;   // seconds to turn from one pose (or clip) into the next
        // Seated in a low car: shins angled well forward into the footwell and the back reclined a little, so the feet
        // stay above the floor and the head under the roof (a straight-down shin put the feet through the floor).
        private const float ShinForward = 72f;   // seated shin angle off vertical, degrees
        private const float SeatRecline = 14f;   // seated lean back, degrees
        private const float SeatedThigh = 70f;   // a thigh this far forward means sitting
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
            p.Holds = meta.holds == "right" ? 1 : meta.holds == "left" ? -1 : 0;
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
            _foreL = ModelLibrary.Find(t, "LeftLowerArm");
            _foreR = ModelLibrary.Find(t, "RightLowerArm");
            _rArmL = HangDown(_armL, _foreL, out var hangL);
            _rArmR = HangDown(_armR, _foreR, out var hangR);
            _rForeL = hangL * Rest(_foreL);
            _rForeR = hangR * Rest(_foreR);
            _hipsRest = _hips.localPosition;
            _handL = ModelLibrary.Find(t, "LeftHand");
            _handR = ModelLibrary.Find(t, "RightHand");
            if (_armL != null && _armR != null && _foreL != null && _foreR != null && _handL != null && _handR != null)
            {
                Vector3 hips = t.InverseTransformPoint(_hips.position);
                _shoulderL = t.InverseTransformPoint(_armL.position) - hips;
                _shoulderR = t.InverseTransformPoint(_armR.position) - hips;
                _reach = Mathf.Min(ArmReach(_armL, _foreL, _handL), ArmReach(_armR, _foreR, _handR));
            }
            _footL = ModelLibrary.Find(t, "LeftFoot");
            _footR = ModelLibrary.Find(t, "RightFoot");
            var toeL = ModelLibrary.Find(t, "LeftToes");
            var toeR = ModelLibrary.Find(t, "RightToes");
            if (_footL != null && _footR != null && toeL != null && toeR != null)
            {
                _ballL = t.InverseTransformPoint(_footL.position) - t.InverseTransformPoint(toeL.position);
                _ballR = t.InverseTransformPoint(_footR.position) - t.InverseTransformPoint(toeR.position);
                _rFootL = Rest(_footL);
                _rFootR = Rest(_footR);
            }
            else _footL = _footR = null;
            _bones = _hips.GetComponentsInChildren<Transform>();
            _boneRest = new Quaternion[_bones.Length];
            _boneFrom = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++) _boneRest[i] = _bones[i].localRotation;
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
                st.speed = 0f;      // time is set here (Step), so a seed can offset it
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
            StopClips();
            Clip = null;
            _drawn = false;
        }

        private void StopClips()
        {
            if (_anim != null) _anim.Stop();
            _clip = _prevClip = null;
        }

        /// <summary>
        /// Runs the named clip; returns false when the poses should have the bones instead.
        /// Loops start at a point set by <see cref="Seed"/>, so a crowd doesn't walk in step.
        /// </summary>
        private bool UpdateClips(float dt)
        {
            if (_anim == null) return false;
            string want = HasClip(Clip) ? Clip : null;
            if (want == null)
            {
                if (_clip != null) StopClips();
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
        private Quaternion HangDown(Transform upper, Transform lower, out Quaternion hang)
        {
            hang = Quaternion.identity;
            if (upper == null) return Quaternion.identity;
            if (lower == null) return Rest(upper);
            var inv = Quaternion.Inverse(transform.rotation);
            Vector3 dir = inv * (lower.position - upper.position);
            float side = Mathf.Sign(transform.InverseTransformPoint(upper.position).x);
            float a = Mathf.Clamp(ArmClear, 0f, 60f) * Mathf.Deg2Rad;
            Vector3 down = new Vector3(side * Mathf.Sin(a), -Mathf.Cos(a), 0f);
            hang = Quaternion.FromToRotation(dir, down);
            return hang * Rest(upper);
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
        public bool PropShown => _prop != null && _prop.gameObject.activeSelf;

        /// <summary>
        /// The middle of each palm, as Limb reaches them (the wrist carried on by Palm of the forearm), for what a shot
        /// puts in the hands: the wheel in a cutscene's close-up of Cal. Skinned bodies only.
        /// </summary>
        public bool Palms(out Vector3 left, out Vector3 right)
        {
            left = right = Vector3.zero;
            if (_handL == null || _handR == null || _foreL == null || _foreR == null) return false;
            left = _handL.position + (_handL.position - _foreL.position) * Palm;
            right = _handR.position + (_handR.position - _foreR.position) * Palm;
            return true;
        }

        public void ShowProp(bool on)
        {
            if (_prop != null) _prop.gameObject.SetActive(on);
        }

        /// <summary>
        /// Her sketchbook open in her hands as she draws: its left edge in her left hand, the cover tipped up toward her
        /// face, the long side running away from her. As modelled it hangs from her right hand, covers to the side, and
        /// in the close-up of her drawing it was a thin red bar down the panel (checker's comic run, 15 Dec 2026). The
        /// book's axes come from its mesh (thinnest through the covers, longest along the spine). It is shown only while
        /// she draws, so the other poses leave it where this put it.
        /// </summary>
        private void LapBook()
        {
            if (Pose != PuppetPose.PassengerSketch || !PropShown || !Palms(out var hold, out _)) return;
            var mf = _prop.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var b = mf.sharedMesh.bounds;
            Vector3 size = b.size;
            int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            int tall = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            if (thin == tall) return;
            var t = transform;
            var cover = (t.up - t.forward * 0.7f).normalized;   // 35 degrees off flat, toward her
            var away = Vector3.ProjectOnPlane(t.forward, cover).normalized;
            var rot = Quaternion.LookRotation(away, cover) * Quaternion.Inverse(Quaternion.LookRotation(Axis(tall), Axis(thin)));
            float k = _prop.lossyScale.x;
            _prop.rotation = rot;
            _prop.position = hold + t.right * (b.extents[3 - thin - tall] * k * 0.8f) - cover * (b.extents[thin] * k)
                             - rot * Vector3.Scale(b.center, _prop.lossyScale);
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _time += dt * Speed;
            bool clip = _anim != null && HasClip(Clip);
            // A new pose, or a clip handing over to a pose or taking over from one: fade from what was drawn last (a body
            // used to snap from its walk into its blows, or from its blows into its fall).
            if (_skinned && _drawn && (clip != _drawnClip || (!clip && Pose != _drawnPose)))
            {
                for (int i = 0; i < _bones.Length; i++) _boneFrom[i] = _bones[i].localRotation;
                _hipsFrom = _hips.localPosition;
                _fade = 0f;
                // The bones a pose leaves alone go back to rest, not to the clip's last frame.
                if (!clip) for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = _boneRest[i];
            }
            _drawnClip = clip;
            _drawnPose = Pose;
            _drawn = true;
            if (!UpdateClips(dt)) Apply(_time + Seed);
            if (_skinned && _fade < 1f)
            {
                _fade = Mathf.Min(1f, _fade + dt / PoseFade);
                float k = Mathf.SmoothStep(0f, 1f, _fade);
                for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = Quaternion.Slerp(_boneFrom[i], _bones[i].localRotation, k);
                _hips.localPosition = Vector3.Lerp(_hipsFrom, _hips.localPosition, k);
            }
            LapBook();
        }

        /// <summary>Forces the pose to update now (used when snapping a cutscene panel).</summary>
        public void Refresh() { Apply(_time + Seed); LapBook(); }

        private static Quaternion X(float deg) => Quaternion.Euler(deg, 0f, 0f);
        private static Quaternion XYZ(float x, float y, float z) => Quaternion.Euler(x, y, z);

        private void Set(Transform t, Quaternion q) { if (t != null) t.localRotation = q; }

        private void Apply(float t)
        {
            float s = Mathf.Sin(t * 6.3f), c = Mathf.Cos(t * 6.3f);
            Vector3 torsoOff = Vector3.zero;
            Quaternion torso = Quaternion.identity, head = Quaternion.identity;
            Quaternion armL = Quaternion.identity, armR = Quaternion.identity, legL = Quaternion.identity, legR = Quaternion.identity;
            float elbowL = 0f, elbowR = 0f;   // skinned: forearms bent up from the line of the upper arm, degrees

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
                {
                    // Knees and arms out round the tank to the bars and pegs (OnBike then puts the hands and feet on them,
                    // where the bike has them). A positive Z turned the left limbs in, so the feet met inside the engine and
                    // the hands at the tank (Blender check, 3 Dec 2026).
                    legL = XYZ(-60f, 0f, -12f); legR = XYZ(-60f, 0f, 12f);
                    armL = XYZ(-70f, 0f, -18f); armR = XYZ(-70f, 0f, 18f);
                    float lean = RideLean();
                    torso = X(lean);
                    head = X(4f - lean);   // eyes on the road however far it leans
                    break;
                }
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
                    // Body frame: "up" runs along the panel to the glass. Both hands down on the glass ahead of the head (the
                    // arms angled into the panel: along the body's line they rose off a sloping window into the air, the
                    // Unity check of 30 Nov 2026), one clawing, the other beating on it; the head lifted to look in, the
                    // legs kicking for a hold.
                    float claw = t * 8.5f;
                    armL = XYZ(-122f + Mathf.Sin(claw) * 6f, 0f, 26f);
                    elbowL = 28f + Mathf.Sin(claw) * 10f;
                    Swing(Mathf.Repeat(t * 1.3f + Seed, 1f), -122f, -148f, 70f, out float arm, out float bend, out _);
                    armR = XYZ(arm, 0f, -26f);
                    elbowR = bend;
                    head = X(-46f + Mathf.Sin(t * 3.1f) * 6f);
                    torso = XYZ(-6f, 0f, Mathf.Sin(t * 2.3f) * 4f);
                    // Thighs swung toward the face, which is down: the legs hang over the end of the car, kicking.
                    legL = XYZ(-48f + Mathf.Sin(t * 5.3f) * 12f, 0f, 9f);
                    legR = XYZ(-48f - Mathf.Sin(t * 4.7f) * 12f, 0f, -9f);
                    if (Holds != 0) HoldLow(ref armL, ref armR, ref elbowL, ref elbowR, -60f);
                    break;
                }
                case PuppetPose.Hang:
                {
                    // At a door, feet on the road, leaning over the car (the caller leans the root in): the roof is below
                    // its shoulders, so one arm reaches over it and grips, the other beats down on the window. They stood
                    // upright with both arms raised over the roof, as if surrendering (the Unity check of 30 Nov 2026).
                    // Dragged along, its legs trail behind it (Drag).
                    float claw = t * 7.5f;
                    armL = XYZ(-100f + Mathf.Sin(claw) * 5f, 0f, 10f);
                    elbowL = 45f;
                    Swing(Mathf.Repeat(t * 1.4f + Seed, 1f), -72f, -125f, 95f, out float arm, out float bend, out float body);
                    armR = XYZ(arm, 0f, -10f);
                    elbowR = bend;
                    head = X(10f + Mathf.Sin(t * 2.7f) * 5f - body * 0.5f);
                    torso = XYZ(6f + body * 0.5f, 0f, Mathf.Sin(t * 3.3f) * 4f);
                    float drag = Mathf.Clamp(Drag, -1f, 1f), scrabble = Mathf.Sin(t * 9f) * 18f * (1f - Mathf.Abs(drag));
                    legL = XYZ(4f + scrabble, 0f, drag * 35f + 4f);
                    legR = XYZ(4f - scrabble, 0f, drag * 35f - 4f);
                    if (Holds != 0) HoldLow(ref armL, ref armR, ref elbowL, ref elbowR, -30f);
                    break;
                }
                case PuppetPose.Pound:
                {
                    // At the car beating on it (owner, 30 Nov 2026: "the attacks are not realistic"; they stood at the car
                    // playing a scream). Feet planted, leaning over what it beats on, deeper over a bonnet than at a door.
                    // Most of the time its hands are on the car, clawing and shoving; then the swinging arm (or both) comes
                    // back up to the ear and down hard on the panel or glass as the blow lands, the other hand braced on
                    // the car. Pressed in behind the ones at the car (Behind), it reaches over them and claws instead.
                    if (Behind)
                    {
                        float reach = t * 6.5f + Seed;
                        torso = XYZ(16f, 0f, Mathf.Sin(reach * 0.5f) * 4f);
                        head = X(6f + Mathf.Sin(reach * 0.7f) * 4f);
                        armL = XYZ(-118f + Mathf.Sin(reach) * 14f, 0f, 14f);
                        armR = XYZ(-118f + Mathf.Sin(reach + 2.3f) * 14f, 0f, -14f);
                        elbowL = 20f + Mathf.Sin(reach) * 15f;
                        elbowR = 20f + Mathf.Sin(reach + 2.3f) * 15f;
                        legL = X(-15f); legR = X(14f);
                        if (Holds != 0) HoldLow(ref armL, ref armR, ref elbowL, ref elbowR, -25f);
                        break;
                    }
                    float lean = Mathf.Lerp(34f, 20f, Reach), strike = Mathf.Lerp(-58f, -90f, Reach);
                    Swing(Phase, strike, -135f, 100f, out float arm, out float bend, out float body);
                    int lead = Holds != 0 ? -Holds : Lead;   // a hand holding something stays low; the other swings
                    float shake = Mathf.Sin(t * 23f) * 2f;
                    torso = XYZ(lean + body, lead * 9f * Mathf.Clamp01(-body / 12f), lead * -3f);
                    head = XYZ(12f - body * 0.9f + shake, 0f, shake * 0.6f);
                    float braced = strike + 10f;
                    armL = XYZ(lead <= 0 ? arm : braced, 0f, lead <= 0 ? 12f : 8f);
                    armR = XYZ(lead >= 0 ? arm : braced, 0f, lead >= 0 ? -12f : -8f);
                    elbowL = lead <= 0 ? bend : 30f;
                    elbowR = lead >= 0 ? bend : 30f;
                    legL = X(-13f); legR = X(11f);
                    torsoOff = new Vector3(0f, -0.03f, 0f);
                    if (Holds != 0) HoldLow(ref armL, ref armR, ref elbowL, ref elbowR, -25f);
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
                ApplySkinned(torso, head, armL, armR, legL, legR, torsoOff, elbowL, elbowR);
                if (Pose == PuppetPose.Ride) OnBike();
                return;
            }
            Set(_torso, torso); Set(_head, head);
            Set(_armL, armL); Set(_armR, armR); Set(_legL, legL); Set(_legR, legR);
            if (_torso != null) _torso.localPosition = _torsoRest + torsoOff;
        }

        /// <summary>The puppet's turns on the bones: torso at the hips; head and arms ride the torso; legs from the root.</summary>
        private void ApplySkinned(Quaternion torso, Quaternion head, Quaternion armL, Quaternion armR, Quaternion legL, Quaternion legR, Vector3 torsoOff,
                                  float elbowL, float elbowR)
        {
            Quaternion root = transform.rotation;
            if (Forward(legL) > SeatedThigh && Forward(legR) > SeatedThigh) torso = torso * Quaternion.Euler(-SeatRecline, 0f, 0f);
            _hips.rotation = root * torso * _rHips;
            var parent = _hips.parent;
            _hips.localPosition = _hipsRest + (parent != null ? parent.InverseTransformVector(transform.TransformVector(torsoOff)) : torsoOff);
            if (_head != null) _head.rotation = root * torso * head * _rHead;
            if (_armL != null) _armL.rotation = root * torso * armL * _rArmL;
            if (_armR != null) _armR.rotation = root * torso * armR * _rArmR;
            // The forearm bends at the elbow up from the line the arm hangs in (0: as modelled, straight down the arm).
            if (_foreL != null) _foreL.rotation = root * torso * armL * X(-elbowL) * _rForeL;
            if (_foreR != null) _foreR.rotation = root * torso * armR * X(-elbowR) * _rForeR;
            Leg(_legL, _shinL, legL, _rLegL, _rShinL, root);
            Leg(_legR, _shinR, legR, _rLegR, _rShinR, root);
        }

        /// <summary>
        /// One blow's swing, from the last blow landing (u = 0) to the next (u = 1). The fist bounces off; the hands stay on
        /// the car for a while, clawing; then the arm goes back up to <paramref name="up"/> and bends by
        /// <paramref name="cocked"/> till the fist is by the ear, holds there a moment, and comes down hard, fastest as it
        /// lands. (With the arm up most of the time, a crowd at the car looked like it had its hands up; the Unity check
        /// of 30 Nov 2026.) Arm and elbow in degrees (the arm's swing as the poses give it, the elbow's bend), and how far
        /// the body rises back from its lean with it.
        /// </summary>
        private static void Swing(float u, float strike, float up, float cocked, out float arm, out float elbow, out float body)
        {
            const float hit = 18f;
            if (u < 0.1f)
            {
                float k = u / 0.1f;
                arm = strike - 6f * Mathf.Sin(k * Mathf.PI);
                elbow = hit + 8f * k;
                body = 6f * (1f - k);
            }
            else if (u < 0.5f)
            {
                float k = (u - 0.1f) / 0.4f;
                arm = strike - 3f * Mathf.Sin(k * Mathf.PI * 3f);
                float c = Mathf.Sin(k * Mathf.PI * 2f);
                elbow = hit + 8f + 10f * c * c;
                body = 0f;
            }
            else if (u < 0.8f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 0.3f);
                arm = Mathf.Lerp(strike, up, k);
                elbow = Mathf.Lerp(hit + 8f, cocked, k);
                body = -10f * k;
            }
            else if (u < 0.88f)
            {
                float k = (u - 0.8f) / 0.08f;
                arm = up - 4f * k;
                elbow = cocked + 6f * k;
                body = -10f - 2f * k;
            }
            else
            {
                float k = (u - 0.88f) / 0.12f;
                k *= k;
                arm = Mathf.Lerp(up - 4f, strike, k);
                elbow = Mathf.Lerp(cocked + 6f, hit, k);
                body = Mathf.Lerp(-12f, 6f, k);
            }
        }

        // The grip sits in the palm, this far past the wrist as a share of the forearm (7 cm on the 1.8 m rider).
        private const float Palm = 0.3f;

        private bool Grips => _skinned && _reach > 0f && GripL != null && GripR != null;

        /// <summary>An arm's reach in the root's space, shoulder to the middle of the palm.</summary>
        private float ArmReach(Transform upper, Transform fore, Transform hand)
        {
            Vector3 a = transform.InverseTransformPoint(upper.position), b = transform.InverseTransformPoint(fore.position);
            return (b - a).magnitude + (transform.InverseTransformPoint(hand.position) - b).magnitude * (1f + Palm);
        }

        /// <summary>
        /// Ride: how far forward the rider leans, degrees: 14 sitting up, or as little more as brings both grips within
        /// 95% of an arm's reach, so the elbows keep a little bend.
        /// </summary>
        private float RideLean()
        {
            const float Upright = 14f, Most = 45f;
            if (!Grips) return Upright;
            Vector3 hips = transform.InverseTransformPoint(_hips.position);
            Vector3 l = transform.InverseTransformPoint(GripL.position) - hips, r = transform.InverseTransformPoint(GripR.position) - hips;
            for (float lean = Upright; lean < Most; lean += 2f)
            {
                var q = X(lean);
                if ((l - q * _shoulderL).magnitude < 0.95f * _reach && (r - q * _shoulderR).magnitude < 0.95f * _reach) return lean;
            }
            return Most;
        }

        /// <summary>Ride: the hands closed on the bike's grips and the balls of the feet on its pegs, flat as they stand.</summary>
        private void OnBike()
        {
            if (!Grips) return;
            // Elbows down under the high bars, a little out and back; knees up and a little out. Bent out to the sides
            // first, they stood at shoulder height (Unity check, 3 Dec 2026); bent down first, 7 cm lower (Blender
            // check, 4 Dec 2026).
            Limb(_armL, _foreL, _handL, GripL.position, new Vector3(-0.5f, -1f, -0.2f), Palm);
            Limb(_armR, _foreR, _handR, GripR.position, new Vector3(0.5f, -1f, -0.2f), Palm);
            if (PegL == null || PegR == null || _footL == null) return;
            Limb(_legL, _shinL, _footL, PegL.position + transform.TransformVector(_ballL), new Vector3(-0.4f, 1f, 0.2f), 0f);
            Limb(_legR, _shinR, _footR, PegR.position + transform.TransformVector(_ballR), new Vector3(0.4f, 1f, 0.2f), 0f);
            _footL.rotation = transform.rotation * _rFootL;
            _footR.rotation = transform.rotation * _rFootR;
        }

        /// <summary>
        /// Bends a limb so its end reaches <paramref name="target"/> (world), the end bone carried straight on from the
        /// lower one by <paramref name="extend"/> of its length (the palm past the wrist; 0 for an ankle). Two bones: the
        /// joint between (elbow, knee) from their lengths by the law of cosines, bent toward <paramref name="pole"/>
        /// (root space).
        /// </summary>
        private void Limb(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 pole, float extend)
        {
            if (upper == null || lower == null || end == null) return;
            Vector3 a = upper.position, to = target - a;
            float l1 = (lower.position - a).magnitude, l2 = (end.position - lower.position).magnitude * (1f + extend);
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f);
            Vector3 dir = to.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(transform.TransformDirection(pole), dir).normalized;
            float cos = (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d);
            Vector3 joint = a + (dir * cos + bend * Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos))) * l1;
            upper.rotation = Quaternion.FromToRotation(lower.position - a, joint - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, a + dir * d - joint) * lower.rotation;
        }

        /// <summary>The arm whose hand holds something (Holds) kept low, at <paramref name="angle"/>, so what it holds stays by the body.</summary>
        private void HoldLow(ref Quaternion armL, ref Quaternion armR, ref float elbowL, ref float elbowR, float angle)
        {
            if (Holds < 0) { armL = XYZ(angle, 0f, 10f); elbowL = 20f; }
            else { armR = XYZ(angle, 0f, -10f); elbowR = 20f; }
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
