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
    ///
    /// Step model (one step = the head goes down fast onto the foot and comes up slowly):
    ///  - step curve: AnimationCurve, rise over 70% of the step, sharp drop over the last 30%; phase comes from the distance walked;
    ///  - heel strike: a small push forward right after the foot lands (the speed is balanced, the average stays the same),
    ///    a spring kick down, a little roll toward the foot that carries the weight, a short landing dip;
    ///  - a tiny Perlin "trauma" shake only for a moment after each footfall (nothing shakes while standing);
    ///  - the near cards get their own delayed motion in TunnelBookDirector (reads BobOffset).
    ///
    /// Credits: the short landing dip (desiredLand / landOffset, eased with Lerp) follows the idea of
    /// CameraManager.BobOnce from unitycoder/UnityAdvancedFPSCharacterController (MIT, Copyright (c) 2022 NecroMarX).
    /// The trauma shake follows the common "trauma + Perlin noise" idea (Squirrel Eiserloh, GDC; EZ Camera Shake, MIT).
    /// All code here is written for this project.
    /// </summary>
    public class TunnelBookCamera : MonoBehaviour
    {
        /// <summary>0 at the start of the path, 1 at the end. Used by the layers for blur.</summary>
        public static float Progress { get; private set; }

        /// <summary>Sideways / vertical offset of the camera from its resting place (metres, in the camera's resting frame).
        /// The director uses it for the delayed motion of the near cards.</summary>
        public static Vector2 BobOffset { get; private set; }

        [Header("Path")]
        public float maxForward = 36f;        // metres of walking from slide 30 to slide 2 (the shore)
        public float edgeEase = 4.0f;         // braking distance before the shore

        [Header("Walking")]
        public float walkSpeed = 2.2f;        // m/s
        public float slowFactor = 0.55f;      // with Shift
        public float acceleration = 2.75f;    // m/s^2 (about 0.8 s to full speed)
        public float deceleration = 4.11f;
        public bool autoWalk = false;         // off by default, T toggles

        [Header("Head bob (synced to steps)")]
        public float strideLength = 1.45f;    // one left+right cycle, metres
        public float bobVertical = 0.027f;     // metres
        public float bobSide = 0.033f;         // metres, gives the near cards visible parallax
        public float bobPitchDegrees = 0.21f; // nod at every step
        public float bobYawDegrees = 0.08f;
        public float rollDegrees = 0.20f;     // slow roll toward the foot that carries the weight
        public float bobBlendTime = 0.35f;

        [Header("Step curve (0 = lowest at foot plant, 1 = highest)")]
        public bool useStepCurve = true;      // off = plain soft wave
        public AnimationCurve stepCurve = DefaultStepCurve();
        [Range(0f, 1.5f)] public float stepCurveStrength = 0.75f; // 1 = bobVertical full height

        [Header("Spring and lean")]
        public float springOmega = 11f;       // rad/s, stiffness of the springs
        public float springDamping = 0.42f;   // underdamped: a little overshoot on footfall
        public float footfallImpulse = 0.07f; // extra downward velocity when a foot lands, m/s
        public float leanDegrees = 0.4f;      // slight forward lean at each step

        [Header("Heel strike")]
        [Range(0f, 0.4f)] public float footSurge = 0.14f;  // forward speed push after the foot lands (fraction of speed, 0 = off)
        public float surgeAttack = 0.08f;     // how fast the push starts (part of one step)
        public float surgeDecay = 0.22f;      // how fast it fades (part of one step)
        public float heelRollKick = 3.0f;     // deg/s kick of the roll toward the planted foot (0 = off)
        public float landKick = 0.003f;       // metres, short extra dip on the plant (0 = off)
        public float landSpeed = 15f;         // how fast the landing dip comes and goes

        [Header("Footfall shake (tiny, only after a step)")]
        [Range(0f, 1f)] public float shakeTrauma = 0.6f;  // added at each footfall (0 = no shake)
        public float shakeDecay = 3.5f;       // trauma per second, so about 0.15 s of shake
        public float shakePosition = 0.008f;  // metres at full trauma
        public float shakeDegrees = 0.25f;    // degrees at full trauma
        public float shakeFrequency = 22f;    // noise speed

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
        float rollSpring, rollSpringV;
        float desiredLand, landOffset;
        float trauma;
        int lastStepIndex;

        static AnimationCurve DefaultStepCurve()
        {
            // time = part of one step after the foot plant, value = head height.
            // falls fast just before the plant, rises slowly after it.
            // u = 0 at the foot plant (lowest). Rise takes 70% of the step, the drop into
            // the next plant takes 30% (faster than a sine, closer to a real heel strike).
            return new AnimationCurve(
                new Keyframe(0.00f, 0.00f, 0.0f, 0.6f),
                new Keyframe(0.35f, 0.62f, 1.1f, 1.1f),
                new Keyframe(0.70f, 1.00f, 0.0f, 0.0f),
                new Keyframe(1.00f, 0.00f, -3.3f, 0.0f));
        }

        void Start()
        {
            startPos = transform.position;
            startRot = transform.rotation;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        void OnDisable() { BobOffset = Vector2.zero; }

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

        static float Noise(float seed, float t) { return Mathf.PerlinNoise(seed, t) * 2f - 1f; }

        void ResetWalk()
        {
            distance = 0f; speed = 0f; phase = 0f;
            bobAmount = 0f; bobAmountVel = 0f;
            springY = 0f; springYv = 0f;
            springLean = 0f; springLeanV = 0f;
            rollSpring = 0f; rollSpringV = 0f;
            desiredLand = 0f; landOffset = 0f;
            trauma = 0f;
            lastStepIndex = 0;
        }

        // 0 = lowest (foot plant), 1 = highest
        float StepHeight(float u)
        {
            if (useStepCurve && stepCurve != null && stepCurve.length >= 2)
                return Mathf.Clamp01(stepCurve.Evaluate(u));
            return 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 2f);
        }

        // shape of the forward push inside one step: starts at the plant, then fades
        float SurgeShape(float u)
        {
            return Smooth01(u / Mathf.Max(0.001f, surgeAttack)) * Mathf.Exp(-u / Mathf.Max(0.01f, surgeDecay));
        }

        float SurgeMean()
        {
            const int N = 24;
            float sum = 0f;
            for (int i = 0; i < N; i++) sum += SurgeShape((i + 0.5f) / N);
            return sum / N;
        }

        void Footfall(int stepIndex)
        {
            float k = bobAmount;
            springYv -= footfallImpulse * k;                       // weight of the landing
            float side = (stepIndex % 2 == 0) ? 1f : -1f;          // +1 = the foot that just landed is on the right
            rollSpringV -= side * heelRollKick * k;                // Unity: negative roll leans the head to the right
            desiredLand = -landKick * k;                           // short extra dip, eased back by Lerp (see credits)
            trauma = Mathf.Min(1f, trauma + shakeTrauma * k);      // start of the tiny shake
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

            // heel strike: a short push forward right after a foot lands, then a little less speed.
            // The mean of the push is subtracted, so the average speed does not change.
            float uNow = phase / Mathf.PI; uNow -= Mathf.Floor(uNow);
            float surgeMod = footSurge * (SurgeShape(uNow) - SurgeMean()) * bobAmount;
            surgeMod = Mathf.Max(-0.5f, surgeMod);

            float before = distance;
            distance = Mathf.Min(maxForward, distance + speed * (1f + surgeMod) * dt);
            float moved = distance - before;
            if (distance >= maxForward - 1e-4f) speed = Mathf.Min(speed, 0.02f);
            Progress = maxForward > 0f ? distance / maxForward : 0f;

            // ----- head bob: phase follows distance walked, one step = half a cycle -----
            phase += moved / strideLength * Mathf.PI * 2f;
            float moving = Mathf.Clamp01(speed / walkSpeed);
            bobAmount = Mathf.SmoothDamp(bobAmount, moving, ref bobAmountVel, bobBlendTime);

            float steps = phase / Mathf.PI;
            int stepIndex = Mathf.FloorToInt(steps);
            float u = steps - stepIndex;                           // 0 at a foot plant, to 1 at the next plant
            if (stepIndex > lastStepIndex)
            {
                if (bobAmount > 0.05f) Footfall(stepIndex);
                lastStepIndex = stepIndex;
            }

            float h = StepHeight(u);
            float curveY = (h - 1f) * bobVertical * stepCurveStrength * bobAmount;   // lowest at the plant

            // the spring only carries the weight of the landing (it rests at 0), the curve keeps its sharp dip
            SpringTo(ref springY, ref springYv, 0f, springOmega, springDamping, dt);

            // short landing dip (see credits)
            float lk = Mathf.Clamp01(dt * landSpeed);
            desiredLand = Mathf.Lerp(desiredLand, 0f, Mathf.Clamp01(dt * landSpeed * 0.5f));
            landOffset = Mathf.Lerp(landOffset, desiredLand, lk);

            float bobY = curveY + springY + landOffset;
            float bobX = Mathf.Sin(phase) * bobSide * bobAmount;
            float pitch = (0.5f - h) * 2f * bobPitchDegrees * bobAmount;           // nods down at the plant
            float yaw = Mathf.Sin(phase + 0.9f) * bobYawDegrees * bobAmount;

            // roll toward the foot that carries the weight (right foot -> +x -> negative roll) plus the kick at the plant
            SpringTo(ref rollSpring, ref rollSpringV, 0f, springOmega, springDamping, dt);
            float roll = -Mathf.Sin(phase) * rollDegrees * bobAmount + rollSpring;

            // slight forward lean (pitch down) that peaks as the foot lands, also sprung
            float leanTarget = (1f - h) * leanDegrees * bobAmount;
            SpringTo(ref springLean, ref springLeanV, leanTarget, springOmega, springDamping, dt);
            pitch += springLean;

            // ----- tiny footfall shake: trauma^2 * Perlin noise, only while trauma is above 0 -----
            trauma = Mathf.Max(0f, trauma - shakeDecay * dt);
            float shX = 0f, shY = 0f, shPitch = 0f, shYaw = 0f, shRoll = 0f;
            if (trauma > 0f)
            {
                float st = trauma * trauma;
                float tt = Time.time * shakeFrequency;
                shX = Noise(11.3f, tt) * shakePosition * st;
                shY = Noise(23.7f, tt) * shakePosition * st;
                shPitch = Noise(37.1f, tt) * shakeDegrees * st;
                shYaw = Noise(51.9f, tt) * shakeDegrees * st;
                shRoll = Noise(67.3f, tt) * shakeDegrees * st;
            }

            // ----- breathing -----
            float n = Time.time;
            Vector3 drift = new Vector3(
                (Mathf.PerlinNoise(n * 0.23f, 1.7f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(n * 0.19f, 5.3f) - 0.5f) * 2f, 0f) * driftPosition;
            float dYaw = (Mathf.PerlinNoise(n * 0.17f, 9.1f) - 0.5f) * 2f * driftDegrees;
            float dPitch = (Mathf.PerlinNoise(n * 0.13f, 3.3f) - 0.5f) * 2f * driftDegrees;

            // the director moves the near cards a little differently from the far ones using this offset
            BobOffset = new Vector2(bobX + shX, bobY + shY);

            // the forward motion is in the cards (they come toward the camera), the camera itself only sways
            transform.position = startPos + startRot * (new Vector3(bobX + shX, bobY + shY, 0f) + drift);
            transform.rotation = startRot * Quaternion.Euler(pitch + dPitch + shPitch, yaw + dYaw + shYaw, roll + shRoll);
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
