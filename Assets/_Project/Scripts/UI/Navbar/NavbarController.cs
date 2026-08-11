using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public enum NavbarTab
    {
        Shop,
        Home,
        Soon
    }

    public sealed class NavbarController : MonoBehaviour
    {
        [Serializable]
        public sealed class TabView
        {
            public NavbarTab tab;
            public Button button;
            public RectTransform root;
            public RectTransform icon;
            public TMP_Text label;

            [Tooltip("Per tab because the three icons are different shapes: the castle is tall and " +
                     "narrow, the shop and the medal are square, so one shared pair of scales would " +
                     "either shrink the castle or push the square icons out past the arch.")]
            public float normalIconScale = 0.62f;
            public float selectedIconScale = 1f;
            public float normalIconY = 115f;
            public float selectedIconY = 253f;

            [NonSerialized] public Coroutine animation;
            [NonSerialized] public UnityAction clickAction;
        }

        [Header("Shared panels")]
        [SerializeField] Image background;
        [SerializeField] Image selectedBackground;
        [SerializeField] RectTransform selectedPanel;
        [SerializeField] Sprite normalTabSprite;
        [SerializeField] Sprite selectedTabSprite;

        [Header("Tabs")]
        [SerializeField] TabView shopTab;
        [SerializeField] TabView homeTab;
        [SerializeField] TabView soonTab;

        [Header("Main menu pages")]
        [SerializeField] GameObject shopPage;
        [SerializeField] GameObject homePage;

        [Header("Animation")]
        [SerializeField, Min(0.01f)] float transitionDuration = 0.2f;
        [SerializeField] float normalLabelY = 55f;
        [SerializeField] float selectedLabelY = 88f;
        [Tooltip("Only the open tab is named, the way the reference navbar does it. " +
                 "Raise this if every tab should keep its caption.")]
        [SerializeField, Range(0f, 1f)] float normalLabelAlpha = 0f;
        [SerializeField, Range(0f, 1f)] float selectedLabelAlpha = 1f;
        [SerializeField] NavbarTab initialTab = NavbarTab.Home;

        Coroutine panelAnimation;
        public NavbarTab SelectedTab { get; private set; }

        void Awake()
        {
            if (background != null) background.sprite = normalTabSprite;
            if (selectedBackground != null) selectedBackground.sprite = selectedTabSprite;

            Bind(shopTab);
            Bind(homeTab);
            Bind(soonTab);
            ApplyImmediate(initialTab, true);
        }

        void OnDestroy()
        {
            Unbind(shopTab);
            Unbind(homeTab);
            Unbind(soonTab);
        }

        public void SelectTab(NavbarTab tab)
        {
            SelectedTab = tab;
            AnimateSelectedPanel(tab);
            Animate(shopTab, tab == NavbarTab.Shop);
            Animate(homeTab, tab == NavbarTab.Home);
            Animate(soonTab, tab == NavbarTab.Soon);
            ApplyPage(tab);
        }

        void Bind(TabView view)
        {
            if (view?.button == null) return;
            view.clickAction = () => SelectTab(view.tab);
            view.button.onClick.AddListener(view.clickAction);
        }

        void Unbind(TabView view)
        {
            if (view?.button != null && view.clickAction != null)
                view.button.onClick.RemoveListener(view.clickAction);
        }

        void ApplyImmediate(NavbarTab tab, bool applyPage)
        {
            SelectedTab = tab;
            SetPanelPosition(tab);
            SetState(shopTab, tab == NavbarTab.Shop);
            SetState(homeTab, tab == NavbarTab.Home);
            SetState(soonTab, tab == NavbarTab.Soon);
            if (applyPage) ApplyPage(tab);
        }

        void ApplyPage(NavbarTab tab)
        {
            // Soon is intentionally visual-only and leaves the current menu page untouched.
            if (tab == NavbarTab.Soon) return;
            if (shopPage != null) shopPage.SetActive(tab == NavbarTab.Shop);
            if (homePage != null) homePage.SetActive(tab == NavbarTab.Home);
        }

        void SetPanelPosition(NavbarTab tab)
        {
            if (selectedPanel == null) return;
            selectedPanel.anchoredPosition = new Vector2(GetPanelX(tab), selectedPanel.anchoredPosition.y);
        }

        float GetPanelX(NavbarTab tab)
        {
            var width = ((RectTransform)transform).rect.width;
            if (width <= 0f) width = 1080f;
            return ((int)tab - 1) * (width / 3f);
        }

        void AnimateSelectedPanel(NavbarTab tab)
        {
            if (selectedPanel == null) return;
            if (panelAnimation != null) StopCoroutine(panelAnimation);
            panelAnimation = StartCoroutine(AnimatePanel(GetPanelX(tab)));
        }

        IEnumerator AnimatePanel(float targetX)
        {
            var start = selectedPanel.anchoredPosition;
            var target = new Vector2(targetX, start.y);
            var elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Smooth(elapsed / transitionDuration);
                selectedPanel.anchoredPosition = Vector2.Lerp(start, target, t);
                yield return null;
            }

            selectedPanel.anchoredPosition = target;
            panelAnimation = null;
        }

        void SetState(TabView view, bool selected)
        {
            if (view == null) return;

            if (view.icon != null)
            {
                view.icon.localScale = Vector3.one * (selected ? view.selectedIconScale : view.normalIconScale);
                view.icon.anchoredPosition = new Vector2(view.icon.anchoredPosition.x, selected ? view.selectedIconY : view.normalIconY);
            }

            if (view.label != null)
            {
                var rect = view.label.rectTransform;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, selected ? selectedLabelY : normalLabelY);
                view.label.alpha = selected ? selectedLabelAlpha : normalLabelAlpha;
            }
        }

        void Animate(TabView view, bool selected)
        {
            if (view == null) return;
            if (view.animation != null) StopCoroutine(view.animation);
            view.animation = StartCoroutine(AnimateState(view, selected));
        }

        IEnumerator AnimateState(TabView view, bool selected)
        {
            var startScale = view.icon != null ? view.icon.localScale.x : 1f;
            var startIcon = view.icon != null ? view.icon.anchoredPosition : Vector2.zero;
            var startLabel = view.label != null ? view.label.rectTransform.anchoredPosition : Vector2.zero;
            var startAlpha = view.label != null ? view.label.alpha : 1f;
            var targetScale = selected ? view.selectedIconScale : view.normalIconScale;
            var targetIcon = new Vector2(startIcon.x, selected ? view.selectedIconY : view.normalIconY);
            var targetLabel = new Vector2(startLabel.x, selected ? selectedLabelY : normalLabelY);
            var targetAlpha = selected ? selectedLabelAlpha : normalLabelAlpha;
            var elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Smooth(elapsed / transitionDuration);

                if (view.icon != null)
                {
                    view.icon.localScale = Vector3.one * Mathf.Lerp(startScale, targetScale, t);
                    view.icon.anchoredPosition = Vector2.Lerp(startIcon, targetIcon, t);
                }

                if (view.label != null)
                {
                    view.label.rectTransform.anchoredPosition = Vector2.Lerp(startLabel, targetLabel, t);
                    view.label.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                }

                yield return null;
            }

            SetState(view, selected);
            view.animation = null;
        }

        static float Smooth(float value)
        {
            var t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }
    }
}
