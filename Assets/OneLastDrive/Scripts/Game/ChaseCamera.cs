using UnityEngine;

namespace OneLastDrive.Game
{
    /// <summary>
    /// Third-person chase camera: trails the car, widens with speed and boost, shakes on rams,
    /// and can be handed a fixed shot for cutscenes and the overlook (looking up at the stars).
    /// <list type="bullet">
    /// <item>The field of view is set across the screen, so a wide phone sees the same road as a 16:9 screen.</item>
    /// <item>The car's size on screen is held between two views: SizeMax (its width as a share of the screen width)
    /// when stopped or reversing, easing to SizeMin by SizeSpeed (about 80 km/h) and staying there however fast it
    /// goes. The camera's distance is worked out from that each frame, so a wider view at speed or on boost
    /// stretches the road, not the car, and the camera no longer drops back as the car speeds up.</item>
    /// <item>The camera pitches so the bottom of the car (where its nearer tyres meet the road) sits a fixed share of
    /// the screen height up from the bottom (between FrameMin and FrameMax, at FrameAim).</item>
    /// </list>
    /// </summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public Transform Target;
        // A longer lens from lower down, as a film's car shots are framed (owner, 29 Nov 2026: "cinema realistic with
        // a comic tone"): the road ahead compresses and the car looks solid instead of stretched by a wide lens. The
        // car's size on screen is unchanged (the camera backs off to keep it); was 74 degrees from 2.2 m.
        public float Height = 1.9f, LookAhead = 4f;
        public float BaseHFov = 64f;            // horizontal, degrees
        public float NearWheel = 1.4f;          // car origin to the axle nearest the camera (DriveSession sets it)
        public float FrameMin = 0.10f, FrameMax = 0.25f, FrameAim = 0.17f;   // car bottom, share of screen height
        // The car's width as a share of the screen width, measured just inside its rear end: stopped (the biggest
        // it gets) and at speed (the smallest). Matched to the two views signed off on the phone.
        public float SizeMax = 0.35f, SizeMin = 0.20f;
        public float SizeSpeed = 22f;           // m/s (about 80 km/h): the car is down to SizeMin from here up
        // The car, from its model (DriveSession sets them): width, and origin to the section the size is measured at.
        public float CarWidth = 1.9f, RearReach = 2.05f;
        private const float SectionHeight = 0.6f;   // height of that section above the road, metres

        /// <summary>The ground's height under a point (DriveSession sets it): the camera stays above the road behind the
        /// car, which on a steep descent is higher than the road under it.</summary>
        public System.Func<Vector3, float> GroundAt;

        /// <summary>A side-on level's camera (SideRig), which then stands in for the chase; null behind the car.</summary>
        public SideRig Side;
        /// <summary>The page's Panel Run (PanelRig), eased in over whichever camera the page has; null with none.</summary>
        public PanelRig Panel;

        private float _yaw;
        private float _size = -1f, _chaseFov = -1f;
        private float _y, _yVel;
        private float _shake, _fovKick;
        private bool _hasShot, _shotCut, _shotStands;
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
            cam.farClipPlane = 2800f;   // the land's far tiles reach 2.6 km (LandTerrain)
            cam.fieldOfView = 60f;
            cam.allowHDR = true;        // light past white for the film pass (ComicPostFX)
            cam.allowMSAA = true;
            go.AddComponent<AudioListener>();
            var c = go.AddComponent<ChaseCamera>();
            c.Cam = cam;
            return c;
        }

        /// <summary>
        /// Cuts to the chase view at once, with nothing left over: no shot, look-back, shake or zoom kick. The camera
        /// outlives each drive (GameFlow keeps one for the game), so a page's shot still running when it ended held the
        /// next page's camera at that shot's spot in the new world: page 8 came out a flat orange frame, the camera
        /// under the land, after page 5's siege shot in the Unity check of 2 Dec 2026.
        /// </summary>
        public void Snap()
        {
            _hasShot = false;
            _shotBlend = 0f;
            _lookBack = 0f;
            _shake = 0f;
            _fovKick = 0f;
            if (Target == null) return;
            Side?.Reset();
            _yaw = Target.eulerAngles.y;
            _size = SizeMax;
            _chaseFov = VerticalFov(BaseHFov);
            Vector3 back = Quaternion.Euler(0f, _yaw, 0f) * Vector3.back;
            transform.position = Target.position + back * BackFor(_size, Height, _chaseFov) + Vector3.up * Height;
            _y = transform.position.y;
            _yVel = 0f;
            transform.LookAt(Target.position + Vector3.up * 1f + Target.forward * LookAhead);
            if (Cam != null)
            {
                Cam.fieldOfView = _chaseFov;
                Frame(1f);
            }
        }

        public void Shake(float amount) { _shake = Mathf.Min(1.2f, _shake + amount); }
        public void Kick(float fov) { _fovKick = Mathf.Max(_fovKick, fov); }

        /// <summary>
        /// Takes an authored shot (DriveSession.UpdateShot, from Core's ShotCamera), called each frame it runs. A shot
        /// following the car from behind or above (drone, crane, low side, the overlook) eases in and out; one that
        /// <paramref name="cut"/>s (look-back, long lens, trackside: ShotCamera.Cuts) cuts in and out. Eased, those flew the
        /// camera through the car or swept the car across the screen (Unity check of 12 Dec 2026; the owner, 11 Dec 2026:
        /// "It should be smooth and realistic"). An eased shot is kept relative to the car, so as it eases out it goes on
        /// moving with the car: left where it was last set, the car drove away from it at full speed in the first frame
        /// of the ease (Unity check of 12 Dec 2026, page 1's crane).
        /// </summary>
        public void SetShot(Vector3 position, Vector3 lookAt, float fov, bool cut = false, bool stands = false)
        {
            if (!_hasShot && cut) _shotBlend = 1f;
            _hasShot = true;
            _shotCut = cut;
            _shotStands = stands;
            var back = Quaternion.Inverse(CarYaw());
            _shotPos = cut ? position : back * (position - Target.position);
            _shotLook = cut ? lookAt : back * (lookAt - Target.position);
            _shotFov = fov;
        }

        private Quaternion CarYaw() => Quaternion.Euler(0f, Target.eulerAngles.y, 0f);

        public void ClearShot()
        {
            if (_hasShot && _shotCut) _shotBlend = 0f;
            _hasShot = false;
        }

        public bool LookBack { set { _lookBack = value ? 1f : 0f; } }

        /// <summary>
        /// Called after the car is posed each frame. <paramref name="speed"/> is the car's forward speed, m/s
        /// (reversing counts as stopped: the car stays at its biggest); <paramref name="travelYaw"/> the way it is
        /// actually going, degrees (NaN: the way it faces).
        /// </summary>
        public void Follow(float speed, bool boosting, float groundY, float dt, float travelYaw = float.NaN)
        {
            if (Target == null) return;
            if (_size < 0f) Snap();
            float heading = Target.eulerAngles.y;
            // Sliding, the camera swings round toward where the car is going, so a drift shows the car sideways on and
            // the road it is sliding down (owner, 30 Nov 2026: "The roads should be great for drifting").
            if (!float.IsNaN(travelYaw) && speed > 6f)
            {
                float slip = Mathf.DeltaAngle(heading, travelYaw);
                heading += slip * 0.65f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 30f, Mathf.Abs(slip)));
            }
            float targetYaw = heading + 180f * _lookBack;
            _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-4.5f * dt));
            float fwd = Mathf.Max(0f, speed);
            float speedK = Mathf.Clamp01(fwd / 55f);
            float chaseFov = VerticalFov(BaseHFov + speedK * 10f + (boosting ? 6f : 0f)) + _fovKick;
            _fovKick = Mathf.MoveTowards(_fovKick, 0f, dt * 25f);
            _chaseFov = Mathf.Lerp(_chaseFov, chaseFov, 1f - Mathf.Exp(-6f * dt));
            float wantSize = Mathf.Lerp(SizeMax, SizeMin, Mathf.SmoothStep(0f, 1f, fwd / Mathf.Max(1f, SizeSpeed)));
            _size = Mathf.Lerp(_size, wantSize, 1f - Mathf.Exp(-2.5f * dt));
            float up = Height + speedK * 0.3f;

            Vector3 pos, look;
            float fov, roll = 0f;
            if (Side != null)
            {
                Side.Pose(Target, Cam.aspect, dt, out pos, out look, out float hfov, out roll);
                fov = VerticalFov(hfov);
            }
            else
            {
                // Locked to the car across the road (no lag to shrink it at speed); eased up and down over bumps.
                Vector3 back = Quaternion.Euler(0f, _yaw, 0f) * Vector3.back;
                pos = Target.position + back * BackFor(_size, up, _chaseFov);
                float wantY = Mathf.Max(Target.position.y + up, groundY + 1.1f);
                if (GroundAt != null) wantY = Mathf.Max(wantY, GroundAt(pos) + 1.2f);
                _y = Mathf.SmoothDamp(_y, wantY, ref _yVel, 0.12f, Mathf.Infinity, dt);
                pos.y = _y;
                look = Target.position + Vector3.up * 1.1f + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (LookAhead + speedK * 5f);
                fov = _chaseFov;
            }
            float panelW = 0f;
            if (Panel != null && Panel.Pose(Target, Cam.aspect, dt, out Vector3 pp, out Vector3 pl, out float ph))
            {
                panelW = Panel.Weight;
                pos = Vector3.Lerp(pos, pp, panelW);
                look = Vector3.Lerp(look, pl, panelW);
                fov = Mathf.Lerp(fov, VerticalFov(ph), panelW);
                roll *= 1f - panelW;
            }

            // In and out over the same 0.8 s: out at twice the speed, the overlook dropped from the stars in 0.45 s
            // (Unity check of 12 Dec 2026).
            _shotBlend = Mathf.MoveTowards(_shotBlend, _hasShot ? 1f : 0f, dt * 1.2f);
            float k = Mathf.SmoothStep(0f, 1f, _shotBlend);
            Vector3 shotPos = _shotCut ? _shotPos : Target.position + CarYaw() * _shotPos;
            Vector3 shotLook = _shotCut ? _shotLook : Target.position + CarYaw() * _shotLook;
            if (k >= 1f) { pos = shotPos; look = shotLook; fov = _shotFov; }
            else if (k > 0f)
            {
                // Blended by where the car sits in each view, not by the point each looks at. Halfway from page 2's
                // side-on camera to its crane, the two look points blended swung the view off the car, and holding the
                // car in by force bounced it a tenth of the screen (Unity checks of 12 Dec 2026). Each end frames the car,
                // so every frame between does, and the car slides from its place in one view to its place in the other.
                Vector3 car = Target.position + Vector3.up * 0.7f;
                Vector2 aim = Vector2.Lerp(Aim(pos, look, car), Aim(shotPos, shotLook, car), k);
                pos = Vector3.Lerp(pos, shotPos, k);
                look = Look(pos, car, aim);
                fov = Mathf.Lerp(fov, _shotFov, k);
            }

            // None for a camera standing by the road (ShotCamera.Stands): a knock to the car doesn't move it, and the
            // shake's 0.3 m at what it looks at swings a long lens up to a sixth of its frame (Unity lens136, 16 Dec 2026).
            Vector3 shake = Vector3.zero;
            if (_shake > 0.001f)
            {
                float t = Time.unscaledTime * 38f;
                shake = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * _shake * 0.6f
                      * (_shotStands ? 1f - k : 1f);
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.5f);
            }
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos + shake, Vector3.up) * Quaternion.Euler(0f, 0f, roll * (1f - k));
            Cam.fieldOfView = fov;
            if (k < 0.999f && Side == null) Frame((1f - k) * (1f - panelW));
            ShareFocus(true);
        }

        /// <summary>Which way a view at <paramref name="eye"/> looking at <paramref name="look"/> points, in degrees across
        /// and up from <paramref name="car"/>.</summary>
        private static Vector2 Aim(Vector3 eye, Vector3 look, Vector3 car)
        {
            Vector3 a = look - eye, c = car - eye;
            return new Vector2(Mathf.DeltaAngle(Yaw(c), Yaw(a)), Pitch(a) - Pitch(c));
        }

        /// <summary>A point to look at from <paramref name="eye"/> that points <paramref name="aim"/> degrees off the car.</summary>
        private static Vector3 Look(Vector3 eye, Vector3 car, Vector2 aim)
        {
            Vector3 c = car - eye;
            var turn = Quaternion.Euler(-Mathf.Clamp(Pitch(c) + aim.y, -89f, 89f), Yaw(c) + aim.x, 0f);
            return eye + turn * Vector3.forward * Mathf.Max(1f, c.magnitude);
        }

        private static float Yaw(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        private static float Pitch(Vector3 v) => Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;

        private static readonly int ViewFocusId = Shader.PropertyToID("_OLD_ViewFocus");

        /// <summary>
        /// Tells ComicFoliage where the car is (its middle, a little up), so the leaf cards between the camera and the
        /// car dissolve and it is never lost in the corn or tall grass it drives through; off for fixed shots.
        /// </summary>
        private void ShareFocus(bool on)
        {
            Vector3 c = Target != null ? Target.position + Vector3.up * 0.8f : Vector3.zero;
            Shader.SetGlobalVector(ViewFocusId, new Vector4(c.x, c.y, c.z, on && Target != null ? 1f : 0f));
        }

        /// <summary>
        /// How far behind the car's origin the camera sits for the car to fill <paramref name="size"/> of the screen
        /// width, from <paramref name="up"/> metres up with a vertical field of view of <paramref name="vfov"/>
        /// degrees, pitched the way Frame() pitches it. Found by halving: the car only shrinks as the camera backs off.
        /// </summary>
        private float BackFor(float size, float up, float vfov)
        {
            float aspect = Cam != null && Cam.aspect > 0.1f ? Cam.aspect : 16f / 9f;
            float tanV = Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad), tanH = tanV * aspect;
            float aim = Mathf.Atan((2f * Mathf.Clamp(FrameAim, FrameMin, FrameMax) - 1f) * tanV);
            float lo = RearReach + 0.5f, hi = RearReach + 60f;
            for (int i = 0; i < 18; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (SizeAt(mid, up, aim, tanH) > size) lo = mid; else hi = mid;
            }
            return 0.5f * (lo + hi);
        }

        /// <summary>The car's width as a share of the screen width from <paramref name="back"/> metres behind its origin.</summary>
        private float SizeAt(float back, float up, float aim, float tanH)
        {
            // Camera axis below the horizontal (negative): the near tyres' contact sits at the framing aim.
            float pitch = Mathf.Atan2(-up, Mathf.Max(0.05f, back - NearWheel)) - aim;
            float depth = (back - RearReach) * Mathf.Cos(pitch) + (SectionHeight - up) * Mathf.Sin(pitch);
            return depth > 0.05f ? CarWidth / (2f * depth * tanH) : 99f;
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
            ShareFocus(false);
        }
    }
}
