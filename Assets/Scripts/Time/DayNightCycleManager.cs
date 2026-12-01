using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    public enum DayTimePhase
    {
        Morning,
        Noon,
        Evening,
        Night
    }

    /// <summary>
    /// Controls the real-time Day-Night visual atmosphere and pictured Time-of-Day Weather badge
    /// synchronized with TimeManager (Morning, Noon, Evening, Night).
    /// Uses a low-sorting-order world tint overlay (below HUD) so gameplay UI stays crisp.
    /// </summary>
    public class DayNightCycleManager : MonoBehaviour
    {
        public static DayNightCycleManager Instance { get; private set; }

        [Header("Atmosphere Tint Colors")]
        [SerializeField] private Color morningColor = new Color(1.00f, 0.82f, 0.58f, 0.16f);
        [SerializeField] private Color noonColor    = new Color(1.00f, 0.98f, 0.90f, 0.00f);
        [SerializeField] private Color eveningColor = new Color(0.94f, 0.46f, 0.22f, 0.24f);
        [SerializeField] private Color twilightColor = new Color(0.28f, 0.18f, 0.40f, 0.32f);
        [SerializeField] private Color nightColor   = new Color(0.07f, 0.10f, 0.26f, 0.48f);

        private Image worldTintOverlay;
        private Transform playerTransform;

        // Pictured Weather / Time-of-Day HUD Badge
        private GameObject badgeRoot;
        private Image phaseIconImage;
        private Text phaseLabelText;
        private Text weatherSubText;

        private Sprite iconMorning;
        private Sprite iconNoon;
        private Sprite iconEvening;
        private Sprite iconNight;

        private WeatherType lastWeather = WeatherType.Sunny;
        private bool lastWeatherActive = false;

        private DayTimePhase currentPhase = DayTimePhase.Morning;

        public DayTimePhase CurrentPhase => currentPhase;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            GeneratePhaseIcons();
            BuildWorldTintOverlay();
            BuildWeatherBadgeHUD();

            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;

            UpdateCycleVisuals(true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            UpdateCycleVisuals(false);
        }

        private void UpdateCycleVisuals(bool forceBadgeUpdate)
        {
            float hour = TimeManager.Instance != null ? TimeManager.Instance.CurrentGameHourFloat : 8f;

            // 1. Determine current phase & weather
            DayTimePhase newPhase = GetPhaseForHour(hour);
            bool weatherActive = WeatherManager.Instance != null && WeatherManager.Instance.IsWeatherSystemActive;
            WeatherType curWeather = WeatherManager.Instance != null ? WeatherManager.Instance.CurrentWeather : WeatherType.Sunny;

            if (forceBadgeUpdate || newPhase != currentPhase || weatherActive != lastWeatherActive || curWeather != lastWeather)
            {
                currentPhase = newPhase;
                lastWeatherActive = weatherActive;
                lastWeather = curWeather;
                UpdatePhaseBadge(currentPhase);
            }

            // 2. Smoothly interpolate world atmosphere tint
            Color targetColor = EvaluateAtmosphereColor(hour);
            if (weatherActive && WeatherManager.Instance != null)
            {
                Color wTint = WeatherManager.Instance.GetWeatherTintOverlay();
                if (wTint.a > 0.001f)
                {
                    targetColor = Color.Lerp(targetColor, new Color(wTint.r, wTint.g, wTint.b, Mathf.Max(targetColor.a, wTint.a)), 0.65f);
                }
            }

            // Soften exterior night/evening tint when inside the cozy cottage (y > 25)
            if (playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
            if (playerTransform != null && playerTransform.position.y > 25f)
            {
                targetColor = new Color(1f, 0.90f, 0.72f, 0.06f);
            }

            if (worldTintOverlay != null)
            {
                worldTintOverlay.color = forceBadgeUpdate
                    ? targetColor
                    : Color.Lerp(worldTintOverlay.color, targetColor, Time.unscaledDeltaTime * 4f);
            }
        }

        public static DayTimePhase GetPhaseForHour(float hour)
        {
            if (hour >= 6f && hour < 11f)  return DayTimePhase.Morning;
            if (hour >= 11f && hour < 17f) return DayTimePhase.Noon;
            if (hour >= 17f && hour < 20f) return DayTimePhase.Evening;
            return DayTimePhase.Night;
        }

        private Color EvaluateAtmosphereColor(float hour)
        {
            // 6:00 -> 11:00 (Morning dawn -> Clear)
            if (hour >= 6f && hour < 11f)
            {
                float t = (hour - 6f) / 5f;
                return Color.Lerp(morningColor, noonColor, Mathf.SmoothStep(0f, 1f, t));
            }
            // 11:00 -> 16:30 (Noon bright daylight)
            if (hour >= 11f && hour < 16.5f)
            {
                return noonColor;
            }
            // 16:30 -> 18:30 (Golden Evening sunset)
            if (hour >= 16.5f && hour < 18.5f)
            {
                float t = (hour - 16.5f) / 2f;
                return Color.Lerp(noonColor, eveningColor, Mathf.SmoothStep(0f, 1f, t));
            }
            // 18:30 -> 20:00 (Dusk twilight -> Night)
            if (hour >= 18.5f && hour < 20f)
            {
                float t = (hour - 18.5f) / 1.5f;
                return Color.Lerp(eveningColor, twilightColor, Mathf.SmoothStep(0f, 1f, t));
            }
            // 20:00 -> 21:30 (Deepening Night)
            if (hour >= 20f && hour < 21.5f)
            {
                float t = (hour - 20f) / 1.5f;
                return Color.Lerp(twilightColor, nightColor, Mathf.SmoothStep(0f, 1f, t));
            }
            // 21:30 -> 6:00 (Night)
            return nightColor;
        }

        private void UpdatePhaseBadge(DayTimePhase phase)
        {
            if (phaseIconImage == null || phaseLabelText == null) return;

            switch (phase)
            {
                case DayTimePhase.Morning:
                    phaseIconImage.sprite = iconMorning;
                    phaseLabelText.text = "MORNING";
                    phaseLabelText.color = new Color(1.0f, 0.88f, 0.58f, 1f);
                    if (weatherSubText != null) weatherSubText.text = "Clear Dawn";
                    break;

                case DayTimePhase.Noon:
                    phaseIconImage.sprite = iconNoon;
                    phaseLabelText.text = "NOON";
                    phaseLabelText.color = new Color(1.0f, 0.96f, 0.72f, 1f);
                    if (weatherSubText != null) weatherSubText.text = "Sunny Sky";
                    break;

                case DayTimePhase.Evening:
                    phaseIconImage.sprite = iconEvening;
                    phaseLabelText.text = "EVENING";
                    phaseLabelText.color = new Color(1.0f, 0.66f, 0.42f, 1f);
                    if (weatherSubText != null) weatherSubText.text = "Golden Dusk";
                    break;

                case DayTimePhase.Night:
                    phaseIconImage.sprite = iconNight;
                    phaseLabelText.text = "NIGHT";
                    phaseLabelText.color = new Color(0.68f, 0.82f, 1.0f, 1f);
                    if (weatherSubText != null) weatherSubText.text = "Starlit Sky";
                    break;
            }

            // Override weather subtext & icon when Chapter 2 Weather System is active
            if (WeatherManager.Instance != null && WeatherManager.Instance.IsWeatherSystemActive)
            {
                WeatherType w = WeatherManager.Instance.CurrentWeather;
                if (weatherSubText != null)
                {
                    weatherSubText.text = WeatherManager.GetWeatherDisplayName(w);
                }

                if (w != WeatherType.Sunny)
                {
                    Sprite weatherSprite = Resources.Load<Sprite>($"UI/weather_{w.ToString().ToLowerInvariant()}");
                    if (weatherSprite != null)
                        phaseIconImage.sprite = weatherSprite;
                }
            }
        }

        // ─────────────────── UI & Overlay Construction ───────────────────

        private void BuildWorldTintOverlay()
        {
            GameObject existing = GameObject.Find("DayNightTintCanvas");
            if (existing != null) Destroy(existing);

            var canvasGO = new GameObject("DayNightTintCanvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5; // Above world, strictly below FarmingCanvas (100)

            var tintGO = new GameObject("AtmosphereTint");
            tintGO.transform.SetParent(canvasGO.transform, false);
            var rt = tintGO.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            worldTintOverlay = tintGO.AddComponent<Image>();
            worldTintOverlay.color = noonColor;
            worldTintOverlay.raycastTarget = false;
        }

        private void BuildWeatherBadgeHUD()
        {
            Canvas mainCanvas = null;
            GameObject fc = GameObject.Find("FarmingCanvas");
            if (fc != null) mainCanvas = fc.GetComponent<Canvas>();
            if (mainCanvas == null) mainCanvas = FindObjectOfType<Canvas>();
            if (mainCanvas == null) return;

            Transform existing = mainCanvas.transform.Find("DayNightWeatherBadge");
            if (existing != null) Destroy(existing.gameObject);

            Font font = UITheme.GetDefaultFont();
            Sprite spPanelWood = UITheme.LoadRuntimeSprite("ui_panel_wood");

            // Position neatly to the left of the top-right Day/Time panel
            badgeRoot = new GameObject("DayNightWeatherBadge");
            badgeRoot.transform.SetParent(mainCanvas.transform, false);
            var rt = badgeRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-268f, -20f);
            rt.sizeDelta = new Vector2(172f, 56f);

            var bg = badgeRoot.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bg, spPanelWood, Color.white);

            // Pictured sky icon on the left
            var iconFrame = new GameObject("IconFrame");
            iconFrame.transform.SetParent(badgeRoot.transform, false);
            var ifRT = iconFrame.AddComponent<RectTransform>();
            ifRT.anchorMin = new Vector2(0f, 0.5f); ifRT.anchorMax = new Vector2(0f, 0.5f);
            ifRT.pivot = new Vector2(0f, 0.5f);
            ifRT.anchoredPosition = new Vector2(10f, 0f);
            ifRT.sizeDelta = new Vector2(38f, 38f);
            phaseIconImage = iconFrame.AddComponent<Image>();
            phaseIconImage.preserveAspect = true;

            // Phase Label (MORNING / NOON / EVENING / NIGHT)
            var lblGO = new GameObject("PhaseLabel");
            lblGO.transform.SetParent(badgeRoot.transform, false);
            var lRT = lblGO.AddComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0f, 1f); lRT.anchorMax = new Vector2(1f, 1f);
            lRT.pivot = new Vector2(0f, 1f);
            lRT.anchoredPosition = new Vector2(56f, -9f);
            lRT.sizeDelta = new Vector2(-64f, 20f);
            phaseLabelText = lblGO.AddComponent<Text>();
            phaseLabelText.font = font;
            phaseLabelText.fontSize = 13;
            phaseLabelText.fontStyle = FontStyle.Bold;
            phaseLabelText.alignment = TextAnchor.MiddleLeft;
            UITheme.AddTextShadow(lblGO, 1f, -1f, 0.8f);

            // Weather Subtext (Clear Dawn / Sunny Sky / Golden Dusk / Starlit Sky)
            var subGO = new GameObject("WeatherSub");
            subGO.transform.SetParent(badgeRoot.transform, false);
            var sRT = subGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 0f); sRT.anchorMax = new Vector2(1f, 0f);
            sRT.pivot = new Vector2(0f, 0f);
            sRT.anchoredPosition = new Vector2(56f, 8f);
            sRT.sizeDelta = new Vector2(-64f, 18f);
            weatherSubText = subGO.AddComponent<Text>();
            weatherSubText.font = font;
            weatherSubText.fontSize = 11;
            weatherSubText.color = UITheme.ParchmentBeige;
            weatherSubText.alignment = TextAnchor.MiddleLeft;
        }

        // ─────────────────── Procedural Pictured Sky Icons ───────────────────

        private void GeneratePhaseIcons()
        {
            iconMorning = CreateSkyIcon(DayTimePhase.Morning);
            iconNoon    = CreateSkyIcon(DayTimePhase.Noon);
            iconEvening = CreateSkyIcon(DayTimePhase.Evening);
            iconNight   = CreateSkyIcon(DayTimePhase.Night);
        }

        private static Sprite CreateSkyIcon(DayTimePhase phase)
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    // Rounded badge mask
                    float dx = (nx - 0.5f) * 2f;
                    float dy = (ny - 0.5f) * 2f;
                    if (dx * dx + dy * dy > 0.96f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = Color.black;
                    switch (phase)
                    {
                        case DayTimePhase.Morning:
                            col = Color.Lerp(new Color(0.98f, 0.65f, 0.42f), new Color(0.55f, 0.80f, 0.96f), ny);
                            // Horizon hill
                            if (ny < 0.28f) col = new Color(0.28f, 0.52f, 0.28f);
                            // Rising sun
                            else if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.34f)) < 0.20f)
                                col = new Color(1.0f, 0.92f, 0.45f);
                            break;

                        case DayTimePhase.Noon:
                            col = Color.Lerp(new Color(0.45f, 0.82f, 0.98f), new Color(0.22f, 0.58f, 0.92f), ny);
                            // Bright sun
                            float dNoon = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.55f));
                            if (dNoon < 0.22f) col = new Color(1.0f, 0.95f, 0.35f);
                            else if (dNoon < 0.29f) col = Color.Lerp(col, new Color(1.0f, 0.92f, 0.55f), 0.45f);
                            break;

                        case DayTimePhase.Evening:
                            col = Color.Lerp(new Color(0.94f, 0.38f, 0.24f), new Color(0.38f, 0.24f, 0.52f), ny);
                            if (ny < 0.26f) col = new Color(0.22f, 0.16f, 0.28f);
                            else if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.32f)) < 0.21f)
                                col = new Color(1.0f, 0.68f, 0.22f);
                            break;

                        case DayTimePhase.Night:
                            col = Color.Lerp(new Color(0.10f, 0.16f, 0.36f), new Color(0.04f, 0.06f, 0.18f), ny);
                            // Crescent moon
                            float dMoon = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.48f, 0.55f));
                            float dCut  = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.58f, 0.60f));
                            if (dMoon < 0.22f && dCut > 0.18f)
                                col = new Color(0.98f, 0.95f, 0.72f);
                            // Twinkling stars
                            if ((x == 7 && y == 22) || (x == 23 && y == 21) || (x == 11 && y == 9) || (x == 24 && y == 11))
                                col = Color.white;
                            break;
                    }

                    tex.SetPixel(x, y, col);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
