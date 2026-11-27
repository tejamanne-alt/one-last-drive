using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Third-person chase camera: trails the car, widens with speed and boost, shakes on rams,
    /// and can be handed a fixed shot for cutscenes and the overlook (looking up at the stars).
    /// </summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public Transform Target;
        public float Distance = 7.2f, Height = 2.5f, LookAhead = 5f;
        public float BaseFov = 60f;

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
            float dist = Distance + speedK * 2.2f + (boosting ? 1.2f : 0f);
            Vector3 back = Quaternion.Euler(0f, _yaw, 0f) * Vector3.back;
            Vector3 want = Target.position + back * dist + Vector3.up * (Height + speedK * 0.4f);
            want.y = Mathf.Max(want.y, groundY + 1.1f);
            Vector3 pos = Vector3.SmoothDamp(transform.position, want, ref _vel, 0.09f, Mathf.Infinity, dt);
            Vector3 look = Target.position + Vector3.up * 1.1f + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (LookAhead + speedK * 6f);
            float fov = BaseFov + speedK * 12f + (boosting ? 8f : 0f) + _fovKick;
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
        }

        /// <summary>Places the camera directly (cutscene panels render from fixed shots).</summary>
        public void Place(Vector3 pos, Vector3 look, float fov)
        {
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos, Vector3.up));
            Cam.fieldOfView = fov;
        }
    }
}
