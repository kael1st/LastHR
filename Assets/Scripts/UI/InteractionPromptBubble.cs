using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    public enum PromptStyle
    {
        Auto = 0,
        SpeechCloud,    // NPCs: fluffy parchment cloud with animated "..." dots + [E] badge
        WoodSign,       // Buildings / Doors / Portals: dark wood plank with brass rivets
        MerchantTag,    // StreetVendor / GeneralStore: gold-trimmed parchment tag
        ParchmentNote,  // NoticeBoard: pinned parchment note
        WaterDrop,      // WaterWell: cool slate-aqua tag
        ParchmentPill   // Bed, Chest, generic interactables: warm cream pill
    }

    /// <summary>
    /// Renders a cohesive, stylized 2D world-space interaction prompt background
    /// matching Last Harvest's wood/parchment/espresso theme, with [E] keycap badge,
    /// auto-sizing 9-sliced background, gentle bobbing, and animated speech cloud dots for NPCs.
    /// </summary>
    public class InteractionPromptBubble : MonoBehaviour
    {
        [Header("Style & Content")]
        [SerializeField] private PromptStyle style = PromptStyle.Auto;
        [SerializeField] private string labelText = "Interact";
        [SerializeField] private string keyText = "E";

        private SpriteRenderer bgRenderer;
        private SpriteRenderer keycapRenderer;
        private SpriteRenderer accentRenderer;
        private TextMesh keyTextMesh;
        private TextMesh labelTextMesh;
        private readonly SpriteRenderer[] cloudDots = new SpriteRenderer[3];

        private Vector3 initialLocalPos;
        private Vector3 baseLocalPos;
        private bool basePosRecorded;
        private float animTime;
        private float showAnim;
        private string lastRawText;
        private bool built;

        // Cached procedural sprites
        private static readonly Dictionary<PromptStyle, Sprite> CachedBgSprites = new Dictionary<PromptStyle, Sprite>();
        private static Sprite cachedKeycapSprite;
        private static Sprite cachedKeycapGoldSprite;
        private static Sprite cachedCloudSprite;
        private static Sprite cachedDotSprite;
        private static Sprite cachedPinSprite;
        private static Sprite cachedWaterSprite;
        private static Sprite cachedCoinSprite;

        private const int SortBg = 5000;
        private const int SortDecor = 5001;
        private const int SortText = 5002;

        public PromptStyle Style => style;

        /// <summary>
        /// Upgrades an existing plain TextMesh prompt (or initializes a fresh GameObject)
        /// into a themed InteractionPromptBubble. Safe to call multiple times.
        /// </summary>
        public static InteractionPromptBubble AttachOrUpgrade(GameObject promptObj, PromptStyle desiredStyle, string rawLabel, string key = "E")
        {
            if (promptObj == null) return null;

            var bubble = promptObj.GetComponent<InteractionPromptBubble>();
            if (bubble == null)
                bubble = promptObj.AddComponent<InteractionPromptBubble>();

            if (desiredStyle != PromptStyle.Auto)
                bubble.style = desiredStyle;
            else if (bubble.style == PromptStyle.Auto)
                bubble.style = DetectStyle(promptObj.transform.parent, rawLabel);

            bubble.keyText = string.IsNullOrEmpty(key) ? "E" : key;
            bubble.SetLabel(rawLabel);
            bubble.EnsureBuilt();
            return bubble;
        }

        public static PromptStyle DetectStyle(Transform owner, string rawLabel)
        {
            if (owner != null)
            {
                if (owner.GetComponent<NPCInteractable>() != null) return PromptStyle.SpeechCloud;
                if (owner.GetComponent<WaterWell>() != null) return PromptStyle.WaterDrop;
                if (owner.GetComponent<StreetVendor>() != null || owner.GetComponent<GeneralStore>() != null) return PromptStyle.MerchantTag;
                if (owner.GetComponent<NoticeBoard>() != null) return PromptStyle.ParchmentNote;
                if (owner.GetComponent<PortalDoor>() != null) return PromptStyle.WoodSign;
            }

            if (!string.IsNullOrEmpty(rawLabel))
            {
                string lower = rawLabel.ToLowerInvariant();
                if (lower.Contains("enter") || lower.Contains("exit") || lower.Contains("leave") || lower.Contains("door"))
                    return PromptStyle.WoodSign;
                if (lower.Contains("merchant") || lower.Contains("store") || lower.Contains("shop") || lower.Contains("sell") || lower.Contains("buy"))
                    return PromptStyle.MerchantTag;
                if (lower.Contains("notice") || lower.Contains("board") || lower.Contains("read"))
                    return PromptStyle.ParchmentNote;
                if (lower.Contains("water") || lower.Contains("well") || lower.Contains("refill"))
                    return PromptStyle.WaterDrop;
            }

            return PromptStyle.ParchmentPill;
        }

        private void Awake()
        {
            RecordBasePos();
            if (style == PromptStyle.Auto)
                style = DetectStyle(transform.parent, labelText);
            EnsureBuilt();
        }

        private void OnEnable()
        {
            RecordBasePos();
            EnsureBuilt();
            showAnim = 0f;
            animTime = 0f;
            SyncFromLegacyTextMesh();
            RefreshLayout();
        }

        private void Update()
        {
            animTime += Time.unscaledDeltaTime;
            showAnim = Mathf.Min(1f, showAnim + Time.unscaledDeltaTime * 9f);

            // Ease-out pop-in scale
            float baseScale = style == PromptStyle.SpeechCloud ? 0.55f : 1f;
            float t = 1f - Mathf.Pow(1f - showAnim, 3f);
            float scale = Mathf.Lerp(0.76f, 1f, t) * baseScale;
            transform.localScale = new Vector3(scale, scale, 1f);

            // Gentle floating bob
            float bobAmp = style == PromptStyle.SpeechCloud ? 0.025f : 0.035f;
            float bob = Mathf.Sin(animTime * 3.2f) * bobAmp;
            transform.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);

            // Animated "..." dots inside NPC speech cloud
            if (style == PromptStyle.SpeechCloud)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (cloudDots[i] == null) continue;
                    float wave = Mathf.Sin(animTime * 5.2f - i * 0.85f);
                    float dotY = 0.04f + Mathf.Max(0f, wave) * 0.055f;
                    float dotScale = 0.88f + Mathf.Max(0f, wave) * 0.24f;
                    cloudDots[i].transform.localPosition = new Vector3((i - 1) * 0.21f, dotY, 0f);
                    cloudDots[i].transform.localScale = new Vector3(dotScale, dotScale, 1f);
                }
            }
        }

        private void LateUpdate()
        {
            SyncFromLegacyTextMesh();
        }

        public void SetLabel(string rawLabel)
        {
            string cleaned = StripKeyPrefix(rawLabel);
            if (cleaned == labelText && built) return;

            labelText = cleaned;
            if (labelTextMesh != null)
            {
                labelTextMesh.text = labelText;
                lastRawText = labelText;
            }
            if (built) RefreshLayout();
        }

        private void RecordBasePos()
        {
            if (basePosRecorded) return;
            initialLocalPos = transform.localPosition;
            baseLocalPos = initialLocalPos;
            basePosRecorded = true;
        }

        private void SyncFromLegacyTextMesh()
        {
            if (labelTextMesh == null) return;
            string current = labelTextMesh.text;
            if (current != lastRawText)
            {
                string cleaned = StripKeyPrefix(current);
                labelText = cleaned;
                if (style == PromptStyle.SpeechCloud)
                {
                    labelTextMesh.text = string.Empty;
                    lastRawText = string.Empty;
                }
                else
                {
                    labelTextMesh.text = cleaned;
                    lastRawText = cleaned;
                    RefreshLayout();
                }
            }
        }

        private static string StripKeyPrefix(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            string trimmed = raw.Trim();
            if (trimmed.StartsWith("[E]"))
                return trimmed.Substring(3).TrimStart();
            if (trimmed.StartsWith("[e]"))
                return trimmed.Substring(3).TrimStart();
            return trimmed;
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;

            // Normalize scale if legacy setup used 0.1x scale on the root
            if (transform.localScale.x < 0.25f)
                transform.localScale = Vector3.one;

            // Reuse or create label TextMesh (keep existing reference on WorldInteractable/NPCInteractable valid!)
            labelTextMesh = GetComponent<TextMesh>();
            if (labelTextMesh == null)
                labelTextMesh = gameObject.AddComponent<TextMesh>();

            if (!string.IsNullOrEmpty(labelTextMesh.text) && string.IsNullOrEmpty(labelText))
                labelText = StripKeyPrefix(labelTextMesh.text);

            Font font = labelTextMesh.font != null ? labelTextMesh.font : UITheme.GetDefaultFont();
            labelTextMesh.font = font;
            labelTextMesh.fontSize = 44;
            labelTextMesh.characterSize = 0.025f;
            labelTextMesh.fontStyle = FontStyle.Bold;
            labelTextMesh.anchor = TextAnchor.MiddleLeft;
            labelTextMesh.alignment = TextAlignment.Left;

            var labelMr = GetComponent<MeshRenderer>();
            if (labelMr != null)
            {
                labelMr.sortingOrder = SortText;
                if (font != null && font.material != null)
                    labelMr.sharedMaterial = font.material;
            }

            // Background child
            var bgGo = FindOrCreateChild("PromptBg");
            bgRenderer = GetOrAdd<SpriteRenderer>(bgGo);
            bgRenderer.sortingOrder = SortBg;

            // Keycap badge child
            var keyGo = FindOrCreateChild("KeyBadge");
            keycapRenderer = GetOrAdd<SpriteRenderer>(keyGo);
            keycapRenderer.sortingOrder = SortDecor;

            var keyTextGo = FindOrCreateChild("KeyText", keyGo.transform);
            keyTextMesh = GetOrAdd<TextMesh>(keyTextGo);
            keyTextMesh.font = font;
            keyTextMesh.fontSize = 40;
            keyTextMesh.characterSize = 0.023f;
            keyTextMesh.fontStyle = FontStyle.Bold;
            keyTextMesh.anchor = TextAnchor.MiddleCenter;
            keyTextMesh.alignment = TextAlignment.Center;
            keyTextMesh.text = keyText;
            keyTextMesh.color = UITheme.DarkEspresso;
            var keyMr = keyTextGo.GetComponent<MeshRenderer>();
            if (keyMr != null)
            {
                keyMr.sortingOrder = SortText;
                if (font != null && font.material != null)
                    keyMr.sharedMaterial = font.material;
            }

            // Optional accent icon
            var accentGo = FindOrCreateChild("PromptAccent");
            accentRenderer = GetOrAdd<SpriteRenderer>(accentGo);
            accentRenderer.sortingOrder = SortDecor;

            // Speech cloud dots (only shown for SpeechCloud)
            for (int i = 0; i < 3; i++)
            {
                var dotGo = FindOrCreateChild($"CloudDot_{i}");
                cloudDots[i] = GetOrAdd<SpriteRenderer>(dotGo);
                cloudDots[i].sprite = GetDotSprite();
                cloudDots[i].color = UITheme.DarkEspresso;
                cloudDots[i].sortingOrder = SortDecor;
                cloudDots[i].transform.localPosition = new Vector3((i - 1) * 0.21f, 0.04f, 0f);
            }

            ApplyStyleVisuals();
            RefreshLayout();
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private GameObject FindOrCreateChild(string childName, Transform customParent = null)
        {
            Transform parent = customParent != null ? customParent : transform;
            Transform existing = parent.Find(childName);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go;
        }

        private void ApplyStyleVisuals()
        {
            bool isCloud = style == PromptStyle.SpeechCloud;

            for (int i = 0; i < 3; i++)
            {
                if (cloudDots[i] != null)
                    cloudDots[i].gameObject.SetActive(isCloud);
            }

            if (isCloud)
            {
                bgRenderer.drawMode = SpriteDrawMode.Simple;
                bgRenderer.sprite = GetCloudSprite();
                bgRenderer.transform.localPosition = Vector3.zero;

                keycapRenderer.sprite = GetKeycapSprite(gold: true);
                keycapRenderer.transform.localScale = new Vector3(0.76f, 0.76f, 1f);
                keycapRenderer.transform.localPosition = new Vector3(0.46f, -0.22f, 0f);

                labelTextMesh.text = string.Empty;
                lastRawText = string.Empty;
                accentRenderer.gameObject.SetActive(false);
                return;
            }

            // Non-cloud styles use 9-sliced themed background + [E] keycap + crisp label
            bgRenderer.drawMode = SpriteDrawMode.Sliced;
            bgRenderer.sprite = GetBgSprite(style);
            bgRenderer.transform.localPosition = Vector3.zero;

            bool goldKey = style == PromptStyle.WoodSign || style == PromptStyle.WaterDrop;
            keycapRenderer.sprite = GetKeycapSprite(gold: goldKey);
            keycapRenderer.transform.localScale = Vector3.one;

            labelTextMesh.color = (style == PromptStyle.WoodSign)
                ? UITheme.ParchmentCream
                : UITheme.DarkEspresso;

            labelTextMesh.text = labelText;
            lastRawText = labelText;

            // Optional theme accent
            if (style == PromptStyle.ParchmentNote)
            {
                accentRenderer.gameObject.SetActive(true);
                accentRenderer.sprite = GetPinSprite();
            }
            else if (style == PromptStyle.WaterDrop)
            {
                accentRenderer.gameObject.SetActive(true);
                accentRenderer.sprite = GetWaterSprite();
            }
            else if (style == PromptStyle.MerchantTag)
            {
                accentRenderer.gameObject.SetActive(true);
                accentRenderer.sprite = GetCoinSprite();
            }
            else
            {
                accentRenderer.gameObject.SetActive(false);
            }
        }

        private void RefreshLayout()
        {
            if (bgRenderer == null) return;
            RecordBasePos();
            if (style == PromptStyle.SpeechCloud)
            {
                baseLocalPos = initialLocalPos + new Vector3(0.42f, -0.10f, 0f);
                transform.localPosition = baseLocalPos;
                transform.localScale = new Vector3(0.55f, 0.55f, 1f);
                return;
            }

            float textWidth = EstimateTextWidth(labelText, labelTextMesh);
            float keyWidth = 0.34f;
            float accentWidth = (style == PromptStyle.WaterDrop || style == PromptStyle.MerchantTag) ? 0.24f : 0f;
            float padLeft = 0.16f;
            float padRight = 0.18f;
            float gap = 0.09f;

            float totalWidth = Mathf.Max(1.05f, padLeft + keyWidth + gap + accentWidth + (accentWidth > 0f ? 0.06f : 0f) + textWidth + padRight);
            float totalHeight = 0.50f;

            bgRenderer.size = new Vector2(totalWidth, totalHeight);

            float cursorX = -totalWidth * 0.5f + padLeft;
            keycapRenderer.transform.localPosition = new Vector3(cursorX + keyWidth * 0.5f, 0f, 0f);
            cursorX += keyWidth + gap;

            if (style == PromptStyle.ParchmentNote && accentRenderer != null)
            {
                accentRenderer.transform.localPosition = new Vector3(0f, totalHeight * 0.5f - 0.02f, 0f);
            }
            else if (accentWidth > 0f && accentRenderer != null)
            {
                accentRenderer.transform.localPosition = new Vector3(cursorX + accentWidth * 0.5f, 0f, 0f);
                cursorX += accentWidth + 0.06f;
            }

            // TextMesh sits at local (0,0,0) on the root, so offset it via anchor?
            // Since labelTextMesh is on the root GameObject, we can't move the root without moving children.
            // Instead, we shift bg/keycap/accent or use TextMesh.offsetZ? No — let's put a child?
            // Wait: WorldInteractable/NPCInteractable holds a reference to `promptTextMesh` on this GameObject.
            // So shifting bg/keycap/accent relative to TextMesh (which stays at local 0,0) keeps everything aligned!
            // Actually, if TextMesh is MiddleLeft at (0,0), then:
            // Text starts at x = 0, ends at x = textWidth.
            // So the center of the whole pill is at:
            //   leftEdge = -(padLeft + keyWidth + gap + accentWidth + (accentWidth > 0 ? 0.06f : 0))
            //   rightEdge = textWidth + padRight
            //   centerX = (leftEdge + rightEdge) * 0.5f
            float leftSpan = padLeft + keyWidth + gap + (accentWidth > 0f ? accentWidth + 0.06f : 0f);
            float centerX = (-leftSpan + textWidth + padRight) * 0.5f;

            bgRenderer.transform.localPosition = new Vector3(centerX, 0f, 0f);

            float keyX = -leftSpan + padLeft + keyWidth * 0.5f;
            keycapRenderer.transform.localPosition = new Vector3(keyX, 0f, 0f);

            if (style == PromptStyle.ParchmentNote && accentRenderer != null)
            {
                accentRenderer.transform.localPosition = new Vector3(centerX, totalHeight * 0.5f - 0.02f, 0f);
            }
            else if (accentWidth > 0f && accentRenderer != null)
            {
                float accX = -leftSpan + padLeft + keyWidth + gap + accentWidth * 0.5f;
                accentRenderer.transform.localPosition = new Vector3(accX, 0f, 0f);
            }

            // Keep the whole visual centered over the interactable's initialLocalPos
            baseLocalPos = new Vector3(initialLocalPos.x - centerX, initialLocalPos.y, initialLocalPos.z);
            transform.localPosition = baseLocalPos;
        }

        private static float EstimateTextWidth(string text, TextMesh tm)
        {
            if (string.IsNullOrEmpty(text)) return 0.2f;
            if (tm != null && tm.font != null)
            {
                tm.font.RequestCharactersInTexture(text, tm.fontSize, tm.fontStyle);
                int advanceSum = 0;
                bool allFound = true;
                for (int i = 0; i < text.Length; i++)
                {
                    if (tm.font.GetCharacterInfo(text[i], out CharacterInfo info, tm.fontSize, tm.fontStyle))
                        advanceSum += info.advance;
                    else
                    {
                        allFound = false;
                        break;
                    }
                }
                if (allFound && advanceSum > 0)
                {
                    // Unity TextMesh scale: 0.1f * characterSize per font-unit
                    return advanceSum * tm.characterSize * 0.1f;
                }
            }
            return text.Length * 0.105f;
        }

        // ── Procedural Sprite Generators (Cached) ─────────────────────────────

        private static Sprite GetBgSprite(PromptStyle s)
        {
            if (CachedBgSprites.TryGetValue(s, out Sprite cached) && cached != null)
                return cached;

            Color fillTop, fillBot, borderCol, innerHi;
            bool rivets = false;
            bool goldTrim = false;

            switch (s)
            {
                case PromptStyle.WoodSign:
                    fillTop = new Color(0.36f, 0.23f, 0.14f, 0.98f);   // WoodMedium
                    fillBot = new Color(0.24f, 0.15f, 0.10f, 0.98f);   // WoodDark
                    borderCol = UITheme.DarkEspresso;
                    innerHi = new Color(0.56f, 0.38f, 0.23f, 0.90f);   // WoodWarm
                    rivets = true;
                    break;
                case PromptStyle.MerchantTag:
                    fillTop = new Color(0.98f, 0.94f, 0.84f, 0.98f);
                    fillBot = new Color(0.90f, 0.82f, 0.66f, 0.98f);
                    borderCol = UITheme.DarkEspresso;
                    innerHi = UITheme.HarvestGold;
                    goldTrim = true;
                    break;
                case PromptStyle.ParchmentNote:
                    fillTop = new Color(0.97f, 0.93f, 0.83f, 0.98f);
                    fillBot = new Color(0.88f, 0.80f, 0.66f, 0.98f);
                    borderCol = UITheme.DarkEspresso;
                    innerHi = new Color(1f, 0.99f, 0.95f, 0.85f);
                    break;
                case PromptStyle.WaterDrop:
                    fillTop = new Color(0.88f, 0.95f, 0.98f, 0.98f);
                    fillBot = new Color(0.73f, 0.87f, 0.93f, 0.98f);
                    borderCol = UITheme.DarkEspresso;
                    innerHi = new Color(0.97f, 0.99f, 1f, 0.9f);
                    break;
                default: // ParchmentPill
                    fillTop = new Color(0.97f, 0.93f, 0.84f, 0.98f);
                    fillBot = new Color(0.89f, 0.82f, 0.69f, 0.98f);
                    borderCol = UITheme.DarkEspresso;
                    innerHi = UITheme.WoodWarm;
                    break;
            }

            const int w = 48;
            const int h = 24;
            var tex = CreateCrispTexture(w, h);
            float r = 6f;

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float dist = RoundedRectSDF(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f, w * 0.5f - 0.5f, h * 0.5f - 0.5f, r);
                    if (dist > 0.4f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    if (dist > -1.4f)
                    {
                        tex.SetPixel(x, y, borderCol);
                    }
                    else if (dist > -2.6f && (goldTrim || y > h - 4))
                    {
                        tex.SetPixel(x, y, innerHi);
                    }
                    else
                    {
                        Color c = Color.Lerp(fillBot, fillTop, v);
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            if (rivets)
            {
                Color rivet = UITheme.HarvestGold;
                int[] rx = { 4, w - 5 };
                int[] ry = { 4, h - 5 };
                foreach (int cx in rx)
                foreach (int cy in ry)
                {
                    tex.SetPixel(cx, cy, rivet);
                    tex.SetPixel(cx + 1, cy, rivet);
                    tex.SetPixel(cx, cy + 1, UITheme.HarvestGoldLight);
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, new Vector4(9, 7, 9, 7));
            CachedBgSprites[s] = sp;
            return sp;
        }

        private static Sprite GetKeycapSprite(bool gold)
        {
            if (gold && cachedKeycapGoldSprite != null) return cachedKeycapGoldSprite;
            if (!gold && cachedKeycapSprite != null) return cachedKeycapSprite;

            const int size = 18;
            var tex = CreateCrispTexture(size, size);
            Color top = gold ? UITheme.HarvestGoldLight : new Color(0.99f, 0.96f, 0.89f, 1f);
            Color bot = gold ? UITheme.HarvestGold : UITheme.ParchmentBeige;
            Color lip = gold ? UITheme.HarvestAmber : UITheme.ParchmentDark;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f, size * 0.5f - 0.5f, size * 0.5f - 0.5f, 4f);
                    if (dist > 0.35f)
                        tex.SetPixel(x, y, Color.clear);
                    else if (dist > -1.25f)
                        tex.SetPixel(x, y, UITheme.DarkEspresso);
                    else if (y <= 3)
                        tex.SetPixel(x, y, lip);
                    else
                        tex.SetPixel(x, y, Color.Lerp(bot, top, (float)y / size));
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 54f);
            if (gold) cachedKeycapGoldSprite = sp;
            else cachedKeycapSprite = sp;
            return sp;
        }

        private static Sprite GetCloudSprite()
        {
            if (cachedCloudSprite != null) return cachedCloudSprite;

            const int w = 54;
            const int h = 40;
            var tex = CreateCrispTexture(w, h);

            // Cloud puffs (cx, cy, radius)
            Vector3[] puffs =
            {
                new Vector3(15f, 20f, 10.5f),
                new Vector3(27f, 24f, 12.5f),
                new Vector3(39f, 20f, 10.5f),
                new Vector3(21f, 16f, 9.0f),
                new Vector3(33f, 16f, 9.0f),
                // Cute thought/speech tail puffs
                new Vector3(16f, 8.5f, 3.6f),
                new Vector3(11.5f, 4.0f, 2.2f)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float minDist = 999f;
                    for (int i = 0; i < puffs.Length; i++)
                    {
                        float dx = (x + 0.5f) - puffs[i].x;
                        float dy = (y + 0.5f) - puffs[i].y;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - puffs[i].z;
                        if (d < minDist) minDist = d;
                    }

                    if (minDist > 0.35f)
                        tex.SetPixel(x, y, Color.clear);
                    else if (minDist > -1.45f)
                        tex.SetPixel(x, y, UITheme.DarkEspresso);
                    else if (y < 14)
                        tex.SetPixel(x, y, UITheme.ParchmentBeige);
                    else
                        tex.SetPixel(x, y, UITheme.ParchmentCream);
                }
            }

            tex.Apply();
            cachedCloudSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.45f), 38f);
            return cachedCloudSprite;
        }

        private static Sprite GetDotSprite()
        {
            if (cachedDotSprite != null) return cachedDotSprite;

            const int s = 10;
            var tex = CreateCrispTexture(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) - s * 0.5f;
                    float dy = (y + 0.5f) - s * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    tex.SetPixel(x, y, d <= 3.6f ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            cachedDotSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 72f);
            return cachedDotSprite;
        }

        private static Sprite GetPinSprite()
        {
            if (cachedPinSprite != null) return cachedPinSprite;

            const int s = 12;
            var tex = CreateCrispTexture(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) - s * 0.5f;
                    float dy = (y + 0.5f) - s * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 4.8f) tex.SetPixel(x, y, Color.clear);
                    else if (d > 3.4f) tex.SetPixel(x, y, UITheme.DarkEspresso);
                    else if (dx < -0.5f && dy > 0.5f) tex.SetPixel(x, y, UITheme.DangerSoft);
                    else tex.SetPixel(x, y, UITheme.DangerRed);
                }
            }
            tex.Apply();
            cachedPinSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
            return cachedPinSprite;
        }

        private static Sprite GetWaterSprite()
        {
            if (cachedWaterSprite != null) return cachedWaterSprite;

            const int s = 14;
            var tex = CreateCrispTexture(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = ((x + 0.5f) - s * 0.5f) / 4.2f;
                    float ny = ((y + 0.5f) - 4.8f) / 4.2f;
                    // Teardrop shape
                    float pinch = ny > 0f ? 1f + ny * 0.75f : 1f;
                    float d = Mathf.Sqrt((nx * pinch) * (nx * pinch) + ny * ny);
                    if (y > 12 || d > 1.15f) tex.SetPixel(x, y, Color.clear);
                    else if (d > 0.88f) tex.SetPixel(x, y, UITheme.DarkEspresso);
                    else if (nx < -0.15f && ny < 0.2f) tex.SetPixel(x, y, new Color(0.75f, 0.94f, 1f, 1f));
                    else tex.SetPixel(x, y, new Color(0.24f, 0.62f, 0.86f, 1f));
                }
            }
            tex.Apply();
            cachedWaterSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 56f);
            return cachedWaterSprite;
        }

        private static Sprite GetCoinSprite()
        {
            if (cachedCoinSprite != null) return cachedCoinSprite;

            const int s = 14;
            var tex = CreateCrispTexture(s, s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) - s * 0.5f;
                    float dy = (y + 0.5f) - s * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 5.8f) tex.SetPixel(x, y, Color.clear);
                    else if (d > 4.4f) tex.SetPixel(x, y, UITheme.DarkEspresso);
                    else if (Mathf.Abs(dx) < 1.1f && Mathf.Abs(dy) < 2.6f) tex.SetPixel(x, y, UITheme.HarvestAmber);
                    else if (dy > 0.5f) tex.SetPixel(x, y, UITheme.HarvestGoldLight);
                    else tex.SetPixel(x, y, UITheme.HarvestGold);
                }
            }
            tex.Apply();
            cachedCoinSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 56f);
            return cachedCoinSprite;
        }

        private static Texture2D CreateCrispTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static float RoundedRectSDF(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px) - (halfW - radius);
            float qy = Mathf.Abs(py) - (halfH - radius);
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                   + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }
    }
}
