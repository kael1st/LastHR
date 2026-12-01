using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    public enum WeatherType
    {
        Sunny,
        Rain,
        Storm,
        GoldenBreeze,
        MistyFog
    }

    /// <summary>
    /// Chapter 2 Weather System.
    /// Manages daily weather (Sunny, Rain, Storm, GoldenBreeze, MistyFog),
    /// crop-specific growth modifiers (some crops are affected by Rain/Storm, others are hardy/unaffected),
    /// automatic rain watering, soil moisture evaporation rates, and atmospheric 2D particle overlays.
    /// </summary>
    public class WeatherManager : MonoBehaviour
    {
        public static WeatherManager Instance { get; private set; }

        [Header("Weather State")]
        [SerializeField] private bool isWeatherSystemActive = false;
        [SerializeField] private WeatherType currentWeather = WeatherType.Sunny;

        [Header("Debug")]
        [SerializeField] private bool enableDebugHotkey = true;

        public bool IsWeatherSystemActive => isWeatherSystemActive;
        public WeatherType CurrentWeather => currentWeather;
        public bool IsRaining => isWeatherSystemActive && (currentWeather == WeatherType.Rain || currentWeather == WeatherType.Storm);

        public event Action<WeatherType> OnWeatherChanged;

        // Visual overlay particle system (Screen-space Canvas above DayNightTintCanvas, below HUD)
        private Canvas weatherCanvas;
        private RectTransform particleContainer;
        private Image lightningFlashOverlay;
        private Image mistOverlayA;
        private Image mistOverlayB;
        private Transform playerTransform;

        private struct WeatherParticle
        {
            public RectTransform rect;
            public Image img;
            public Vector2 velocity;
            public float alpha;
            public float phase;
        }

        private readonly List<WeatherParticle> particles = new List<WeatherParticle>();
        private float lightningTimer = 6f;
        private float lightningFlashAlpha = 0f;
        private float rainAutoWaterTimer = 0f;
        private Sprite softCircleSprite;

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
            if (GardenManager.Instance != null)
            {
                GardenManager.Instance.OnDayChanged += HandleDayChanged;
            }

            BuildWeatherVisualOverlay();
            RefreshParticlePoolForWeather(currentWeather);
        }

        private void OnDestroy()
        {
            if (GardenManager.Instance != null)
            {
                GardenManager.Instance.OnDayChanged -= HandleDayChanged;
            }

            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (enableDebugHotkey && Input.GetKeyDown(KeyCode.F6))
            {
                if (!isWeatherSystemActive)
                    isWeatherSystemActive = true;
                CycleWeatherDebug();
            }

            if (!isWeatherSystemActive)
            {
                SetWeatherCanvasVisible(false);
                return;
            }

            if (playerTransform == null)
            {
                var p = GameObject.FindWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            bool isIndoors = playerTransform != null && playerTransform.position.y > 25f;
            SetWeatherCanvasVisible(!isIndoors && currentWeather != WeatherType.Sunny);

            if (!isIndoors)
            {
                UpdateWeatherParticles(Time.unscaledDeltaTime);
            }

            // Auto-water dry tilled plots during Rain or Storm
            if (IsRaining && (TimeManager.Instance == null || !TimeManager.Instance.IsTimePaused))
            {
                rainAutoWaterTimer += Time.deltaTime;
                if (rainAutoWaterTimer >= 1.5f)
                {
                    rainAutoWaterTimer = 0f;
                    AutoWaterPlots();
                }
            }
        }

        // ─────────────────── Public API ───────────────────

        public void ActivateWeatherForChapter2(WeatherType initialWeather = WeatherType.Rain)
        {
            isWeatherSystemActive = true;
            SetWeather(initialWeather, showNotification: true);
            if (IsRaining) AutoWaterPlots();
        }

        public void SetWeather(WeatherType weather, bool showNotification = true)
        {
            currentWeather = weather;
            RefreshParticlePoolForWeather(weather);
            OnWeatherChanged?.Invoke(currentWeather);

            if (IsRaining) AutoWaterPlots();

            if (showNotification && isWeatherSystemActive && InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    $"Weather: {GetWeatherDisplayName(weather)} — {GetWeatherShortEffect(weather)}",
                    true
                );
            }
        }

        public void CycleWeatherDebug()
        {
            int next = ((int)currentWeather + 1) % Enum.GetValues(typeof(WeatherType)).Length;
            SetWeather((WeatherType)next, showNotification: true);
        }

        /// <summary>
        /// Returns the growth speed multiplier for a given crop under the current weather.
        /// Some crops (RainLover, StormSensitive) are affected by Rain/Storm; others (Hardy, SunLover, MistLover) are unaffected by Rain.
        /// </summary>
        public float GetGrowthMultiplier(CropData crop)
        {
            if (!isWeatherSystemActive || crop == null) return 1f;

            CropWeatherAffinity aff = crop.EffectiveAffinity;

            switch (currentWeather)
            {
                case WeatherType.Sunny:
                    return 1.0f;

                case WeatherType.Rain:
                    switch (aff)
                    {
                        case CropWeatherAffinity.RainLover:      return 1.45f;
                        case CropWeatherAffinity.StormSensitive: return 1.35f;
                        case CropWeatherAffinity.Hardy:
                        case CropWeatherAffinity.SunLover:
                        case CropWeatherAffinity.MistLover:
                        default:                                 return 1.0f; // Unaffected by Rain
                    }

                case WeatherType.Storm:
                    switch (aff)
                    {
                        case CropWeatherAffinity.StormSensitive: return 0.55f; // Delicate crops slow down in Storm
                        case CropWeatherAffinity.RainLover:      return 0.85f;
                        case CropWeatherAffinity.SunLover:       return 0.80f;
                        case CropWeatherAffinity.Hardy:
                        case CropWeatherAffinity.MistLover:
                        default:                                 return 1.0f; // Hardy crops unaffected
                    }

                case WeatherType.GoldenBreeze:
                    switch (aff)
                    {
                        case CropWeatherAffinity.SunLover:       return 1.50f;
                        case CropWeatherAffinity.StormSensitive: return 1.25f;
                        case CropWeatherAffinity.MistLover:      return 1.25f;
                        case CropWeatherAffinity.Hardy:          return 1.15f;
                        case CropWeatherAffinity.RainLover:
                        default:                                 return 1.0f;
                    }

                case WeatherType.MistyFog:
                    switch (aff)
                    {
                        case CropWeatherAffinity.MistLover:      return 1.35f;
                        case CropWeatherAffinity.RainLover:      return 1.20f;
                        default:                                 return 1.0f;
                    }

                default:
                    return 1.0f;
            }
        }

        public float GetSoilEvaporationMultiplier()
        {
            if (!isWeatherSystemActive) return 1f;
            switch (currentWeather)
            {
                case WeatherType.Rain:
                case WeatherType.Storm:        return 0f;   // Rain keeps soil saturated
                case WeatherType.MistyFog:     return 0.5f; // Mist slows drying
                case WeatherType.GoldenBreeze: return 1.15f;
                default:                       return 1.0f;
            }
        }

        public float GetWindSwayIntensity()
        {
            if (!isWeatherSystemActive) return 0f;
            switch (currentWeather)
            {
                case WeatherType.Storm:        return 1.0f;
                case WeatherType.GoldenBreeze: return 0.45f;
                case WeatherType.Rain:         return 0.25f;
                default:                       return 0f;
            }
        }

        public static string GetWeatherDisplayName(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.Sunny:        return "Sunny";
                case WeatherType.Rain:         return "Gentle Rain";
                case WeatherType.Storm:        return "Thunderstorm";
                case WeatherType.GoldenBreeze: return "Golden Breeze";
                case WeatherType.MistyFog:     return "Misty Fog";
                default:                       return "Clear";
            }
        }

        public static string GetWeatherShortEffect(WeatherType weather)
        {
            switch (weather)
            {
                case WeatherType.Sunny:        return "Balanced growth for all crops.";
                case WeatherType.Rain:         return "Auto-waters soil! Rain-loving crops grow faster; hardy crops unaffected.";
                case WeatherType.Storm:        return "Auto-waters soil, but delicate crops (Strawberries) grow slower.";
                case WeatherType.GoldenBreeze: return "Sun-loving crops (Melon, Starfruit) surge in warm wind!";
                case WeatherType.MistyFog:     return "Soil stays moist longer; Mystic & Berry crops flourish.";
                default:                       return "";
            }
        }

        public Color GetWeatherTintOverlay()
        {
            if (!isWeatherSystemActive) return Color.clear;
            switch (currentWeather)
            {
                case WeatherType.Rain:         return new Color(0.18f, 0.28f, 0.42f, 0.22f);
                case WeatherType.Storm:        return new Color(0.10f, 0.14f, 0.26f, 0.36f);
                case WeatherType.GoldenBreeze: return new Color(0.98f, 0.78f, 0.32f, 0.12f);
                case WeatherType.MistyFog:     return new Color(0.76f, 0.84f, 0.88f, 0.20f);
                default:                       return Color.clear;
            }
        }

        // ─────────────────── Day Transition & Auto-Water ───────────────────

        private void HandleDayChanged(int newDay, string season)
        {
            if (GardenManager.Instance != null && GardenManager.Instance.IsRewinding)
                return;

            if (!isWeatherSystemActive)
            {
                if (currentWeather != WeatherType.Sunny)
                    SetWeather(WeatherType.Sunny, false);
                return;
            }

            // Roll varied weather for the new day (avoiding 3 identical days in a row)
            WeatherType nextWeather = RollNextWeather(newDay);
            SetWeather(nextWeather, showNotification: true);
        }

        private WeatherType RollNextWeather(int day)
        {
            // Day 2 starts with Rain so Chapter 2 immediately showcases Rain!
            if (day == 2) return WeatherType.Rain;

            // Weighted roll so Rain/Storm/Creative weather appear frequently in Chapter 2
            int roll = UnityEngine.Random.Range(0, 100);
            WeatherType candidate;
            if (roll < 30) candidate = WeatherType.Rain;
            else if (roll < 50) candidate = WeatherType.Storm;
            else if (roll < 70) candidate = WeatherType.GoldenBreeze;
            else if (roll < 85) candidate = WeatherType.MistyFog;
            else candidate = WeatherType.Sunny;

            if (candidate == currentWeather)
            {
                // Shift to keep daily weather dynamic
                candidate = (WeatherType)(((int)candidate + 1) % 5);
            }

            return candidate;
        }

        private void AutoWaterPlots()
        {
            var plots = FindObjectsOfType<GardenPlot>();
            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] != null && plots[i].SoilState == PlotSoilState.TilledDry)
                {
                    plots[i].WaterFromWeather();
                }
            }
        }

        // ─────────────────── Snapshot Integration ───────────────────

        public void CaptureSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            snap.weatherSystemActive = isWeatherSystemActive;
            snap.weatherType = (int)currentWeather;
        }

        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            isWeatherSystemActive = snap.weatherSystemActive;
            WeatherType restored = (WeatherType)Mathf.Clamp(snap.weatherType, 0, 4);
            SetWeather(restored, showNotification: false);
        }

        // ─────────────────── Atmospheric Visuals ───────────────────

        private void BuildWeatherVisualOverlay()
        {
            GameObject existing = GameObject.Find("WeatherOverlayCanvas");
            if (existing != null) Destroy(existing);

            var canvasGO = new GameObject("WeatherOverlayCanvas");
            weatherCanvas = canvasGO.AddComponent<Canvas>();
            weatherCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            weatherCanvas.sortingOrder = 8; // Above DayNightTintCanvas (5), below FarmingCanvas (100)

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var containerGO = new GameObject("WeatherParticles");
            containerGO.transform.SetParent(canvasGO.transform, false);
            particleContainer = containerGO.AddComponent<RectTransform>();
            particleContainer.anchorMin = Vector2.zero;
            particleContainer.anchorMax = Vector2.one;
            particleContainer.offsetMin = Vector2.zero;
            particleContainer.offsetMax = Vector2.zero;

            // Mist layers
            mistOverlayA = CreateFullScreenTint(canvasGO.transform, "MistLayerA", new Color(0.85f, 0.90f, 0.94f, 0f));
            mistOverlayB = CreateFullScreenTint(canvasGO.transform, "MistLayerB", new Color(0.80f, 0.88f, 0.92f, 0f));

            // Lightning flash overlay
            lightningFlashOverlay = CreateFullScreenTint(canvasGO.transform, "LightningFlash", new Color(0.90f, 0.95f, 1f, 0f));

            softCircleSprite = CreateSoftCircleSprite();
        }

        private Image CreateFullScreenTint(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private void SetWeatherCanvasVisible(bool visible)
        {
            if (weatherCanvas != null && weatherCanvas.gameObject.activeSelf != visible)
                weatherCanvas.gameObject.SetActive(visible);
        }

        private void RefreshParticlePoolForWeather(WeatherType weather)
        {
            if (particleContainer == null) return;

            for (int i = 0; i < particles.Count; i++)
            {
                if (particles[i].rect != null)
                    Destroy(particles[i].rect.gameObject);
            }
            particles.Clear();

            if (mistOverlayA != null) mistOverlayA.color = new Color(0.85f, 0.90f, 0.94f, 0f);
            if (mistOverlayB != null) mistOverlayB.color = new Color(0.80f, 0.88f, 0.92f, 0f);
            if (lightningFlashOverlay != null) lightningFlashOverlay.color = new Color(0.90f, 0.95f, 1f, 0f);

            if (!isWeatherSystemActive || weather == WeatherType.Sunny) return;

            int count = 0;
            switch (weather)
            {
                case WeatherType.Rain:         count = 75; break;
                case WeatherType.Storm:        count = 130; break;
                case WeatherType.GoldenBreeze: count = 42; break;
                case WeatherType.MistyFog:     count = 24; break;
            }

            for (int i = 0; i < count; i++)
            {
                var pGO = new GameObject($"WP_{i}");
                pGO.transform.SetParent(particleContainer, false);
                var rt = pGO.AddComponent<RectTransform>();
                var img = pGO.AddComponent<Image>();
                img.raycastTarget = false;

                var wp = new WeatherParticle
                {
                    rect = rt,
                    img = img,
                    phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f)
                };

                if (weather == WeatherType.Rain || weather == WeatherType.Storm)
                {
                    bool storm = weather == WeatherType.Storm;
                    rt.sizeDelta = storm ? new Vector2(3f, 34f) : new Vector2(2.5f, 22f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, storm ? -18f : -7f);
                    img.color = storm
                        ? new Color(0.70f, 0.82f, 0.96f, UnityEngine.Random.Range(0.32f, 0.62f))
                        : new Color(0.68f, 0.84f, 0.98f, UnityEngine.Random.Range(0.28f, 0.55f));
                    wp.velocity = storm
                        ? new Vector2(-340f, -1250f) * UnityEngine.Random.Range(0.85f, 1.2f)
                        : new Vector2(-110f, -880f) * UnityEngine.Random.Range(0.85f, 1.15f);
                }
                else if (weather == WeatherType.GoldenBreeze)
                {
                    float sz = UnityEngine.Random.Range(6f, 13f);
                    rt.sizeDelta = new Vector2(sz, sz);
                    img.sprite = softCircleSprite;
                    img.color = new Color(1.0f, 0.88f, 0.42f, UnityEngine.Random.Range(0.35f, 0.70f));
                    wp.velocity = new Vector2(UnityEngine.Random.Range(75f, 155f), UnityEngine.Random.Range(-28f, 22f));
                }
                else if (weather == WeatherType.MistyFog)
                {
                    float sz = UnityEngine.Random.Range(180f, 340f);
                    rt.sizeDelta = new Vector2(sz, sz * 0.55f);
                    img.sprite = softCircleSprite;
                    img.color = new Color(0.88f, 0.93f, 0.96f, UnityEngine.Random.Range(0.08f, 0.18f));
                    wp.velocity = new Vector2(UnityEngine.Random.Range(22f, 52f), UnityEngine.Random.Range(-6f, 6f));
                }

                rt.anchoredPosition = new Vector2(
                    UnityEngine.Random.Range(-1050f, 1050f),
                    UnityEngine.Random.Range(-600f, 600f)
                );

                particles.Add(wp);
            }
        }

        private void UpdateWeatherParticles(float dt)
        {
            if (dt <= 0f) return;

            for (int i = 0; i < particles.Count; i++)
            {
                var wp = particles[i];
                if (wp.rect == null) continue;

                Vector2 pos = wp.rect.anchoredPosition + wp.velocity * dt;

                if (currentWeather == WeatherType.GoldenBreeze)
                {
                    pos.y += Mathf.Sin(Time.unscaledTime * 2.2f + wp.phase) * 28f * dt;
                }

                // Wrap around 1920x1080 reference bounds
                if (pos.y < -620f) pos.y = 620f;
                if (pos.y > 620f) pos.y = -620f;
                if (pos.x < -1080f) pos.x = 1080f;
                if (pos.x > 1080f) pos.x = -1080f;

                wp.rect.anchoredPosition = pos;
            }

            if (currentWeather == WeatherType.MistyFog && mistOverlayA != null)
            {
                float pulse = 0.08f + 0.04f * Mathf.Sin(Time.unscaledTime * 0.6f);
                mistOverlayA.color = new Color(0.86f, 0.91f, 0.95f, pulse);
            }

            if (currentWeather == WeatherType.Storm && lightningFlashOverlay != null)
            {
                lightningTimer -= dt;
                if (lightningTimer <= 0f)
                {
                    lightningTimer = UnityEngine.Random.Range(7f, 15f);
                    lightningFlashAlpha = 0.42f;
                }

                if (lightningFlashAlpha > 0f)
                {
                    lightningFlashAlpha = Mathf.Max(0f, lightningFlashAlpha - dt * 1.8f);
                    lightningFlashOverlay.color = new Color(0.92f, 0.96f, 1f, lightningFlashAlpha);
                }
            }
            else if (lightningFlashOverlay != null && lightningFlashAlpha > 0f)
            {
                lightningFlashAlpha = 0f;
                lightningFlashOverlay.color = new Color(0.92f, 0.96f, 1f, 0f);
            }
        }

        private static Sprite CreateSoftCircleSprite()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
