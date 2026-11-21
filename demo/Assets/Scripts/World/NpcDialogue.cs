using UnityEngine;
using UnityEngine.Events;
using Karkas.Core;
using Karkas.Dialogue;

namespace Karkas.World
{
    /// <summary>Подойти и нажать E — начать диалог в существующем окне, со стилем этого NPC.</summary>
    public class NpcDialogue : MonoBehaviour
    {
        [SerializeField] Interactable interactable;
        [SerializeField] DialogueRunner runner;
        [SerializeField] DialogueData dialogue;
        [SerializeField] DialogueStyle style;
        [SerializeField] DialogueStyleApplier applier;
        [SerializeField] GameObject dialogueUiRoot;
        [SerializeField] string flagOnComplete;
        [SerializeField] SceneExitGate gateToUnlock;
        [SerializeField] DukeReward dukeReward;
        [SerializeField] bool onlyOnce = true;
        public UnityEvent onCompleted;

        bool running;
        bool done;

        void Awake()
        {
            if (interactable == null)
                interactable = GetComponent<Interactable>();
            if (interactable != null)
                interactable.onInteract.AddListener(Begin);
        }

        void OnDestroy()
        {
            if (interactable != null)
                interactable.onInteract.RemoveListener(Begin);
            if (runner != null)
                runner.OnDialogueEnded.RemoveListener(OnEnded);
        }

        public void Begin()
        {
            if (running)
                return;
            if (onlyOnce && done)
                return;
            if (runner == null || dialogue == null || dialogue.LineCount == 0)
            {
                Debug.LogWarning("NpcDialogue: нет раннера или реплик.", this);
                return;
            }

            if (applier != null)
                applier.Apply(style);
            if (dialogueUiRoot != null)
                dialogueUiRoot.SetActive(true);

            running = true;
            GameplayLock.Push();
            runner.OnDialogueEnded.AddListener(OnEnded);
            runner.StartDialogue(dialogue);
        }

        void OnEnded()
        {
            if (runner != null)
                runner.OnDialogueEnded.RemoveListener(OnEnded);

            running = false;
            done = true;
            if (dialogueUiRoot != null)
                dialogueUiRoot.SetActive(false);
            GameplayLock.Pop();

            if (interactable != null && onlyOnce)
                interactable.SetLocked(true);

            if (StoryState.Active != null && !string.IsNullOrEmpty(flagOnComplete))
                StoryState.Active.SetFlag(flagOnComplete);

            if (gateToUnlock != null)
                gateToUnlock.Unlock();
            if (dukeReward != null)
                dukeReward.Grant();

            onCompleted?.Invoke();
        }
    }
}
