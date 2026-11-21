using UnityEngine;
using UnityEngine.Events;

namespace Karkas.World
{
    /// <summary>Точка взаимодействия. Подсказка показывается, когда герой рядом.</summary>
    public class Interactable : MonoBehaviour
    {
        [SerializeField] string prompt = "E — осмотреть";
        [SerializeField] string lockedPrompt = "";
        [SerializeField] float radius = 1.8f;
        [SerializeField] bool requireStanding = true;
        [SerializeField] bool locked;
        public UnityEvent onInteract;

        public string Prompt => locked && !string.IsNullOrEmpty(lockedPrompt) ? lockedPrompt : prompt;
        public float Radius => radius;
        public bool RequireStanding => requireStanding;
        public bool IsLocked => locked;
        public bool IsAvailable => isActiveAndEnabled;

        public void SetPrompt(string text)
        {
            prompt = text;
        }

        public void SetLocked(bool value)
        {
            locked = value;
        }

        public bool IsInRange(Vector3 point)
        {
            return Vector3.Distance(transform.position, point) <= radius;
        }

        public bool TryInteract(bool playerStanding)
        {
            if (!IsAvailable)
                return false;
            if (requireStanding && !playerStanding)
                return false;
            if (locked)
                return false;
            onInteract?.Invoke();
            return true;
        }
    }
}
