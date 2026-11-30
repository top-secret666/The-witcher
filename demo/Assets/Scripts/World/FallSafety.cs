using UnityEngine;
using Karkas.Core;

namespace Karkas.World
{
    /// <summary>
    /// Невидимый пол на всю проходимую зону и страховка: ниже y = -5
    /// либо возвращает на спавн, либо грузит следующую сцену, если уже за выходом.
    /// </summary>
    public class FallSafety : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        [SerializeField] Vector3 spawnPosition;
        [SerializeField] float spawnYaw;
        [SerializeField] float killY = -5f;
        [SerializeField] float exitPastZ = 38f;
        [SerializeField] string nextSceneName = "03_Duke";
        [SerializeField] bool loadNextIfPastExit = true;

        bool leaving;
        bool spawnCaptured;

        public static FallSafety EnsureOn(FirstPersonController host)
        {
            if (host == null)
                return null;
            FallSafety safety = host.GetComponent<FallSafety>();
            if (safety == null)
                safety = host.gameObject.AddComponent<FallSafety>();
            safety.player = host;
            return safety;
        }

        void Awake()
        {
            if (player == null)
                player = GetComponent<FirstPersonController>();
            CaptureSpawnIfNeeded();
            WalkableFloor.Ensure();
        }

        void Start()
        {
            CaptureSpawnIfNeeded();
        }

        void CaptureSpawnIfNeeded()
        {
            if (spawnCaptured)
                return;
            Transform t = player != null ? player.transform : transform;
            spawnPosition = t.position;
            spawnYaw = t.eulerAngles.y;
            spawnCaptured = true;
        }

        void LateUpdate()
        {
            if (leaving || player == null)
                return;

            Vector3 pos = player.transform.position;
            if (pos.y >= killY)
                return;

            if (loadNextIfPastExit && !string.IsNullOrEmpty(nextSceneName) && pos.z >= exitPastZ)
            {
                leaving = true;
                GameFlow.LoadNextOr(nextSceneName);
                return;
            }

            player.Teleport(spawnPosition, spawnYaw);
        }
    }

    /// <summary>Большой невидимый пол, чтобы нельзя было провалиться за краем декорации.</summary>
    public static class WalkableFloor
    {
        const string Name = "WalkableFloor";

        public static void Ensure()
        {
            if (GameObject.Find(Name) != null)
                return;

            var go = new GameObject(Name);
            go.transform.position = new Vector3(0f, -0.2f, 20f);
            var box = go.AddComponent<BoxCollider>();
            // x ±60, z от -50 до 90 — покрывает болото, выход и площадку Герцога.
            box.size = new Vector3(120f, 0.6f, 140f);
        }
    }
}
