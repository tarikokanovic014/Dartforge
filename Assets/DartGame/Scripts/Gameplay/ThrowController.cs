using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DartGame
{
    /// <summary>
    /// Human throwing. The dart is held in front of the eye and follows the mouse (aim). With the realistic
    /// control the player presses the button, pulls the mouse back (down) and flicks it forward (up); the dart
    /// leaves the hand when the button is released. The flick speed decides the release speed of the dart (too
    /// slow = low, too fast = high) and a sideways flick pulls the dart sideways - just like a real arm.
    /// </summary>
    public class ThrowController : MonoBehaviour
    {
        public const float ReferenceSpeed = 6.0f;

        public event Action<DartProjectile> Thrown;
        public event Action<string> Hint;

        public bool Active { get; private set; }
        public Vector3 AimWorld { get; private set; }
        public bool HasAim { get; private set; }
        public bool IsDrawing => m_Phase == Phase.Drawing;
        /// <summary>Flick strength of the last throw relative to the calibrated ideal (1 = perfect).</summary>
        public float LastPowerRatio { get; private set; } = 1f;
        /// <summary>Sideways component of the last flick (-1..1).</summary>
        public float LastLateral { get; private set; }
        public float Concentration { get; private set; }

        enum Phase { Idle, Aiming, Drawing }

        struct Sample
        {
            public float Time;
            public Vector2 Pos;
        }

        GameSettings m_Settings;
        CameraRig m_Rig;
        Dartboard m_Board;
        Func<Vector2, bool> m_IsOverUi;
        DartVisual m_Held;
        Phase m_Phase;
        Vector2 m_PressScreen;
        Vector3 m_LockedAim;
        float m_Draw;
        float m_LowestY;
        readonly List<Sample> m_Samples = new List<Sample>();
        float m_RefGesture = 2.4f;
        float m_FocusHeld;
        readonly Rng m_Rng = Rng.FromTime();
        int m_Seed = 1000;

        public void Init(GameSettings settings, CameraRig rig, Dartboard board, Func<Vector2, bool> isOverUi)
        {
            m_Settings = settings;
            m_Rig = rig;
            m_Board = board;
            m_IsOverUi = isOverUi;
            m_Rig.ThrowFov = settings.fieldOfView;
        }

        /// <summary>Puts a new dart in the player's hand.</summary>
        public void Begin(DartDesign design)
        {
            End();
            m_Held = DartVisual.Create(design, 1f, true, null);
            m_Held.name = "Held Dart";
            Active = true;
            m_Phase = Phase.Aiming;
            m_Draw = 0f;
            UpdateHeldPose(Time.unscaledTime, true);
        }

        public void End()
        {
            Active = false;
            m_Phase = Phase.Idle;
            HasAim = false;
            if (m_Held != null) Destroy(m_Held.gameObject);
            m_Held = null;
        }

        static bool ReadPointer(out Vector2 pos, out bool held, out bool down, out bool up)
        {
            var touch = Touchscreen.current;
            if (touch != null)
            {
                var t = touch.primaryTouch;
                if (t.press.isPressed || t.press.wasReleasedThisFrame)
                {
                    pos = t.position.ReadValue();
                    held = t.press.isPressed;
                    down = t.press.wasPressedThisFrame;
                    up = t.press.wasReleasedThisFrame;
                    return true;
                }
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                pos = mouse.position.ReadValue();
                held = mouse.leftButton.isPressed;
                down = mouse.leftButton.wasPressedThisFrame;
                up = mouse.leftButton.wasReleasedThisFrame;
                return true;
            }
            pos = Vector2.zero;
            held = down = up = false;
            return false;
        }

        void Update()
        {
            if (!Active || m_Held == null || Time.timeScale <= 0f) return;
            if (!ReadPointer(out Vector2 pointer, out bool held, out bool down, out bool up)) return;

            float now = Time.unscaledTime;
            HandleZoomAndFocus();

            if (m_Phase == Phase.Aiming)
            {
                if (!m_IsOverUi(pointer))
                {
                    if (TryAim(pointer, out Vector3 aim)) m_LockedAim = aim;
                }
                if (down && !m_IsOverUi(pointer))
                {
                    if (m_Settings.throwControl == ThrowControl.Click)
                    {
                        ThrowClick();
                        return;
                    }
                    m_Phase = Phase.Drawing;
                    m_PressScreen = pointer;
                    m_LowestY = pointer.y;
                    m_Samples.Clear();
                }
            }

            if (m_Phase == Phase.Drawing)
            {
                m_Samples.Add(new Sample { Time = now, Pos = pointer / Mathf.Max(1f, Screen.height) });
                while (m_Samples.Count > 2 && now - m_Samples[0].Time > 0.25f) m_Samples.RemoveAt(0);
                m_LowestY = Mathf.Min(m_LowestY, pointer.y);
                // Pulling the mouse down draws the dart back towards the face.
                float pull = (m_PressScreen.y - pointer.y) / Mathf.Max(1f, Screen.height);
                m_Draw = Mathf.Clamp(pull * 0.35f, -0.02f, 0.07f);
                if (up || !held) ReleaseFlick(pointer);
            }

            UpdateHeldPose(now, false);
        }

        void HandleZoomAndFocus()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    m_Rig.ThrowFov = Mathf.Clamp(m_Rig.ThrowFov - Mathf.Sign(scroll) * 1.5f, 12f, 45f);
                    m_Settings.fieldOfView = m_Rig.ThrowFov;
                }
                // Right mouse button: concentrate (steadier hand for a few seconds).
                if (mouse.rightButton.isPressed) m_FocusHeld += Time.unscaledDeltaTime;
                else m_FocusHeld = Mathf.Max(0f, m_FocusHeld - Time.unscaledDeltaTime * 2f);
            }
            float focus = Mathf.Clamp01(m_FocusHeld / 0.5f);
            float fatigue = Mathf.Clamp01((m_FocusHeld - 3.5f) / 2f);
            Concentration = Mathf.Clamp01(focus - fatigue * 1.5f);
        }

        bool TryAim(Vector2 screen, out Vector3 aim)
        {
            aim = Vector3.zero;
            var cam = m_Rig.Camera;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            if (ray.direction.z <= 1e-4f) return false;
            float t = (m_Board.FaceZ - ray.origin.z) / ray.direction.z;
            aim = ray.origin + ray.direction * t;
            Vector3 c = m_Board.Center;
            aim.x = Mathf.Clamp(aim.x, c.x - 0.6f, c.x + 0.6f);
            aim.y = Mathf.Clamp(aim.y, c.y - 0.6f, c.y + 0.6f);
            return true;
        }

        /// <summary>Natural hand movement: slow drift plus a fine tremor, reduced while concentrating.</summary>
        Vector3 Sway(float t)
        {
            float amp = m_Settings.SwayAmplitude * Mathf.Lerp(1f, 0.35f, Concentration);
            float fatigue = Mathf.Clamp01((m_FocusHeld - 3.5f) / 2f);
            amp *= 1f + fatigue * 1.5f;
            float x = (Noise.Value(t * 0.45f, 0.3f, 11) - 0.5f) * 2f + (Noise.Value(t * 5.5f, 1.7f, 12) - 0.5f) * 0.25f;
            float y = (Noise.Value(t * 0.38f, 4.1f, 13) - 0.5f) * 2f + (Noise.Value(t * 6.1f, 2.9f, 14) - 0.5f) * 0.25f;
            return new Vector3(x, y, 0f) * amp;
        }

        void UpdateHeldPose(float now, bool snap)
        {
            var cam = m_Rig.Camera;
            if (cam == null || m_Held == null) return;
            AimWorld = m_LockedAim + Sway(now);
            HasAim = true;
            m_Rig.AimPoint = m_LockedAim;

            // Hold position in camera space, scaled so the dart keeps its place on screen when zooming.
            float scale = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(13f * Mathf.Deg2Rad);
            Vector3 local = new Vector3(0.042f * scale, -0.05f * scale, 0.36f);
            Vector3 hand = cam.transform.TransformPoint(local);

            Vector3 dir = EstimateLaunchDirection(hand, AimWorld);
            Vector3 pos = hand - dir * m_Draw - Vector3.up * (m_Draw * 0.3f);
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            m_Held.transform.SetPositionAndRotation(pos, rot);
        }

        /// <summary>Quick analytic estimate of the launch direction for the held pose (the exact one is solved on release).</summary>
        static Vector3 EstimateLaunchDirection(Vector3 from, Vector3 target)
        {
            Vector3 d = target - from;
            float horizontal = new Vector2(d.x, d.z).magnitude;
            float t = horizontal / ReferenceSpeed;
            float pitch = Mathf.Atan2(d.y + 0.5f * 9.81f * t * t, horizontal);
            float yaw = Mathf.Atan2(d.x, d.z);
            return LaunchSolver.Direction(yaw, pitch);
        }

        void ReleaseFlick(Vector2 pointer)
        {
            m_Phase = Phase.Aiming;
            // Peak flick velocity (screen heights per second) over short windows of the last 150 ms, so a release
            // a moment after the flick still counts.
            float now = Time.unscaledTime;
            Vector2 v = Vector2.zero;
            for (int i = m_Samples.Count - 1; i > 0; i--)
            {
                var b = m_Samples[i];
                if (now - b.Time > 0.15f) break;
                for (int j = i - 1; j >= 0; j--)
                {
                    var a = m_Samples[j];
                    float dt = b.Time - a.Time;
                    if (dt < 0.03f) continue;
                    if (dt > 0.08f) break;
                    Vector2 cand = (b.Pos - a.Pos) / dt;
                    if (cand.y > v.y) v = cand;
                    break;
                }
            }
            v *= m_Settings.sensitivity;
            float totalUp = (pointer.y - m_LowestY) / Mathf.Max(1f, Screen.height);

            WarpBack();

            if (v.y < 0.35f || totalUp < 0.03f)
            {
                m_Draw = 0f;
                Hint?.Invoke("Zum Werfen: Taste halten, Maus kurz zurückziehen und zügig nach oben schnippen.");
                return;
            }

            float ratio = v.y / m_RefGesture;
            float lateral = Mathf.Clamp(v.x / Mathf.Max(0.1f, v.y), -1f, 1f);
            LastPowerRatio = ratio;
            LastLateral = lateral;
            if (m_Settings.autoCalibrateFlick)
                m_RefGesture = Mathf.Clamp(Mathf.Lerp(m_RefGesture, v.y, 0.2f), 0.9f, 7f);

            float speedFactor = Mathf.Clamp(1f + m_Settings.SpeedErrorFactor * (ratio - 1f), 0.72f, 1.32f);
            float lateralDeg = Mathf.Atan(lateral) * Mathf.Rad2Deg * m_Settings.LateralErrorFactor;
            Launch(speedFactor, lateralDeg);
        }

        void ThrowClick()
        {
            float jitter = m_Settings.difficulty == Difficulty.Beginner ? 0.005f : m_Settings.difficulty == Difficulty.Advanced ? 0.01f : 0.016f;
            float speedFactor = 1f + m_Rng.Gaussian() * jitter;
            LastPowerRatio = speedFactor;
            LastLateral = 0f;
            Launch(speedFactor, 0f);
        }

        void WarpBack()
        {
            var mouse = Mouse.current;
            if (mouse != null && Touchscreen.current == null) mouse.WarpCursorPosition(m_PressScreen);
        }

        void Launch(float speedFactor, float lateralDeg)
        {
            var dart = m_Held;
            m_Held = null;
            Active = false;
            m_Phase = Phase.Idle;
            m_Draw = 0f;

            var model = dart.Model;
            Vector3 release = dart.transform.position;
            Vector3 target = AimWorld;
            Vector3 ideal = LaunchSolver.SolveVelocity(model, release, target, ReferenceSpeed);

            float jitter = m_Settings.ReleaseJitterDeg;
            float yaw = lateralDeg + m_Rng.Gaussian() * jitter;
            float pitch = m_Rng.Gaussian() * jitter * 1.2f;
            Vector3 right = Vector3.Cross(Vector3.up, ideal).normalized;
            Vector3 v = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-pitch, right) * ideal * speedFactor;

            // Imperfect release: a small angle between dart and flight path makes it fishtail.
            float aoa = Mathf.Abs(m_Rng.Gaussian()) * (0.8f + 1.5f * (int)m_Settings.difficulty * 0.5f);
            Vector3 axisError = new Vector3(m_Rng.Range(-1f, 1f), m_Rng.Range(-1f, 1f), 0f).normalized;
            Quaternion rotation = Quaternion.AngleAxis(aoa, axisError) * Quaternion.LookRotation(v, Vector3.up);
            Vector3 omega = rotation * new Vector3(m_Rng.Gaussian() * 1.5f, m_Rng.Gaussian() * 1.5f, m_Rng.Range(20f, 60f));

            var projectile = dart.gameObject.AddComponent<DartProjectile>();
            dart.name = "Dart";
            projectile.Launch(m_Board, release, v, rotation, omega, m_Seed++);
            HasAim = false;
            Thrown?.Invoke(projectile);
        }
    }
}
