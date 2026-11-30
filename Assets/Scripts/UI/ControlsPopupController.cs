using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FarmingSystem.UI
{
    /// <summary>
    /// Replaces the static upper-left ControlsGuide HUD card with a centered,
    /// animated pop-up modal (with an X close button) shown once at the start
    /// of each new game session.
    /// </summary>
    public class ControlsPopupController : MonoBehaviour
    {
        private static bool hookRegistered;
        private static bool shownThisRun;
        private static bool hasPendingPopup;
        private static Transform pendingCanvasTransform;
        private static Image pendingSourceBg;
        private static Text pendingSourceText;

        private CanvasGroup backdropGroup;
        private RectTransform cardRect;
        private bool isClosing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneHook()
        {
            if (hookRegistered) return;
            hookRegistered = true;
            SceneManager.sceneLoaded += OnSceneLoaded;

            // Handle initial scene on Play
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "MainMenu")
            {
                shownThisRun = false;
                hasPendingPopup = false;
                return;
            }

            GameObject guideObj = GameObject.Find("ControlsGuide");
            if (guideObj == null) return;

            // Always remove the static upper-left corner guide from the HUD
            guideObj.SetActive(false);

            if (shownThisRun) return;
            shownThisRun = true;

            Canvas parentCanvas = guideObj.GetComponentInParent<Canvas>();
            if (parentCanvas == null) return;

            Text sourceText = guideObj.GetComponentInChildren<Text>(true);
            Image sourceBg = guideObj.GetComponent<Image>();

            // Defer until after the Chapter 1 title flash transition if QuotaManager/Chapter1 is present
            if (Object.FindObjectOfType<QuotaManager>() != null || Object.FindObjectOfType<Chapter1ObjectiveHUD>() != null)
            {
                hasPendingPopup = true;
                pendingCanvasTransform = parentCanvas.transform;
                pendingSourceBg = sourceBg;
                pendingSourceText = sourceText;
                return;
            }

            CreatePopup(parentCanvas.transform, sourceBg, sourceText);
        }

        /// <summary>
        /// Shows the deferred Controls popup after the Chapter 1 flash transition completes.
        /// </summary>
        public static void ShowPendingPopup()
        {
            if (!hasPendingPopup || pendingCanvasTransform == null) return;
            hasPendingPopup = false;
            CreatePopup(pendingCanvasTransform, pendingSourceBg, pendingSourceText);
            pendingCanvasTransform = null;
            pendingSourceBg = null;
            pendingSourceText = null;
        }

        private static void CreatePopup(Transform canvasTransform, Image sourceBg, Text sourceText)
        {
            // Fullscreen dimmed backdrop
            GameObject backdropObj = new GameObject("ControlsPopupBackdrop");
            backdropObj.transform.SetParent(canvasTransform, false);
            backdropObj.transform.SetAsLastSibling();

            RectTransform bdRect = backdropObj.AddComponent<RectTransform>();
            bdRect.anchorMin = Vector2.zero;
            bdRect.anchorMax = Vector2.one;
            bdRect.offsetMin = Vector2.zero;
            bdRect.offsetMax = Vector2.zero;

            Image bdImg = backdropObj.AddComponent<Image>();
            bdImg.color = new Color(0.08f, 0.05f, 0.03f, 0.58f);

            CanvasGroup cg = backdropObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // Centered parchment card
            GameObject cardObj = new GameObject("ControlsPopupCard");
            cardObj.transform.SetParent(backdropObj.transform, false);

            RectTransform cardRT = cardObj.AddComponent<RectTransform>();
            cardRT.anchorMin = new Vector2(0.5f, 0.5f);
            cardRT.anchorMax = new Vector2(0.5f, 0.5f);
            cardRT.pivot = new Vector2(0.5f, 0.5f);
            cardRT.anchoredPosition = Vector2.zero;
            cardRT.sizeDelta = new Vector2(440f, 300f);
            cardRT.localScale = Vector3.one * 0.65f;

            Image cardImg = cardObj.AddComponent<Image>();
            if (sourceBg != null && sourceBg.sprite != null)
            {
                cardImg.sprite = sourceBg.sprite;
                cardImg.type = sourceBg.type;
                cardImg.color = new Color(1f, 0.98f, 0.94f, 1f);
            }
            else
            {
                cardImg.color = new Color(0.95f, 0.90f, 0.78f, 1f);
            }

            Shadow shadow = cardObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.07f, 0.04f, 0.65f);
            shadow.effectDistance = new Vector2(4f, -6f);

            // Title & Body Text
            Font font = sourceText != null ? sourceText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string bodyContent = sourceText != null
                ? sourceText.text
                : "<b>HOW TO PLAY:</b>\n• <b>WASD</b>: Move character\n• <b>1 - 9 / Scroll</b>: Select Hotbar Slot\n• <b>Left Click</b>: Till / Water / Plant / Harvest\n• <b>E</b>: Talk / Interact";

            GameObject textObj = new GameObject("ControlsText");
            textObj.transform.SetParent(cardObj.transform, false);
            RectTransform textRT = textObj.AddComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(26f, 22f);
            textRT.offsetMax = new Vector2(-46f, -24f);

            Text bodyText = textObj.AddComponent<Text>();
            bodyText.font = font;
            bodyText.fontSize = 15;
            bodyText.lineSpacing = 1.28f;
            bodyText.color = new Color(0.17f, 0.11f, 0.07f, 1f);
            bodyText.supportRichText = true;
            bodyText.alignment = TextAnchor.MiddleLeft;
            bodyText.text = bodyContent;

            // Top-right X Close Button
            GameObject closeObj = new GameObject("CloseButton");
            closeObj.transform.SetParent(cardObj.transform, false);
            RectTransform closeRT = closeObj.AddComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1f, 1f);
            closeRT.anchorMax = new Vector2(1f, 1f);
            closeRT.pivot = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(-12f, -12f);
            closeRT.sizeDelta = new Vector2(32f, 32f);

            Image closeBg = closeObj.AddComponent<Image>();
            closeBg.color = new Color(0.72f, 0.24f, 0.18f, 1f);

            Button closeBtn = closeObj.AddComponent<Button>();
            ColorBlock colors = closeBtn.colors;
            colors.normalColor = new Color(0.72f, 0.24f, 0.18f, 1f);
            colors.highlightedColor = new Color(0.86f, 0.30f, 0.22f, 1f);
            colors.pressedColor = new Color(0.55f, 0.16f, 0.12f, 1f);
            closeBtn.colors = colors;

            GameObject xTextObj = new GameObject("X");
            xTextObj.transform.SetParent(closeObj.transform, false);
            RectTransform xRT = xTextObj.AddComponent<RectTransform>();
            xRT.anchorMin = Vector2.zero;
            xRT.anchorMax = Vector2.one;
            xRT.offsetMin = Vector2.zero;
            xRT.offsetMax = Vector2.zero;

            Text xText = xTextObj.AddComponent<Text>();
            xText.font = font;
            xText.fontSize = 18;
            xText.fontStyle = FontStyle.Bold;
            xText.color = Color.white;
            xText.alignment = TextAnchor.MiddleCenter;
            xText.text = "X";

            ControlsPopupController controller = backdropObj.AddComponent<ControlsPopupController>();
            controller.backdropGroup = cg;
            controller.cardRect = cardRT;

            closeBtn.onClick.AddListener(controller.ClosePopup);
            controller.StartCoroutine(controller.AnimateOpen());
        }

        private void Update()
        {
            if (!isClosing && Input.GetKeyDown(KeyCode.Escape))
            {
                ClosePopup();
            }
        }

        private IEnumerator AnimateOpen()
        {
            const float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Smooth fade + subtle overshoot pop (0.65 -> 1.05 -> 1.0)
                backdropGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
                float scale = t < 0.7f
                    ? Mathf.Lerp(0.65f, 1.05f, Mathf.SmoothStep(0f, 1f, t / 0.7f))
                    : Mathf.Lerp(1.05f, 1.0f, Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
                cardRect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            backdropGroup.alpha = 1f;
            cardRect.localScale = Vector3.one;
        }

        public void ClosePopup()
        {
            if (isClosing) return;
            isClosing = true;
            AudioManager.Play(SFXType.UIClose, 0.8f);
            StartCoroutine(AnimateClose());
        }

        private IEnumerator AnimateClose()
        {
            const float duration = 0.18f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                backdropGroup.alpha = Mathf.Lerp(1f, 0f, t);
                float scale = Mathf.Lerp(1f, 0.82f, t);
                cardRect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
