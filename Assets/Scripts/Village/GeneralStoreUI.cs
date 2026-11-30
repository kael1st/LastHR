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

        private bool isOpen = false;
        private int closedFrame = -1;
        private Font cachedFont;
        private Sprite cardSprite;
        private Sprite btnSprite;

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
            EnsureDefaultStockIfEmpty();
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

        private void RefreshUI()
        {
            if (coinsText != null && CurrencyManager.Instance != null)
                coinsText.text = CurrencyManager.Instance.GetFormattedCoins();

            if (itemsContainer == null) return;
            for (int i = itemsContainer.childCount - 1; i >= 0; i--)
                Destroy(itemsContainer.GetChild(i).gameObject);

            foreach (var item in stockedItems)
            {
                if (item == null) continue;
                CreateStoreRow(item);
            }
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
