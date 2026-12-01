using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Cartoonish 2D UI for Clara's General Store.
    /// Always stocks reliable starter seeds (Turnip, Carrot, Strawberry) so players
    /// can discover and buy their first seeds anytime with CurrencyManager coins.
    /// </summary>
    public class GeneralStoreUI : MonoBehaviour
    {
        public static GeneralStoreUI Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text coinsText;
        [SerializeField] private Transform itemsContainer;
        [SerializeField] private Text feedbackText;

        [Header("Stocked Starter Seeds")]
        [SerializeField] private List<ItemData> stockedItems = new List<ItemData>();

        private enum StoreCategory
        {
            All,
            Seeds,
            Fertilizers
        }

        private bool isOpen = false;
        private int closedFrame = -1;
        private Font cachedFont;
        private Sprite cardSprite;
        private Sprite btnSprite;
        private StoreCategory currentCategory = StoreCategory.All;
        private bool layoutUpgraded = false;
        private ScrollRect scrollRect;
        private readonly Dictionary<StoreCategory, Image> tabImages = new Dictionary<StoreCategory, Image>();
        private readonly Dictionary<StoreCategory, Text> tabTexts = new Dictionary<StoreCategory, Text>();

        public bool IsOpen => isOpen;
        public int ClosedFrame => closedFrame;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (closeButton != null)
                closeButton.onClick.AddListener(CloseStore);
            if (modalRoot != null)
                modalRoot.SetActive(false);

            cachedFont = UITheme.GetDefaultFont();
            cardSprite = UITheme.LoadRuntimeSprite("ui_panel_parchment");
            btnSprite = UITheme.LoadRuntimeSprite("ui_button_chunky");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (isOpen && Input.GetKeyDown(KeyCode.Escape))
                CloseStore();
        }

        public void SetStockedItems(List<ItemData> items)
        {
            stockedItems.Clear();
            if (items != null) stockedItems.AddRange(items);
        }

        public void OpenStore()
        {
            EnsureScrollAndSections();
            EnsureDefaultStockIfEmpty();
            EnsureChapter2Stock();
            EnsureChapter3Stock();
            isOpen = true;
            if (modalRoot != null) modalRoot.SetActive(true);
            if (feedbackText != null)
                feedbackText.text = "\"Welcome to Clara's General Store! Compare seed cost, growth time, and harvest value.\"";
            RefreshUI();
            AudioManager.Play(SFXType.UIOpen, 0.85f);

            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyGeneralStoreOpened();
        }

        public void CloseStore()
        {
            if (!isOpen) return;
            isOpen = false;
            closedFrame = Time.frameCount;
            if (modalRoot != null) modalRoot.SetActive(false);
            AudioManager.Play(SFXType.UIClose, 0.85f);
        }

        private void EnsureDefaultStockIfEmpty()
        {
            if (stockedItems.Count > 0) return;
            var allItems = Resources.FindObjectsOfTypeAll<ItemData>();
            foreach (var item in allItems)
            {
                if (item != null && item.IsSeed && (item.rarity == RarityTier.Common || item.rarity == RarityTier.Rare))
                {
                    if (!stockedItems.Contains(item))
                        stockedItems.Add(item);
                }
            }
        }

        private void EnsureChapter2Stock()
        {
            if (Chapter2ProgressionManager.Instance == null || !Chapter2ProgressionManager.Instance.IsChapter2Active)
                return;

            var allItems = Resources.FindObjectsOfTypeAll<ItemData>();
            foreach (var item in allItems)
            {
                if (item != null && item.IsSeed && item.name.Contains("GoldenMelon"))
                {
                    if (!stockedItems.Contains(item))
                        stockedItems.Add(item);
                }
            }
        }

        private void EnsureChapter3Stock()
        {
            if (Chapter3ProgressionManager.Instance == null || !Chapter3ProgressionManager.Instance.IsChapter3Active)
                return;

            var allItems = Resources.FindObjectsOfTypeAll<ItemData>();
            foreach (var item in allItems)
            {
                if (item != null && item.IsFertilizer)
                {
                    if (!stockedItems.Contains(item))
                        stockedItems.Add(item);
                }
            }

#if UNITY_EDITOR
            // Fallback in Editor if ScriptableObjects aren't loaded in memory yet
            string[] fertPaths = {
                "Assets/ScriptableObjects/Items/BasicFertilizer.asset",
                "Assets/ScriptableObjects/Items/DeluxeFertilizer.asset"
            };
            foreach (string path in fertPaths)
            {
                var fert = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (fert != null && !stockedItems.Contains(fert))
                    stockedItems.Add(fert);
            }
#endif
        }

        private void EnsureScrollAndSections()
        {
            if (layoutUpgraded || itemsContainer == null) return;
            layoutUpgraded = true;

            RectTransform insetRT = itemsContainer as RectTransform;
            Transform storeCard = itemsContainer.parent;

            // 1. Shrink ItemsInset top slightly to make room for Section Tabs
            if (insetRT != null)
            {
                insetRT.offsetMin = new Vector2(18f, 56f);
                insetRT.offsetMax = new Vector2(-18f, -110f);
            }

            // 2. Remove old VerticalLayoutGroup from ItemsInset and add RectMask2D + ScrollRect
            var oldVlg = itemsContainer.GetComponent<VerticalLayoutGroup>();
            if (oldVlg != null) Destroy(oldVlg);

            if (itemsContainer.GetComponent<RectMask2D>() == null)
                itemsContainer.gameObject.AddComponent<RectMask2D>();

            scrollRect = itemsContainer.GetComponent<ScrollRect>();
            if (scrollRect == null)
                scrollRect = itemsContainer.gameObject.AddComponent<ScrollRect>();

            // 3. Create scrollable Content child
            GameObject contentGO = new GameObject("ScrollContent");
            contentGO.transform.SetParent(itemsContainer, false);
            var contentRT = contentGO.AddComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = Vector2.zero;

            var vlg = contentGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = insetRT;
            scrollRect.content = contentRT;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            itemsContainer = contentRT;

            // 4. Build Section Tabs Bar on StoreCard above ItemsInset
            if (storeCard != null)
            {
                GameObject tabBar = new GameObject("SectionTabs");
                tabBar.transform.SetParent(storeCard, false);
                var tbRT = tabBar.AddComponent<RectTransform>();
                tbRT.anchorMin = new Vector2(0f, 1f);
                tbRT.anchorMax = new Vector2(1f, 1f);
                tbRT.pivot = new Vector2(0.5f, 1f);
                tbRT.anchoredPosition = new Vector2(0f, -70f);
                tbRT.sizeDelta = new Vector2(-36f, 34f);

                var hlg = tabBar.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                CreateSectionTab(tabBar.transform, StoreCategory.All, "ALL ITEMS");
                CreateSectionTab(tabBar.transform, StoreCategory.Seeds, "SEEDS");
                CreateSectionTab(tabBar.transform, StoreCategory.Fertilizers, "FERTILIZERS");
                UpdateTabVisuals();
            }
        }

        private void CreateSectionTab(Transform parent, StoreCategory category, string label)
        {
            GameObject tabGO = new GameObject($"Tab_{category}");
            tabGO.transform.SetParent(parent, false);
            var img = tabGO.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, btnSprite, UITheme.WoodInset);
            var btn = tabGO.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SelectCategory(category));

            GameObject txtGO = new GameObject("Label");
            txtGO.transform.SetParent(tabGO.transform, false);
            var txtRT = txtGO.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero; txtRT.offsetMax = Vector2.zero;
            var txt = txtGO.AddComponent<Text>();
            txt.font = cachedFont;
            txt.fontSize = 13;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            txt.color = UITheme.ParchmentBeige;

            tabImages[category] = img;
            tabTexts[category] = txt;
        }

        private void SelectCategory(StoreCategory category)
        {
            if (currentCategory == category) return;
            currentCategory = category;
            UpdateTabVisuals();
            RefreshUI();
            AudioManager.Play(SFXType.UIClick, 0.75f);
        }

        private void UpdateTabVisuals()
        {
            foreach (var kvp in tabImages)
            {
                bool active = kvp.Key == currentCategory;
                if (kvp.Value != null)
                    kvp.Value.color = active ? UITheme.ForestGreen : UITheme.WoodInset;
                if (tabTexts.TryGetValue(kvp.Key, out var txt) && txt != null)
                    txt.color = active ? UITheme.HarvestGoldLight : UITheme.ParchmentBeige;
            }
        }

        private void RefreshUI()
        {
            if (coinsText != null && CurrencyManager.Instance != null)
                coinsText.text = CurrencyManager.Instance.GetFormattedCoins();

            if (itemsContainer == null) return;
            for (int i = itemsContainer.childCount - 1; i >= 0; i--)
                Destroy(itemsContainer.GetChild(i).gameObject);

            var seeds = new List<ItemData>();
            var fertilizers = new List<ItemData>();
            var others = new List<ItemData>();

            foreach (var item in stockedItems)
            {
                if (item == null) continue;
                if (item.IsFertilizer) fertilizers.Add(item);
                else if (item.IsSeed) seeds.Add(item);
                else others.Add(item);
            }

            if (currentCategory == StoreCategory.All)
            {
                if (seeds.Count > 0)
                {
                    CreateSectionHeader("SEEDS");
                    foreach (var s in seeds) CreateStoreRow(s);
                }
                if (fertilizers.Count > 0)
                {
                    CreateSectionHeader("FERTILIZERS (CHAPTER 3)");
                    foreach (var f in fertilizers) CreateStoreRow(f);
                }
                if (others.Count > 0)
                {
                    CreateSectionHeader("SUPPLIES");
                    foreach (var o in others) CreateStoreRow(o);
                }
            }
            else if (currentCategory == StoreCategory.Seeds)
            {
                foreach (var s in seeds) CreateStoreRow(s);
            }
            else if (currentCategory == StoreCategory.Fertilizers)
            {
                if (fertilizers.Count > 0)
                {
                    foreach (var f in fertilizers) CreateStoreRow(f);
                }
                else
                {
                    CreateSectionHeader("Unlock Chapter 3 to stock Fertilizers!");
                }
            }

            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 1f;
        }

        private void CreateSectionHeader(string title)
        {
            GameObject hdrObj = new GameObject($"Section_{title}");
            hdrObj.transform.SetParent(itemsContainer, false);
            var rt = hdrObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 24f);
            var txt = hdrObj.AddComponent<Text>();
            txt.font = cachedFont;
            txt.fontSize = 13;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.color = UITheme.HarvestGoldLight;
            txt.text = $"  ▸ {title}";
            UITheme.AddTextShadow(hdrObj, 1f, -1f, 0.8f);
        }

        private void CreateStoreRow(ItemData item)
        {
            int unitPrice = item.buyPrice > 0 ? item.buyPrice : 15;

            GameObject row = new GameObject($"StoreRow_{item.displayName}");
            row.transform.SetParent(itemsContainer, false);
            var rt = row.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 74f);

            var bg = row.AddComponent<Image>();
            UITheme.ApplySlicedSprite(bg, cardSprite, Color.white);

            // Icon
            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(row.transform, false);
            var iRt = iconObj.AddComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0.5f); iRt.anchorMax = new Vector2(0f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(14f, 0f);
            iRt.sizeDelta = new Vector2(48f, 48f);
            var iImg = iconObj.AddComponent<Image>();
            iImg.sprite = item.icon;
            iImg.preserveAspect = true;

            // Name & Desc
            GameObject infoObj = new GameObject("Info");
            infoObj.transform.SetParent(row.transform, false);
            var infoRt = infoObj.AddComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0f, 0f); infoRt.anchorMax = new Vector2(1f, 1f);
            infoRt.offsetMin = new Vector2(74f, 6f); infoRt.offsetMax = new Vector2(-240f, -6f);
            var infoTxt = infoObj.AddComponent<Text>();
            infoTxt.font = cachedFont;
            infoTxt.fontSize = 15;
            infoTxt.alignment = TextAnchor.MiddleLeft;
            infoTxt.color = UITheme.DarkEspresso;
            string desc = string.IsNullOrEmpty(item.description) ? "Plant in tilled soil." : item.description;
            if (item.cropData != null && item.cropData.harvestItem != null)
            {
                int sellVal = item.cropData.harvestItem.sellPrice;
                int days = item.cropData.daysToMature;
                infoTxt.text = $"<b>{item.displayName}</b>  ({unitPrice} G)  •  <color=#2E6B38>Sells: {sellVal} G/crop • {days}d</color>\n<size=12>{desc}</size>";
            }
            else
            {
                infoTxt.text = $"<b>{item.displayName}</b>  ({unitPrice} G each)\n<size=12>{desc}</size>";
            }

            // Buy x1 and Buy x5 buttons
            CreateBuyButton(row.transform, "Buy x1", new Vector2(-132f, 0f), 96f, () => TryBuy(item, 1, unitPrice));
            CreateBuyButton(row.transform, "Buy x5", new Vector2(-22f, 0f), 96f, () => TryBuy(item, 5, unitPrice));
        }

        private void CreateBuyButton(Transform parent, string label, Vector2 pos, float width, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(label);
            btnObj.transform.SetParent(parent, false);
            var rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, 42f);

            var img = btnObj.AddComponent<Image>();
            UITheme.ApplySlicedSprite(img, btnSprite, UITheme.ForestGreen);

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            UITheme.ConfigureButtonTransitions(btn, UITheme.ForestGreen);
            btn.onClick.AddListener(onClick);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            var tRt = txtObj.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = tRt.offsetMax = Vector2.zero;
            var txt = txtObj.AddComponent<Text>();
            txt.font = cachedFont;
            txt.fontSize = 14;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = UITheme.ParchmentCream;
            txt.text = label;
            UITheme.AddTextShadow(txtObj, 1f, -1f, 0.7f);
        }

        private void TryBuy(ItemData item, int qty, int unitPrice)
        {
            if (CurrencyManager.Instance == null || PlayerInventory.Instance == null) return;

            long total = (long)unitPrice * qty;
            if (!CurrencyManager.Instance.CanAfford(total))
            {
                if (feedbackText != null)
                    feedbackText.text = $"Not enough gold! Need {total:N0} G.";
                return;
            }

            if (!PlayerInventory.Instance.AddItem(item, qty))
            {
                if (feedbackText != null)
                    feedbackText.text = "Your inventory is full!";
                return;
            }

            CurrencyManager.Instance.TrySpendCoins(total);
            if (feedbackText != null)
                feedbackText.text = $"Purchased {qty}x {item.displayName} for {total:N0} G!";
            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifySeedsPurchased(item, qty);
            RefreshUI();
        }
    }
}
