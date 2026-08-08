using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Bottom navigation bar: one tab per page, only the selected page stays enabled.</summary>
    public class MainMenuNav : MonoBehaviour
    {
        [Serializable]
        public class Tab
        {
            public string name;
            public Button button;
            public GameObject page;
            public Image icon;
            public TMP_Text label;
            public Image highlight;
        }

        [SerializeField] Tab[] tabs;
        [SerializeField] int defaultTab;

        [Header("Look")]
        [SerializeField] Color activeTint = new Color(1f, 0.82f, 0.32f);
        [SerializeField] Color inactiveTint = new Color(1f, 1f, 1f, 0.42f);
        [SerializeField] Color activeHighlight = new Color(1f, 1f, 1f, 0.10f);

        int selected = -1;

        void Awake()
        {
            if (tabs == null || tabs.Length == 0)
            {
                Debug.LogError($"[MainMenuNav] No tabs configured on '{name}'. Disabling.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                if (tabs[i].button != null)
                    tabs[i].button.onClick.AddListener(() => Select(index));
            }

            Select(Mathf.Clamp(defaultTab, 0, tabs.Length - 1));
        }

        public void Select(int index)
        {
            if (index == selected) return;
            selected = index;

            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                bool isActive = i == index;

                if (tab.page != null) tab.page.SetActive(isActive);
                if (tab.icon != null) tab.icon.color = isActive ? activeTint : inactiveTint;
                if (tab.label != null) tab.label.color = isActive ? activeTint : inactiveTint;
                if (tab.highlight != null)
                    tab.highlight.color = isActive ? activeHighlight : new Color(activeHighlight.r, activeHighlight.g, activeHighlight.b, 0f);
            }
        }
    }
}
