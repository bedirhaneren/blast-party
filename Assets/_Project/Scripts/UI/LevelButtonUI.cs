using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// One level on the level select: number, earned stars, or a lock. Drawn as a card on the old
    /// grid, or as a round medallion on the roadmap once <see cref="ApplyRoadmapSkin"/> is called.
    /// </summary>
    public class LevelButtonUI : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image panel;
        [SerializeField] Image rim;
        [SerializeField] TMP_Text numberText;
        [SerializeField] GameObject starsRow;
        [SerializeField] Image[] stars = new Image[3];
        [SerializeField] GameObject lockIcon;

        [Header("Unlocked")]
        [SerializeField] Color panelColor = new Color(0.086f, 0.106f, 0.196f, 0.94f);
        [SerializeField] Color rimColor = new Color(1f, 1f, 1f, 0.22f);
        [SerializeField] Color numberColor = Color.white;

        [Header("Completed")]
        [SerializeField] Color completedRimColor = new Color(1f, 0.82f, 0.32f, 0.55f);

        [Header("Locked")]
        [SerializeField] Color lockedPanelColor = new Color(0.06f, 0.07f, 0.13f, 0.72f);
        [SerializeField] Color lockedRimColor = new Color(1f, 1f, 1f, 0.08f);

        [Header("Stars")]
        [SerializeField] Color starEarned = new Color(1f, 0.82f, 0.32f);
        [SerializeField] Color starEmpty = new Color(1f, 1f, 1f, 0.15f);

        RoadmapThemeSO roadmapSkin;

        /// <summary>
        /// Switches this button to the roadmap look: the theme's medallion art replaces the card, and
        /// the number and stars are restyled to read over busy map art. Call before <see cref="Bind"/>.
        /// </summary>
        public void ApplyRoadmapSkin(RoadmapThemeSO theme)
        {
            if (theme == null || theme.nodeUnlockedSprite == null)
                return;
            roadmapSkin = theme;

            // The card's frame and drop shadow are rounded rectangles; the medallion brings its own rim.
            rim.gameObject.SetActive(false);
            var shadow = transform.Find("Shadow");
            if (shadow != null)
                shadow.gameObject.SetActive(false);

            panel.type = Image.Type.Simple;
            panel.preserveAspect = true;

            // A dark outline keeps the number readable on the purple enamel and on the lava glow.
            numberText.fontSize = theme.nodeNumberSize;
            numberText.enableAutoSizing = false;
            numberText.outlineWidth = 0.22f;
            numberText.outlineColor = theme.nodeNumberOutline;
            var numberRect = numberText.rectTransform;
            numberRect.anchoredPosition = new Vector2(0f, 6f);

            // Stars sit on the bottom of the gold rim, like a ribbon, instead of inside the card.
            var starsRect = (RectTransform)starsRow.transform;
            starsRect.anchoredPosition = new Vector2(0f, theme.nodeStarsOffsetY);
            for (int i = 0; i < stars.Length; i++)
            {
                var starRect = stars[i].rectTransform;
                starRect.sizeDelta = new Vector2(theme.nodeStarSize, theme.nodeStarSize);
                float side = i - (stars.Length - 1) * 0.5f;
                // A slight smile curve: the middle star sits lowest and the outer ones lift.
                starRect.anchoredPosition = new Vector2(side * theme.nodeStarSpacing, Mathf.Abs(side) * theme.nodeStarCurve);
                starRect.localRotation = Quaternion.Euler(0f, 0f, -side * 12f);
            }
            starEmpty = theme.nodeStarEmpty;
        }

        public void Bind(int levelId, bool unlocked, bool completed, int earnedStars, Action onClick)
        {
            numberText.text = levelId.ToString();

            button.interactable = unlocked;
            if (unlocked && onClick != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick());
                UiClickSound.Attach(button);
            }

            numberText.gameObject.SetActive(unlocked);
            // A level you have not cleared shows an empty row, so the grid keeps one rhythm.
            starsRow.SetActive(unlocked);
            numberText.color = numberColor;

            for (int i = 0; i < stars.Length; i++)
                stars[i].color = i < earnedStars ? starEarned : starEmpty;

            if (roadmapSkin != null)
            {
                bool hasLockedArt = roadmapSkin.nodeLockedSprite != null;
                panel.sprite = unlocked || !hasLockedArt ? roadmapSkin.nodeUnlockedSprite : roadmapSkin.nodeLockedSprite;
                // The locked medallion has its padlock painted in; without that art, dim the open one.
                panel.color = unlocked || hasLockedArt ? Color.white : roadmapSkin.nodeLockedTint;
                lockIcon.SetActive(!unlocked && !hasLockedArt);
                return;
            }

            lockIcon.SetActive(!unlocked);
            panel.color = unlocked ? panelColor : lockedPanelColor;
            rim.color = unlocked ? (completed ? completedRimColor : rimColor) : lockedRimColor;
        }
    }
}
