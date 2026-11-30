#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace FarmingSystem.Editor
{
    public static class QuotaAndMenuIntegrationTests
    {
        [MenuItem("Last Harvest/Run Integration Tests")]
        public static void RunAllTests()
        {
            int passed = 0;
            int failed = 0;

            Debug.Log("=================================================");
            Debug.Log("[TEST RUNNER] Starting Last Harvest Integration Tests...");
            Debug.Log("=================================================");

            Test_BuildSettingsFlow(ref passed, ref failed);
            Test_MainMenuSceneStructure(ref passed, ref failed);
            Test_OpeningCutsceneNarrativeAndSkip(ref passed, ref failed);
            Test_GameplaySceneInitialization(ref passed, ref failed);
            Test_QuotaEconomyAndProgression(ref passed, ref failed);
            Test_Quota5VictoryCondition(ref passed, ref failed);
            Test_QuotaDeadlineFailureAndGameOver(ref passed, ref failed);
            Test_TimeRewindQuotaPreservation(ref passed, ref failed);
            Test_RunRestartCleanliness(ref passed, ref failed);

            Debug.Log("=================================================");
            if (failed == 0)
            {
                Debug.Log($"<color=green><b>[TEST RUNNER] ALL {passed} TESTS PASSED CLEANLY!</b></color>");
            }
            else
            {
                Debug.LogError($"<color=red><b>[TEST RUNNER] {failed} TESTS FAILED, {passed} passed.</b></color>");
            }
            Debug.Log("=================================================");
        }

        private static void Assert(bool condition, string testName, ref int passed, ref int failed, string failureDetail = "")
        {
            if (condition)
            {
                Debug.Log($"<color=green>[PASS]</color> {testName}");
                passed++;
            }
            else
            {
                Debug.LogError($"<color=red>[FAIL]</color> {testName} - {failureDetail}");
                failed++;
            }
        }

        private static void Test_BuildSettingsFlow(ref int passed, ref int failed)
        {
            var scenes = EditorBuildSettings.scenes;
            Assert(scenes != null && scenes.Length >= 2, "BuildSettings_ContainsAtLeastTwoScenes", ref passed, ref failed, $"Count: {scenes?.Length}");
            Assert(scenes.Length > 0 && scenes[0].path.EndsWith("MainMenu.unity"), "BuildSettings_Scene0IsMainMenu", ref passed, ref failed, $"Scene 0: {scenes[0]?.path}");
            Assert(scenes.Length > 1 && scenes[1].path.EndsWith("SampleScene.unity"), "BuildSettings_Scene1IsSampleScene", ref passed, ref failed, $"Scene 1: {scenes[1]?.path}");
            Assert(EditorSceneManager.playModeStartScene != null && EditorSceneManager.playModeStartScene.name == "MainMenu", "BuildSettings_PlayModeStartSceneIsMainMenu", ref passed, ref failed, $"Found: {EditorSceneManager.playModeStartScene?.name}");
        }

        private static void Test_MainMenuSceneStructure(ref int passed, ref int failed)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert(scene.IsValid() && scene.isLoaded, "MainMenu_SceneOpensValidly", ref passed, ref failed);

            var menuController = Object.FindObjectOfType<MainMenuController>();
            Assert(menuController != null, "MainMenu_ControllerExists", ref passed, ref failed);

            // Verify "LAST HARVEST" title focus
            var titleText = GameObject.Find("GameTitle")?.GetComponent<Text>();
            Assert(titleText != null && titleText.text == "LAST HARVEST", "MainMenu_TitleIsLastHarvest", ref passed, ref failed);

            // Verify Start, Settings, Quit buttons exist
            var startBtn = GameObject.Find("StartButton")?.GetComponent<Button>();
            var settingsBtn = GameObject.Find("SettingsButton")?.GetComponent<Button>();
            var quitBtn = GameObject.Find("QuitButton")?.GetComponent<Button>();
            Assert(startBtn != null, "MainMenu_StartButtonExists", ref passed, ref failed);
            Assert(settingsBtn != null, "MainMenu_SettingsButtonExists", ref passed, ref failed);
            Assert(quitBtn != null, "MainMenu_QuitButtonExists", ref passed, ref failed);

            // Verify Continue button is NOT present (no save system)
            var continueBtn = GameObject.Find("ContinueButton");
            Assert(continueBtn == null, "MainMenu_NoFakeContinueButton", ref passed, ref failed, "Fake Continue button was found!");

            // Verify Settings Modal elements
            var settingsPanel = menuController.transform.Find("SettingsPanel");
            Assert(settingsPanel != null, "MainMenu_SettingsPanelExists", ref passed, ref failed);
        }

        private static void Test_OpeningCutsceneNarrativeAndSkip(ref int passed, ref int failed)
        {
            var cutsceneController = Object.FindObjectOfType<OpeningCutsceneController>();
            Assert(cutsceneController != null, "Cutscene_ControllerExists", ref passed, ref failed);

            SerializedObject so = new SerializedObject(cutsceneController);
            var slidesProp = so.FindProperty("slides");
            Assert(slidesProp != null && slidesProp.arraySize >= 4, "Cutscene_HasAtLeast4NarrativeSlides", ref passed, ref failed, $"Slides: {slidesProp?.arraySize}");

            // Verify narrative covers the required story premises
            bool mentionsResponsibility = false;
            bool mentionsCropsOrHarvest = false;
            bool mentionsQuota = false;
            bool mentionsSeizureOrForeclosure = false;

            for (int i = 0; i < slidesProp.arraySize; i++)
            {
                var elem = slidesProp.GetArrayElementAtIndex(i);
                string text = elem.FindPropertyRelative("narrative").stringValue.ToLower();
                if (text.Contains("responsibility") || text.Contains("sole")) mentionsResponsibility = true;
                if (text.Contains("crop") || text.Contains("till") || text.Contains("harvest")) mentionsCropsOrHarvest = true;
                if (text.Contains("quota") || text.Contains("syndicate") || text.Contains("tribute")) mentionsQuota = true;
                if (text.Contains("seize") || text.Contains("foreclose") || text.Contains("lost")) mentionsSeizureOrForeclosure = true;
            }

            Assert(mentionsResponsibility, "Cutscene_NarrativeEstablishesResponsibility", ref passed, ref failed);
            Assert(mentionsCropsOrHarvest, "Cutscene_NarrativeEstablishesFarmingAndSelling", ref passed, ref failed);
            Assert(mentionsQuota, "Cutscene_NarrativeEstablishesQuotas", ref passed, ref failed);
            Assert(mentionsSeizureOrForeclosure, "Cutscene_NarrativeEstablishesFarmLossConsequence", ref passed, ref failed);

            // Verify Skip button exists
            var cutscenePanel = cutsceneController.transform.Find("OpeningCutscenePanel");
            var skipBtn = cutscenePanel != null ? cutscenePanel.Find("SkipBtn")?.GetComponent<Button>() : null;
            Assert(skipBtn != null, "Cutscene_SkipButtonExists", ref passed, ref failed);

            // Verify Next button exists
            var nextBtn = cutscenePanel != null ? cutscenePanel.Find("SlideCard/NextBtn")?.GetComponent<Button>() : null;
            Assert(nextBtn != null, "Cutscene_NextButtonExists", ref passed, ref failed);

            // Verify all slides have valid anime graphics assigned
            for (int i = 0; i < slidesProp.arraySize; i++)
            {
                var elem = slidesProp.GetArrayElementAtIndex(i);
                var graphic = elem.FindPropertyRelative("slideGraphic").objectReferenceValue;
                Assert(graphic != null, $"Cutscene_Slide{i + 1}_HasAssignedGraphic", ref passed, ref failed);
            }
        }

        private static void Test_GameplaySceneInitialization(ref int passed, ref int failed)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            Assert(scene.IsValid() && scene.isLoaded, "Gameplay_SceneOpensValidly", ref passed, ref failed);

            // Verify Managers exist without duplicates
            var qmList = Object.FindObjectsOfType<QuotaManager>();
            Assert(qmList.Length == 1, "Gameplay_ExactlyOneQuotaManager", ref passed, ref failed, $"Count: {qmList.Length}");

            var gmList = Object.FindObjectsOfType<GardenManager>();
            Assert(gmList.Length == 1, "Gameplay_ExactlyOneGardenManager", ref passed, ref failed, $"Count: {gmList.Length}");

            var cmList = Object.FindObjectsOfType<CurrencyManager>();
            Assert(cmList.Length == 1, "Gameplay_ExactlyOneCurrencyManager", ref passed, ref failed, $"Count: {cmList.Length}");

            var tmList = Object.FindObjectsOfType<TimeManager>();
            Assert(tmList.Length == 1, "Gameplay_ExactlyOneTimeManager", ref passed, ref failed, $"Count: {tmList.Length}");

            var playerList = GameObject.FindGameObjectsWithTag("Player");
            Assert(playerList.Length == 1, "Gameplay_ExactlyOnePlayer", ref passed, ref failed, $"Count: {playerList.Length}");

            // Verify UI Components exist
            var quotaHUD = Object.FindObjectOfType<QuotaHUD>();
            Assert(quotaHUD != null, "Gameplay_QuotaHUDExists", ref passed, ref failed);

            var failureUI = Object.FindObjectOfType<QuotaFailureUI>();
            Assert(failureUI != null, "Gameplay_QuotaFailureUIExists", ref passed, ref failed);

            var victoryUI = Object.FindObjectOfType<VictoryCutsceneUI>();
            Assert(victoryUI != null, "Gameplay_VictoryCutsceneUIExists", ref passed, ref failed);
        }

        private static void Test_QuotaEconomyAndProgression(ref int passed, ref int failed)
        {
            var qm = Object.FindObjectOfType<QuotaManager>();
            Assert(qm != null, "Quota_ManagerNotNull", ref passed, ref failed);

            // Tutorial grace period check: sales do not progress inactive quota
            qm.DeactivateQuotaForTutorial();
            Assert(!qm.IsQuotaActive, "Quota_InactiveDuringTutorial", ref passed, ref failed);
            qm.RegisterSale(null, 1, 50);
            Assert(qm.CurrentQuotaProgress == 0, "Quota_TutorialSaleDoesNotCountTowardQuota", ref passed, ref failed);

            // Activate Daily Quota #1
            qm.ActivateDailyQuota(1);
            Assert(qm.IsQuotaActive, "Quota_ActiveAfterActivation", ref passed, ref failed);
            Assert(qm.CurrentQuotaIndex == 1, "Quota_InitialIndexIs1", ref passed, ref failed);
            Assert(qm.CurrentQuotaProgress == 0, "Quota_InitialProgressIs0", ref passed, ref failed);
            Assert(qm.CurrentQuotaTarget == 75, "Quota_InitialTargetIs75", ref passed, ref failed);
            Assert(qm.DaysRemaining == 1, "Quota_DailyDeadlineIs1Day", ref passed, ref failed);
            Assert(!qm.IsQuotaMet, "Quota_NotMetInitially", ref passed, ref failed);
            Assert(!qm.IsGameOver, "Quota_NotGameOverInitially", ref passed, ref failed);

            // Test Sale contribution
            qm.RegisterSale(null, 3, 45);
            Assert(qm.CurrentQuotaProgress == 45, "Quota_SaleRegisteredProgress45", ref passed, ref failed);
            Assert(!qm.IsQuotaMet, "Quota_NotMetAt45G", ref passed, ref failed);

            // Complete Daily Quota 1
            qm.RegisterSale(null, 2, 30);
            Assert(qm.CurrentQuotaProgress == 75, "Quota_SaleRegisteredProgress75", ref passed, ref failed);
            Assert(qm.IsQuotaMet, "Quota_MetAt75G", ref passed, ref failed);

            // Test Advancement to Daily Quota 2
            qm.AdvanceToNextQuota(2);
            Assert(qm.CurrentQuotaIndex == 2, "Quota_AdvancedToQuota2", ref passed, ref failed);
            Assert(qm.CurrentQuotaProgress == 0, "Quota_ProgressResetOnAdvance", ref passed, ref failed);
            Assert(qm.CurrentQuotaTarget == 150, "Quota_TargetIncreasedTo150G", ref passed, ref failed);
            Assert(!qm.IsQuotaMet, "Quota_NotMetOnNewQuota", ref passed, ref failed);

            // Verify future daily target curve balances against crops
            long q3 = qm.CalculateQuotaTarget(3);
            long q4 = qm.CalculateQuotaTarget(4);
            long q5 = qm.CalculateQuotaTarget(5);
            Assert(q3 == 250, "Quota_Target3Is250G", ref passed, ref failed);
            Assert(q4 == 400, "Quota_Target4Is400G", ref passed, ref failed);
            Assert(q5 == 600, "Quota_Target5Is600G", ref passed, ref failed);
            Assert(q5 > q4 && q4 > q3, "Quota_TargetScalesProgressively", ref passed, ref failed);
        }

        private static void Test_Quota5VictoryCondition(ref int passed, ref int failed)
        {
            var qm = Object.FindObjectOfType<QuotaManager>();
            var tm = Object.FindObjectOfType<TimeManager>();
            Assert(qm != null && tm != null, "Victory_ManagersAvailable", ref passed, ref failed);
            Assert(qm.TotalQuotasToWin == 5, "Victory_TotalQuotasIs5", ref passed, ref failed);

            bool victoryEventFired = false;
            int completedQuotas = 0;
            System.Action<int, long, int> handler = (q, g, d) =>
            {
                victoryEventFired = true;
                completedQuotas = q;
            };
            qm.OnVictory += handler;

            try
            {
                qm.InitializeQuotaState(5, 5, true);
                Assert(qm.CurrentQuotaIndex == 5, "Victory_OnQuota5", ref passed, ref failed);
                Assert(!qm.IsGameWon, "Victory_NotWonInitially", ref passed, ref failed);

                qm.RegisterSale(null, 10, 600);
                Assert(qm.IsQuotaMet, "Victory_Quota5MetAt600G", ref passed, ref failed);

                qm.AdvanceToNextQuota(11);
                Assert(qm.IsGameWon, "Victory_IsGameWonTrueAfterQuota5", ref passed, ref failed);
                Assert(victoryEventFired && completedQuotas == 5, "Victory_OnVictoryEventFiredFor5Quotas", ref passed, ref failed);
                Assert(tm.IsTimePaused, "Victory_TimeIsPaused", ref passed, ref failed);

                qm.InitializeQuotaState(1, 1);
                tm.SetTimePaused(false);
                Assert(!qm.IsGameWon, "Victory_ClearedOnReset", ref passed, ref failed);
            }
            finally
            {
                qm.OnVictory -= handler;
            }
        }

        private static void Test_QuotaDeadlineFailureAndGameOver(ref int passed, ref int failed)
        {
            var qm = Object.FindObjectOfType<QuotaManager>();
            var tm = Object.FindObjectOfType<TimeManager>();
            Assert(qm != null && tm != null, "GameOver_ManagersAvailable", ref passed, ref failed);

            // Set up test quota: Target 500, Day 1 to Day 3
            qm.InitializeQuotaState(2, 1);
            qm.RegisterSale(null, 2, 250); // Achieved 250 / 500 (Under target)
            Assert(!qm.IsQuotaMet, "GameOver_QuotaNotMet", ref passed, ref failed);

            // Simulate deadline expiration
            qm.TriggerGameOver();
            Assert(qm.IsGameOver, "GameOver_FlagIsTrue", ref passed, ref failed);
            Assert(tm.IsTimePaused, "GameOver_TimeIsPaused", ref passed, ref failed);

            // Test restart
            qm.InitializeQuotaState(1, 1);
            Assert(!qm.IsGameOver, "GameOver_ClearedOnReset", ref passed, ref failed);
        }

        private static void Test_TimeRewindQuotaPreservation(ref int passed, ref int failed)
        {
            var qm = Object.FindObjectOfType<QuotaManager>();
            var gm = Object.FindObjectOfType<GardenManager>();
            var cm = Object.FindObjectOfType<CurrencyManager>();

            Assert(qm != null && gm != null && cm != null, "Rewind_ManagersAvailable", ref passed, ref failed);

            // Day 1 state
            qm.InitializeQuotaState(1, 1, true);
            cm.SetCoins(100);
            qm.RegisterSale(null, 2, 40); // Progress = 40 / 75

            // Capture Snapshot on Day 1
            GameStateSnapshot snap = gm.CaptureSnapshot();
            Assert(snap.quotaActive, "Snapshot_CapturesQuotaActive", ref passed, ref failed);
            Assert(snap.quotaIndex == 1, "Snapshot_CapturesQuotaIndex1", ref passed, ref failed);
            Assert(snap.quotaProgress == 40, "Snapshot_CapturesQuotaProgress40", ref passed, ref failed);
            Assert(snap.quotaTarget == 75, "Snapshot_CapturesQuotaTarget75", ref passed, ref failed);
            Assert(snap.totalGoldContributed == 40, "Snapshot_CapturesTotalGold40", ref passed, ref failed);

            // Simulate Day 2: Player sells crops on Day 2 -> progress = 120, coins = 180
            cm.SetCoins(180);
            qm.RegisterSale(null, 4, 80);
            Assert(qm.CurrentQuotaProgress == 120, "Rewind_ProgressOnDay2Is120", ref passed, ref failed);

            // Perform Pocket Watch Rewind back to Day 1 Snapshot
            qm.RestoreFromSnapshot(snap);
            Assert(qm.CurrentQuotaIndex == 1, "Rewind_RestoresQuotaIndex1", ref passed, ref failed);
            Assert(qm.CurrentQuotaProgress == 40, "Rewind_RestoresQuotaProgress40", ref passed, ref failed, "Quota progress did not revert to snapshot!");
            Assert(qm.TotalGoldContributed == 40, "Rewind_RestoresTotalGold40", ref passed, ref failed);
            Assert(!qm.IsQuotaMet, "Rewind_RestoresIsMetCorrectly", ref passed, ref failed);
        }

        private static void Test_RunRestartCleanliness(ref int passed, ref int failed)
        {
            var qm = Object.FindObjectOfType<QuotaManager>();
            qm.InitializeQuotaState(1, 1);

            Assert(qm.CurrentQuotaIndex == 1, "Restart_QuotaIndexIs1", ref passed, ref failed);
            Assert(qm.CurrentQuotaProgress == 0, "Restart_ProgressIsZero", ref passed, ref failed);
            Assert(!qm.IsGameOver, "Restart_NotGameOver", ref passed, ref failed);
        }
    }
}
#endif
