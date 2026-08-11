using System;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatFormationLayoutPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.combat_formation_layout_smoke.running";
        private const string ErrorKey =
            "divinium.combat_formation_layout_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.combat_formation_layout_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static readonly string[] TestPartyIds =
        {
            "kaelo",
            "jonah",
            "arua",
            "silar"
        };

        private static CombatController controller;
        private static CombatView view;
        private static PartyRosterComponent party;
        private static EnemyDefinition enemy;
        private static EncounterDefinition runtimeEncounter;
        private static MethodInfo closeCombatMethod;
        private static int partyCount;
        private static int enemyCount;
        private static int frame;
        private static float deadline;
        private static TestPhase phase;

        static CombatFormationLayoutPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Combat/Run Formation Layout Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Combat formation layout smoke test passed."
                        : "Combat formation layout smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession saveSession =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                if (saveSession != null)
                {
                    saveSession.gameObject.SetActive(false);
                }

                LocalizationSettings.InitializationOperation.WaitForCompletion();
                controller =
                    UnityEngine.Object.FindFirstObjectByType<CombatController>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                party =
                    UnityEngine.Object.FindFirstObjectByType<
                        PartyRosterComponent>(FindObjectsInactive.Include);

                Require(controller != null, "CombatController is missing.");
                Require(
                    view != null && view.HasCoreReferences,
                    "CombatView references are incomplete.");
                Require(party != null, "PartyRosterComponent is missing.");
                enemy = controller.ContentCatalog?.FindEnemy(
                    "training_sentinel");
                Require(enemy != null, "Training Sentinel is missing.");

                closeCombatMethod = typeof(CombatController).GetMethod(
                    "CloseCombat",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Require(
                    closeCombatMethod != null,
                    "CombatController.CloseCombat is unavailable.");

                PrepareParty();
                controller.ActionPresentationDelay = 0.01f;
                partyCount = 1;
                enemyCount = 1;
                frame = 0;
                phase = TestPhase.SceneSettle;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void PrepareParty()
        {
            party.RestoreSave(new GameSaveData
            {
                party = new PartySaveData()
            });
            for (int i = 0; i < TestPartyIds.Length; i++)
            {
                Require(
                    party.Recruit(TestPartyIds[i], 3, true),
                    "Could not recruit " + TestPartyIds[i] + ".");
            }
            Require(
                party.SetActiveParty(TestPartyIds),
                "Could not prepare the four-member test party.");
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                switch (phase)
                {
                    case TestPhase.SceneSettle:
                        if (++frame >= 4)
                        {
                            phase = TestPhase.StartEncounter;
                        }
                        break;

                    case TestPhase.StartEncounter:
                        StartCurrentEncounter();
                        deadline = Time.unscaledTime + 2f;
                        phase = TestPhase.WaitForOpening;
                        break;

                    case TestPhase.WaitForOpening:
                        if (!view.presentationPlayer.IsOpening)
                        {
                            ValidateCurrentFormation();
                            CloseCurrentEncounter();
                            frame = 0;
                            deadline = Time.unscaledTime + 2f;
                            phase = TestPhase.WaitForClose;
                            break;
                        }
                        Require(
                            Time.unscaledTime < deadline,
                            CurrentLabel() + " opening transition timed out.");
                        break;

                    case TestPhase.WaitForClose:
                        if (!CombatController.IsCombatActive &&
                            !view.root.activeSelf &&
                            Time.timeScale > 0f)
                        {
                            DestroyRuntimeEncounter();
                            if (!MoveNextFormation())
                            {
                                Complete();
                                return;
                            }
                            phase = TestPhase.StartEncounter;
                            break;
                        }
                        Require(
                            Time.unscaledTime < deadline,
                            CurrentLabel() + " did not close cleanly.");
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void StartCurrentEncounter()
        {
            var activeParty = new string[partyCount];
            Array.Copy(TestPartyIds, activeParty, partyCount);
            Require(
                party.SetActiveParty(activeParty),
                "Could not prepare " + CurrentLabel() + " party formation.");

            var entry = new EncounterEnemyEntry();
            entry.Configure(enemy, enemyCount);
            runtimeEncounter =
                ScriptableObject.CreateInstance<EncounterDefinition>();
            runtimeEncounter.name = "Layout Test " + CurrentLabel();
            runtimeEncounter.Configure(
                "layout_test_" + partyCount + "v" + enemyCount,
                "Formation Test " + CurrentLabel(),
                "Test Formazione " + CurrentLabel(),
                "Runtime encounter used to validate every formation size.",
                "Incontro runtime usato per verificare ogni formazione.",
                "Controlled Resonance",
                "Risonanza Controllata",
                new List<EncounterEnemyEntry> { entry },
                true,
                1f,
                Array.Empty<EncounterItemReward>(),
                1700 + partyCount * 10 + enemyCount,
                EncounterMusicMode.Silent);

            Require(
                controller.StartEncounter(runtimeEncounter),
                "Could not start " + CurrentLabel() + ".");
        }

        private static void ValidateCurrentFormation()
        {
            Canvas.ForceUpdateCanvases();
            Require(
                controller.Session != null &&
                controller.Session.Party.Count == partyCount &&
                controller.Session.Enemies.Count == enemyCount,
                CurrentLabel() + " session has the wrong combatant counts.");

            CombatantCardView[] partyCards =
                view.partyContent.GetComponentsInChildren<
                    CombatantCardView>(false);
            CombatantCardView[] enemyCards =
                view.enemyContent.GetComponentsInChildren<
                    CombatantCardView>(false);
            Require(
                partyCards.Length == partyCount &&
                enemyCards.Length == enemyCount,
                CurrentLabel() + " rendered the wrong number of cards.");

            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.root.transform,
                "Combat " + CurrentLabel());
            ValidateRow(partyCards, view.partyContent, "Party");
            ValidateRow(enemyCards, view.enemyContent, "Enemy");
            Debug.Log("Combat layout validated: " + CurrentLabel() + ".");
        }

        private static void ValidateRow(
            IReadOnlyList<CombatantCardView> cards,
            RectTransform row,
            string rowName)
        {
            float expectedWidth = -1f;
            for (int i = 0; i < cards.Count; i++)
            {
                CombatantCardView card = cards[i];
                Require(
                    card != null && card.HasCoreReferences,
                    CurrentLabel() + " contains an incomplete " +
                    rowName + " card.");
                RectTransform rect = card.RectTransform;
                UiTextReadabilityAssertions.AssertInside(
                    rect,
                    row,
                    CurrentLabel() + " " + rowName + " card " + (i + 1));
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    card,
                    CurrentLabel() + " " + rowName + " card " + (i + 1));
                Require(
                    rect.rect.width >= 150f && rect.rect.height >= 140f,
                    CurrentLabel() + " " + rowName + " card " + (i + 1) +
                    " is too small for readable combat data.");
                if (expectedWidth < 0f)
                {
                    expectedWidth = rect.rect.width;
                }
                else
                {
                    Require(
                        Mathf.Abs(rect.rect.width - expectedWidth) <= 1f,
                        CurrentLabel() + " " + rowName +
                        " cards do not share a consistent width.");
                }
            }
        }

        private static void CloseCurrentEncounter()
        {
            closeCombatMethod.Invoke(controller, new object[] { false });
        }

        private static bool MoveNextFormation()
        {
            if (enemyCount < 4)
            {
                enemyCount++;
                return true;
            }
            if (partyCount < 4)
            {
                partyCount++;
                enemyCount = 1;
                return true;
            }
            return false;
        }

        private static string CurrentLabel()
        {
            return partyCount + "v" + enemyCount;
        }

        private static void Complete()
        {
            DestroyRuntimeEncounter();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            DestroyRuntimeEncounter();
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void DestroyRuntimeEncounter()
        {
            if (runtimeEncounter == null)
            {
                return;
            }
            UnityEngine.Object.Destroy(runtimeEncounter);
            runtimeEncounter = null;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished =
                SessionState.GetBool(ExitWhenFinishedKey, false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private enum TestPhase
        {
            SceneSettle,
            StartEncounter,
            WaitForOpening,
            WaitForClose
        }
    }
}
