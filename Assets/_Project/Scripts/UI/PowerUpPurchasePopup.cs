using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>Premium shared store popup shown from every empty power-up slot.</summary>
    public class PowerUpPurchasePopup : MonoBehaviour
    {
        static PowerUpPurchasePopup instance;

        PowerUpManager manager;
        PowerUpDefinitionSO powerUp;
        CanvasGroup canvasGroup;
        RectTransform card;
        Image powerIcon;
        TMP_Text title;
        TMP_Text balance;
        TMP_Text feedback;
        Button buyButton;
        Coroutine animationRoutine;

        public static void ShowFor(Canvas canvas, PowerUpManager manager,
                                   PowerUpDefinitionSO powerUp, Sprite icon)
        {
            if (instance == null) instance = Create(canvas);
            if (instance == null) return;
            instance.Open(manager, powerUp, icon);
        }

        static PowerUpPurchasePopup Create(Canvas canvas)
        {
            if (canvas == null) return null;

            var overlay = UI("PowerUpPurchasePopup", canvas.transform, typeof(Image), typeof(CanvasGroup));
            Stretch(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.035f, 0.012f, 0.09f, 0.84f);
            var popup = overlay.AddComponent<PowerUpPurchasePopup>();
            popup.canvasGroup = overlay.GetComponent<CanvasGroup>();

            var glow = Image("AmbientGlow", overlay.transform, FindSprite("trophy_glow"));
            Place(glow.rectTransform, new Vector2(0, 40), new Vector2(850, 850));
            glow.color = new Color(0.75f, 0.42f, 1f, 0.42f);
            glow.raycastTarget = false;

            var cardGo = UI("PremiumCard", overlay.transform, typeof(Image));
            popup.card = cardGo.GetComponent<RectTransform>();
            Place(popup.card, Vector2.zero, new Vector2(760, 940));
            var cardImage = cardGo.GetComponent<Image>();
            cardImage.sprite = FindSprite("win_panel");
            cardImage.preserveAspect = true;
            cardImage.color = Color.white;

            popup.title = Label("Title", cardGo.transform, "POWER-UP STORE", 46,
                                new Vector2(0, 310), new Vector2(600, 80));
            popup.title.color = new Color(1f, 0.91f, 0.55f);
            popup.title.outlineColor = new Color32(54, 16, 85, 255);
            popup.title.outlineWidth = 0.2f;

            var iconGlow = Image("IconGlow", cardGo.transform, FindSprite("trophy_glow"));
            Place(iconGlow.rectTransform, new Vector2(0, 125), new Vector2(350, 350));
            iconGlow.color = new Color(1f, 0.77f, 0.25f, 0.55f);
            iconGlow.raycastTarget = false;

            popup.powerIcon = Image("PowerIcon", cardGo.transform, null);
            Place(popup.powerIcon.rectTransform, new Vector2(0, 135), new Vector2(225, 225));
            popup.powerIcon.preserveAspect = true;
            popup.powerIcon.raycastTarget = false;

            Label("Offer", cardGo.transform, "GET 1 EXTRA USE", 31,
                  new Vector2(0, -20), new Vector2(570, 62));

            var balancePill = UI("BalancePill", cardGo.transform, typeof(Image));
            Place(balancePill.GetComponent<RectTransform>(), new Vector2(0, -105), new Vector2(390, 70));
            balancePill.GetComponent<Image>().color = new Color(0.13f, 0.035f, 0.24f, 0.86f);
            var balanceCoin = Image("Coin", balancePill.transform, FindSprite("coin_icon"));
            Place(balanceCoin.rectTransform, new Vector2(-130, 0), new Vector2(52, 52));
            balanceCoin.preserveAspect = true;
            popup.balance = Label("Balance", balancePill.transform, "", 29,
                                  new Vector2(25, 0), new Vector2(260, 55));

            popup.feedback = Label("Feedback", cardGo.transform, "", 25,
                                   new Vector2(0, -165), new Vector2(560, 55));
            popup.feedback.color = new Color(1f, 0.55f, 0.58f);

            popup.buyButton = SpriteButton("BuyButton", cardGo.transform, FindSprite("claim_button"),
                                           new Vector2(0, -275), new Vector2(500, 145));
            var priceCoin = Image("Coin", popup.buyButton.transform, FindSprite("coin_icon"));
            Place(priceCoin.rectTransform, new Vector2(-125, 2), new Vector2(62, 62));
            priceCoin.preserveAspect = true;
            Label("BuyText", popup.buyButton.transform, $"{PowerUpInventory.ChargePrice}   BUY", 38,
                  new Vector2(35, 3), new Vector2(330, 80));
            popup.buyButton.onClick.AddListener(popup.Buy);

            var close = SpriteButton("CloseButton", cardGo.transform, FindSprite("claim_x2_button"),
                                     new Vector2(0, -385), new Vector2(250, 82));
            Label("CloseText", close.transform, "CANCEL", 27, Vector2.zero, new Vector2(210, 55));
            close.onClick.AddListener(popup.Hide);

            overlay.SetActive(false);
            return popup;
        }

        void Open(PowerUpManager owner, PowerUpDefinitionSO definition, Sprite icon)
        {
            manager = owner;
            powerUp = definition;
            powerIcon.sprite = icon;
            title.text = definition.displayName.ToUpperInvariant();
            feedback.text = "";
            Refresh();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            card.localScale = Vector3.one * 0.72f;
            float elapsed = 0f;
            const float duration = 0.34f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                canvasGroup.alpha = Mathf.Clamp01(t * 1.8f);
                float scale = t < 0.72f
                    ? Mathf.Lerp(0.72f, 1.07f, Smooth(t / 0.72f))
                    : Mathf.Lerp(1.07f, 1f, Smooth((t - 0.72f) / 0.28f));
                card.localScale = Vector3.one * scale;
                yield return null;
            }
            canvasGroup.alpha = 1f;
            card.localScale = Vector3.one;
            animationRoutine = null;
        }

        void Buy()
        {
            if (manager.TryPurchaseCharge(powerUp)) { Hide(); return; }
            feedback.text = "NOT ENOUGH GOLD";
            Refresh();
        }

        void Refresh()
        {
            int coins = ServiceLocator.TryGet<EconomyManager>(out var economy) ? economy.Coins : 0;
            balance.text = coins.ToString("N0");
            buyButton.interactable = PowerUpInventory.CanAffordCharge();
        }

        public void Hide()
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = null;
            gameObject.SetActive(false);
        }

        static Sprite FindSprite(string assetName)
        {
            return Resources.FindObjectsOfTypeAll<Sprite>()
                .FirstOrDefault(sprite => sprite != null &&
                    string.Equals(sprite.name, assetName, System.StringComparison.OrdinalIgnoreCase));
        }

        static Image Image(string name, Transform parent, Sprite sprite)
        {
            var image = UI(name, parent, typeof(Image)).GetComponent<Image>();
            image.sprite = sprite;
            return image;
        }

        static GameObject UI(string name, Transform parent, params System.Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            foreach (var component in components) go.AddComponent(component);
            return go;
        }

        static TMP_Text Label(string name, Transform parent, string value, float size,
                              Vector2 position, Vector2 dimensions)
        {
            var text = UI(name, parent, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(16, size * 0.7f);
            text.fontSizeMax = size;
            Place(text.rectTransform, position, dimensions);
            return text;
        }

        static Button SpriteButton(string name, Transform parent, Sprite sprite,
                                   Vector2 position, Vector2 size)
        {
            var go = UI(name, parent, typeof(Image), typeof(Button));
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            Place(go.GetComponent<RectTransform>(), position, size);
            var button = go.GetComponent<Button>();
            UiClickSound.Attach(button);
            return button;
        }

        static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
