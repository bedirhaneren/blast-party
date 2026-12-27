using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>One card on the level select grid: number, earned stars, or a lock.</summary>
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

            lockIcon.SetActive(!unlocked);
            numberText.gameObject.SetActive(unlocked);
            // A level you have not cleared shows an empty row, so the grid keeps one rhythm.
            starsRow.SetActive(unlocked);

            panel.color = unlocked ? panelColor : lockedPanelColor;
            rim.color = unlocked ? (completed ? completedRimColor : rimColor) : lockedRimColor;
            numberText.color = numberColor;

            for (int i = 0; i < stars.Length; i++)
                stars[i].color = i < earnedStars ? starEarned : starEmpty;
        }
    }
}
