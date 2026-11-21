using UnityEngine;
using TMPro;

namespace Karkas.World
{
    /// <summary>Конец демо-куска: пауза и «Продолжение следует».</summary>
    public class DemoEndScreen : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] string title = "Конец демо-куска / пауза";
        [SerializeField] string body = "Продолжение следует";

        bool shown;

        void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        public void Show()
        {
            if (shown)
                return;
            shown = true;
            if (titleText != null)
                titleText.text = title;
            if (bodyText != null)
                bodyText.text = body;
            if (root != null)
                root.SetActive(true);
            GameplayLock.Push();
        }
    }
}
