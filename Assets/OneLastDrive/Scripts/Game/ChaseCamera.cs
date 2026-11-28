using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Third-person chase camera: trails the car, widens with speed and boost, shakes on rams,
    /// and can be handed a fixed shot for cutscenes and the overlook (looking up at the stars).
    /// The field of view is set across the screen, so a wide phone sees the same road and the same
    /// big car as a 16:9 screen, and the camera pitches so the bottom of the car (where its nearer tyres
    /// meet the road) sits a fixed share of the screen height up from the bottom (between FrameMin and
    /// FrameMax, at FrameAim).
    /// </summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public Transform Target;
        public float Distance = 6.6f, Height = 2.2f, LookAhead = 4f;
        public float BaseHFov = 74f;            // horizontal, degrees
        public float NearWheel = 1.4f;          // car origin to the axle nearest the camera (DriveSession sets it)
        public float FrameMin = 0.10f, FrameMax = 0.25f, FrameAim = 0.17f;   // car bottom, share of screen height

        private Vector3 _vel;
        private float _yaw;
        private float _shake, _fovKick;
        private bool _hasShot;
        private Vector3 _shotPos, _shotLook;
        private float _shotFov;
        private float _shotBlend;
        private float _lookBack;

        public static ChaseCamera Create(Transform parent)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1400f;
            cam.fieldOfView = 60f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            go.AddComponent<AudioListener>();
            var c = go.AddComponent<ChaseCamera>();
            c.Cam = cam;
            return c;
        }

        public void Snap()
        {
            if (Target == null) return;
            _yaw = Target.eulerAngles.y;
            Vector3 back = Quaternion.Euler(0f, _yaw, 0f) * Vector3.back;
            transform.position = Target.position + back * Distance + Vector3.up * Height;
            transform.LookAt(Target.position + Vector3.up * 1f + Target.forward * LookAhead);
            if (Cam != null) Cam.fieldOfView = VerticalFov(BaseHFov);
            _vel = Vector3.zero;
        }

        public void Shake(float amount) { _shake = Mathf.Min(1.2f, _shake + amount); }
        public void Kick(float fov) { _fovKick = Mathf.Max(_fovKick, fov); }

        public void SetShot(Vector3 position, Vector3 lookAt, float fov)
        {
            _hasShot = true;
            _shotPos = position;
            _shotLook = lookAt;
            _shotFov = fov;
        }

        public void ClearShot() { _hasShot = false; }

        public bool LookBack { set { _lookBack = value ? 1f : 0f; } }

        /// <summary>Called after the car is posed each frame.</summary>
        public void Follow(float speed, bool boosting, float groundY, float dt)
        {
            if (Target == null) return;
            float targetYaw = Target.eulerAngles.y + 180f * _lookBack;
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-4.5f * dt));
            float speedK = Mathf.Clamp01(speed / 55f);
            float dist = Distance + speedK * 1.4f + (boosting ? 0.8f : 0f);
            Vector3 back = Quaternion.Euler(0f, _yaw, 0f) * Vector3.back;
            Vector3 want = Target.position + back * dist + Vector3.up * (Height + speedK * 0.3f);
            want.y = Mathf.Max(want.y, groundY + 1.1f);
            Vector3 pos = Vector3.SmoothDamp(transform.position, want, ref _vel, 0.09f, Mathf.Infinity, dt);
            Vector3 look = Target.position + Vector3.up * 1.1f + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (LookAhead + speedK * 5f);
            float fov = VerticalFov(BaseHFov + speedK * 10f + (boosting ? 6f : 0f)) + _fovKick;
            _fovKick = Mathf.MoveTowards(_fovKick, 0f, dt * 25f);

            if (_hasShot) _shotBlend = Mathf.MoveTowards(_shotBlend, 1f, dt * 1.2f);
            else _shotBlend = Mathf.MoveTowards(_shotBlend, 0f, dt * 2f);
            float k = Mathf.SmoothStep(0f, 1f, _shotBlend);
            if (k > 0f)
            {
                pos = Vector3.Lerp(pos, _shotPos, k);
                look = Vector3.Lerp(look, _shotLook, k);
                fov = Mathf.Lerp(fov, _shotFov, k);
            }

            Vector3 shake = Vector3.zero;
            if (_shake > 0.001f)
            {
                float t = Time.unscaledTime * 38f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * _shake * 0.6f;
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.5f);
            }
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos + shake, Vector3.up);
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, 1f - Mathf.Exp(-6f * dt));
            if (k < 0.999f) Frame(1f - k);
        }

        /// <summary>The vertical field of view that shows <paramref name="hfov"/> degrees across this screen.</summary>
        private float VerticalFov(float hfov)
        {
            float aspect = Cam != null && Cam.aspect > 0.1f ? Cam.aspect : 16f / 9f;
            return 2f * Mathf.Atan(Mathf.Tan(hfov * 0.5f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Pitches the camera so the bottom of the car (where its nearer tyres meet the road) sits at FrameAim of
        /// the screen height, clamped to FrameMin..FrameMax. Weighted out while a fixed shot blends in.
        /// </summary>
        private void Frame(float weight)
        {
            Vector3 toCam = transform.position - Target.position;
            toCam.y = 0f;
            Vector3 dir = toCam.sqrMagnitude > 0.01f ? toCam.normalized : -Target.forward;
            Vector3 near = Target.position + dir * NearWheel;
            Vector3 p = transform.InverseTransformPoint(near);
            if (p.z < 0.5f) return;
            float tanHalf = Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float now = Mathf.Atan2(p.y, p.z);
            float aim = Mathf.Clamp(FrameAim, FrameMin, FrameMax);
            float want = Mathf.Atan((2f * aim - 1f) * tanHalf);
            // Pitching down by d raises a fixed point on screen by d.
            float d = (want - now) * Mathf.Rad2Deg * weight;
            transform.rotation = Quaternion.AngleAxis(d, transform.right) * transform.rotation;
        }

        /// <summary>Places the camera directly (cutscene panels render from fixed shots).</summary>
        public void Place(Vector3 pos, Vector3 look, float fov)
        {
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
            Cam.fieldOfView = fov;
        }
    }
}
