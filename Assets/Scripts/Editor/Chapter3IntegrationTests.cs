#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FarmingSystem.Editor
{
    public static class Chapter3IntegrationTests
    {
        [MenuItem("Last Harvest/Run Chapter 3 Integration Tests")]
        public static void RunAllTests()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================");
            Debug.Log("[CHAPTER 3 TEST RUNNER] Starting Chapter 3 Tests...");
            Debug.Log("=================================================");

            Test_FertilizerAndSoilQuality(ref passed, ref failed);
            Test_CropQualityPricingAndStacking(ref passed, ref failed);
            Test_RaccoonRaidStealAndScare(ref passed, ref failed);
            Test_SnapshotRewindPreservesChapter3(ref passed, ref failed);

            Debug.Log("=================================================");
            if (failed == 0)
            {
                Debug.Log($"<color=green><b>[CHAPTER 3 TEST RUNNER] ALL {passed} TESTS PASSED!</b></color>");
            }
            else
            {
                Debug.LogError($"<color=red><b>[CHAPTER 3 TEST RUNNER] {failed} FAILED, {passed} passed.</b></color>");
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
                if (Object.FindObjectOfType<Chapter2ProgressionManager>() == null) qm.gameObject.AddComponent<Chapter2ProgressionManager>();
                if (Object.FindObjectOfType<Chapter3ProgressionManager>() == null) qm.gameObject.AddComponent<Chapter3ProgressionManager>();
                if (Object.FindObjectOfType<RaccoonRaidManager>() == null) qm.gameObject.AddComponent<RaccoonRaidManager>();
            }
        }

        private static void Test_FertilizerAndSoilQuality(ref int passed, ref int failed)
        {
            EnsureManagersForTest();
            var plot = Object.FindObjectOfType<GardenPlot>();
            var inv = Object.FindObjectOfType<PlayerInventory>();
            var turnipSeed = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/TurnipSeeds.asset");

            Assert(plot != null && inv != null && turnipSeed != null,
                "Ch3_PlotAndSeedExist", ref passed, ref failed);
            if (plot == null || inv == null || turnipSeed == null) return;

            inv.InitializeSlots();
            // Reset plot to untilled
            plot.RestoreFromSnapshot(PlotSoilState.Untilled, null, 0, false, 0f, 0, SoilQuality.Standard);

            // Cannot fertilize untilled soil
            Assert(!plot.Fertilize(SoilQuality.Rich), "Ch3_CannotFertilizeUntilled", ref passed, ref failed);

            // Till & fertilize Rich -> Pristine
            plot.Till();
            Assert(plot.Fertilize(SoilQuality.Rich), "Ch3_FertilizeToRich", ref passed, ref failed);
            Assert(plot.SoilQuality == SoilQuality.Rich, "Ch3_SoilQualityIsRich", ref passed, ref failed);
            Assert(plot.Fertilize(SoilQuality.Pristine), "Ch3_UpgradeToPristine", ref passed, ref failed);
            Assert(!plot.Fertilize(SoilQuality.Rich), "Ch3_CannotDowngradeSoil", ref passed, ref failed);

            // Plant & advance to ripe, then harvest -> Gold quality
            plot.Plant(turnipSeed);
            for (int i = 0; i < 5; i++) plot.AdvanceGrowthStage();
            Assert(plot.IsRipe, "Ch3_CropIsRipe", ref passed, ref failed);

            bool harvested = plot.Harvest(inv, out ItemData harvestedItem, out int yieldAmount, out CropQuality qual);
            Assert(harvested && harvestedItem != null && yieldAmount > 0, "Ch3_HarvestSuccess", ref passed, ref failed);
            Assert(qual == CropQuality.Gold, "Ch3_PristineYieldsGoldQuality", ref passed, ref failed, $"Got {qual}");
            Assert(plot.SoilQuality == SoilQuality.Standard, "Ch3_SoilResetsAfterHarvest", ref passed, ref failed);
        }

        private static void Test_CropQualityPricingAndStacking(ref int passed, ref int failed)
        {
            EnsureManagersForTest();
            var inv = Object.FindObjectOfType<PlayerInventory>();
            var cm = Object.FindObjectOfType<CurrencyManager>();
            var turnipCrop = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/Turnip.asset");
            if (turnipCrop == null)
                turnipCrop = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/TurnipCrop.asset");

            Assert(inv != null && turnipCrop != null, "Ch3_TurnipCropAssetExists", ref passed, ref failed);
            if (inv == null || turnipCrop == null) return;

            inv.InitializeSlots();
            foreach (var s in inv.Slots) s.Clear();

            inv.AddItem(turnipCrop, 2, CropQuality.Normal);
            inv.AddItem(turnipCrop, 2, CropQuality.Silver);
            inv.AddItem(turnipCrop, 2, CropQuality.Gold);

            Assert(inv.CountItem(turnipCrop, CropQuality.Normal) == 2, "Ch3_NormalStackCount", ref passed, ref failed);
            Assert(inv.CountItem(turnipCrop, CropQuality.Silver) == 2, "Ch3_SilverStackCount", ref passed, ref failed);
            Assert(inv.CountItem(turnipCrop, CropQuality.Gold) == 2, "Ch3_GoldStackCount", ref passed, ref failed);
            Assert(inv.CountItem(turnipCrop) == 6, "Ch3_TotalCountAllQualities", ref passed, ref failed);

            int basePrice = turnipCrop.GetSellPrice(CropQuality.Normal);
            int silverPrice = turnipCrop.GetSellPrice(CropQuality.Silver);
            int goldPrice = turnipCrop.GetSellPrice(CropQuality.Gold);
            Assert(silverPrice > basePrice && goldPrice > silverPrice,
                "Ch3_QualityPricesIncrease", ref passed, ref failed,
                $"Normal={basePrice}, Silver={silverPrice}, Gold={goldPrice}");

            var res = VendorTransactionService.SellItem(inv, turnipCrop, 1, CropQuality.Gold);
            Assert(res.Success && res.UnitPrice == goldPrice && inv.CountItem(turnipCrop, CropQuality.Gold) == 1,
                "Ch3_VendorSellsGoldAtGoldPrice", ref passed, ref failed, res.Message);
        }

        private static void Test_RaccoonRaidStealAndScare(ref int passed, ref int failed)
        {
            EnsureManagersForTest();
            var rrm = Object.FindObjectOfType<RaccoonRaidManager>();
            var plot = Object.FindObjectOfType<GardenPlot>();
            var turnipSeed = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/TurnipSeeds.asset");

            Assert(rrm != null && plot != null && turnipSeed != null, "Ch3_RaccoonManagersExist", ref passed, ref failed);
            if (rrm == null || plot == null || turnipSeed == null) return;

            // Night probability should be significantly higher than daytime
            Assert(rrm.GetRaidProbabilityForHour(22) > rrm.GetRaidProbabilityForHour(12),
                "Ch3_NightRaidProbabilityHigherThanDay", ref passed, ref failed);

            // Case 1: Raccoon steals crop
            plot.RestoreFromSnapshot(PlotSoilState.TilledWatered, turnipSeed.cropData, 1, false, 0f);
            var raider1 = rrm.ForceSpawnRaidOnPlot(plot);
            Assert(raider1 != null && raider1.State == RaccoonState.Approaching, "Ch3_RaccoonSpawned", ref passed, ref failed);
            raider1.CompleteTheft();
            Assert(!plot.HasCrop && raider1.HasStolenLoot && raider1.State == RaccoonState.FleeingWithLoot,
                "Ch3_RaccoonStoleCrop", ref passed, ref failed);

            // Case 2: Player scares raccoon away before theft
            plot.RestoreFromSnapshot(PlotSoilState.TilledWatered, turnipSeed.cropData, 2, false, 0f);
            var raider2 = rrm.ForceSpawnRaidOnPlot(plot);
            raider2.ScareAway();
            Assert(plot.HasCrop && !raider2.HasStolenLoot && raider2.State == RaccoonState.ScaredOff,
                "Ch3_RaccoonScaredOffCropSafe", ref passed, ref failed);

            rrm.ClearAllRaiders();
        }

        private static void Test_SnapshotRewindPreservesChapter3(ref int passed, ref int failed)
        {
            EnsureManagersForTest();
            var gm = Object.FindObjectOfType<GardenManager>();
            var ch3 = Object.FindObjectOfType<Chapter3ProgressionManager>();
            var plot = Object.FindObjectOfType<GardenPlot>();

            Assert(gm != null && ch3 != null && plot != null, "Ch3_SnapshotManagersExist", ref passed, ref failed);
            if (gm == null || ch3 == null || plot == null) return;

            ch3.BeginChapter3(showIntroCutscene: false);
            plot.RestoreFromSnapshot(PlotSoilState.TilledDry, null, 0, false, 0f, 0, SoilQuality.Pristine);

            var snap = gm.CaptureSnapshot();
            Assert(snap.chapter3Active, "Ch3_SnapshotCapturedChapter3Active", ref passed, ref failed);

            // Mutate plot soil quality and chapter3 state
            plot.RestoreFromSnapshot(PlotSoilState.Untilled, null, 0, false, 0f, 0, SoilQuality.Standard);
            snap.chapter3Active = true;
            ch3.RestoreFromSnapshot(snap);
            Assert(ch3.IsChapter3Active, "Ch3_SnapshotRestoredChapter3Active", ref passed, ref failed);
        }
    }
}
#endif
