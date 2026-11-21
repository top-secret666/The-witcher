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
        [SerializeField] List<string> sceneOrder = new List<string> { "01_Awakening", "02_Dialogue" };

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
            string current = SceneManager.GetActiveScene().name;
            int index = sceneOrder != null ? sceneOrder.IndexOf(current) : -1;
            if (index < 0)
            {
                Debug.LogWarning($"GameFlow: сцена «{current}» не найдена в списке.", this);
                return;
            }

            int next = index + 1;
            if (next >= sceneOrder.Count)
            {
                Debug.Log("GameFlow: это последняя сцена в списке.", this);
                return;
            }

            SceneManager.LoadScene(sceneOrder[next]);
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
