using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Centralized visual theme for Last Harvest's Cartoonish / Stylized 2D UI.
    /// Provides a cohesive palette (warm earthy browns, muted forest greens,
    /// soft cream/beige, harvest gold, muted danger reds/oranges) and helper
    /// methods to style runtime-constructed UI elements consistently.
    /// </summary>
    public static class UITheme
    {
        // ── Core Color Palette ───────────────────────────────────────────────
        public static readonly Color DarkEspresso       = new Color(0.17f, 0.11f, 0.07f, 1.00f); // #2B1C12 (Ink & deep outlines)
        public static readonly Color WoodDark           = new Color(0.24f, 0.15f, 0.10f, 0.98f); // #3D2619 (Main window wood)
        public static readonly Color WoodMedium         = new Color(0.36f, 0.23f, 0.14f, 1.00f); // #5C3B24 (Headers, secondary panels)
        public static readonly Color WoodWarm           = new Color(0.52f, 0.34f, 0.20f, 1.00f); // #855733 (Warm wood trim)
        public static readonly Color WoodInset          = new Color(0.16f, 0.10f, 0.07f, 0.94f); // #291A12 (Recessed grids & bars)

        public static readonly Color ParchmentCream     = new Color(0.96f, 0.92f, 0.83f, 1.00f); // #F5EAD4 (Light cards & primary light text)
        public static readonly Color ParchmentBeige     = new Color(0.90f, 0.83f, 0.70f, 1.00f); // #E6D4B3 (Secondary parchment / muted text)
        public static readonly Color ParchmentDark      = new Color(0.76f, 0.66f, 0.52f, 1.00f); // #C2A884 (Parchment borders / subtle labels)

        public static readonly Color ForestGreen        = new Color(0.24f, 0.45f, 0.28f, 1.00f); // #3D7347 (Primary positive action)
        public static readonly Color ForestGreenBright  = new Color(0.32f, 0.58f, 0.36f, 1.00f); // #52945C (Progress met / success)
        public static readonly Color ForestGreenDark    = new Color(0.17f, 0.33f, 0.20f, 1.00f); // #2B5433

        public static readonly Color HarvestGold        = new Color(0.92f, 0.72f, 0.24f, 1.00f); // #EBB83D (Gold accents, titles, coins)
        public static readonly Color HarvestGoldLight   = new Color(0.98f, 0.85f, 0.44f, 1.00f); // #FAD970 (Bright highlights)
        public static readonly Color HarvestAmber       = new Color(0.84f, 0.54f, 0.18f, 1.00f); // #D68A2E (Warning / pending badge)

        public static readonly Color DangerRed          = new Color(0.72f, 0.26f, 0.22f, 1.00f); // #B84238 (Destructive / close / alert)
        public static readonly Color DangerRedDark      = new Color(0.45f, 0.15f, 0.13f, 1.00f); // #732621 (Foreclosure header)
        public static readonly Color DangerSoft         = new Color(0.95f, 0.48f, 0.40f, 1.00f); // #F27A66 (Readable red text on dark bg)

        public static readonly Color ScrimBackdrop      = new Color(0.08f, 0.05f, 0.03f, 0.72f); // Warm dark overlay

        // ── Sprite Paths (Resources or AssetDatabase) ────────────────────────
        public const string UI_SPRITES_FOLDER = "Assets/Sprites/UI";

        public static Font GetDefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        /// <summary>
        /// Applies a soft dark-espresso drop shadow to any Text for crisp readability.
        /// </summary>
        public static Shadow AddTextShadow(GameObject go, float x = 1.5f, float y = -1.5f, float alpha = 0.75f)
        {
            var shadow = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
            shadow.effectColor = new Color(DarkEspresso.r, DarkEspresso.g, DarkEspresso.b, alpha);
            shadow.effectDistance = new Vector2(x, y);
            return shadow;
        }

        /// <summary>
        /// Applies a crisp dark-espresso outline to badges or HUD numbers.
        /// </summary>
        public static Outline AddTextOutline(GameObject go, float dist = 1.2f, float alpha = 0.85f)
        {
            var outline = go.GetComponent<Outline>() ?? go.AddComponent<Outline>();
            outline.effectColor = new Color(DarkEspresso.r, DarkEspresso.g, DarkEspresso.b, alpha);
            outline.effectDistance = new Vector2(dist, -dist);
            return outline;
        }

        /// <summary>
        /// Configures ColorBlock on a Unity UI Button so hover/press/disabled states feel tactile and responsive.
        /// </summary>
        public static void ConfigureButtonTransitions(Button btn, Color baseTint)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = baseTint;
            cb.highlightedColor = Color.Lerp(baseTint, Color.white, 0.16f);
            cb.pressedColor = Color.Lerp(baseTint, DarkEspresso, 0.22f);
            cb.selectedColor = Color.Lerp(baseTint, Color.white, 0.10f);
            cb.disabledColor = new Color(baseTint.r * 0.55f, baseTint.g * 0.55f, baseTint.b * 0.55f, 0.65f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
        }

        /// <summary>
        /// Loads a UI sprite from Resources/UI/ at runtime (if mirrored) or returns null gracefully.
        /// </summary>
        public static Sprite LoadRuntimeSprite(string spriteName)
        {
            return Resources.Load<Sprite>($"UI/{spriteName}");
        }

        /// <summary>
        /// Applies a 9-sliced sprite (if available) or falls back to a clean solid color.
        /// </summary>
        public static void ApplySlicedSprite(Image img, Sprite sprite, Color tint)
        {
            if (img == null) return;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            img.color = tint;
        }
    }
}
