using System.Collections;
using UnityEngine;
using TMPro;

namespace Karkas.World
{
    /// <summary>Короткое сообщение по центру экрана, например про новое умение.</summary>
    public class ToastNotice : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text label;
        [SerializeField] float defaultSeconds = 2.6f;

        Coroutine routine;

        void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        public void Show(string text)
        {
            Show(text, defaultSeconds);
        }

        public void Show(string text, float seconds)
        {
            if (routine != null)
                StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine(text, seconds));
        }

        IEnumerator ShowRoutine(string text, float seconds)
        {
            if (label != null)
                label.text = text;
            if (root != null)
                root.SetActive(true);
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, seconds));
            if (root != null)
                root.SetActive(false);
            routine = null;
        }
    }
}
