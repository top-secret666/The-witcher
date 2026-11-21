using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Karkas.Core;

namespace Karkas.World
{
    /// <summary>Крошечный инвентарь: предметы и флаги в StoryState, список текстом на экране.</summary>
    public class SimpleInventory : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text listText;

        struct Entry
        {
            public string flag;
            public string title;
        }

        static readonly Entry[] Catalog =
        {
            new Entry { flag = StoryFlags.CanStealPhrases, title = "Умение: воровать фразы" },
            new Entry { flag = StoryFlags.HasFirstWords, title = "Первые слова" },
            new Entry { flag = StoryFlags.HasReceipt, title = "Расписка" },
            new Entry { flag = StoryFlags.HasMap, title = "Карта" },
            new Entry { flag = StoryFlags.HasContract, title = "Контракт" }
        };

        void Start()
        {
            Refresh();
        }

        public void Add(string flag, string titleIfNew)
        {
            if (StoryState.Active != null)
                StoryState.Active.SetFlag(flag);
            Refresh();
        }

        public void Refresh()
        {
            var lines = new List<string>();
            StoryState state = StoryState.Active;
            if (state != null)
            {
                for (int i = 0; i < Catalog.Length; i++)
                {
                    if (state.HasFlag(Catalog[i].flag))
                        lines.Add("• " + Catalog[i].title);
                }
            }

            bool show = lines.Count > 0;
            if (root != null)
                root.SetActive(show);
            if (listText != null)
                listText.text = show ? "С собой\n" + string.Join("\n", lines) : "";
        }
    }
}
