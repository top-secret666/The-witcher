using UnityEngine;

namespace Karkas.World
{
    /// <summary>
    /// Блокирует ходьбу и взаимодействие, пока открыт оверлей, диалог или финальный экран.
    /// Сбрасывается при загрузке сцены, чтобы статика не пережила переход.
    /// </summary>
    public static class GameplayLock
    {
        static int depth;

        public static bool IsLocked => depth > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            depth = 0;
        }

        public static void Clear()
        {
            depth = 0;
        }

        public static void Push()
        {
            depth++;
        }

        public static void Pop()
        {
            if (depth > 0)
                depth--;
        }
    }
}
