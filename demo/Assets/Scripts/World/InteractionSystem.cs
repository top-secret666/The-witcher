using UnityEngine;
using TMPro;

namespace Karkas.World
{
    /// <summary>Ищет объект рядом, на который смотрит камера, и по E вызывает действие.</summary>
    public class InteractionSystem : MonoBehaviour
    {
        [SerializeField] FirstPersonController player;
        [SerializeField] TMP_Text promptText;
        [SerializeField] GameObject promptRoot;
        [SerializeField] float maxLookAngle = 28f;

        Interactable[] cache;
        float cacheAt = -999f;

        void Awake()
        {
            if (player == null)
                player = FindFirstObjectByType<FirstPersonController>();
        }

        void Update()
        {
            if (promptRoot != null && (player == null || GameplayLock.IsLocked))
            {
                promptRoot.SetActive(false);
                return;
            }

            Interactable nearest = FindAimed();
            bool show = nearest != null && (!nearest.RequireStanding || player.IsStanding);
            if (promptRoot != null)
                promptRoot.SetActive(show);
            if (show && promptText != null)
                promptText.text = nearest.Prompt;

            if (!show)
                return;
            if (!Input.GetKeyDown(KeyCode.E))
                return;
            if (nearest.IsLocked)
                return;
            nearest.TryInteract(player.IsStanding);
        }

        Interactable FindAimed()
        {
            if (player == null)
                return null;
            if (Time.unscaledTime - cacheAt > 0.5f || cache == null)
            {
                cache = FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                cacheAt = Time.unscaledTime;
            }

            Transform eye = player.Eye;
            Interactable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < cache.Length; i++)
            {
                Interactable item = cache[i];
                if (item == null || !item.IsAvailable)
                    continue;
                if (!IsAimed(eye, item, out float dist))
                    continue;
                if (dist >= bestScore)
                    continue;
                best = item;
                bestScore = dist;
            }

            return best;
        }

        bool IsAimed(Transform eye, Interactable item, out float dist)
        {
            Vector3 point = item.transform.position;
            Collider col = item.GetComponent<Collider>();
            if (col != null)
                point = col.bounds.center;

            Vector3 to = point - eye.position;
            dist = to.magnitude;
            if (dist > item.Radius)
                return false;
            if (dist < 0.001f)
                return true;

            float allowed = dist < 2.2f ? 72f : maxLookAngle;
            return Vector3.Angle(eye.forward, to) <= allowed;
        }
    }
}
