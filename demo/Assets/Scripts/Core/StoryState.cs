using System.Collections.Generic;
using UnityEngine;
using Karkas.Dialogue;

namespace Karkas.Core
{
    /// <summary>
    /// Счётчик «жестокое / милосердное» и флаги. От него позже зависит форма рта в финале.
    /// Откуда идея: Chapter1Save / VnChoiceEffects (там были suspicion и trust).
    /// В Play Mode лучше работать с копией, чтобы значения не записались в сам ассет.
    /// </summary>
    [CreateAssetMenu(fileName = "StoryState", menuName = "Karkas/Story State")]
    public class StoryState : ScriptableObject
    {
        static StoryState active;

        /// <summary>Текущее состояние. Назначает GameFlow при старте.</summary>
        public static StoryState Active => active;

        [SerializeField] int cruelCount;
        [SerializeField] int mercifulCount;
        [SerializeField] List<string> flags = new List<string>();

        public int CruelCount => cruelCount;
        public int MercifulCount => mercifulCount;

        /// <summary>Больше нуля — чаще выбирали милосердное. Пригодится для формы рта.</summary>
        public int MouthBias => mercifulCount - cruelCount;

        public static void SetActive(StoryState state)
        {
            active = state;
        }

        public void ResetState()
        {
            cruelCount = 0;
            mercifulCount = 0;
            if (flags != null)
                flags.Clear();
        }

        public void ApplyEffect(ChoiceEffect effect)
        {
            if (effect == ChoiceEffect.Cruel)
                cruelCount++;
            else if (effect == ChoiceEffect.Merciful)
                mercifulCount++;
        }

        public bool HasFlag(string id)
        {
            return !string.IsNullOrEmpty(id) && flags != null && flags.Contains(id);
        }

        public void SetFlag(string id)
        {
            if (string.IsNullOrEmpty(id))
                return;
            if (flags == null)
                flags = new List<string>();
            if (!flags.Contains(id))
                flags.Add(id);
        }

        public void ClearFlag(string id)
        {
            if (flags != null && !string.IsNullOrEmpty(id))
                flags.Remove(id);
        }
    }
}
