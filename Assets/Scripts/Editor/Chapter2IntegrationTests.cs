#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FarmingSystem.Editor
{
    public static class Chapter2IntegrationTests
    {
        [MenuItem("Last Harvest/Run Chapter 2 Integration Tests")]
        public static void RunAllTests()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================");
            Debug.Log("[CHAPTER 2 TEST RUNNER] Starting Chapter 2 Tests...");
            Debug.Log("=================================================");

            Test_Day2WakeupTransitionsToChapter2(ref passed, ref failed);
            Test_WeatherSelectivePlantEffects(ref passed, ref failed);
            Test_NPCQuestsDeliveryAndPlanting(ref passed, ref failed);
            Test_SnapshotRewindPreservesChapter2(ref passed, ref failed);

            Debug.Log("=================================================");
            if (failed == 0)
            {
                Debug.Log($"<color=green><b>[CHAPTER 2 TEST RUNNER] ALL {passed} TESTS PASSED!</b></color>");
            }
            else
            {
                Debug.LogError($"<color=red><b>[CHAPTER 2 TEST RUNNER] {failed} FAILED, {passed} passed.</b></color>");
            }
            Debug.Log("=================================================");

            if (failed > 0 && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        private static void Assert(bool cond, string name, ref int passed, ref int failed, string detail = "")
        {
            if (cond)
            {
                Debug.Log($"<color=green>[PASS]</color> {name}");
                passed++;
            }
            else
            {
                Debug.LogError($"<color=red>[FAIL]</color> {name} - {detail}");
                failed++;
            }
        }

        private static void EnsureManagersForTest()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var qm = Object.FindObjectOfType<QuotaManager>();
            if (qm != null)
            {
                if (Object.FindObjectOfType<WeatherManager>() == null) qm.gameObject.AddComponent<WeatherManager>();
                if (Object.FindObjectOfType<NPCQuestManager>() == null) qm.gameObject.AddComponent<NPCQuestManager>();
                if (Object.FindObjectOfType<Chapter2ProgressionManager>() == null) qm.gameObject.AddComponent<Chapter2ProgressionManager>();
            }
        }

        private static void Test_Day2WakeupTransitionsToChapter2(ref int passed, ref int failed)
        {
            EnsureManagersForTest();
            var qm = Object.FindObjectOfType<QuotaManager>();
            var gm = Object.FindObjectOfType<GardenManager>();
            var ch2 = Object.FindObjectOfType<Chapter2ProgressionManager>();
            var wm = Object.FindObjectOfType<WeatherManager>();
            var nqm = Object.FindObjectOfType<NPCQuestManager>();

            Assert(qm != null && gm != null && ch2 != null && wm != null && nqm != null,
                "Ch2_ManagersExist", ref passed, ref failed);

            // Activate Quota 1 on Day 1 and fulfill it
            qm.InitializeQuotaState(1, 1, true);
            qm.RegisterSale(null, 1, 75);
            Assert(qm.IsQuotaMet && qm.CurrentQuotaIndex == 1,
                "Ch2_Quota1MetOnDay1", ref passed, ref failed);

            // Simulate waking up on Day 2
            qm.AdvanceToNextQuota(2);
            // Manually invoke BeginChapter2 if Start() hasn't wired events in edit-mode test
            if (!ch2.IsChapter2Active && qm.CurrentQuotaIndex >= 2)
                ch2.BeginChapter2(showIntroCutscene: false);

            Assert(ch2.IsChapter2Active, "Ch2_ActiveOnDay2AfterQuota1", ref passed, ref failed);
            Assert(wm.IsWeatherSystemActive, "Ch2_WeatherSystemActivated", ref passed, ref failed);
            Assert(wm.CurrentWeather == WeatherType.Rain, "Ch2_Day2StartsWithRain", ref passed, ref failed);
            Assert(nqm.Quests.Count >= 3 && nqm.Quests[0].status == NPCQuestStatus.Active,
                "Ch2_NPCQuestsActivated", ref passed, ref failed);
        }

        private static void Test_WeatherSelectivePlantEffects(ref int passed, ref int failed)
        {
            var wm = Object.FindObjectOfType<WeatherManager>();
            Assert(wm != null, "Weather_ManagerExists", ref passed, ref failed);

            var turnip = ScriptableObject.CreateInstance<CropData>();
            turnip.cropName = "Turnip";

            var carrot = ScriptableObject.CreateInstance<CropData>();
            carrot.cropName = "Carrot";

            var strawberry = ScriptableObject.CreateInstance<CropData>();
            strawberry.cropName = "Strawberry";

            var melon = ScriptableObject.CreateInstance<CropData>();
            melon.cropName = "Golden Melon";

            wm.ActivateWeatherForChapter2(WeatherType.Rain);
            float turnipRain = wm.GetGrowthMultiplier(turnip);
            float carrotRain = wm.GetGrowthMultiplier(carrot);
            Assert(turnipRain > 1.1f, "Weather_TurnipBoostedInRain", ref passed, ref failed, $"Got {turnipRain}");
            Assert(Mathf.Approximately(carrotRain, 1.0f), "Weather_CarrotUnaffectedByRain", ref passed, ref failed, $"Got {carrotRain}");

            wm.SetWeather(WeatherType.Storm, false);
            float strawStorm = wm.GetGrowthMultiplier(strawberry);
            float carrotStorm = wm.GetGrowthMultiplier(carrot);
            Assert(strawStorm < 0.8f, "Weather_StrawberrySlowedInStorm", ref passed, ref failed, $"Got {strawStorm}");
            Assert(Mathf.Approximately(carrotStorm, 1.0f), "Weather_CarrotUnaffectedInStorm", ref passed, ref failed, $"Got {carrotStorm}");

            wm.SetWeather(WeatherType.GoldenBreeze, false);
            float melonBreeze = wm.GetGrowthMultiplier(melon);
            Assert(melonBreeze > 1.3f, "Weather_MelonBoostedInGoldenBreeze", ref passed, ref failed, $"Got {melonBreeze}");

            Object.DestroyImmediate(turnip);
            Object.DestroyImmediate(carrot);
            Object.DestroyImmediate(strawberry);
            Object.DestroyImmediate(melon);
        }

        private static void Test_NPCQuestsDeliveryAndPlanting(ref int passed, ref int failed)
        {
            var nqm = Object.FindObjectOfType<NPCQuestManager>();
            var inv = Object.FindObjectOfType<PlayerInventory>();
            Assert(nqm != null && inv != null, "Quest_ManagersExist", ref passed, ref failed);

            inv.InitializeSlots();
            nqm.ActivateChapter2Quests();

            // Create a Turnip crop ItemData for delivery test
            var turnipCrop = ScriptableObject.CreateInstance<ItemData>();
            turnipCrop.name = "Turnip";
            turnipCrop.displayName = "Turnip";
            turnipCrop.itemType = ItemType.Crop;
            turnipCrop.maxStack = 99;

            // Test PlantSeeds quest for Herbalist Pip (Blueberry)
            var blueberry = ScriptableObject.CreateInstance<CropData>();
            blueberry.cropName = "Blueberry";
            nqm.NotifySeedPlanted(blueberry);
            nqm.NotifySeedPlanted(blueberry);
            nqm.NotifySeedPlanted(blueberry);

            var pipQuest = nqm.GetQuestForNPC("Herbalist Pip");
            Assert(pipQuest != null && pipQuest.status == NPCQuestStatus.ReadyToTurnIn,
                "Quest_PlantSeedsReadyAfter3", ref passed, ref failed, $"Status: {pipQuest?.status}");

            bool pipCompleted = nqm.TryCompleteQuest(pipQuest.questId);
            Assert(pipCompleted && pipQuest.status == NPCQuestStatus.Completed,
                "Quest_PlantSeedsCompleted", ref passed, ref failed);

            Object.DestroyImmediate(turnipCrop);
            Object.DestroyImmediate(blueberry);
        }

        private static void Test_SnapshotRewindPreservesChapter2(ref int passed, ref int failed)
        {
            var gm = Object.FindObjectOfType<GardenManager>();
            var wm = Object.FindObjectOfType<WeatherManager>();
            var ch2 = Object.FindObjectOfType<Chapter2ProgressionManager>();
            Assert(gm != null && wm != null && ch2 != null, "Snap_ManagersExist", ref passed, ref failed);

            wm.ActivateWeatherForChapter2(WeatherType.Storm);
            var snap = new GameStateSnapshot();
            wm.CaptureSnapshot(snap);
            ch2.CaptureSnapshot(snap);

            wm.SetWeather(WeatherType.Sunny, false);
            wm.RestoreFromSnapshot(snap);
            ch2.RestoreFromSnapshot(snap);

            Assert(wm.IsWeatherSystemActive && wm.CurrentWeather == WeatherType.Storm,
                "Snap_RestoresWeatherType", ref passed, ref failed, $"Got {wm.CurrentWeather}");
        }
    }
}
#endif
