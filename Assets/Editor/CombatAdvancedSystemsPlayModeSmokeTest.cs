using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CombatAdvancedSystemsPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.combat_advanced_smoke.running";
        private const string ErrorKey =
            "divinium.combat_advanced_smoke.error";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static int frame;

        static CombatAdvancedSystemsPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem(
            "DIVINIUM/Combat/Run Advanced Systems Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            var saveSession = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            if (saveSession != null)
            {
                var data = new SerializedObject(saveSession);
                data.FindProperty("loadActiveSlotOnStart").boolValue = false;
                data.FindProperty("autoSaveOnQuit").boolValue = false;
                data.FindProperty("autoSaveOnPause").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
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
                frame = 0;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
                return;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(
                    ErrorKey,
                    string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Advanced combat systems Play Mode smoke test passed."
                        : "Advanced combat systems Play Mode smoke test failed: " +
                          error);
            }
        }

        private static void Tick()
        {
            if (++frame < 3)
            {
                return;
            }
            EditorApplication.update -= Tick;
            try
            {
                RunAssertions();
                EditorApplication.ExitPlaymode();
            }
            catch (Exception exception)
            {
                SessionState.SetString(ErrorKey, exception.ToString());
                EditorApplication.ExitPlaymode();
            }
        }

        private static void RunAssertions()
        {
            CombatBalanceProfile balance = Load<CombatBalanceProfile>(
                "Assets/GameData/Combat/CombatBalance_Normal.asset");
            CombatContentCatalog content = Load<CombatContentCatalog>(
                "Assets/GameData/Combat/CombatContentCatalog.asset");
            ItemCatalog items = Load<ItemCatalog>(
                "Assets/GameData/Items/ItemCatalog.asset");
            CharacterDefinition kaeloDefinition = Load<CharacterDefinition>(
                "Assets/GameData/Characters/kaelo.asset");
            CharacterDefinition tiriaDefinition = Load<CharacterDefinition>(
                "Assets/GameData/Characters/tiria.asset");
            CharacterDefinition aruaDefinition = Load<CharacterDefinition>(
                "Assets/GameData/Characters/arua.asset");

            Require(balance != null, "Combat balance asset is missing.");
            Require(
                content != null,
                "Combat content catalog is missing.");
            Require(
                content.IsValid(out string contentError),
                "Combat content catalog is invalid: " + contentError);
            Require(
                content.Statuses.Count == 30,
                "Combat content should contain 30 status definitions.");
            Require(
                content.FindEnemy("training_sentinel") != null,
                "Combat content should contain the training sentinel.");
            Require(
                content.Encounters.Count >= 4,
                "Combat content should contain the three advanced " +
                "trials and the sentinel trial.");
            Require(
                content.FindEncounter("arena_formation_trial") != null &&
                content.FindEncounter("veins_pressure_trial") != null &&
                content.FindEncounter("mixed_resonance_trial") != null &&
                content.FindEncounter("prototype_combat_trial") != null,
                "One or more combat encounters are missing from the catalog.");

            ValidateEnemyContent(content);
            ValidateStatusRules(content, kaeloDefinition, balance);
            ValidateTalismans(items, kaeloDefinition, content, balance);
            ValidateKaeloTechniques(
                content,
                kaeloDefinition,
                balance);
            ValidateTimelineTechniques(
                content,
                kaeloDefinition,
                tiriaDefinition,
                aruaDefinition,
                balance);
            ValidateRoundConfirmationForAllCommands(
                content,
                items,
                kaeloDefinition,
                balance);
            ValidateRememberedCombatCommands(
                content,
                kaeloDefinition,
                balance);
            ValidateSceneEncounterStart(content);
        }

        private static void ValidateRememberedCombatCommands(
            CombatContentCatalog content,
            CharacterDefinition partyDefinition,
            CombatBalanceProfile balance)
        {
            EncounterDefinition encounter = content.FindEncounter(
                "prototype_combat_trial");
            EnemyDefinition enemyDefinition = content.FindEnemy(
                "training_sentinel");
            TechniqueDefinition technique = FindTechnique(
                partyDefinition,
                "kaelo.eye_of_the_abyss");
            Require(
                encounter != null && enemyDefinition != null &&
                technique != null,
                "Remembered command test content is incomplete.");

            CombatantState firstActor = CreatePartyMember(
                partyDefinition,
                7,
                balance,
                null,
                100,
                0);
            CombatantState secondActor = CreatePartyMember(
                partyDefinition,
                7,
                balance,
                null,
                100,
                1);
            CombatantState enemy = CombatantState.CreateEnemy(
                "enemy.remembered.target",
                enemyDefinition.DisplayName.Resolve(),
                0,
                enemyDefinition,
                30,
                balance.MaximumEnergy);
            var session = new CombatSession(
                balance,
                6201,
                content);
            session.Start(
                encounter,
                new[] { firstActor, secondActor },
                new[] { enemy });

            Require(
                !session.TryQueueRememberedPlayerAction(
                    new CombatActionSelection(
                        firstActor.RuntimeId,
                        CombatCommandType.Item),
                    out _),
                "A remembered Item command was repeated automatically.");
            Require(
                !session.TryQueueRememberedPlayerAction(
                    new CombatActionSelection(
                        firstActor.RuntimeId,
                        CombatCommandType.Escape),
                    out _),
                "A remembered Escape command was repeated automatically.");

            var previousTechnique = new CombatActionSelection(
                firstActor.RuntimeId,
                CombatCommandType.Technique,
                new[] { "enemy.remembered.missing" },
                technique);
            Require(
                session.TryQueueRememberedPlayerAction(
                    previousTechnique,
                    out CombatActionSelection queuedTechnique) &&
                queuedTechnique.TargetRuntimeIds.Count == 1 &&
                queuedTechnique.TargetRuntimeIds[0] == enemy.RuntimeId,
                "A remembered Technique did not repair its invalid target.");
            Require(
                session.TryQueueRememberedPlayerAction(
                    new CombatActionSelection(
                        secondActor.RuntimeId,
                        CombatCommandType.Defend),
                    out CombatActionSelection queuedDefend) &&
                queuedDefend.Command == CombatCommandType.Defend &&
                session.PlayerActions.Count == 2 &&
                session.PrepareRound() &&
                session.CanConfirmRound(),
                "Valid remembered commands did not produce a reviewable plan.");
        }

        private static void ValidateEnemyContent(
            CombatContentCatalog content)
        {
            foreach (string id in new[] { "ordeal_warrior", "concord_guard", "vein_pulsator", "pressure_regulator" })
            {
                EnemyDefinition prototype = content.FindEnemy(id);
                Require(
                    prototype != null && prototype.Techniques.Count >= 2,
                    id + " should expose at least two configurable Techniques.");
            }
            for (int i = 0; i < content.Enemies.Count; i++)
            {
                EnemyDefinition enemy = content.Enemies[i];
                Require(
                    enemy != null &&
                    !string.IsNullOrWhiteSpace(enemy.EnemyId),
                    "Enemy catalog contains an invalid definition.");
                if (enemy.EnemyId == "training_sentinel")
                {
                    continue;
                }
                for (int techniqueIndex = 0;
                     techniqueIndex < enemy.Techniques.Count;
                     techniqueIndex++)
                {
                    TechniqueDefinition technique =
                        enemy.Techniques[techniqueIndex];
                    Require(
                        technique != null &&
                        (technique.HasDirectDamage ||
                         technique.HasResolvableEffects),
                        enemy.EnemyId +
                        " contains an empty Technique.");
                }
            }

            EnemyDefinition pulsator = content.FindEnemy("vein_pulsator");
            EnemyDefinition regulator = content.FindEnemy(
                "pressure_regulator");
            Require(
                pulsator != null &&
                pulsator.AiProfile == EnemyAiProfile.Controller,
                "Vein Pulsator should use the Controller AI profile.");
            Require(
                regulator != null &&
                regulator.AiProfile == EnemyAiProfile.Defensive,
                "Pressure Regulator should use the Defensive AI profile.");
        }

        private static void ValidateStatusRules(
            CombatContentCatalog content,
            CharacterDefinition definition,
            CombatBalanceProfile balance)
        {
            CombatantState combatant = CreatePartyMember(
                definition,
                7,
                balance,
                null);
            int baseAttack = combatant.GetEffectiveStats().attack;
            StatusDefinition vigor = content.FindStatus("vigor");
            Require(vigor != null, "Vigor status is missing.");
            Require(
                combatant.AddStatus(vigor, 1f, 3, 1, "test"),
                "Vigor could not be applied.");
            int buffedAttack = combatant.GetEffectiveStats().attack;
            Require(
                buffedAttack > baseAttack,
                "Vigor did not increase Attack.");
            Require(
                combatant.AddStatus(vigor, 0.5f, 3, 1, "weaker") &&
                combatant.Statuses.Count == 1 &&
                combatant.GetEffectiveStats().attack == buffedAttack,
                "Status refresh should keep the stronger value without stacking.");

            var expired = new List<CombatStatusState>();
            combatant.TickStatusesAtRoundEnd(1, expired);
            Require(
                combatant.HasStatus("vigor") && expired.Count == 0,
                "Status duration ticked on its application round.");
            combatant.TickStatusesAtRoundEnd(2, expired);
            combatant.TickStatusesAtRoundEnd(3, expired);
            combatant.TickStatusesAtRoundEnd(4, expired);
            Require(
                !combatant.HasStatus("vigor"),
                "Vigor did not expire after three later round ends.");

            StatusDefinition bleeding = content.FindStatus("bleeding");
            Require(
                combatant.AddStatus(bleeding, 1f, 3, 4, "test"),
                "Bleeding could not be applied.");
            combatant.ApplyDamage(combatant.CurrentHealth - 1);
            int periodicDamage = combatant.ApplyNonLethalPeriodicDamage(
                Mathf.CeilToInt(
                    combatant.MaximumHealth *
                    combatant.GetPeriodicDamageFraction()));
            Require(
                periodicDamage == 0 && combatant.CurrentHealth == 1,
                "Bleeding must never reduce a combatant below 1 HP.");

            CombatantState barrierTarget = CreatePartyMember(
                definition,
                7,
                balance,
                null);
            barrierTarget.ApplyBarrier(20, 3, 1);
            CombatDamageResult barrierHit =
                barrierTarget.ApplyIncomingDamage(15);
            Require(
                barrierHit.BarrierDamage == 15 &&
                barrierHit.HealthDamage == 0 &&
                barrierTarget.BarrierHealth == 5,
                "Barrier did not absorb incoming damage before HP.");
        }

        private static void ValidateTalismans(
            ItemCatalog items,
            CharacterDefinition definition,
            CombatContentCatalog content,
            CombatBalanceProfile balance)
        {
            Require(items != null, "Item catalog is missing.");

            CombatantState startingEnergy = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("broken_seal"));
            Require(
                startingEnergy.Energy == 45,
                "Broken Seal did not set starting Energy to 45.");

            CombatantState currentRing = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("current_ring"));
            int guardEnergy = currentRing.GainEnergy(
                15,
                CombatEnergyGainSource.Defend);
            Require(
                guardEnergy == 19,
                "Current Ring did not increase Defend Energy by 25%.");

            CombatantState resonantStone = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("resonant_stone"));
            Require(
                resonantStone.GetBasicAttackEnergyGain() == 20 &&
                resonantStone.GetBasicAttackEnergyGain() == 10,
                "Resonant Stone did not affect only the first basic Attack.");

            CombatantState unbrokenThread = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("unbroken_thread"));
            CombatDamageResult firstLethal =
                unbrokenThread.ApplyIncomingDamage(
                    unbrokenThread.CurrentHealth + 100);
            Require(
                firstLethal.LethalHitPrevented &&
                unbrokenThread.CurrentHealth == 1,
                "Unbroken Thread did not prevent the first lethal hit.");
            unbrokenThread.ApplyIncomingDamage(10);
            Require(
                unbrokenThread.IsDefeated,
                "Unbroken Thread prevented more than one lethal hit.");

            CombatantState driversRope = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("drivers_rope"));
            Require(
                driversRope.TryNegateControlStatus() &&
                !driversRope.TryNegateControlStatus(),
                "Driver's Rope did not negate exactly one control.");

            CombatantState whiteFragment = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("white_fragment"));
            Require(
                Mathf.Approximately(
                    whiteFragment.GetElementResistanceMultiplier(
                        CombatElement.Air),
                    0.85f) &&
                Mathf.Approximately(
                    whiteFragment.GetElementResistanceMultiplier(
                        CombatElement.None),
                    1f),
                "White Fragment damage resistance is incorrect.");

            CombatantState brokenMask = CreatePartyMember(
                definition,
                7,
                balance,
                items.Find<TalismanDefinition>("broken_mask"));
            CombatantState markedTarget = CreatePartyMember(
                definition,
                7,
                balance,
                null);
            markedTarget.AddStatus(
                content.FindStatus("exposed"),
                1f,
                2,
                1,
                "test");
            Require(
                Mathf.Approximately(
                    brokenMask.GetConditionalDamageMultiplier(markedTarget),
                    1.12f),
                "Broken Mask did not recognize a canonical condition.");
        }

        private static void ValidateKaeloTechniques(
            CombatContentCatalog content,
            CharacterDefinition definition,
            CombatBalanceProfile balance)
        {
            TechniqueDefinition eye = FindTechnique(
                definition,
                "kaelo.eye_of_the_abyss");
            TechniqueDefinition fracture = FindTechnique(
                definition,
                "kaelo.resonant_fracture");
            Require(
                eye != null && fracture != null,
                "Kaelo's prototype Techniques are missing.");

            CombatantState kaelo = CreatePartyMember(
                definition,
                7,
                balance,
                null,
                100);
            EnemyDefinition regulator = content.FindEnemy(
                "pressure_regulator");
            CombatantState enemy = CombatantState.CreateEnemy(
                "enemy.test.regulator",
                regulator.DisplayName.Resolve(),
                0,
                regulator,
                30,
                100);
            EncounterDefinition encounter = content.FindEncounter(
                "veins_pressure_trial");

            var eyeSession = new CombatSession(balance, 3101, content);
            eyeSession.Start(encounter, new[] { kaelo }, new[] { enemy });
            var eyeAction = new CombatActionSelection(
                kaelo.RuntimeId,
                CombatCommandType.Technique,
                new[] { enemy.RuntimeId },
                eye);
            Require(
                eyeSession.TryQueuePlayerAction(eyeAction, out string error),
                "Eye of the Abyss could not be queued: " + error);
            Require(
                eyeSession.PrepareRound(),
                "Eye of the Abyss round could not be prepared.");
            eyeSession.BeginResolution();
            eyeSession.ResolveAction(eyeAction);
            Require(
                enemy.HasStatus("abyssal_mark") &&
                enemy.IsAnalyzed &&
                kaelo.HasModifier(CombatModifierKind.NextAttackInfallible),
                "Eye of the Abyss did not apply its three canonical effects.");

            enemy.ApplyBarrier(enemy.MaximumHealth, 2, 1);
            kaelo.GainEnergy(100);
            var fractureSession = new CombatSession(balance, 3102, content);
            fractureSession.Start(
                encounter,
                new[] { kaelo },
                new[] { enemy });
            var fractureAction = new CombatActionSelection(
                kaelo.RuntimeId,
                CombatCommandType.Technique,
                new[] { enemy.RuntimeId },
                fracture);
            Require(
                fractureSession.TryQueuePlayerAction(
                    fractureAction,
                    out error),
                "Resonant Fracture could not be queued: " + error);
            Require(
                fractureSession.PrepareRound(),
                "Resonant Fracture round could not be prepared.");
            fractureSession.BeginResolution();
            fractureSession.ResolveAction(fractureAction);
            Require(
                !enemy.HasStatus("abyssal_mark") &&
                enemy.HasStatus("fracture"),
                "Marked Resonant Fracture did not consume Mark and apply Fracture.");

            CombatantState silencedKaelo = CreatePartyMember(
                definition,
                7,
                balance,
                null,
                100);
            silencedKaelo.AddStatus(
                content.FindStatus("silenced"),
                1f,
                1,
                1,
                "test");
            CombatantState freshEnemy = CombatantState.CreateEnemy(
                "enemy.test.fresh",
                regulator.DisplayName.Resolve(),
                0,
                regulator,
                30,
                100);
            var silenceSession = new CombatSession(balance, 3103, content);
            silenceSession.Start(
                encounter,
                new[] { silencedKaelo },
                new[] { freshEnemy });
            var blockedAction = new CombatActionSelection(
                silencedKaelo.RuntimeId,
                CombatCommandType.Technique,
                new[] { freshEnemy.RuntimeId },
                eye);
            Require(
                !silenceSession.TryQueuePlayerAction(
                    blockedAction,
                    out error) &&
                error == "technique_blocked",
                "Silenced did not prevent Technique selection.");
        }

        private static void ValidateTimelineTechniques(
            CombatContentCatalog content,
            CharacterDefinition kaeloDefinition,
            CharacterDefinition tiriaDefinition,
            CharacterDefinition aruaDefinition,
            CombatBalanceProfile balance)
        {
            Require(
                tiriaDefinition != null && aruaDefinition != null,
                "Timeline test character definitions are missing.");
            TechniqueDefinition loosenedKnot = FindTechnique(
                tiriaDefinition,
                "tiria.loosened_knot");
            TechniqueDefinition openWay = FindTechnique(
                tiriaDefinition,
                "tiria.open_way");
            Require(
                loosenedKnot != null && openWay != null,
                "Tiria's timeline Techniques are missing.");

            EnemyDefinition warrior = content.FindEnemy("ordeal_warrior");
            EncounterDefinition encounter = content.FindEncounter(
                "prototype_combat_trial");
            Require(
                warrior != null && encounter != null,
                "Timeline test enemy content is missing.");

            CombatantState knotTiria = CreatePartyMember(
                tiriaDefinition,
                1,
                balance,
                null,
                100,
                0);
            CombatantState knotArua = CreatePartyMember(
                aruaDefinition,
                1,
                balance,
                null,
                30,
                1);
            knotArua.AddStatus(
                content.FindStatus("bound"),
                1f,
                2,
                1,
                "test");
            int aruaBaseEvasion =
                aruaDefinition.CalculateStats(1).evasion;
            CombatantState knotEnemy = CombatantState.CreateEnemy(
                "enemy.timeline.knot",
                warrior.DisplayName.Resolve(),
                0,
                warrior,
                30,
                balance.MaximumEnergy);
            var knotSession = new CombatSession(balance, 4101, content);
            knotSession.Start(
                encounter,
                new[] { knotTiria, knotArua },
                new[] { knotEnemy });
            var knotAction = new CombatActionSelection(
                knotTiria.RuntimeId,
                CombatCommandType.Technique,
                new[] { knotArua.RuntimeId },
                loosenedKnot);
            var knotAruaAction = new CombatActionSelection(
                knotArua.RuntimeId,
                CombatCommandType.Attack,
                new[] { knotEnemy.RuntimeId });
            Require(
                knotSession.TryQueuePlayerAction(
                    knotAction,
                    out string error) &&
                knotSession.TryQueuePlayerAction(
                    knotAruaAction,
                    out error) &&
                knotSession.PrepareRound(),
                "Loosened Knot timeline could not be prepared: " + error);
            Require(
                IndexOfActor(knotSession.Timeline, knotEnemy.RuntimeId) <
                IndexOfActor(knotSession.Timeline, knotArua.RuntimeId),
                "Loosened Knot test did not begin with Arua behind the enemy.");
            knotSession.BeginResolution();
            knotSession.ResolveAction(knotSession.Timeline[0]);
            Require(
                IndexOfActor(knotSession.Timeline, knotArua.RuntimeId) == 1 &&
                !knotArua.HasStatus("bound") &&
                knotArua.GetEffectiveStats().evasion ==
                aruaBaseEvasion + 15,
                "Loosened Knot did not cleanse, advance and protect its ally.");

            CombatantState openKaelo = CreatePartyMember(
                kaeloDefinition,
                30,
                balance,
                null,
                30,
                0);
            CombatantState openTiria = CreatePartyMember(
                tiriaDefinition,
                22,
                balance,
                null,
                100,
                1);
            CombatantState openArua = CreatePartyMember(
                aruaDefinition,
                1,
                balance,
                null,
                30,
                2);
            CombatantState openEnemy = CombatantState.CreateEnemy(
                "enemy.timeline.open",
                warrior.DisplayName.Resolve(),
                0,
                warrior,
                30,
                balance.MaximumEnergy);
            var openSession = new CombatSession(balance, 4102, content);
            openSession.Start(
                encounter,
                new[] { openKaelo, openTiria, openArua },
                new[] { openEnemy });
            var kaeloDefend = new CombatActionSelection(
                openKaelo.RuntimeId,
                CombatCommandType.Defend);
            var openAction = new CombatActionSelection(
                openTiria.RuntimeId,
                CombatCommandType.Technique,
                Array.Empty<string>(),
                openWay);
            var openAruaAction = new CombatActionSelection(
                openArua.RuntimeId,
                CombatCommandType.Attack,
                new[] { openEnemy.RuntimeId });
            Require(
                openSession.TryQueuePlayerAction(
                    kaeloDefend,
                    out error) &&
                openSession.TryQueuePlayerAction(
                    openAction,
                    out error) &&
                openSession.TryQueuePlayerAction(
                    openAruaAction,
                    out error) &&
                openSession.PrepareRound(),
                "Open Way timeline could not be prepared: " + error);
            Require(
                openSession.Timeline.Count == 4 &&
                openSession.Timeline[0].ActorRuntimeId ==
                openKaelo.RuntimeId &&
                openSession.Timeline[1].ActorRuntimeId ==
                openTiria.RuntimeId &&
                IndexOfActor(openSession.Timeline, openEnemy.RuntimeId) <
                IndexOfActor(openSession.Timeline, openArua.RuntimeId),
                "Open Way test timeline does not have the required initial order.");
            openSession.BeginResolution();
            openSession.ResolveAction(openSession.Timeline[0]);
            int kaeloEnergyAfterDefend = openKaelo.Energy;
            openSession.ResolveAction(openSession.Timeline[1]);
            Require(
                openSession.Timeline.Count == 4 &&
                openSession.Timeline[2].ActorRuntimeId ==
                openArua.RuntimeId &&
                openKaelo.Energy == kaeloEnergyAfterDefend + 20 &&
                openKaelo.HasStatus("delay_immunity") &&
                openTiria.HasStatus("delay_immunity") &&
                openArua.HasStatus("delay_immunity"),
                "Open Way did not reorder pending allies without extra turns.");
        }

        private static void ValidateRoundConfirmationForAllCommands(
            CombatContentCatalog content,
            ItemCatalog items,
            CharacterDefinition partyDefinition,
            CombatBalanceProfile balance)
        {
            EncounterDefinition encounter = content.FindEncounter(
                "prototype_combat_trial");
            EnemyDefinition enemyDefinition = content.FindEnemy(
                "training_sentinel");
            TechniqueDefinition technique = FindTechnique(
                partyDefinition,
                "kaelo.eye_of_the_abyss");
            ConsumableItemDefinition item =
                items.Find<ConsumableItemDefinition>("linen_bandage");
            Require(
                encounter != null &&
                encounter.EscapeAllowed &&
                enemyDefinition != null &&
                technique != null &&
                item != null &&
                item.CanUseIn(ItemUsageContext.Combat),
                "Round confirmation test content is incomplete.");

            Array commands = Enum.GetValues(typeof(CombatCommandType));
            for (int commandIndex = 0;
                 commandIndex < commands.Length;
                 commandIndex++)
            {
                CombatCommandType command =
                    (CombatCommandType)commands.GetValue(commandIndex);
                if (command == CombatCommandType.Switch)
                {
                    ValidateReserveConfirmation(encounter, content, partyDefinition, enemyDefinition, balance);
                    continue;
                }
                CombatantState firstActor = CreatePartyMember(
                    partyDefinition,
                    7,
                    balance,
                    null,
                    100,
                    0);
                CombatantState secondActor = CreatePartyMember(
                    partyDefinition,
                    7,
                    balance,
                    null,
                    100,
                    1);
                firstActor.ApplyDamage(
                    Mathf.Max(1, firstActor.MaximumHealth / 4));
                secondActor.ApplyDamage(
                    Mathf.Max(1, secondActor.MaximumHealth / 4));
                CombatantState enemy = CombatantState.CreateEnemy(
                    "enemy.confirm." + command.ToString().ToLowerInvariant(),
                    enemyDefinition.DisplayName.Resolve(),
                    0,
                    enemyDefinition,
                    30,
                    balance.MaximumEnergy);
                var session = new CombatSession(
                    balance,
                    5000 + commandIndex,
                    content);
                session.Start(
                    encounter,
                    new[] { firstActor, secondActor },
                    new[] { enemy });

                CombatActionSelection firstAction =
                    BuildConfirmationAction(
                        command,
                        firstActor,
                        enemy,
                        technique,
                        item);
                CombatCommandType secondCommand =
                    command == CombatCommandType.Item
                        ? CombatCommandType.Defend
                        : command;
                CombatActionSelection secondAction =
                    BuildConfirmationAction(
                        secondCommand,
                        secondActor,
                        enemy,
                        technique,
                        item);

                Require(
                    session.TryQueuePlayerAction(
                        firstAction,
                        out string error),
                    command + " could not be queued: " + error);
                Require(
                    !session.CanConfirmRound(),
                    command +
                    " enabled confirmation before the party plan was complete.");
                Require(
                    session.TryQueuePlayerAction(secondAction, out error),
                    command +
                    " could not complete the party plan: " +
                    error);
                Require(
                    !session.CanConfirmRound(),
                    command +
                    " enabled confirmation before timeline preview.");
                Require(
                    session.PrepareRound() &&
                    session.Phase == CombatPhase.RoundPreview &&
                    session.PlayerActions.Count == 2 &&
                    session.CanConfirmRound(),
                    command +
                    " did not enable confirmation for a complete round.");
                session.BeginResolution();
                Require(
                    session.Phase == CombatPhase.Resolving &&
                    !session.CanConfirmRound(),
                    command +
                    " left confirmation enabled during resolution.");
            }
        }

        private static void ValidateReserveConfirmation(EncounterDefinition encounter, CombatContentCatalog content,
            CharacterDefinition definition, EnemyDefinition opponent, CombatBalanceProfile balance)
        {
            var outgoing = CreatePartyMember(definition, 7, balance, null, 100, 0);
            var reserveDefinition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>("Assets/GameData/Characters/jonah.asset");
            var incoming = CreatePartyMember(reserveDefinition, 7, balance, null, 100, 1);
            var enemy = CombatantState.CreateEnemy("enemy.reserve.confirm", "Probe", 0, opponent, 30, 100);
            var session = new CombatSession(balance, 5010, content);
            session.Start(encounter, new[] { outgoing }, new[] { enemy }, new[] { incoming });
            Require(session.TryQueuePlayerAction(new CombatActionSelection(outgoing.RuntimeId, CombatCommandType.Switch,
                new[] { incoming.RuntimeId }), out string error), error);
            Require(session.Phase == CombatPhase.PlayerSelection && !session.CanConfirmRound(), "Switch skipped round preparation.");
            Require(session.PrepareRound() && session.CanConfirmRound(), "Switch cannot complete a round.");
            session.BeginResolution(); session.ResolveAction(session.PlayerActions[0]);
            Require(session.Party[0] == incoming && !session.Timeline.Any(action => action.ActorRuntimeId == incoming.RuntimeId),
                "Switch failed or granted an extra incoming action.");
        }

        private static CombatActionSelection BuildConfirmationAction(
            CombatCommandType command,
            CombatantState actor,
            CombatantState enemy,
            TechniqueDefinition technique,
            ConsumableItemDefinition item)
        {
            switch (command)
            {
                case CombatCommandType.Attack:
                    return new CombatActionSelection(
                        actor.RuntimeId,
                        command,
                        new[] { enemy.RuntimeId });
                case CombatCommandType.Heal:
                    return new CombatActionSelection(
                        actor.RuntimeId,
                        command,
                        new[] { actor.RuntimeId });
                case CombatCommandType.Item:
                    return new CombatActionSelection(
                        actor.RuntimeId,
                        command,
                        new[] { actor.RuntimeId },
                        null,
                        item);
                case CombatCommandType.Technique:
                    return new CombatActionSelection(
                        actor.RuntimeId,
                        command,
                        new[] { enemy.RuntimeId },
                        technique);
                case CombatCommandType.Defend:
                case CombatCommandType.Dodge:
                case CombatCommandType.Escape:
                    return new CombatActionSelection(
                        actor.RuntimeId,
                        command);
                default:
                    throw new InvalidOperationException(
                        "Missing round confirmation test for " + command + ".");
            }
        }

        private static void ValidateSceneEncounterStart(
            CombatContentCatalog content)
        {
            CombatController controller =
                UnityEngine.Object.FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            Require(
                controller != null &&
                controller.enabled &&
                controller.ContentCatalog == content,
                "Gameplay CombatController is not connected to the content catalog.");
            Require(
                CombatController.TryStartEncounter(
                    "mixed_resonance_trial"),
                "The mixed encounter could not be started by catalog ID.");
            Require(
                controller.Session != null &&
                controller.Session.Encounter != null &&
                controller.Session.Encounter.EncounterId ==
                "mixed_resonance_trial" &&
                controller.Session.Enemies.Count == 3,
                "The scene controller did not build the mixed enemy formation.");
        }

        private static CombatantState CreatePartyMember(
            CharacterDefinition definition,
            int level,
            CombatBalanceProfile balance,
            TalismanDefinition talisman,
            int startingEnergy = 30,
            int slotIndex = 0)
        {
            CombatStatBlock stats = definition.CalculateStats(level);
            return CombatantState.CreatePartyMember(
                "party.test." + Guid.NewGuid().ToString("N"),
                slotIndex,
                definition,
                level,
                stats,
                stats.maxHealth,
                startingEnergy,
                balance.MaximumEnergy,
                talisman?.ItemId,
                talisman);
        }

        private static int IndexOfActor(
            IReadOnlyList<CombatActionSelection> timeline,
            string runtimeId)
        {
            for (int i = 0; i < timeline.Count; i++)
            {
                if (string.Equals(
                    timeline[i].ActorRuntimeId,
                    runtimeId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static TechniqueDefinition FindTechnique(
            CharacterDefinition definition,
            string techniqueId)
        {
            for (int i = 0; i < definition.Techniques.Count; i++)
            {
                TechniqueDefinition technique = definition.Techniques[i];
                if (technique != null &&
                    string.Equals(
                        technique.TechniqueId,
                        techniqueId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return technique;
                }
            }
            return null;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path);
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
            SessionState.SetBool(RunningKey, false);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
