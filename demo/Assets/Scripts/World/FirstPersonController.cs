using UnityEngine;

namespace Karkas.World
{
    /// <summary>
    /// Вид от первого лица: WASD, мышь смотрит вокруг, Esc снимает или возвращает курсор.
    /// Пока герой лежит, ходить нельзя.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] CharacterController character;
        [SerializeField] Transform eye;
        [SerializeField] float moveSpeed = 3.4f;
        [SerializeField] float mouseSensitivity = 2.2f;
        [SerializeField] float minPitch = -75f;
        [SerializeField] float maxPitch = 75f;
        [SerializeField] float eyeHeight = 1.6f;
        [SerializeField] float lieHeight = 0.28f;
        [SerializeField] float liePitch = 38f;
        [SerializeField] bool startsLying = true;
        [SerializeField] float standSeconds = 0.45f;
        [SerializeField] bool lockCursorOnStart = true;

        float yaw;
        float pitch;
        float standT = 1f;
        bool cursorLocked;
        bool userUnlocked;

        public static FirstPersonController Current { get; private set; }
        public bool IsStanding { get; private set; }
        public Transform Eye => eye != null ? eye : transform;
        public bool CanMove => IsStanding && !GameplayLock.IsLocked;

        void Awake()
        {
            Current = this;
            GameplayLock.Clear();
            FallSafety.EnsureOn(this);
            if (character == null)
                character = GetComponent<CharacterController>();
            if (eye == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null)
                    eye = cam.transform;
            }

            yaw = transform.eulerAngles.y;
            if (startsLying)
            {
                IsStanding = false;
                standT = 0f;
                pitch = liePitch;
            }
            else
            {
                IsStanding = true;
                standT = 1f;
                pitch = 0f;
            }

            ApplyPose(standT);
            if (lockCursorOnStart)
                SetCursorLocked(true);
        }

        void OnDisable()
        {
            if (Current == this)
                Current = null;
            SetCursorLocked(false);
        }

        void OnDestroy()
        {
            if (Current == this)
                Current = null;
        }

        public void Teleport(Vector3 position, float newYaw)
        {
            if (character != null)
                character.enabled = false;
            transform.position = position;
            yaw = newYaw;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (character != null)
                character.enabled = true;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                userUnlocked = cursorLocked;
                SetCursorLocked(!cursorLocked);
            }

            bool busy = GameplayLock.IsLocked;
            if (busy && cursorLocked)
                SetCursorLocked(false);
            else if (!busy && lockCursorOnStart && !cursorLocked && !userUnlocked)
                SetCursorLocked(true);

            if (IsStanding && standT < 1f)
            {
                standT = Mathf.MoveTowards(standT, 1f, Time.deltaTime / Mathf.Max(0.05f, standSeconds));
                ApplyPose(standT);
            }

            if (busy)
                return;

            if (!IsStanding && WantsStandOrWalk())
                StandUp();

            Look();
            if (CanMove)
                Move();
        }

        public void StandUp()
        {
            if (IsStanding)
                return;
            IsStanding = true;
            standT = 0f;
            pitch = 0f;
        }

        static bool WantsStandOrWalk()
        {
            return Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.E)
                || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A)
                || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D)
                || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.LeftArrow)
                || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.RightArrow);
        }

        public void RelockCursorAfterUi()
        {
            if (lockCursorOnStart && !GameplayLock.IsLocked)
                SetCursorLocked(true);
        }

        void Look()
        {
            if (!cursorLocked)
                return;

            float mx = 0f;
            float my = 0f;
            try
            {
                mx = Input.GetAxis("Mouse X");
                my = Input.GetAxis("Mouse Y");
            }
            catch (System.Exception)
            {
                mx = 0f;
                my = 0f;
            }

            yaw += mx * mouseSensitivity * 60f * Time.deltaTime;
            pitch -= my * mouseSensitivity * 60f * Time.deltaTime;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (eye != null)
                eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            float h = ReadAxis("Horizontal", KeyCode.A, KeyCode.D, KeyCode.LeftArrow, KeyCode.RightArrow);
            float v = ReadAxis("Vertical", KeyCode.S, KeyCode.W, KeyCode.DownArrow, KeyCode.UpArrow);
            Vector3 dir = transform.right * h + transform.forward * v;
            if (dir.sqrMagnitude > 1f)
                dir.Normalize();

            Vector3 velocity = dir * moveSpeed;
            velocity.y = -2f;
            if (character != null)
                character.Move(velocity * Time.deltaTime);
            else
                transform.position += new Vector3(velocity.x, 0f, velocity.z) * Time.deltaTime;
        }

        void ApplyPose(float t)
        {
            float height = Mathf.Lerp(lieHeight, eyeHeight, t);
            if (eye != null)
            {
                Vector3 lp = eye.localPosition;
                lp.y = height;
                eye.localPosition = lp;
                if (standT < 1f)
                    eye.localRotation = Quaternion.Euler(Mathf.Lerp(liePitch, pitch, t), 0f, 0f);
            }
        }

        public void SetCursorLocked(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        static float ReadAxis(string axis, KeyCode negA, KeyCode posA, KeyCode negB, KeyCode posB)
        {
            float value = 0f;
            try
            {
                value = Input.GetAxisRaw(axis);
            }
            catch (System.Exception)
            {
                value = 0f;
            }

            if (Mathf.Abs(value) >= 0.01f)
                return Mathf.Sign(value);
            if (Input.GetKey(negA) || Input.GetKey(negB))
                return -1f;
            if (Input.GetKey(posA) || Input.GetKey(posB))
                return 1f;
            return 0f;
        }
    }
}
