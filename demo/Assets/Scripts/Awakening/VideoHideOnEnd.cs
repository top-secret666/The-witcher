using UnityEngine;
using UnityEngine.Video;

namespace Karkas.Awakening
{
    /// <summary>
    /// Гифка в прототипе не зациклена: после последнего кадра renderWake ничего не рисует.
    /// Скорость как у гифки на цикле 33 мс: playbackSpeed = 16/33.
    /// Наш mp4 5 с при этой скорости длится ≈ 10,3 с и покрывает сцену 6,6 с.
    /// Если клип всё же кончится раньше — кадр гаснет (как «ничего не рисуем» в Java).
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public class VideoHideOnEnd : MonoBehaviour
    {
        VideoPlayer player;

        public bool Finished { get; private set; }

        void Awake()
        {
            player = GetComponent<VideoPlayer>();
            player.isLooping = false;
            player.playbackSpeed = WakeTimeline.VideoPlaybackSpeed;
            player.loopPointReached += OnEnded;
        }

        void OnDestroy()
        {
            if (player != null)
                player.loopPointReached -= OnEnded;
        }

        void OnEnded(VideoPlayer source)
        {
            Finished = true;
        }
    }
}
