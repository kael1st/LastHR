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
        [Tooltip("Target amount for Quota 1.")]
        [SerializeField] private long initialQuotaTarget = 200;

        [Tooltip("Deadline duration in days for Quota 1.")]
        [SerializeField] private int initialDeadlineDays = 3;

        [Tooltip("Multiplier applied to target for each subsequent quota when beyond predefined tiers.")]
        [SerializeField] private float targetScalingMultiplier = 1.6f;

        [Tooltip("How many quotas must be completed before granting an additional deadline day.")]
        [SerializeField] private int extraDayEveryNQuotas = 3;

        [Tooltip("Maximum allowed deadline days.")]
        [SerializeField] private int maxDeadlineDays = 6;

        [Tooltip("Total number of quotas the player must complete to win the run.")]
        [SerializeField] private int totalQuotasToWin = 5;

        [Header("Predefined Quota Tiers (Optional override)")]
        [SerializeField] private List<QuotaTier> predefinedTiers = new List<QuotaTier>
        {
            new QuotaTier(1, 200, 3),   // Quota 1: 200 G, 3 days
            new QuotaTier(2, 500, 3),   // Quota 2: 500 G, 3 days
            new QuotaTier(3, 1000, 4),  // Quota 3: 1,000 G, 4 days
            new QuotaTier(4, 2000, 4),  // Quota 4: 2,000 G, 4 days
            new QuotaTier(5, 3500, 4),  // Quota 5: 3,500 G, 4 days
            new QuotaTier(6, 5500, 5)   // Quota 6: 5,500 G, 5 days
        };

        [Header("Runtime State (Read Only)")]
        [SerializeField] private int currentQuotaIndex = 1;
        [SerializeField] private long currentQuotaProgress = 0;
        [SerializeField] private long currentQuotaTarget = 200;
        [SerializeField] private int quotaStartDay = 1;
        [SerializeField] private int quotaDeadlineDay = 3;
        [SerializeField] private bool isQuotaMet = false;
        [SerializeField] private bool isGameOver = false;
        [SerializeField] private bool isGameWon = false;
        [SerializeField] private long totalGoldContributed = 0;

        // Events
        public event Action<int, long, long, int> OnQuotaUpdated;      // (quotaIndex, progress, target, daysRemaining)
        public event Action<int> OnQuotaMet;                           // (quotaIndex)
        public event Action<int, long, int> OnQuotaAdvanced;           // (newQuotaIndex, newTarget, newDeadlineDays)
        public event Action<int, long, long> OnGameOver;               // (failedQuotaIndex, target, achieved)
        public event Action<int, long, int> OnVictory;                 // (quotasCompleted, totalGoldContributed, daysTaken)

        // Public properties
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

            InitializeQuotaState(1, 1);
        }

        private void Start()
        {
            if (GardenManager.Instance != null)
            {
                GardenManager.Instance.OnDayChanged += HandleDayChanged;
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

        public void InitializeQuotaState(int quotaNumber, int startDay)
        {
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
            int tierIdx = quotaIndex - 1;
            if (predefinedTiers != null && tierIdx >= 0 && tierIdx < predefinedTiers.Count)
            {
                return predefinedTiers[tierIdx].deadlineDays;
            }

            int extra = (quotaIndex - 1) / extraDayEveryNQuotas;
            return Mathf.Clamp(initialDeadlineDays + extra, initialDeadlineDays, maxDeadlineDays);
        }

        /// <summary>
        /// Centralized transaction hook: Selling harvested crops contributes directly to the current quota progress.
        /// </summary>
        public void RegisterSale(ItemData item, int quantity, long totalPayout)
        {
            if (isGameOver || isGameWon || totalPayout <= 0) return;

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
                        ? $"★ FINAL QUOTA #{currentQuotaIndex} MET! Deliver to claim your freedom! ★"
                        : $"★ QUOTA #{currentQuotaIndex} MET! ({currentQuotaProgress:N0} / {currentQuotaTarget:N0} G) ★";
                    InventoryUI.Instance.ShowNotification(msg, true);
                }
            }

            NotifyQuotaUpdated();
        }

        /// <summary>
        /// Called automatically whenever the calendar day advances in GardenManager.
        /// Evaluates quota deadlines: if a deadline expires without meeting target, triggers Game Over.
        /// If met and day passes deadline, advances to next quota tier.
        /// </summary>
        private void HandleDayChanged(int newDay, string season)
        {
            if (isGameOver || isGameWon) return;

            // Check if we passed the deadline day
            if (newDay > quotaDeadlineDay)
            {
                if (isQuotaMet)
                {
                    // Quota was successfully met before deadline! Advance to next quota.
                    AdvanceToNextQuota(newDay);
                }
                else
                {
                    // DEADLINE EXPIRED! Run failed!
                    TriggerGameOver();
                    return;
                }
            }
            else
            {
                // Day within quota period -> update UI with new remaining days
                NotifyQuotaUpdated();

                if (DaysRemaining == 1 && !isQuotaMet)
                {
                    if (InventoryUI.Instance != null)
                    {
                        InventoryUI.Instance.ShowNotification(
                            $"⚠ FINAL DAY FOR QUOTA #{currentQuotaIndex}! Need {currentQuotaTarget - currentQuotaProgress:N0} G more!",
                            false
                        );
                    }
                }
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
                TriggerVictory();
                return;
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
                    $"NEW QUOTA #{currentQuotaIndex}: Earn {currentQuotaTarget:N0} G within {duration} days!",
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

            snap.quotaIndex = currentQuotaIndex;
            snap.quotaProgress = currentQuotaProgress;
            snap.quotaTarget = currentQuotaTarget;
            snap.quotaDeadlineDay = quotaDeadlineDay;
            snap.quotaFulfilled = isQuotaMet;
        }

        /// <summary>
        /// Restores quota state from a day snapshot when rewinding with the Pocket Watch.
        /// Restores quota progress and deadline consistently, preventing duplication exploits.
        /// </summary>
        public void RestoreFromSnapshot(GameStateSnapshot snap)
        {
            if (snap == null) return;

            currentQuotaIndex = snap.quotaIndex > 0 ? snap.quotaIndex : 1;
            currentQuotaProgress = snap.quotaProgress;
            currentQuotaTarget = snap.quotaTarget > 0 ? snap.quotaTarget : CalculateQuotaTarget(currentQuotaIndex);
            quotaDeadlineDay = snap.quotaDeadlineDay > 0 ? snap.quotaDeadlineDay : snap.day + CalculateDeadlineDays(currentQuotaIndex) - 1;
            isQuotaMet = snap.quotaFulfilled;
            isGameOver = false;
            isGameWon = false;

            NotifyQuotaUpdated();
        }

        public void NotifyQuotaUpdated()
        {
            OnQuotaUpdated?.Invoke(currentQuotaIndex, currentQuotaProgress, currentQuotaTarget, DaysRemaining);
        }
    }
}
