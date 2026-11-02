using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DartGame
{
    public enum CameraMode
    {
        Menu,
        Throw,
        Spectator,
        CloseUp,
        Workshop,
        /// <summary>Wider view for the "Board &amp; Kulisse" page: board on the right, a lot of the venue visible.</summary>
        Showcase
    }

    /// <summary>Owns the main camera and blends smoothly between the game's viewpoints.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static readonly Vector3 EyePosition = new Vector3(0.02f, 1.69f, -2.24f);

        public Camera Camera { get; private set; }
        public CameraMode Mode { get; private set; } = CameraMode.Menu;

        /// <summary>Throw view: the point on the board the player is aiming at.</summary>
        public Vector3 AimPoint = new Vector3(0f, BoardGeometry.CenterHeight, 0f);
        public float ThrowFov = 26f;
        public Vector3 CloseUpFocus = new Vector3(0f, BoardGeometry.CenterHeight, 0f);

        public Vector3 WorkshopTarget;
        public float WorkshopYaw = 30f;
        public float WorkshopPitch = 12f;
        public float WorkshopDistance = 0.38f;

        PostFx m_Post;
        Vector3 m_Position;
        Quaternion m_Rotation;
        float m_Fov;
        float m_Blend = 3f;
        float m_ModeTime;

        public void Init(PostFx post)
        {
            m_Post = post;
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            Camera = go.AddComponent<Camera>();
            Camera.nearClipPlane = 0.02f;
            Camera.farClipPlane = 60f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.01f, 0.01f, 0.012f);
            Camera.allowHDR = true;
            Camera.allowMSAA = true;
            Camera.fieldOfView = 40f;
            go.AddComponent<AudioListener>();

            var data = Camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderShadows = true;
            data.dithering = true;
            data.stopNaN = true;

            ComputeTarget(out m_Position, out m_Rotation, out m_Fov, 0f);
            Apply();
        }

        public void SetMode(CameraMode mode, float blendSpeed = 3f)
        {
            if (Mode == mode) return;
            Mode = mode;
            m_Blend = blendSpeed;
            m_ModeTime = 0f;
        }

        void LateUpdate()
        {
            if (Camera == null) return;
            float dt = Time.unscaledDeltaTime;
            m_ModeTime += dt;
            ComputeTarget(out Vector3 pos, out Quaternion rot, out float fov, Time.unscaledTime);
            // Faster response once the transition is done (aim following).
            float speed = m_ModeTime > 1.2f ? Mathf.Max(m_Blend, 7f) : m_Blend;
            float k = 1f - Mathf.Exp(-dt * speed);
            m_Position = Vector3.Lerp(m_Position, pos, k);
            m_Rotation = Quaternion.Slerp(m_Rotation, rot, k);
            m_Fov = Mathf.Lerp(m_Fov, fov, k);
            Apply();
        }

        void Apply()
        {
            Camera.transform.SetPositionAndRotation(m_Position, m_Rotation);
            Camera.fieldOfView = m_Fov;
            if (m_Post != null)
            {
                float focus;
                float aperture = Mode == CameraMode.Throw || Mode == CameraMode.Spectator ? 11f : 8f;
                switch (Mode)
                {
                    case CameraMode.CloseUp: focus = Vector3.Distance(m_Position, CloseUpFocus); aperture = 4f; break;
                    case CameraMode.Workshop: focus = WorkshopDistance; aperture = 5.6f; break;
                    default: focus = Mathf.Max(0.5f, -m_Position.z); break;
                }
                m_Post.SetFocus(focus, aperture);
            }
        }

        void ComputeTarget(out Vector3 pos, out Quaternion rot, out float fov, float t)
        {
            Vector3 board = new Vector3(0f, BoardGeometry.CenterHeight, 0f);
            switch (Mode)
            {
                case CameraMode.Throw:
                {
                    // Breathing: a few millimetres of slow head movement.
                    Vector3 breath = new Vector3(Mathf.Sin(t * 0.7f) * 0.002f, Mathf.Sin(t * 1.6f) * 0.0025f, 0f);
                    pos = EyePosition + breath;
                    Vector3 look = Vector3.Lerp(board, AimPoint, 0.35f);
                    rot = Quaternion.LookRotation(look - pos, Vector3.up);
                    fov = ThrowFov;
                    break;
                }
                case CameraMode.Spectator:
                    pos = new Vector3(0.95f, 1.6f, -3.1f);
                    rot = Quaternion.LookRotation(new Vector3(0.02f, 1.62f, -0.35f) - pos, Vector3.up);
                    fov = 33f;
                    break;
                case CameraMode.CloseUp:
                    pos = CloseUpFocus + new Vector3(0.06f, 0.07f, -0.46f);
                    rot = Quaternion.LookRotation(CloseUpFocus - pos, Vector3.up);
                    fov = 30f;
                    break;
                case CameraMode.Workshop:
                {
                    Quaternion orbit = Quaternion.Euler(WorkshopPitch, WorkshopYaw, 0f);
                    pos = WorkshopTarget - orbit * Vector3.forward * WorkshopDistance;
                    rot = Quaternion.LookRotation(WorkshopTarget - pos, Vector3.up);
                    fov = 32f;
                    break;
                }
                case CameraMode.Showcase:
                {
                    float s = t * 0.06f;
                    pos = new Vector3(0.62f + Mathf.Sin(s) * 0.08f, 1.66f + Mathf.Sin(s * 1.3f) * 0.03f, -2.05f);
                    rot = Quaternion.LookRotation(board + new Vector3(-0.52f, -0.06f, 0f) - pos, Vector3.up);
                    fov = 40f;
                    break;
                }
                default:
                {
                    // Slow cinematic drift for the menus. Like the hero of the DARTFORGE website the board sits
                    // big on the right, the title has the left half of the screen.
                    float s = t * 0.05f;
                    pos = new Vector3(0.5f + Mathf.Sin(s) * 0.12f, 1.78f + Mathf.Sin(s * 1.7f) * 0.04f, -1.45f + Mathf.Cos(s * 0.8f) * 0.08f);
                    rot = Quaternion.LookRotation(board + new Vector3(-0.33f, -0.02f, 0f) - pos, Vector3.up);
                    fov = 34f;
                    break;
                }
            }
        }
    }
}
