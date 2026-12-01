using System;
using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Orchestrates Chapter 2: CHANGING SKIES.
    /// Triggers automatically when the player completes the first Daily Quota and wakes up on Day 2.
    /// Activates the Weather System (Rain, Storm, Golden Breeze, Misty Fog) and Chapter 2 NPC Quests.
    /// Requires completing the Chapter 2 NPC Quests in addition to fulfilling quotas to progress to Victory.
    /// </summary>
    public class Chapter2ProgressionManager : MonoBehaviour
    {
        public static Chapter2ProgressionManager Instance { get; private set; }

        [Header("Chapter 2 State (Read Only)")]
        [SerializeField] private bool isChapter2Active = false;
        [SerializeField] private bool isChapter2Completed = false;
        [SerializeField] private bool hasShownIntroCutscene = false;

        private bool pendingIntroCutscene = false;

        public bool IsChapter2Active => isChapter2Active;
        public bool IsChapter2Completed => isChapter2Completed;
        public bool HasShownIntroCutscene => hasShownIntroCutscene;
        public bool PendingIntroCutscene => pendingIntroCutscene;

        public bool AreRequiredQuestsComplete
        {
            get
            {
                if (NPCQuestManager.Instance == null) return false;
                return NPCQuestManager.Instance.AreAllChapter2QuestsCompleted();
            }
        }

        public event Action OnChapter2Started;
        public event Action OnChapter2Completed;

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
            {
                QuotaManager.Instance.OnQuotaAdvanced += HandleQuotaAdvanced;
            }
            if (NPCQuestManager.Instance != null)
            {
                NPCQuestManager.Instance.OnQuestsUpdated += HandleQuestsUpdated;
            }
        }

        private void OnDestroy()
        {
            if (QuotaManager.Instance != null)
            {
                QuotaManager.Instance.OnQuotaAdvanced -= HandleQuotaAdvanced;
            }
            if (NPCQuestManager.Instance != null)
            {
                NPCQuestManager.Instance.OnQuestsUpdated -= HandleQuestsUpdated;
            }

            if (Instance == this)
                Instance = null;
        }

        private void HandleQuotaAdvanced(int newQuotaIndex, long newTarget, int deadlineDays)
        {
            if (GardenManager.Instance != null && GardenManager.Instance.IsRewinding)
                return;

            // After fulfilling the 1st Quota and advancing to Day 2 / Quota #2 -> Proceed to Chapter 2!
            if (!isChapter2Active && newQuotaIndex >= 2)
            {
                BeginChapter2(showIntroCutscene: true);
            }
        }

        public void BeginChapter2(bool showIntroCutscene = true)
        {
            if (isChapter2Active) return;

            isChapter2Active = true;
            isChapter2Completed = false;

            // Ensure Chapter 1 is marked completed
            if (Chapter1ProgressionManager.Instance != null &&
                Chapter1ProgressionManager.Instance.CurrentStage < Chapter1Stage.Completed_DailyLoop)
            {
                Chapter1ProgressionManager.Instance.CompleteStage6AndActivateQuota();
            }

            // Activate Weather System starting with Gentle Rain on Day 2
            if (WeatherManager.Instance != null)
            {
                WeatherManager.Instance.ActivateWeatherForChapter2(WeatherType.Rain);
            }

            // Activate Chapter 2 NPC Quests
            if (NPCQuestManager.Instance != null)
            {
                NPCQuestManager.Instance.ActivateChapter2Quests();
            }

            if (showIntroCutscene && !hasShownIntroCutscene)
            {
                pendingIntroCutscene = true;

                // If we're NOT currently in the middle of SleepTransitionController, show immediately
                bool isSleeping = SleepTransitionController.Instance != null && SleepTransitionController.Instance.IsSleeping;
                if (!isSleeping)
                {
                    ShowPendingIntroCutsceneIfAny();
                }
            }

            OnChapter2Started?.Invoke();
            Debug.Log("[Chapter2ProgressionManager] Chapter 2: CHANGING SKIES activated!");
        }

        public void ShowPendingIntroCutsceneIfAny()
        {
            if (!pendingIntroCutscene || hasShownIntroCutscene) return;
            pendingIntroCutscene = false;
            hasShownIntroCutscene = true;

            if (Chapter2IntroCutsceneUI.Instance == null)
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

                if (canvas != null && canvas.GetComponent<Chapter2IntroCutsceneUI>() == null)
                    canvas.gameObject.AddComponent<Chapter2IntroCutsceneUI>();
            }

            if (Chapter2IntroCutsceneUI.Instance != null)
            {
                Chapter2IntroCutsceneUI.Instance.Show();
            }
            else if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    "CHAPTER 2: CHANGING SKIES — Weather & Village Quests unlocked!", true);
            }
        }

        private void HandleQuestsUpdated()
        {
            if (!isChapter2Active || isChapter2Completed) return;

            if (AreRequiredQuestsComplete)
            {
                isChapter2Completed = true;
                OnChapter2Completed?.Invoke();

                if (InventoryUI.Instance != null)
                {
                    InventoryUI.Instance.ShowNotification(
                        "★ CHAPTER 2 QUESTS COMPLETE! The villagers stand with you—fulfill the remaining quotas to win! ★",
                        true
                    );
                }
            }
        }

        // ─────────────────── Snapshot Integration ───────────────────

        public void CaptureSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            snap.chapter2Active = isChapter2Active;
            snap.chapter2Completed = isChapter2Completed;
            snap.hasShownChapter2Intro = hasShownIntroCutscene;
        }

        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;
            isChapter2Active = snap.chapter2Active;
            isChapter2Completed = snap.chapter2Completed;
            hasShownIntroCutscene = snap.hasShownChapter2Intro;
            pendingIntroCutscene = false;

            if (isChapter2Active)
                OnChapter2Started?.Invoke();
        }
    }
}
