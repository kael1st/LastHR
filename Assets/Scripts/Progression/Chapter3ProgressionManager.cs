using System;
using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Orchestrates Chapter 3: RICH EARTH & NIGHT RAIDERS.
    /// Triggers automatically when the player advances to Quota #3 (Day 3) or manually via BeginChapter3().
    /// Unlocks Fertilizers (Soil Quality -> Silver/Gold Crop Quality) in Clara's General Store
    /// and activates Night Raccoon Raids via RaccoonRaidManager.
    /// </summary>
    public class Chapter3ProgressionManager : MonoBehaviour
    {
        public static Chapter3ProgressionManager Instance { get; private set; }

        [Header("Chapter 3 State (Read Only)")]
        [SerializeField] private bool isChapter3Active = false;
        [SerializeField] private bool hasShownIntroCutscene = false;

        private bool pendingIntroCutscene = false;

        public bool IsChapter3Active => isChapter3Active;
        public bool HasShownIntroCutscene => hasShownIntroCutscene;
        public bool PendingIntroCutscene => pendingIntroCutscene;

        public event Action OnChapter3Started;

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
            if (QuotaManager.Instance != null)
                QuotaManager.Instance.OnQuotaAdvanced += HandleQuotaAdvanced;
        }

        private void OnDestroy()
        {
            if (QuotaManager.Instance != null)
                QuotaManager.Instance.OnQuotaAdvanced -= HandleQuotaAdvanced;

            if (Instance == this)
                Instance = null;
        }

        private void HandleQuotaAdvanced(int newQuotaIndex, long newTarget, int deadlineDays)
        {
            if (GardenManager.Instance != null && GardenManager.Instance.IsRewinding)
                return;

            if (!isChapter3Active && newQuotaIndex >= 3)
            {
                BeginChapter3(showIntroCutscene: true);
            }
        }

        public void BeginChapter3(bool showIntroCutscene = true)
        {
            if (isChapter3Active) return;

            isChapter3Active = true;

            // Ensure Chapter 2 is also active if skipped
            if (Chapter2ProgressionManager.Instance != null && !Chapter2ProgressionManager.Instance.IsChapter2Active)
            {
                Chapter2ProgressionManager.Instance.BeginChapter2(showIntroCutscene: false);
            }

            // Ensure RaccoonRaidManager exists
            if (RaccoonRaidManager.Instance == null && FindObjectOfType<RaccoonRaidManager>() == null)
            {
                gameObject.AddComponent<RaccoonRaidManager>();
            }

            if (showIntroCutscene && !hasShownIntroCutscene)
            {
                pendingIntroCutscene = true;
                bool isSleeping = SleepTransitionController.Instance != null && SleepTransitionController.Instance.IsSleeping;
                if (!isSleeping)
                {
                    ShowPendingIntroCutsceneIfAny();
                }
            }

            OnChapter3Started?.Invoke();
            Debug.Log("[Chapter3ProgressionManager] Chapter 3: RICH EARTH & NIGHT RAIDERS activated!");
        }

        public void ShowPendingIntroCutsceneIfAny()
        {
            if (!pendingIntroCutscene || hasShownIntroCutscene) return;
            pendingIntroCutscene = false;
            hasShownIntroCutscene = true;

            if (Chapter3IntroCutsceneUI.Instance == null)
            {
                Canvas canvas = null;
                GameObject fc = GameObject.Find("FarmingCanvas");
                if (fc != null) canvas = fc.GetComponent<Canvas>();
                if (canvas == null)
                {
                    var raycaster = FindObjectOfType<UnityEngine.UI.GraphicRaycaster>();
                    if (raycaster != null) canvas = raycaster.GetComponent<Canvas>();
                }
                if (canvas == null) canvas = FindObjectOfType<Canvas>();

                if (canvas != null && canvas.GetComponent<Chapter3IntroCutsceneUI>() == null)
                    canvas.gameObject.AddComponent<Chapter3IntroCutsceneUI>();
            }

            if (Chapter3IntroCutsceneUI.Instance != null)
            {
                Chapter3IntroCutsceneUI.Instance.Show();
            }
            else if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    "CHAPTER 3: RICH EARTH & NIGHT RAIDERS — Fertilizers unlocked! Watch out for night raccoons!", true);
            }
        }

        // ─────────────────── Snapshot Integration ───────────────────

        public void CaptureSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            snap.chapter3Active = isChapter3Active;
            snap.hasShownChapter3Intro = hasShownIntroCutscene;
        }

        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            isChapter3Active = snap.chapter3Active;
            hasShownIntroCutscene = snap.hasShownChapter3Intro;
            pendingIntroCutscene = false;

            if (!isChapter3Active && RaccoonRaidManager.Instance != null)
            {
                RaccoonRaidManager.Instance.ClearAllRaiders();
            }

            if (isChapter3Active)
                OnChapter3Started?.Invoke();
        }
    }
}
