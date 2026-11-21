using UnityEngine;
using Karkas.Core;

namespace Karkas.World
{
    /// <summary>Проход на следующую сцену. Пока нет флага — закрыт.</summary>
    public class SceneExitGate : MonoBehaviour
    {
        [SerializeField] Interactable interactable;
        [SerializeField] GameObject closedArt;
        [SerializeField] GameObject openArt;
        [SerializeField] string requiredFlag = StoryFlags.TalkedToPhilosopher;
        [SerializeField] string nextSceneName = "03_Duke";
        [SerializeField] float autoExitPastZ = 0.6f;
        [SerializeField] float autoExitHalfWidth = 3.2f;

        bool open;
        bool leaving;

        void Awake()
        {
            if (interactable == null)
                interactable = GetComponent<Interactable>();
            if (interactable != null)
                interactable.onInteract.AddListener(TryExit);
            Apply(CheckOpen());
        }

        void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(TryExit);
        }

        void Update()
        {
            bool now = CheckOpen();
            if (now != open)
                Apply(now);

            if (open && !leaving)
                TryAutoExit();
        }

        public void Unlock()
        {
            if (StoryState.Active != null && !string.IsNullOrEmpty(requiredFlag))
                StoryState.Active.SetFlag(requiredFlag);
            Apply(true);
        }

        bool CheckOpen()
        {
            return StoryState.Active != null
                && !string.IsNullOrEmpty(requiredFlag)
                && StoryState.Active.HasFlag(requiredFlag);
        }

        void Apply(bool value)
        {
            open = value;
            if (closedArt != null)
                closedArt.SetActive(!value);
            if (openArt != null)
                openArt.SetActive(value);
            if (interactable != null)
                interactable.SetLocked(!value);
        }

        void TryAutoExit()
        {
            FirstPersonController player = FirstPersonController.Current;
            if (player == null)
                return;

            Vector3 to = player.transform.position - transform.position;
            float forward = Vector3.Dot(to, transform.forward);
            float sideways = Vector3.Dot(to, transform.right);
            if (forward >= autoExitPastZ && Mathf.Abs(sideways) <= autoExitHalfWidth && Mathf.Abs(to.y) < 4f)
                GoToNext();
        }

        void TryExit()
        {
            if (!CheckOpen())
                return;
            GoToNext();
        }

        void GoToNext()
        {
            if (leaving)
                return;
            leaving = true;
            GameFlow.LoadNextOr(nextSceneName);
        }
    }
}
