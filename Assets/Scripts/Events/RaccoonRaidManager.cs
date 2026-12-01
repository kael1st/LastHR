using System.Collections.Generic;
using UnityEngine;

namespace FarmingSystem
{
    /// <summary>
    /// Manages random Raccoon Raid events for Chapter 3.
    /// Raids occur predominantly at Night (19:00 - 05:00) and target GardenPlots
    /// that currently have seeds, growing plants, or ripe crops.
    /// </summary>
    public class RaccoonRaidManager : MonoBehaviour
    {
        public static RaccoonRaidManager Instance { get; private set; }

        [Header("Raid Timing & Probability")]
        [SerializeField] private float checkIntervalSeconds = 12f;
        [SerializeField] private float raidCooldownSeconds = 35f;
        [SerializeField] private int maxConcurrentRaiders = 1;
        [SerializeField] private float spawnDistanceFromPlot = 6.5f;

        [Header("Time-of-Day Probabilities")]
        [Range(0f, 1f)] [SerializeField] private float nightRaidChance = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float eveningRaidChance = 0.12f;
        [Range(0f, 1f)] [SerializeField] private float dayRaidChance = 0.03f;

        [Header("Debug")]
        [SerializeField] private bool enableDebugHotkeyF8 = true;

        private readonly List<RaccoonRaider> activeRaiders = new List<RaccoonRaider>();
        private float checkTimer = 0f;
        private float cooldownTimer = 0f;

        public int ActiveRaiderCount
        {
            get
            {
                activeRaiders.RemoveAll(r => r == null);
                return activeRaiders.Count;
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
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (enableDebugHotkeyF8 && Input.GetKeyDown(KeyCode.F8))
            {
                TrySpawnRaid(ignoreConditions: true);
            }

            if (Chapter3ProgressionManager.Instance == null || !Chapter3ProgressionManager.Instance.IsChapter3Active)
                return;

            if (TimeManager.Instance != null && TimeManager.Instance.IsTimePaused)
                return;

            if ((SleepTransitionController.Instance != null && SleepTransitionController.Instance.IsSleeping) ||
                (QuotaManager.Instance != null && (QuotaManager.Instance.IsGameOver || QuotaManager.Instance.IsGameWon)))
                return;

            activeRaiders.RemoveAll(r => r == null);

            if (cooldownTimer > 0f)
                cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);

            checkTimer += Time.deltaTime;
            if (checkTimer >= checkIntervalSeconds)
            {
                checkTimer = 0f;
                TrySpawnRaid(ignoreConditions: false);
            }
        }

        public float GetRaidProbabilityForHour(int hour)
        {
            if (hour >= 19 || hour < 5)
                return nightRaidChance;
            if (hour >= 17 && hour < 19)
                return eveningRaidChance;
            return dayRaidChance;
        }

        public bool TrySpawnRaid(bool ignoreConditions = false)
        {
            activeRaiders.RemoveAll(r => r == null);

            if (!ignoreConditions)
            {
                if (cooldownTimer > 0f) return false;
                if (activeRaiders.Count >= maxConcurrentRaiders) return false;

                int hour = TimeManager.Instance != null ? TimeManager.Instance.CurrentHour : 12;
                float chance = GetRaidProbabilityForHour(hour);
                if (Random.value > chance) return false;
            }

            List<GardenPlot> candidates = GetPlotsWithCrops();
            if (candidates.Count == 0)
            {
                if (ignoreConditions && InventoryUI.Instance != null)
                    InventoryUI.Instance.ShowNotification("[Debug] No planted crops for raccoon to target!", false);
                return false;
            }

            GardenPlot target = candidates[Random.Range(0, candidates.Count)];
            return ForceSpawnRaidOnPlot(target) != null;
        }

        public RaccoonRaider ForceSpawnRaidOnPlot(GardenPlot target)
        {
            if (target == null || !target.HasCrop) return null;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * spawnDistanceFromPlot;
            Vector3 spawnPos = target.transform.position + offset;

            // Escape toward a nearby perimeter direction
            float escapeAngle = angle + Random.Range(-0.5f, 0.5f);
            Vector3 escapePos = target.transform.position + new Vector3(Mathf.Cos(escapeAngle), Mathf.Sin(escapeAngle), 0f) * (spawnDistanceFromPlot + 1.5f);

            GameObject raiderObj = new GameObject("RaccoonRaider");
            RaccoonRaider raider = raiderObj.AddComponent<RaccoonRaider>();
            raider.Initialize(target, spawnPos, escapePos);
            raider.OnRaidFinished += HandleRaidFinished;

            activeRaiders.Add(raider);
            cooldownTimer = raidCooldownSeconds;

            AudioManager.Play(SFXType.Footstep, 0.7f, 0.1f);
            if (InventoryUI.Instance != null)
            {
                InventoryUI.Instance.ShowNotification(
                    "Rustling in the night... A raccoon is sneaking toward your garden! Chase it off!", false);
            }

            return raider;
        }

        private void HandleRaidFinished(RaccoonRaider raider, bool didSteal)
        {
            activeRaiders.Remove(raider);
        }

        private List<GardenPlot> GetPlotsWithCrops()
        {
            var list = new List<GardenPlot>();
            GardenPlot[] allPlots = FindObjectsOfType<GardenPlot>();
            for (int i = 0; i < allPlots.Length; i++)
            {
                if (allPlots[i] != null && allPlots[i].HasCrop)
                    list.Add(allPlots[i]);
            }
            return list;
        }

        public void ClearAllRaiders()
        {
            for (int i = activeRaiders.Count - 1; i >= 0; i--)
            {
                if (activeRaiders[i] != null)
                    Destroy(activeRaiders[i].gameObject);
            }
            activeRaiders.Clear();
        }
    }
}
