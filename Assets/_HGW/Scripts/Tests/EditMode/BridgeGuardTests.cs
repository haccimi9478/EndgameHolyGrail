using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class BridgeGuardTests
    {
        static GridPosition Cell(int x, int y=4) => new GridPosition(x,y);
        static TacticalBattleState Create(bool council=false,string id="Combat_1")
        {
            var run = new ChallengeRunState {ServantSummoned=true};
            run.Kit.Councillor=council;
            var battle=SaberBattleFactory.Create(run,new MapEventState(id,MapEventType.Combat,"赤甲守卫","",Vector2.zero));
            run.Kit.Apply(battle,run.EffectiveManaCap);
            return battle;
        }

        [Test]
        public void FirstGuardIsLocalToChurchBridge()
        {
            var battle=Create();
            Assert.IsTrue(battle.IsBridgeBattle);
            Assert.AreEqual(1,battle.Enemies.Count);
            Assert.AreEqual("赤甲守卫",battle.Enemies[0].DisplayName);
            var other=Create(false,"Combat_5");
            Assert.IsFalse(other.IsBridgeBattle);
            Assert.AreEqual(2,other.Enemies.Count);
        }

        [Test]
        public void DeploymentDoesNotSpendActions()
        {
            var b=Create();
            var guard=b.Enemies[0];
            guard.Position=Cell(2);
            Assert.IsFalse(b.TryAttack(b.Allies[1],guard));
            Assert.IsFalse(b.TryUseSkill(0,guard.Position,out _));
            b.EndPlayerTurn();
            Assert.AreEqual(1,b.Round);
            Assert.AreEqual(guard.MaxHealth,guard.Health);
            Assert.IsTrue(b.CompleteDeployment());
            Assert.AreSame(guard,b.ActiveUnit);
            b.ResolveEnemyTurn();
            Assert.IsTrue(b.TryAttack(b.Allies[1],guard));
            Assert.IsFalse(b.TryAttack(b.Allies[1],guard));
        }

        [Test]
        public void GuardAdvancesThenHitsThePredictedUnit()
        {
            var b=Create();
            b.CompleteDeployment();
            var p=b.PreviewGuard();
            Assert.AreEqual(Cell(4),p.Destination);
            Assert.IsFalse(p.Strikes);
            InitiativeTests.AdvanceTo(b,b.Enemies[0]);
            b.ResolveEnemyTurn();
            Assert.AreEqual(p.Destination,b.Enemies[0].Position);
            p=b.PreviewGuard();
            Assert.IsTrue(p.Strikes);
            Assert.AreSame(b.Allies[1],p.Target);
            p.Target.AddShield(10);
            InitiativeTests.AdvanceTo(b,b.Enemies[0]);
            b.ResolveEnemyTurn();
            Assert.AreEqual(p.Destination,b.Enemies[0].Position);
            Assert.AreEqual(146,p.Target.Health);
            Assert.AreEqual(0,p.Target.Shield);
            Assert.AreEqual(120,b.Allies[0].Health);
        }

        [Test]
        public void GuardRoutesAroundCoverAndRetargets()
        {
            var b=Create();
            b.CompleteDeployment();
            b.AddCover(Cell(5));
            var intent=b.PreviewGuard();
            foreach(var cell in intent.Steps)
            {
                Assert.IsFalse(b.IsCover(cell));
                Assert.IsFalse(b.IsOccupied(cell));
            }
            b.ResolveEnemyTurn();
            Assert.AreEqual(intent.Destination,b.Enemies[0].Position);
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            Assert.IsTrue(b.TryMove(b.Allies[0],Cell(2,3)));
            var next = b.PreviewGuard();
            Assert.AreSame(b.Allies[0],next.Target);
            b.EndPlayerTurn();
            b.ResolveEnemyTurn();
            Assert.AreEqual(next.Destination,b.Enemies[0].Position);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothHeroesCanWinAndCannotActAfterVictory(bool council)
        {
            var b=Create(council);
            b.CompleteDeployment();
            var guard=b.Enemies[0];
            b.ResolveEnemyTurn();
            Assert.IsTrue(b.TryMove(b.Allies[1],Cell(3)));
            for(int n=0;n<18 && !b.IsFinished;n++)
            {
                if (b.PlayerActing)
                {
                    var actor=b.ActiveUnit;
                    if (actor.IsProtagonist && actor.Position.X==1) b.TryMove(actor,Cell(2,3));
                    b.TryAttack(actor,guard);
                }
                InitiativeTests.Step(b);
            }
            Assert.IsTrue(b.PlayerWon);
            Assert.IsFalse(b.TryAttack(b.Allies[0],guard));
            Assert.IsNull(b.PreviewGuard());
        }

        [Test]
        public void MasterDeathAndTimeoutAreDifferentLosses()
        {
            var b=Create();
            b.CompleteDeployment();
            b.Allies[1].TakeDamage(1000);
            for(int i=0;i<40 && !b.IsFinished;i++) InitiativeTests.Step(b);
            Assert.AreEqual(BattleEndReason.ProtagonistRetreated,b.EndReason);
            b=Create();
            b.CompleteDeployment();
            for(int i=0;i<40 && !b.IsFinished;i++) InitiativeTests.Step(b);
            Assert.AreEqual(BattleEndReason.RoundLimit,b.EndReason);
            Assert.IsFalse(b.PlayerWon);
        }
    }
}
