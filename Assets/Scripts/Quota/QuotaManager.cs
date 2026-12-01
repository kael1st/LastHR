using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FarmingSystem
{
    [Serializable]
    public class QuotaTier
    {
        public int quotaNumber;
        public long targetAmount;
        public int deadlineDays;

        public QuotaTier(int number, long target, int days)
        {
            quotaNumber = number;
            targetAmount = target;
            deadlineDays = days;
        }
    }

    /// <summary>
    /// Central manager for the Lethal Company-inspired daily quota, deadline, and run failure system.
    /// Tracks quota progress, evaluates deadlines on day transitions, balances progression curves,
    /// and synchronizes seamlessly with the day rewind system to prevent exploits.
    /// </summary>
    public class QuotaManager : MonoBehaviour
    {
        public static QuotaManager Instance { get; private set; }

        [Header("Progression Settings")]
        [Tooltip("If true, Daily Quota starts inactive during Chapter 1's peaceful farming tutorial.")]
        [SerializeField] private bool startInTutorialMode = true;

        [Tooltip("Target amount for Daily Quota 1.")]
        [SerializeField] private long initialQuotaTarget = 75;

        [Tooltip("Deadline duration in days for each Daily Quota (1 = daily).")]
        [SerializeField] private int initialDeadlineDays = 1;

        [Tooltip("Multiplier applied to target for each subsequent quota when beyond predefined tiers.")]
        [SerializeField] private float targetScalingMultiplier = 1.35f;

        [Tooltip("Maximum allowed deadline days (1 for strict Daily Quota).")]
        [SerializeField] private int maxDeadlineDays = 1;

        [Tooltip("Total number of daily quotas the player must complete to win the run.")]
        [SerializeField] private int totalQuotasToWin = 5;

        [Header("Predefined Daily Quota Tiers")]
        [SerializeField] private List<QuotaTier> predefinedTiers = new List<QuotaTier>
        {
            new QuotaTier(1, 75, 1),    // Day 1 Quota: 75 G (1 day)
            new QuotaTier(2, 150, 1),   // Day 2 Quota: 150 G (1 day)
            new QuotaTier(3, 250, 1),   // Day 3 Quota: 250 G (1 day)
            new QuotaTier(4, 400, 1),   // Day 4 Quota: 400 G (1 day)
            new QuotaTier(5, 600, 1),   // Day 5 Quota: 600 G (1 day)
            new QuotaTier(6, 850, 1)    // Day 6 Quota: 850 G (1 day)
        };

        [Header("Runtime State (Read Only)")]
        [SerializeField] private bool isQuotaActive = false;
        [SerializeField] private int currentQuotaIndex = 1;
        [SerializeField] private long currentQuotaProgress = 0;
        [SerializeField] private long currentQuotaTarget = 75;
        [SerializeField] private int quotaStartDay = 1;
        [SerializeField] private int quotaDeadlineDay = 1;
        [SerializeField] private bool isQuotaMet = false;
        [SerializeField] private bool isGameOver = false;
        [SerializeField] private bool isGameWon = false;
        [SerializeField] private long totalGoldContributed = 0;

        // Events
        public event Action<bool> OnQuotaActiveChanged;                // (isActive)
        public event Action<int, long, long, int> OnQuotaUpdated;      // (quotaIndex, progress, target, daysRemaining)
        public event Action<int> OnQuotaMet;                           // (quotaIndex)
        public event Action<int, long, int> OnQuotaAdvanced;           // (newQuotaIndex, newTarget, newDeadlineDays)
        public event Action<int, long, long> OnGameOver;               // (failedQuotaIndex, target, achieved)
        public event Action<int, long, int> OnVictory;                 // (quotasCompleted, totalGoldContributed, daysTaken)

        // Public properties
        public bool IsQuotaActive => isQuotaActive;
        public int CurrentQuotaIndex => currentQuotaIndex;
        public long CurrentQuotaProgress => currentQuotaProgress;
        public long CurrentQuotaTarget => currentQuotaTarget;
        public int QuotaDeadlineDay => quotaDeadlineDay;
        public bool IsQuotaMet => isQuotaMet;
        public bool IsGameOver => isGameOver;
        public bool IsGameWon => isGameWon;
        public int TotalQuotasToWin => totalQuotasToWin;
        public long TotalGoldContributed => totalGoldContributed;

        public int DaysRemaining
        {
            get
            {
                int currentDay = 1;
                var gm = GardenManager.Instance != null ? GardenManager.Instance : FindObjectOfType<GardenManager>();
                if (gm != null) currentDay = gm.CurrentDay;
                return Mathf.Max(0, quotaDeadlineDay - currentDay + 1);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            NormalizeDailyQuotaTiers();

            if (startInTutorialMode)
            {
                DeactivateQuotaForTutorial();
            }
            else
            {
                InitializeQuotaState(1, 1, true);
            }
        }

        /// <summary>
        /// Ensures scene-serialized legacy 3-day tiers are upgraded to the Daily Quota System.
        /// </summary>
        private void NormalizeDailyQuotaTiers()
        {
            if (predefinedTiers != null && predefinedTiers.Count > 0 && predefinedTiers[0].deadlineDays > 1)
            {
                initialQuotaTarget = 75;
                initialDeadlineDays = 1;
                maxDeadlineDays = 1;
                targetScalingMultiplier = 1.35f;
                predefinedTiers = new List<QuotaTier>
                {
                    new QuotaTier(1, 75, 1),
                    new QuotaTier(2, 150, 1),
                    new QuotaTier(3, 250, 1),
                    new QuotaTier(4, 400, 1),
                    new QuotaTier(5, 600, 1),
                    new QuotaTier(6, 850, 1)
                };
            }
        }

        private void Start()
        {
            if (GardenManager.Instance != null)
            {
                GardenManager.Instance.OnDayChanged += HandleDayChanged;
            }

            // Ensure Chapter 1 progression, Chapter 2 progression, Weather, NPC Quests & objective HUD exist in gameplay scene
            if (Chapter1ProgressionManager.Instance == null && FindObjectOfType<Chapter1ProgressionManager>() == null)
            {
                gameObject.AddComponent<Chapter1ProgressionManager>();
            }
            if (WeatherManager.Instance == null && FindObjectOfType<WeatherManager>() == null)
            {
                gameObject.AddComponent<WeatherManager>();
            }
            if (NPCQuestManager.Instance == null && FindObjectOfType<NPCQuestManager>() == null)
            {
                gameObject.AddComponent<NPCQuestManager>();
            }
            if (Chapter2ProgressionManager.Instance == null && FindObjectOfType<Chapter2ProgressionManager>() == null)
            {
                gameObject.AddComponent<Chapter2ProgressionManager>();
            }
            if (Chapter3ProgressionManager.Instance == null && FindObjectOfType<Chapter3ProgressionManager>() == null)
            {
                gameObject.AddComponent<Chapter3ProgressionManager>();
            }
            if (RaccoonRaidManager.Instance == null && FindObjectOfType<RaccoonRaidManager>() == null)
            {
                gameObject.AddComponent<RaccoonRaidManager>();
            }
            if (Chapter1ObjectiveHUD.Instance == null && FindObjectOfType<Chapter1ObjectiveHUD>() == null)
            {
                var canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                    canvas.gameObject.AddComponent<Chapter1ObjectiveHUD>();
            }

            NotifyQuotaUpdated();
        }

        private void OnDestroy()
        {
            if (GardenManager.Instance != null)
            {
                GardenManager.Instance.OnDayChanged -= HandleDayChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void InitializeQuotaState(int quotaNumber, int startDay, bool activate = true)
        {
            isQuotaActive = activate;
            currentQuotaIndex = Mathf.Max(1, quotaNumber);
            quotaStartDay = startDay;
            currentQuotaProgress = 0;
            isQuotaMet = false;
            isGameOver = false;
            isGameWon = false;
            if (currentQuotaIndex <= 1)
            {
                totalGoldContributed = 0;
            }

            int duration = CalculateDeadlineDays(currentQuotaIndex);
            quotaDeadlineDay = quotaStartDay + duration - 1;
            currentQuotaTarget = CalculateQuotaTarget(currentQuotaIndex);

            OnQuotaActiveChanged?.Invoke(isQuotaActive);
            NotifyQuotaUpdated();
        }

        /// <summary>
        /// Activates the Daily Quota System once the player completes the Chapter 1 farming tutorial.
        /// </summary>
        public void ActivateDailyQuota(int startDay = -1)
        {
            int day = startDay > 0 ? startDay : (GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1);
            InitializeQuotaState(1, day, true);

            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    $"DAILY QUOTA ACTIVE: Earn {currentQuotaTarget:N0} G before Day {day} ends!",
                    true
                );
            }
        }

        /// <summary>
        /// Places QuotaManager in peaceful tutorial grace mode (no active quota or failure condition).
        /// </summary>
        public void DeactivateQuotaForTutorial()
        {
            isQuotaActive = false;
            currentQuotaIndex = 1;
            currentQuotaProgress = 0;
            currentQuotaTarget = CalculateQuotaTarget(1);
            quotaStartDay = 1;
            quotaDeadlineDay = 1;
            isQuotaMet = false;
            isGameOver = false;
            isGameWon = false;
            totalGoldContributed = 0;

            OnQuotaActiveChanged?.Invoke(false);
            NotifyQuotaUpdated();
        }

        public long CalculateQuotaTarget(int quotaIndex)
        {
            int tierIdx = quotaIndex - 1;
            if (predefinedTiers != null && tierIdx >= 0 && tierIdx < predefinedTiers.Count)
            {
                return predefinedTiers[tierIdx].targetAmount;
            }

            // Exponential fallback curve beyond predefined tiers
            long baseTarget = initialQuotaTarget;
            if (predefinedTiers != null && predefinedTiers.Count > 0)
            {
                var last = predefinedTiers[predefinedTiers.Count - 1];
                baseTarget = last.targetAmount;
                int extraRounds = quotaIndex - predefinedTiers.Count;
                double scaled = baseTarget * Math.Pow(targetScalingMultiplier, extraRounds);
                // Round nicely to nearest 50
                return (long)(Math.Round(scaled / 50.0) * 50.0);
            }

            double defScaled = baseTarget * Math.Pow(targetScalingMultiplier, quotaIndex - 1);
            return (long)(Math.Round(defScaled / 50.0) * 50.0);
        }

        public int CalculateDeadlineDays(int quotaIndex)
        {
            // Daily Quota System: every active survival day has its own 1-day quota.
            return Mathf.Clamp(initialDeadlineDays, 1, Mathf.Max(1, maxDeadlineDays));
        }

        /// <summary>
        /// Centralized transaction hook: Selling harvested crops contributes directly to the current quota progress.
        /// </summary>
        public void RegisterSale(ItemData item, int quantity, long totalPayout)
        {
            if (!isQuotaActive || isGameOver || isGameWon || totalPayout <= 0) return;

            currentQuotaProgress += totalPayout;
            totalGoldContributed += totalPayout;

            bool wasMet = isQuotaMet;
            if (!isQuotaMet && currentQuotaProgress >= currentQuotaTarget)
            {
                isQuotaMet = true;
                OnQuotaMet?.Invoke(currentQuotaIndex);

                if (InventoryUI.Instance != null)
                {
                    string msg = currentQuotaIndex >= totalQuotasToWin
                        ? $"★ FINAL DAILY QUOTA #{currentQuotaIndex} MET! Deliver to claim your freedom! ★"
                        : $"★ DAILY QUOTA #{currentQuotaIndex} MET! ({currentQuotaProgress:N0} / {currentQuotaTarget:N0} G) ★";
                    InventoryUI.Instance.ShowNotification(msg, true);
                }
            }

            NotifyQuotaUpdated();
        }

        /// <summary>
        /// Called automatically whenever the calendar day advances in GardenManager.
        /// Evaluates daily quota completion at day end: if unmet, triggers Game Over;
        /// if met, advances to the next day's quota. Ignored during tutorial or rewind.
        /// </summary>
        private void HandleDayChanged(int newDay, string season)
        {
            if (GardenManager.Instance != null && GardenManager.Instance.IsRewinding)
            {
                NotifyQuotaUpdated();
                return;
            }

            if (!isQuotaActive || isGameOver || isGameWon) return;

            // Check if we passed the daily deadline
            if (newDay > quotaDeadlineDay)
            {
                if (isQuotaMet)
                {
                    // Daily quota was met! Advance to next day's quota.
                    AdvanceToNextQuota(newDay);
                }
                else
                {
                    // DAILY DEADLINE EXPIRED! Run failed!
                    TriggerGameOver();
                    return;
                }
            }
            else
            {
                NotifyQuotaUpdated();
            }
        }

        /// <summary>
        /// Advances to the next quota. Can be called automatically at deadline or manually by the player when quota is met.
        /// </summary>
        public void AdvanceToNextQuota(int startDay = -1)
        {
            if (isGameOver || isGameWon) return;

            if (currentQuotaIndex >= totalQuotasToWin)
            {
                // Gate Victory behind Chapter 2 NPC Quests if Chapter 2 is active and quests are incomplete
                if (Chapter2ProgressionManager.Instance != null &&
                    Chapter2ProgressionManager.Instance.IsChapter2Active &&
                    !Chapter2ProgressionManager.Instance.AreRequiredQuestsComplete)
                {
                    if (InventoryUI.Instance != null)
                    {
                        InventoryUI.Instance.ShowNotification(
                            "Quota met! Complete all Chapter 2 Village NPC Quests to progress further and claim victory!",
                            true
                        );
                    }
                }
                else
                {
                    TriggerVictory();
                    return;
                }
            }

            int day = startDay > 0 ? startDay : (GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1);

            currentQuotaIndex++;
            currentQuotaProgress = 0;
            isQuotaMet = false;
            quotaStartDay = day;

            int duration = CalculateDeadlineDays(currentQuotaIndex);
            quotaDeadlineDay = quotaStartDay + duration - 1;
            currentQuotaTarget = CalculateQuotaTarget(currentQuotaIndex);

            OnQuotaAdvanced?.Invoke(currentQuotaIndex, currentQuotaTarget, duration);
            NotifyQuotaUpdated();

            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    $"NEW DAILY QUOTA #{currentQuotaIndex}: Earn {currentQuotaTarget:N0} G before Day {day} ends!",
                    true
                );
            }
        }

        /// <summary>
        /// Triggers run victory when all required quotas (default 5) are completed.
        /// Halts the in-game clock and notifies listeners (VictoryCutsceneUI).
        /// </summary>
        public void TriggerVictory()
        {
            if (isGameOver || isGameWon) return;
            isGameWon = true;

            var tm = TimeManager.Instance != null ? TimeManager.Instance : FindObjectOfType<TimeManager>();
            if (tm != null)
            {
                tm.SetTimePaused(true);
            }

            int currentDay = GardenManager.Instance != null ? GardenManager.Instance.CurrentDay : 1;
            OnVictory?.Invoke(totalQuotasToWin, totalGoldContributed, currentDay);

            Debug.Log($"[QuotaManager] VICTORY! All {totalQuotasToWin} quotas completed in {currentDay} days (Total Contributed: {totalGoldContributed:N0} G).");
        }

        /// <summary>
        /// Triggers run failure and brings up the Game Over screen.
        /// Disables gameplay interactions and halts the in-game clock.
        /// </summary>
        public void TriggerGameOver()
        {
            if (isGameOver || isGameWon) return;
            isGameOver = true;

            // Halt clock time
            var tm = TimeManager.Instance != null ? TimeManager.Instance : FindObjectOfType<TimeManager>();
            if (tm != null)
            {
                tm.SetTimePaused(true);
            }

            OnGameOver?.Invoke(currentQuotaIndex, currentQuotaTarget, currentQuotaProgress);

            Debug.LogWarning($"[QuotaManager] RUN FAILED! Quota #{currentQuotaIndex} expired without meeting target. Required: {currentQuotaTarget:N0} G, Achieved: {currentQuotaProgress:N0} G.");
        }

        /// <summary>
        /// Restarts the run cleanly by reloading the gameplay scene.
        /// </summary>
        public void RestartRun()
        {
            isGameOver = false;
            isGameWon = false;
            var tm = TimeManager.Instance != null ? TimeManager.Instance : FindObjectOfType<TimeManager>();
            if (tm != null)
            {
                tm.SetTimePaused(false);
            }

            string activeScene = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(activeScene))
            {
                SceneManager.LoadScene(activeScene);
            }
            else
            {
                SceneManager.LoadScene("SampleScene");
            }
        }

        /// <summary>
        /// Returns to the Main Menu.
        /// </summary>
        public void ReturnToMainMenu()
        {
            isGameOver = false;
            isGameWon = false;
            var tm = TimeManager.Instance != null ? TimeManager.Instance : FindObjectOfType<TimeManager>();
            if (tm != null)
            {
                tm.SetTimePaused(false);
            }

            SceneManager.LoadScene("MainMenu");
        }

        // ─────────────────── Time Rewind Integration ───────────────────

        /// <summary>
        /// Captures the current quota state into the day snapshot.
        /// </summary>
        public void CaptureSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;

            snap.quotaActive = isQuotaActive;
            snap.quotaIndex = currentQuotaIndex;
            snap.quotaProgress = currentQuotaProgress;
            snap.quotaTarget = currentQuotaTarget;
            snap.quotaDeadlineDay = quotaDeadlineDay;
            snap.quotaFulfilled = isQuotaMet;
            snap.totalGoldContributed = totalGoldContributed;
        }

        /// <summary>
        /// Restores quota state from a day snapshot when rewinding with the Pocket Watch.
        /// Restores quota progress, active state, and deadline consistently, preventing duplication exploits.
        /// </summary>
        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;

            isQuotaActive = snap.quotaActive;
            currentQuotaIndex = snap.quotaIndex > 0 ? snap.quotaIndex : 1;
            currentQuotaProgress = snap.quotaProgress;
            currentQuotaTarget = snap.quotaTarget > 0 ? snap.quotaTarget : CalculateQuotaTarget(currentQuotaIndex);
            quotaStartDay = snap.day > 0 ? snap.day : 1;
            quotaDeadlineDay = snap.quotaDeadlineDay > 0 ? snap.quotaDeadlineDay : quotaStartDay + CalculateDeadlineDays(currentQuotaIndex) - 1;
            isQuotaMet = snap.quotaFulfilled;
            totalGoldContributed = snap.totalGoldContributed;
            isGameOver = false;
            isGameWon = false;

            OnQuotaActiveChanged?.Invoke(isQuotaActive);
            NotifyQuotaUpdated();
        }

        public void NotifyQuotaUpdated()
        {
            OnQuotaUpdated?.Invoke(currentQuotaIndex, currentQuotaProgress, currentQuotaTarget, DaysRemaining);
        }
    }
}
