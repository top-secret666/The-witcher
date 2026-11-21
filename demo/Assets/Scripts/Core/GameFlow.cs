using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Karkas.Core
{
    /// <summary>
    /// Простой порядок сцен: знает список имён и умеет загрузить следующую.
    /// Сцены сами друг о друге не знают.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Instance { get; private set; }

        [Tooltip("Имена сцен в Build Settings, по порядку. Первая — 01_Awakening.")]
        [SerializeField] List<string> sceneOrder = new List<string> { "01_Awakening", "02_Swamp", "03_Duke" };

        [SerializeField] StoryState storyState;
        [Tooltip("Копия ассета на время игры, чтобы счётчики не сохранились в файл сами.")]
        [SerializeField] bool cloneStoryStateOnPlay = true;
        [SerializeField] bool dontDestroyOnLoad = true;

        StoryState runtimeState;

        public StoryState State => runtimeState != null ? runtimeState : storyState;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (dontDestroyOnLoad)
                DontDestroyOnLoad(gameObject);

            runtimeState = storyState;
            if (storyState != null && cloneStoryStateOnPlay)
            {
                runtimeState = Instantiate(storyState);
                runtimeState.name = storyState.name + " (Runtime)";
                runtimeState.ResetState();
            }

            if (runtimeState != null)
                StoryState.SetActive(runtimeState);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void LoadNext()
        {
            LoadNextOr(null);
        }

        /// <summary>
        /// Грузит следующую сцену из списка. Если GameFlow нет или текущей сцены
        /// в списке нет — грузит fallback (для болота это 03_Duke).
        /// </summary>
        public static void LoadNextOr(string fallbackScene)
        {
            if (Instance != null)
            {
                string current = SceneManager.GetActiveScene().name;
                int index = Instance.sceneOrder != null ? Instance.sceneOrder.IndexOf(current) : -1;
                if (index >= 0 && Instance.sceneOrder != null && index + 1 < Instance.sceneOrder.Count)
                {
                    string next = Instance.sceneOrder[index + 1];
                    if (!string.IsNullOrEmpty(next))
                    {
                        SceneManager.LoadScene(next);
                        return;
                    }
                }
            }

            if (!string.IsNullOrEmpty(fallbackScene))
                SceneManager.LoadScene(fallbackScene);
            else
                Debug.LogWarning("GameFlow: некуда переходить.");
        }

        public void LoadSceneByName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;
            SceneManager.LoadScene(sceneName);
        }

        public void ReloadCurrent()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
