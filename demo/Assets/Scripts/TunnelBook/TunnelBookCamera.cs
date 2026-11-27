using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karkas.TunnelBook
{
    /// <summary>
    /// First person walk for the tunnel book. The player looks only forward and walks only forward.
    /// W / Up = walk, Shift = slower, T = auto-walk on/off, R = back to the start.
    /// Speed has smooth acceleration and braking, the head bob follows the distance walked (steps).
    /// Vertical bob is a damped spring (a little weight and overshoot when a foot lands)
    /// plus a slight forward lean on each step.
    /// </summary>
    public class TunnelBookCamera : MonoBehaviour
    {
        /// <summary>0 at the start of the path, 1 at the end. Used by the layers for blur.</summary>
        public static float Progress { get; private set; }

        [Header("Path")]
        public float maxForward = 36f;        // metres of walking from slide 30 to slide 2 (the shore)
        public float edgeEase = 4.0f;         // braking distance before the shore

        [Header("Walking")]
        public float walkSpeed = 1.7f;        // m/s
        public float slowFactor = 0.55f;      // with Shift
        public float acceleration = 2.18f;    // m/s^2 (about 0.8 s to full speed)
        public float deceleration = 3.26f;
        public bool autoWalk = false;         // off by default, T toggles

        [Header("Head bob (synced to steps)")]
        public float strideLength = 1.45f;    // one left+right cycle, metres
        public float bobVertical = 0.027f;     // metres
        public float bobSide = 0.033f;         // metres, gives the near cards visible parallax
        public float bobPitchDegrees = 0.21f; // nod at every step
        public float bobYawDegrees = 0.08f;
        public float rollDegrees = 0.20f;
        public float bobBlendTime = 0.35f;

        [Header("Spring and lean")]
        public float springOmega = 11f;       // rad/s, stiffness of the vertical spring
        public float springDamping = 0.42f;   // underdamped: a little overshoot on footfall
        public float footfallImpulse = 0.07f; // extra downward velocity when a foot lands, m/s
        public float leanDegrees = 0.4f;      // slight forward lean at each step

        [Header("Breathing (always on, tiny)")]
        public float driftPosition = 0.016f;
        public float driftDegrees = 0.065f;

        [Header("UI")]
        public bool showHint = true;

        Vector3 startPos;
        Quaternion startRot;
        float distance;
        float speed;
        float phase;
        float bobAmount, bobAmountVel;
        float hintTimer;
        float springY, springYv;
        float springLean, springLeanV;
        float prevStep = 1f;

        void Start()
        {
            startPos = transform.position;
            startRot = transform.rotation;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        static void ReadInput(out bool forward, out bool slow, out bool toggle, out bool restart)
        {
            forward = slow = toggle = restart = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            forward = kb.wKey.isPressed || kb.upArrowKey.isPressed;
            slow = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            toggle = kb.tKey.wasPressedThisFrame;
            restart = kb.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            forward = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            slow = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            toggle = Input.GetKeyDown(KeyCode.T);
            restart = Input.GetKeyDown(KeyCode.R);
#endif
        }

        static float Smooth01(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        static void SpringTo(ref float x, ref float v, float target, float omega, float zeta, float dt)
        {
            // Hooke's law with damping: x'' = ω²(target − x) − 2ζω v
            float a = omega * omega * (target - x) - 2f * zeta * omega * v;
            v += a * dt;
            x += v * dt;
        }

        void ResetWalk()
        {
            distance = 0f; speed = 0f; phase = 0f;
            bobAmount = 0f; bobAmountVel = 0f;
            springY = 0f; springYv = 0f;
            springLean = 0f; springLeanV = 0f;
            prevStep = 1f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            hintTimer += dt;
            ReadInput(out bool fwd, out bool slow, out bool toggle, out bool restart);
            if (toggle) autoWalk = !autoWalk;
            if (restart) ResetWalk();

            bool walk = fwd || autoWalk;
            float target = walk ? walkSpeed * (slow ? slowFactor : 1f) : 0f;
            // brake smoothly toward the end of the path
            target *= Mathf.Max(0.06f, Smooth01((maxForward - distance) / edgeEase));
            float a = target > speed ? acceleration : deceleration;
            speed = Mathf.MoveTowards(speed, target, a * dt);

            float before = distance;
            distance = Mathf.Min(maxForward, distance + speed * dt);
            float moved = distance - before;
            if (distance >= maxForward - 1e-4f) speed = Mathf.Min(speed, 0.02f);
            Progress = maxForward > 0f ? distance / maxForward : 0f;

            // ----- head bob: phase follows distance walked -----
            phase += moved / strideLength * Mathf.PI * 2f;
            float moving = Mathf.Clamp01(speed / walkSpeed);
            bobAmount = Mathf.SmoothDamp(bobAmount, moving, ref bobAmountVel, bobBlendTime);

            float step = Mathf.Cos(phase * 2f);                  // two steps per cycle
            float yTarget = (step - 1f) * 0.5f * bobVertical * bobAmount;          // lowest when a foot lands
            // kick the spring downward on footfall so the landing has a little weight
            if (bobAmount > 0.05f && prevStep > -0.92f && step <= -0.92f)
                springYv -= footfallImpulse * bobAmount;
            prevStep = step;
            SpringTo(ref springY, ref springYv, yTarget, springOmega, springDamping, dt);
            float bobY = springY;

            float bobX = Mathf.Sin(phase) * bobSide * bobAmount;
            float pitch = Mathf.Sin(phase * 2f - 0.5f) * bobPitchDegrees * bobAmount;
            float yaw = Mathf.Sin(phase + 0.9f) * bobYawDegrees * bobAmount;
            float roll = Mathf.Sin(phase) * rollDegrees * bobAmount;

            // slight forward lean (pitch down) that peaks as the foot lands, also sprung
            float leanTarget = (1f - step) * 0.5f * leanDegrees * bobAmount;
            SpringTo(ref springLean, ref springLeanV, leanTarget, springOmega, springDamping, dt);
            pitch += springLean;

            // ----- breathing -----
            float n = Time.time;
            Vector3 drift = new Vector3(
                (Mathf.PerlinNoise(n * 0.23f, 1.7f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(n * 0.19f, 5.3f) - 0.5f) * 2f, 0f) * driftPosition;
            float dYaw = (Mathf.PerlinNoise(n * 0.17f, 9.1f) - 0.5f) * 2f * driftDegrees;
            float dPitch = (Mathf.PerlinNoise(n * 0.13f, 3.3f) - 0.5f) * 2f * driftDegrees;

            // the forward motion is in the cards (they come toward the camera), the camera itself only sways
            transform.position = startPos + startRot * (new Vector3(bobX, bobY, 0f) + drift);
            transform.rotation = startRot * Quaternion.Euler(pitch + dPitch, yaw + dYaw, roll);
        }

        void OnGUI()
        {
            if (!showHint || hintTimer > 12f) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.LowerCenter };
            style.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
            GUI.Label(new Rect(0, Screen.height - 40, Screen.width, 30),
                "W - идти к берегу    Shift - медленнее    T - авто-ходьба    R - сначала", style);
        }
    }
}
