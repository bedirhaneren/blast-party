using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    public class LevelSelectController : MonoBehaviour
    {
        [SerializeField] LevelDataSO[] levels;
        [SerializeField] RectTransform buttonContainer;
        [SerializeField] LevelButtonUI buttonPrefab;

        [Header("Roadmap")]
        [Tooltip("Map themes from the bottom of the map up. Each covers its own segment count and the " +
                 "last one repeats. Leave empty to fall back to the old grid of cards.")]
        [SerializeField] RoadmapThemeSO[] roadmapThemes;

        [Tooltip("Height of the dark fade under the header, in canvas units.")]
        [SerializeField] float headerFadeHeight = 380f;

        // The level button prefab is authored for a 240-unit grid cell; the roadmap scales it from there.
        const float ButtonAuthoredSize = 240f;

        readonly List<Segment> segments = new List<Segment>();
        readonly List<Node> nodes = new List<Node>();
        ScrollRect scrollRect;
        RectTransform viewport;
        float laidOutWidth = -1f;
        int focusLevelIndex = -1;
        bool focusLevelCompleted;
        float nodeBaseScale = 1f;

        struct Segment
        {
            public RectTransform rect;
            public RoadmapThemeSO theme;
        }

        struct Node
        {
            public RectTransform rect;
            public int segment;
            public int slot;
        }

        void Awake()
        {
            PlayerServices.EnsureRegistered();
        }

        void Start()
        {
            BuildButtons();
        }

        void LateUpdate()
        {
            // The web build resizes with the browser window; keep the map filling the width.
            if (viewport != null && segments.Count > 0 && !Mathf.Approximately(viewport.rect.width, laidOutWidth))
                LayoutRoadmap(scrollToFocus: false);

            // The next level to play breathes gently, so the eye finds it on a busy map.
            if (focusLevelIndex >= 0 && focusLevelIndex < nodes.Count && !focusLevelCompleted)
            {
                float pulse = nodeBaseScale * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 3.2f));
                nodes[focusLevelIndex].rect.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        void BuildButtons()
        {
            if (buttonPrefab == null || buttonContainer == null)
            {
                Debug.LogError($"[LevelSelectController] Button prefab or container is not assigned on '{name}'.", this);
                return;
            }

            var progression = ServiceLocator.Get<ProgressionManager>();
            bool useRoadmap = HasUsableTheme();
            if (useRoadmap)
                PrepareRoadmap();

            int placed = 0;
            foreach (var level in levels)
            {
                // A gap in the inspector list should cost one button, not the whole screen.
                if (level == null)
                {
                    Debug.LogWarning($"[LevelSelectController] Empty slot in the level list on '{name}'; skipping it.", this);
                    continue;
                }

                var card = Instantiate(buttonPrefab, buttonContainer);
                card.name = $"LevelButton_{level.levelId}";

                bool unlocked = progression.IsUnlocked(level.levelId);
                if (useRoadmap)
                    card.ApplyRoadmapSkin(ThemeForLevel(placed));
                var captured = level;
                card.Bind(
                    level.levelId,
                    unlocked,
                    progression.IsCompleted(level.levelId),
                    progression.GetBestStars(level.levelId),
                    () => SelectLevel(captured));

                if (useRoadmap)
                {
                    AddNode((RectTransform)card.transform, placed);
                    // The map opens on the furthest level the player can reach.
                    if (unlocked)
                    {
                        focusLevelIndex = placed;
                        focusLevelCompleted = progression.IsCompleted(level.levelId);
                    }
                }

                placed++;
            }

            if (useRoadmap)
                LayoutRoadmap(scrollToFocus: true);
        }

        // ---- Roadmap ----------------------------------------------------------------------------

        bool HasUsableTheme()
        {
            if (roadmapThemes == null)
                return false;
            foreach (var theme in roadmapThemes)
                if (theme != null && theme.IsUsable)
                    return true;
            return false;
        }

        /// <summary>The theme for the n-th segment from the bottom; the last theme repeats.</summary>
        RoadmapThemeSO ThemeForSegment(int segmentIndex)
        {
            RoadmapThemeSO last = null;
            int start = 0;
            foreach (var theme in roadmapThemes)
            {
                if (theme == null || !theme.IsUsable)
                    continue;
                last = theme;
                int count = Mathf.Max(1, theme.segmentCount);
                if (segmentIndex < start + count)
                    return theme;
                start += count;
            }
            return last;
        }

        /// <summary>The theme of the segment that the n-th level lands on.</summary>
        RoadmapThemeSO ThemeForLevel(int levelIndex)
        {
            int segmentIndex = 0;
            while (true)
            {
                var theme = ThemeForSegment(segmentIndex);
                if (levelIndex < theme.SlotCount)
                    return theme;
                levelIndex -= theme.SlotCount;
                segmentIndex++;
            }
        }

        void PrepareRoadmap()
        {
            // The grid layout and its size fitter would fight the hand placement below.
            if (buttonContainer.TryGetComponent<GridLayoutGroup>(out var grid))
                grid.enabled = false;
            if (buttonContainer.TryGetComponent<ContentSizeFitter>(out var fitter))
                fitter.enabled = false;

            scrollRect = buttonContainer.GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;

                // The map is the screen: let the scroll view fill its parent and sit behind the header.
                var scrollRectTransform = (RectTransform)scrollRect.transform;
                scrollRectTransform.anchorMin = Vector2.zero;
                scrollRectTransform.anchorMax = Vector2.one;
                scrollRectTransform.offsetMin = Vector2.zero;
                scrollRectTransform.offsetMax = Vector2.zero;
                scrollRectTransform.SetAsFirstSibling();
                scrollRect.movementType = ScrollRect.MovementType.Clamped;

                AddHeaderFade(scrollRectTransform);
            }
            else
            {
                viewport = (RectTransform)buttonContainer.parent;
            }
        }

        void AddHeaderFade(RectTransform scrollRectTransform)
        {
            Sprite fade = null;
            foreach (var theme in roadmapThemes)
                if (theme != null && theme.headerFade != null) { fade = theme.headerFade; break; }
            if (fade == null)
                return;

            var go = new GameObject("RoadmapHeaderFade", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(scrollRectTransform.parent, false);
            rt.SetSiblingIndex(scrollRectTransform.GetSiblingIndex() + 1);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, headerFadeHeight);
            rt.anchoredPosition = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.sprite = fade;
            image.raycastTarget = false;
        }

        void AddNode(RectTransform cardRect, int levelIndex)
        {
            // Fill segments bottom-up; a new segment starts once the current one is out of slots.
            int segmentIndex = 0;
            int slot = levelIndex;
            while (true)
            {
                EnsureSegment(segmentIndex);
                int count = segments[segmentIndex].theme.SlotCount;
                if (slot < count)
                    break;
                slot -= count;
                segmentIndex++;
            }

            cardRect.anchorMin = Vector2.zero;
            cardRect.anchorMax = Vector2.zero;
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(ButtonAuthoredSize, ButtonAuthoredSize);
            nodes.Add(new Node { rect = cardRect, segment = segmentIndex, slot = slot });
        }

        void EnsureSegment(int index)
        {
            while (segments.Count <= index)
            {
                var theme = ThemeForSegment(segments.Count);
                var go = new GameObject($"RoadmapSegment_{segments.Count}", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(buttonContainer, false);
                // Art sits under every level button, and lower segments under higher ones.
                rt.SetSiblingIndex(segments.Count);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;

                var image = go.GetComponent<Image>();
                image.sprite = theme.segmentSprite;
                image.raycastTarget = false;

                segments.Add(new Segment { rect = rt, theme = theme });
            }
        }

        void LayoutRoadmap(bool scrollToFocus)
        {
            if (segments.Count == 0 || viewport == null)
                return;

            Canvas.ForceUpdateCanvases();
            float width = viewport.rect.width;
            if (width <= 0f)
                return;
            laidOutWidth = width;

            var bottoms = new float[segments.Count];
            float y = 0f;
            for (int i = 0; i < segments.Count; i++)
            {
                float height = segments[i].theme.SegmentHeight(width);
                bottoms[i] = y;
                // One unit of overlap hides any hairline gap between segments.
                segments[i].rect.sizeDelta = new Vector2(width, height + 1f);
                segments[i].rect.anchoredPosition = new Vector2(0f, y);
                y += height;
            }
            float totalHeight = y;
            buttonContainer.sizeDelta = new Vector2(buttonContainer.sizeDelta.x, totalHeight);

            foreach (var node in nodes)
            {
                var theme = segments[node.segment].theme;
                float height = theme.SegmentHeight(width);
                var slot = theme.slots[node.slot];
                node.rect.anchoredPosition = new Vector2(
                    slot.x * width + theme.buttonOffset.x * width,
                    bottoms[node.segment] + slot.y * height + theme.buttonOffset.y * width);
                float scale = theme.buttonWidthFraction * width / ButtonAuthoredSize;
                node.rect.localScale = new Vector3(scale, scale, 1f);
                nodeBaseScale = scale;
            }

            if (scrollToFocus)
                ScrollTo(focusLevelIndex >= 0 ? focusLevelIndex : 0, totalHeight);
        }

        void ScrollTo(int nodeIndex, float totalHeight)
        {
            if (nodeIndex >= nodes.Count)
                return;

            float viewHeight = viewport.rect.height;
            float nodeFromBottom = nodes[nodeIndex].rect.anchoredPosition.y;
            // The content hangs from its top edge, so a larger y shows a lower part of the map.
            float top = totalHeight - nodeFromBottom - viewHeight * 0.5f;
            float maxScroll = Mathf.Max(0f, totalHeight - viewHeight);
            var position = buttonContainer.anchoredPosition;
            position.y = Mathf.Clamp(top, 0f, maxScroll);
            buttonContainer.anchoredPosition = position;
            if (scrollRect != null)
                scrollRect.StopMovement();
        }

        // ---- Navigation -------------------------------------------------------------------------

        void SelectLevel(LevelDataSO level)
        {
            LevelSelection.PendingLevel = level;
            GameManager.EnsureExists().GoToGameplay();
        }

        public void OnHomePressed()
        {
            GameManager.EnsureExists().GoToMainMenu();
        }
    }
}
