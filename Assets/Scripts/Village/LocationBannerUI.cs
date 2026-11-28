using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Displays a cartoonish wooden/parchment location banner at the top of the screen
    /// when the player enters a new area of the village.
    /// </summary>
    public class LocationBannerUI : MonoBehaviour
    {
        public static LocationBannerUI Instance { get; private set; }

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text locationTitleText;
        [SerializeField] private Text locationSubtitleText;
        [SerializeField] private float displayDuration = 2.4f;

        private string lastLocation = "";
        private Coroutine bannerRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ShowLocation(string title, string subtitle = "")
        {
            if (string.IsNullOrEmpty(title) || title == lastLocation) return;
            lastLocation = title;

            if (locationTitleText != null)
                locationTitleText.text = title;
            if (locationSubtitleText != null)
            {
                locationSubtitleText.text = subtitle;
                locationSubtitleText.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            }

            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(AnimateBanner());
        }

        private IEnumerator AnimateBanner()
        {
            if (canvasGroup == null) yield break;

            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, t / 0.25f);
                yield return null;
            }
            canvasGroup.alpha = 1f;

            yield return new WaitForSeconds(displayDuration);

            t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.45f);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            bannerRoutine = null;
        }
    }
}
