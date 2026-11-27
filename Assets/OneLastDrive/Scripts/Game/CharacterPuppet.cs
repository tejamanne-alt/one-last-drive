using UnityEngine;

namespace OneLastDrive.Game
{
    public enum PuppetPose
    {
        Stand, Drive, Passenger, PassengerPoint, PassengerSketch, PassengerSleep, LookUp,
        Shamble, Run, Waddle, Stomp, Latched, Flung, Down, Ride, Cheer,
    }

    /// <summary>
    /// A segmented character (Torso, Head, Arm.L/R, Leg.L/R from the Blender puppet build) posed
    /// procedurally. Poses update "on twos" (12 fps) for the hand-made look while the car and camera
    /// run at full frame rate.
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
        private int _lastFrame = -1;
        private float _time;

        public static CharacterPuppet Build(string model, Transform parent)
        {
            var go = ModelLibrary.Spawn("characters", model, parent, new Vector3(0.6f, model == "zombie_brute" ? 2.6f : (model == "june" ? 1.4f : 1.8f), 0.4f));
            var p = go.AddComponent<CharacterPuppet>();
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

        public bool HasProp => _prop != null;

        public void ShowProp(bool on)
        {
            if (_prop != null) _prop.gameObject.SetActive(on);
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime * Speed;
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
                Vector3 to = transform.InverseTransformPoint(LookTarget) - (_head.localPosition);
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -70f, 70f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -50f, 30f);
                head = Quaternion.Euler(pitch, yaw, 0f);
            }

            Set(_torso, torso); Set(_head, head);
            Set(_armL, armL); Set(_armR, armR); Set(_legL, legL); Set(_legR, legR);
            if (_torso != null) _torso.localPosition = _torsoRest + torsoOff;
        }
    }
}
