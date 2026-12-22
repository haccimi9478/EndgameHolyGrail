using HGW.Challenge;
using HGW.Core;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class ChallengeAndTacticalTests
    {
        [Test]
        public void AutomaticUnitRoutesAroundCoverAndAttacks()
        {
            var battle = new TacticalBattleState();
            var soldier = new BattleUnitState("auto", "龙牙兵", BattleTeam.Ally, new GridPosition(0, 0), 100, 20, 1, 1, isAutomatic: true);
            var enemy = new BattleUnitState("enemy", "敌人", BattleTeam.Enemy, new GridPosition(2, 0), 100, 0, 1, 0);
            battle.AddUnit(soldier);
            battle.AddUnit(enemy);
            battle.AddCover(new GridPosition(1, 0));
            battle.CompleteDeployment();
            battle.EndPlayerTurn();
            Assert.That(soldier.Position.Y, Is.EqualTo(1));
            Assert.That(soldier.Position.X, Is.EqualTo(0));
            battle.ResolveEnemyTurn();
            battle.EndPlayerTurn();
            battle.ResolveEnemyTurn();
            battle.EndPlayerTurn();
            Assert.That(enemy.Health, Is.EqualTo(80));
        }

        [Test]
        public void AutomaticUnitStopsEnemyPhaseWhenItWins()
        {
            var battle = new TacticalBattleState();
            var soldier = new BattleUnitState("auto", "龙牙兵", BattleTeam.Ally, new GridPosition(0, 0), 100, 20, 1, 1, isAutomatic: true);
            var enemy = new BattleUnitState("enemy", "敌人", BattleTeam.Enemy, new GridPosition(1, 0), 10, 99, 1, 0);
            battle.AddUnit(soldier);
            battle.AddUnit(enemy);
            battle.CompleteDeployment();
            battle.EndPlayerTurn();
            Assert.That(battle.PlayerWon, Is.True);
            Assert.That(soldier.Health, Is.EqualTo(100));
        }

        [Test]
        public void DragonSoldierCostsResourceAndAutomaticallyMovesAndAttacks()
        {
            var run = new ChallengeRunState { DragonTeeth = 1 };
            var battle = new TacticalBattleState();
            var enemy = new BattleUnitState("enemy", "敌人", BattleTeam.Enemy, new GridPosition(2, 0), 100, 0, 1, 0);
            battle.AddUnit(enemy);
            Assert.That(battle.TrySummonDragonSoldier(run, out _), Is.True);
            Assert.That(run.DragonTeeth, Is.EqualTo(0));
            Assert.That(battle.TrySummonDragonSoldier(run, out _), Is.False);
            battle.CompleteDeployment();
            InitiativeTests.AdvanceTo(battle,battle.Allies[0]);
            battle.EndPlayerTurn();
            Assert.That(battle.Allies[0].Position.X, Is.EqualTo(1));
            Assert.That(enemy.Health, Is.EqualTo(82));
            Assert.That(battle.TrySummonDragonSoldier(run, out _), Is.False);
        }

        [Test]
        public void MordredTrialDoesNotSpendSummonMaterials()
        {
            var run = new ChallengeRunState { DragonTeeth = 1 };
            var battle = new TacticalBattleState(5, BattleScenarioType.MordredTrial);
            Assert.That(battle.TrySummonDragonSoldier(run, out _), Is.False);
            Assert.That(run.DragonTeeth, Is.EqualTo(1));
        }

        [Test]
        public void ResolvedSlotsStaySpentUntilNextDayAndJointActionCostsBoth()
        {
            var run = new ChallengeRunState();
            var events = new[] {
                new MapEventState("a", MapEventType.Intel, "A", "A", Vector2.zero),
                new MapEventState("b", MapEventType.Intel, "B", "B", Vector2.one)
            };
            run.BeginDay(events);
            Assert.That(run.TryAssign(ActorRole.Master, 1, "a", out _), Is.True);
            Assert.That(run.TryAssign(ActorRole.Servant, 1, "a", out _), Is.True);
            run.ResolveEvent("a", true);
            run.ClearResolvedAction(1, "a");
            Assert.That(run.IsSlotSpent(ActorRole.Master, 1), Is.True);
            Assert.That(run.IsSlotSpent(ActorRole.Servant, 1), Is.True);
            Assert.That(run.TryAssign(ActorRole.Master, 1, "b", out _), Is.False);
            run.BeginDay(new[] { new MapEventState("b", MapEventType.Intel, "B", "B", Vector2.one) });
            Assert.That(run.TryAssign(ActorRole.Master, 1, "b", out _), Is.True);
        }

        [Test]
        public void ChurchPurchasesCheckFundsAndKeepRunWideStock()
        {
            var run = new ChallengeRunState { SaintSand = 14 };
            Assert.That(run.TryBuyChurchPotion(out _), Is.False);
            Assert.That(run.ChurchPotionsRemaining, Is.EqualTo(3));
            run.SaintSand = 75;
            Assert.That(run.TryBuyChurchManaCharm(out _), Is.True);
            Assert.That(run.ManaGearBonus, Is.EqualTo(20));
            Assert.That(run.TryBuyChurchManaCharm(out _), Is.False);
            for (var i = 0; i < 3; i++) Assert.That(run.TryBuyChurchPotion(out _), Is.True);
            Assert.That(run.TryBuyChurchPotion(out _), Is.False);
            Assert.That(run.SaintSand, Is.EqualTo(0));
            run.ApplyHeavyInjury();
            Assert.That(run.UsePotionToHeal(), Is.True);
            Assert.That(run.IsHeavyInjured, Is.False);
            Assert.That(run.Potions, Is.EqualTo(2));
        }

        [Test]
        public void ResolvingActionPreservesOtherEventInSameSlot()
        {
            var run = new ChallengeRunState();
            run.BeginDay(new[] {
                new MapEventState("a", MapEventType.Intel, "A", "A", Vector2.zero),
                new MapEventState("b", MapEventType.Combat, "B", "B", Vector2.one)
            });
            Assert.That(run.TryAssign(ActorRole.Master, 1, "a", out _), Is.True);
            Assert.That(run.TryAssign(ActorRole.Servant, 1, "b", out _), Is.True);
            run.ClearResolvedAction(1, "a");
            Assert.That(run.HasSlot(ActorRole.Master, 1, out _), Is.False);
            Assert.That(run.HasSlot(ActorRole.Servant, 1, out var remaining), Is.True);
            Assert.That(remaining.EventId, Is.EqualTo("b"));
        }

        [Test]
        public void JointEventMustShareSlotAndClearsBothParticipants()
        {
            var run = new ChallengeRunState();
            run.BeginDay(new[] { new MapEventState("a", MapEventType.Intel, "A", "A", Vector2.zero) });
            Assert.That(run.TryAssign(ActorRole.Master, 1, "a", out _), Is.True);
            Assert.That(run.TryAssign(ActorRole.Servant, 2, "a", out _), Is.False);
            Assert.That(run.TryAssign(ActorRole.Servant, 1, "a", out _), Is.True);
            run.ClearResolvedAction(1, "a");
            Assert.That(run.Plan, Is.Empty);
        }

        [Test]
        public void JointActionRequiresSameSlotAndEvent()
        {
            var run = new ChallengeRunState { Phase = ChallengePhase.Planning };
            run.BeginDay(new[]
            {
                new MapEventState("event_a", MapEventType.Combat, "A", "A", Vector2.zero)
            });

            Assert.That(run.TryAssign(ActorRole.Master, 2, "event_a", out _), Is.True);
            Assert.That(run.TryAssign(ActorRole.Servant, 2, "event_a", out _), Is.True);
            Assert.That(run.IsJointAction(2, "event_a"), Is.True);
        }

        [Test]
        public void SameEventCannotBeAssignedTwiceByOneActor()
        {
            var run = new ChallengeRunState { Phase = ChallengePhase.Planning };
            run.BeginDay(new[]
            {
                new MapEventState("event_a", MapEventType.Intel, "A", "A", Vector2.zero)
            });

            Assert.That(run.TryAssign(ActorRole.Master, 1, "event_a", out _), Is.True);
            Assert.That(run.TryAssign(ActorRole.Master, 3, "event_a", out var reason), Is.False);
            Assert.That(reason, Is.Not.Empty);
        }

        [Test]
        public void BattleConsumesManaCapAndNonCombatRestoresIt()
        {
            var run = new ChallengeRunState { Phase = ChallengePhase.Planning };
            run.BeginDay(new[]
            {
                new MapEventState("combat", MapEventType.Combat, "战斗", "战斗", Vector2.zero),
                new MapEventState("intel", MapEventType.Intel, "情报", "情报", Vector2.one)
            });

            run.ResolveEvent("combat", true);
            Assert.That(run.RawManaCap, Is.EqualTo(90));
            run.ResolveEvent("intel", true);
            Assert.That(run.RawManaCap, Is.EqualTo(100));
        }

        [Test]
        public void HeavyInjuryHalvesManaAndReturnsAfterTwoDayEnds()
        {
            var run = new ChallengeRunState { Phase = ChallengePhase.Planning, ManaGearBonus = 20 };
            run.ApplyHeavyInjury();

            Assert.That(run.EffectiveActionSlots(ActorRole.Master), Is.EqualTo(4));
            Assert.That(run.EffectiveManaCap, Is.EqualTo(60));
            run.EndDay();
            Assert.That(run.IsHeavyInjured, Is.True);
            run.EndDay();
            Assert.That(run.IsHeavyInjured, Is.False);
        }

        [Test]
        public void ThirdSuccessfulIntelGuaranteesMordredClue()
        {
            var run = new ChallengeRunState();

            Assert.That(run.DiscoverMordredClue(1, 0.9f), Is.False);
            Assert.That(run.DiscoverMordredClue(3, 0.9f), Is.True);
            Assert.That(run.DiscoverMordredClue(3, 0.9f), Is.True);
            Assert.That(run.MordredUnlocked, Is.True);
        }

        [Test]
        public void ProtagonistCanMoveAndAttackIndependently()
        {
            var battle = new TacticalBattleState();
            var protagonist = new BattleUnitState(
                "master", "主角", BattleTeam.Ally, new GridPosition(1, 1), 100, 20, 2, 2, true);
            var enemy = new BattleUnitState(
                "enemy", "敌人", BattleTeam.Enemy, new GridPosition(3, 1), 50, 15, 1, 1, piece:ChessPiece.King);
            battle.AddUnit(protagonist);
            battle.AddUnit(enemy);

            battle.CompleteDeployment();
            Assert.That(battle.TryMove(protagonist, new GridPosition(2, 1)), Is.True);
            Assert.That(battle.TryAttack(protagonist, enemy), Is.True);
            Assert.That(enemy.Health, Is.EqualTo(30));
        }

        [Test]
        public void FinalDayGeneratesOnlySaberBoss()
        {
            var run = ChallengeContentFactory.CreateSaberRun();
            for (var day = 1; day < ChallengeRunState.FinalDay; day++)
            {
                run.EndDay();
            }

            var events = ChallengeContentFactory.CreateSaberDayEvents(
                run,
                new SeededRandomSource(7));

            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].Type, Is.EqualTo(MapEventType.Boss));
            Assert.That(events[0].Id, Is.EqualTo("saber_boss"));
        }

        [Test]
        public void UnlockedMordredAppearsInDailyEvents()
        {
            var run = ChallengeContentFactory.CreateSaberRun();
            run.DiscoverMordredClue(3, 0.9f);
            run.DiscoverMordredClue(3, 0.9f);

            var events = ChallengeContentFactory.CreateSaberDayEvents(
                run,
                new SeededRandomSource(9));

            Assert.That(run.MordredUnlocked, Is.True);
            Assert.That(events.Exists(item => item.Type == MapEventType.MordredChallenge), Is.True);
        }

        [Test]
        public void MordredBattleEndsAfterFirstHealthBar()
        {
            var run = ChallengeContentFactory.CreateSaberRun();
            var battle = SaberBattleFactory.Create(run, ChallengeContentFactory.CreateMordredChallenge());
            BattleUnitState mordred = null;
            foreach (var enemy in battle.Enemies)
            {
                if (enemy.Id == "mordred")
                {
                    mordred = enemy;
                    break;
                }
            }
            var attacker = new BattleUnitState(
                "test_attacker",
                "测试攻击者",
                BattleTeam.Ally,
                new GridPosition(4, 3),
                100,
                1000,
                2,
                1, piece:ChessPiece.Queen);
            battle.AddUnit(attacker);
            battle.CompleteDeployment();
            InitiativeTests.AdvanceTo(battle,attacker);

            Assert.That(battle.TryAttack(attacker, mordred), Is.True);
            Assert.That(battle.IsFinished, Is.True);
            Assert.That(battle.EndReason, Is.EqualTo(BattleEndReason.MordredBarBroken));
            Assert.That(battle.PlayerWon, Is.True);
        }

        [Test]
        public void SaberBossGetsStackingKnightReduction()
        {
            var run = ChallengeContentFactory.CreateSaberRun();
            var battle = SaberBattleFactory.Create(run, ChallengeContentFactory.CreateBossEvent());
            BattleUnitState arthur = null;
            foreach (var enemy in battle.Enemies)
            {
                if (enemy.Id == "arthur")
                {
                    arthur = enemy;
                    break;
                }
            }
            var attacker = new BattleUnitState(
                "test_attacker",
                "测试攻击者",
                BattleTeam.Ally,
                new GridPosition(3, 4),
                100,
                100,
                2,
                1, piece:ChessPiece.Queen);
            battle.AddUnit(attacker);
            battle.CompleteDeployment();
            InitiativeTests.AdvanceTo(battle,attacker);

            Assert.That(battle.TryAttack(attacker, arthur), Is.True);
            Assert.That(arthur.DamageReduction, Is.EqualTo(60));
            Assert.That(arthur.Health, Is.EqualTo(280));
            Assert.That(arthur.HealthBars, Is.EqualTo(2));
        }

        [Test]
        public void DeploymentOnlyAllowsLeftTwoColumns()
        {
            var run = ChallengeContentFactory.CreateSaberRun();
            var battle = SaberBattleFactory.Create(
                run,
                new MapEventState("combat", MapEventType.Combat, "战斗", "战斗", Vector2.zero));
            var ally = battle.Allies[0];

            Assert.That(battle.TryMove(ally, new GridPosition(2, 3)), Is.False);
            Assert.That(battle.TryDeploy(ally, new GridPosition(2, 3)), Is.False);
            Assert.That(battle.TryDeploy(ally, new GridPosition(0, 3)), Is.True);
            Assert.That(ally.Position.X, Is.EqualTo(0));
        }

        [Test]
        public void SkillConfigurationRespectsOneAndHalfManaBudget()
        {
            var loadout = new SkillLoadoutState(100, SaberSkillCatalog.All);

            foreach (var definition in SaberSkillCatalog.All)
            {
                for (var count = 0; count < definition.MaxCopies; count++)
                {
                    loadout.TryChangeCount(definition.Id, 1, out _);
                }
            }

            Assert.That(loadout.ConfiguredCost, Is.LessThanOrEqualTo(150));
            Assert.That(loadout.IsValid, Is.True);
            Assert.That(
                loadout.TryChangeCount("saber_excalibur", 1, out var reason),
                Is.False);
            Assert.That(reason, Is.Not.Empty);
        }

        [Test]
        public void ConfiguredSkillConsumesManaAndStartsCooldown()
        {
            var loadout = new SkillLoadoutState(100, SaberSkillCatalog.All);
            Assert.That(loadout.TryChangeCount("master_missile", 1, out _), Is.True);
            var battle = SaberBattleFactory.Create(
                ChallengeContentFactory.CreateSaberRun(),
                new MapEventState("combat", MapEventType.Combat, "战斗", "战斗", Vector2.zero));
            battle.ConfigureSkillLoadout(loadout);
            battle.CompleteDeployment();

            InitiativeTests.AdvanceTo(battle,battle.Allies[0]);
            var enemy = battle.Enemies[0];
            enemy.Position = new GridPosition(3, 3);
            var success = battle.TryUseSkill(0, enemy.Position, out var message);

            Assert.That(success, Is.True, message);
            Assert.That(battle.Mana, Is.EqualTo(88));
            Assert.That(battle.SkillCardsUsedThisTurn, Is.EqualTo(1));
            Assert.That(battle.Skills[0].UsesRemaining, Is.EqualTo(0));
            Assert.That(battle.Skills[0].CooldownRemaining, Is.EqualTo(2));
            Assert.That(enemy.Health, Is.EqualTo(74));

            battle.EndPlayerTurn();
            Assert.AreEqual(2,battle.Skills[0].CooldownRemaining);
            InitiativeTests.AdvanceTo(battle,battle.Allies[0]);
            Assert.That(battle.SkillCardsUsedThisTurn, Is.EqualTo(0));
            Assert.That(battle.Skills[0].CooldownRemaining, Is.EqualTo(1));
            Assert.That(battle.Mana, Is.GreaterThan(88));
            Assert.That(battle.Mana, Is.LessThanOrEqualTo(battle.MaxMana));
        }
    }
}
