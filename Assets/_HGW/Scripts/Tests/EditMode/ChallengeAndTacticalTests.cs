using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class ChallengeAndTacticalTests
    {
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
                "enemy", "敌人", BattleTeam.Enemy, new GridPosition(3, 1), 50, 15, 1, 1);
            battle.AddUnit(protagonist);
            battle.AddUnit(enemy);

            Assert.That(battle.TryMove(protagonist, new GridPosition(2, 1)), Is.True);
            Assert.That(battle.TryAttack(protagonist, enemy), Is.True);
            Assert.That(enemy.Health, Is.EqualTo(30));
        }
    }
}
