using UnityEngine;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Cartoonish Parchment Notice Board UI showing daily Syndicate Quota status
    /// and helpful village announcements.
    /// </summary>
    public class NoticeBoardUI : MonoBehaviour
    {
        public static NoticeBoardUI Instance { get; private set; }

        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text headerDayText;
        [SerializeField] private Text quotaNoticeText;
        [SerializeField] private Text villageNoticesText;

        private bool isOpen = false;
        private int closedFrame = -1;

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
                closeButton.onClick.AddListener(CloseBoard);
            if (modalRoot != null)
                modalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (isOpen && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)))
                CloseBoard();
        }

        public void OpenBoard()
        {
            isOpen = true;
            if (modalRoot != null) modalRoot.SetActive(true);
            RefreshNotices();
            AudioManager.Play(SFXType.UIOpen, 0.85f);

            if (Chapter1ProgressionManager.Instance != null)
                Chapter1ProgressionManager.Instance.NotifyNoticeBoardOpened();
        }

        public void CloseBoard()
        {
            if (!isOpen) return;
            isOpen = false;
            closedFrame = Time.frameCount;
            if (modalRoot != null) modalRoot.SetActive(false);
            AudioManager.Play(SFXType.UIClose, 0.85f);
        }

        private void RefreshNotices()
        {
            int day = GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1;
            string season = GardenManager.Instance != null ? GardenManager.Instance.Season : "Spring";

            if (headerDayText != null)
                headerDayText.text = $"WILLOWBROOK NOTICE BOARD  —  DAY {day} ({season.ToUpperInvariant()})";

            if (quotaNoticeText != null)
            {
                if (QuotaManager.Instance != null)
                {
                    var qm = QuotaManager.Instance;
                    if (!qm.IsQuotaActive)
                    {
                        quotaNoticeText.text =
                            "<b>CHAPTER 1: FIRST HARVEST — WELCOME TO WILLOWBROOK</b>\n" +
                            "No Syndicate Daily Quota is active yet. Explore the village, buy your first seeds at Clara's General Store, and practice farming & trading!";
                    }
                    else
                    {
                        string status = qm.IsQuotaMet ? "DAILY QUOTA MET! Rest in your cottage bed when ready." : $"DUE TONIGHT — Earn {qm.CurrentQuotaTarget - qm.CurrentQuotaProgress:N0} G more before sleeping!";
                        quotaNoticeText.text =
                            $"<b>SYNDICATE DAILY QUOTA #{qm.CurrentQuotaIndex} (Day {day})</b>\n" +
                            $"Target: <b>{qm.CurrentQuotaTarget:N0} G</b>   |   Today's Progress: <b>{qm.CurrentQuotaProgress:N0} G</b>\n" +
                            $"Status: {status}";
                    }
                }
                else
                {
                    quotaNoticeText.text = "<b>SYNDICATE TRIBUTE NOTICE</b>\nSell harvested crops to Shopkeeper Clara to meet your daily quota.";
                }
            }

            if (villageNoticesText != null)
            {
                villageNoticesText.text =
                    "<b>• CLARA'S GENERAL STORE & MARKET (East Square):</b>\n" +
                    "  Talk to Shopkeeper Clara to buy rotating rare & mythical seeds (restocks every 2 minutes) and sell harvested crops for gold!\n" +
                    "  Her shop counter also stocks Turnip, Carrot & Strawberry seeds daily.\n\n" +
                    "<b>• OLD FARMER BRAM'S ADVICE:</b>\n" +
                    "  Till empty soil with your Hoe, plant seeds, and water them daily. Rest in your cottage bed after 7:00 PM.\n\n" +
                    "<b>• RUMOR MILL:</b>\n" +
                    "  Wanderer Rowan says that Pocket Watch you carry can rewind time by a day if things go awry...";
            }
        }
    }
}
