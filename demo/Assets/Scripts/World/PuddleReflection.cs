using UnityEngine;
using Karkas.Core;

namespace Karkas.World
{
    /// <summary>По E показывает оверлей отражения: овал без лица и заголовок.</summary>
    public class PuddleReflection : MonoBehaviour
    {
        [SerializeField] Interactable interactable;
        [SerializeField] GameObject overlayRoot;
        [SerializeField] string flagOnLook = StoryFlags.LookedInPuddle;

        bool open;
        int ignoreUntilFrame = -1;

        void Awake()
        {
            if (interactable == null)
                interactable = GetComponent<Interactable>();
            if (interactable != null)
                interactable.onInteract.AddListener(Open);
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(Open);
        }

        void Update()
        {
            if (!open)
                return;
            if (Time.frameCount <= ignoreUntilFrame)
                return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        public void Open()
        {
            if (open)
                return;
            open = true;
            if (overlayRoot != null)
                overlayRoot.SetActive(true);
            GameplayLock.Push();
            ignoreUntilFrame = Time.frameCount;
            if (StoryState.Active != null && !string.IsNullOrEmpty(flagOnLook))
                StoryState.Active.SetFlag(flagOnLook);
        }

        public void Close()
        {
            if (!open)
                return;
            open = false;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            GameplayLock.Pop();
        }
    }
}
