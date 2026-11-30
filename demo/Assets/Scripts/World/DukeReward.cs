using System.Collections;
using UnityEngine;
using Karkas.Core;

namespace Karkas.World
{
    /// <summary>После диалога с Герцогом: умение, предметы и экран паузы.</summary>
    public class DukeReward : MonoBehaviour
    {
        [SerializeField] SimpleInventory inventory;
        [SerializeField] ToastNotice toast;
        [SerializeField] DemoEndScreen endScreen;
        [SerializeField] float toastSeconds = 2.8f;
        [SerializeField] float pauseBeforeEnd = 0.6f;

        bool granted;

        public void Grant()
        {
            if (granted)
                return;
            granted = true;
            StartCoroutine(GrantRoutine());
        }

        IEnumerator GrantRoutine()
        {
            StoryState state = StoryState.Active;
            if (state != null)
            {
                state.SetFlag(StoryFlags.MetDuke);
                state.SetFlag(StoryFlags.CanStealPhrases);
                state.SetFlag(StoryFlags.HasFirstWords);
                state.SetFlag(StoryFlags.HasReceipt);
                state.SetFlag(StoryFlags.HasMap);
                state.SetFlag(StoryFlags.HasContract);
            }

            GameplayLock.Push();

            if (inventory != null)
                inventory.Refresh();

            if (toast != null)
                toast.Show("Получено умение: воровать фразы", toastSeconds);

            yield return new WaitForSecondsRealtime(toastSeconds + pauseBeforeEnd);

            if (endScreen != null)
                endScreen.Show();
        }
    }
}
