using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public class CouncilTests
    {
        static GridPosition P(int x,int y=3) => new GridPosition(x,y);
        static TacticalBattleState Battle(bool cannon=false,int power=6,int distance=2)
        {
            var state = new TacticalBattleState();
            state.AddUnit(new BattleUnitState("servant","hero",BattleTeam.Ally,P(1),200,40,1,2));
            state.AddUnit(new BattleUnitState("target","target",BattleTeam.Enemy,P(1+distance),300,1,1,1));
            state.ConfigureCouncil(power,cannon);
            return state;
        }

        [Test]
        public void SummonAssetsAreAvailable()
        {
            foreach(var id in new[]{"Altar","Councillor"})
                Assert.IsNotNull(Resources.Load<GameObject>("IslandPieces/"+id).GetComponentInChildren<Renderer>());
            foreach(var id in new[]{"CouncilPortrait","CouncilPrints"})
                Assert.IsNotNull(Resources.Load<Texture2D>("AtlasUI/"+id));
            for(int n=1;n<=13;n++) Assert.AreEqual(n,CouncilCards.Print(CouncilCards.Get(n)));
        }

        [Test]
        public void LeapFlipsHandOnceAndRangeExpires()
        {
            var b=Battle();
            b.CompleteDeployment();
            Assert.IsTrue(b.TryUseSkill(0,P(3),out _));
            Assert.AreEqual(P(2),b.Allies[0].Position);
            Assert.AreEqual(P(4),b.Enemies[0].Position);
            Assert.AreEqual(280,b.Enemies[0].Health);
            Assert.AreEqual(5,b.Allies[0].AttackRange);
            Assert.AreEqual(1,b.BonusMove(b.Allies[0]));
            Assert.AreEqual(2,CouncilCards.Print(b.Skills[0].Definition));
            Assert.IsFalse(b.TryUseSkill(1,P(3),out _));
            Assert.IsTrue(b.TryUseSkill(2,P(2),out _));
            b.EndPlayerTurn();
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            Assert.AreEqual(4,b.Allies[0].AttackRange);
            Assert.IsTrue(b.Skills[0].IsReady);
            Assert.AreEqual(0,b.BonusMove(b.Allies[0]));
            Assert.IsTrue(b.Charged);
        }

        [Test]
        public void GearUnlocksOverloadAndCombo()
        {
            var kit = new ExpeditionKit { Councillor=true, StartInCannon=true };
            Assert.AreEqual(6,kit.CouncilAttack);
            kit.Equip(0);
            Assert.AreEqual(8,kit.CouncilAttack);
            kit.Award();
            kit.Equip(1);
            Assert.AreEqual(6,kit.CouncilPower);
            kit.ClaimHex(1,HexPath.Edge);
            Assert.AreEqual(8,kit.CouncilPower);
            kit.ClaimHex(3,HexPath.Heart);
            kit.ClaimHex(5,HexPath.Gale);
            var b=Battle();
            kit.Apply(b,100);
            b.CompleteDeployment();
            Assert.AreEqual(6,b.Skills.Count);
            Assert.AreEqual(24,b.Allies[0].Shield);
            Assert.AreEqual("council_13",b.Skills[4].Definition.Id);
            Assert.IsTrue(b.TryUseSkill(4,P(3),out _));
            Assert.AreEqual(220,b.Enemies[0].Health);
            Assert.AreEqual(20,b.Allies[0].DamageReduction);
            b.EndPlayerTurn();
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            Assert.IsFalse(b.Skills[4].IsReady);
            Assert.AreEqual(0,b.Allies[0].DamageReduction);
        }

        [Test]
        public void ForecastIncludesChargeAndAccountsForBothHitsWithoutSpendingShield()
        {
            var b=Battle(true,12);
            b.CompleteDeployment();
            var target=b.Enemies[0];
            target.AddShield(10);
            target.DamageReduction=12;
            Assert.AreEqual(80,b.SkillPower(5).Total);
            Assert.IsTrue(b.TryUseSkill(2,P(1),out _));
            Assert.AreEqual(100,b.SkillPower(5).Total);
            int forecast=b.PreviewHealthLoss(5,P(3),target,out int absorbed);
            Assert.AreEqual(78,forecast);
            Assert.AreEqual(10,absorbed);
            Assert.AreEqual(10,target.Shield);
            Assert.AreEqual(300,target.Health);
            Assert.IsTrue(b.Charged);
            Assert.IsTrue(b.TryUseSkill(5,P(3),out _));
            Assert.AreEqual(300-forecast,target.Health);
            Assert.AreEqual(0,target.Shield);
        }

        [Test]
        public void ForecastClampsOverkillAndCarriesOnlyFollowUpAcrossBossBars()
        {
            var b=Battle(false,12);
            var boss=new BattleUnitState("boss","boss",BattleTeam.Enemy,P(2),100,5,1,1,
                healthBars:2,isBoss:true);
            b.AddUnit(boss);
            b.CompleteDeployment();
            boss.TakeDamage(94);
            int predicted=b.PreviewHealthLoss(5,P(2),boss,out _);
            Assert.AreEqual(66,predicted);
            Assert.AreEqual(2,boss.HealthBars);
            Assert.AreEqual(6,boss.Health);
            Assert.IsTrue(b.TryUseSkill(5,P(2),out _));
            Assert.AreEqual(1,boss.HealthBars);
            Assert.AreEqual(40,boss.Health);
        }

        [Test]
        public void ChargedBallHitsClusterAndStacksMovement()
        {
            var b=Battle(true,8);
            b.AddUnit(new BattleUnitState("other","other",BattleTeam.Enemy,P(3,4),100,1,1,1));
            b.CompleteDeployment();
            b.Enemies[0].DamageReduction=20;
            Assert.IsTrue(b.TryUseSkill(2,P(1),out _));
            Assert.IsTrue(b.TryUseSkill(0,P(3),out _));
            Assert.AreEqual(240,b.Enemies[0].Health);
            Assert.AreEqual(40,b.Enemies[1].Health);
            Assert.AreEqual(3,b.BonusMove(b.Allies[0]));
            Assert.IsFalse(b.Charged);
        }

        [Test]
        public void GateExtendsShotsAndBoostsAllies()
        {
            var b=Battle(true,6,6);
            var ally=new BattleUnitState("friend","friend",BattleTeam.Ally,P(3,2),100,1,1,1);
            b.AddUnit(ally);
            b.CompleteDeployment();
            Assert.IsFalse(b.CouncilTarget(0,P(7)));
            Assert.IsTrue(b.TryUseSkill(1,P(3),out _));
            b.EndPlayerTurn();
            InitiativeTests.AdvanceTo(b,ally);
            Assert.IsTrue(b.TryMove(ally,P(3,4)));
            b.EndPlayerTurn();
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            b.Enemies[0].Position=P(2);
            Assert.IsTrue(b.TryUseSkill(3,P(2),out _));
            b.EndPlayerTurn();
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            b.Enemies[0].Position=P(7);
            Assert.AreEqual(20,b.SkillPower(0).Total);
            Assert.AreEqual(40,b.PreviewHealthLoss(0,P(7),b.Enemies[0],out _));
            Assert.IsTrue(b.TryUseSkill(0,P(7),out _));
            Assert.AreEqual(240,b.Enemies[0].Health);
        }

        [Test]
        public void TransformLetsTheHeroPassAnEnemyButNotStopOnIt()
        {
            var b=Battle(false,12,1);
            b.CompleteDeployment();
            var hero=b.Allies[0];
            Assert.IsFalse(b.CanMoveAlly(hero,P(3)));
            Assert.IsTrue(b.TryUseSkill(3,P(2),out _));
            Assert.IsFalse(b.CanMoveAlly(hero,P(2)));
            Assert.IsTrue(b.TryMove(hero,P(3)));
            Assert.IsTrue(b.TryMove(hero,P(4)));
            Assert.IsFalse(b.TryMove(hero,P(5)));
            Assert.IsTrue(b.CouncilLocked(5));
            Assert.IsFalse(b.TryUseSkill(5,P(2),out _));
        }

        [Test]
        public void UltimateHitsBothTeamsAndCannotBeReusedAfterFlip()
        {
            var b=Battle();
            b.AddUnit(new BattleUnitState("friend","friend",BattleTeam.Ally,P(4),100,1,1,1));
            b.CompleteDeployment();
            Assert.IsTrue(b.TryUseSkill(4,P(3),out _));
            Assert.AreEqual(80,b.Allies[1].Health);
            Assert.AreEqual(P(6),b.Allies[1].Position);
            Assert.AreEqual(P(5),b.Enemies[0].Position);
            b.EndPlayerTurn();
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            b.Enemies[0].Position=P(4);
            Assert.IsTrue(b.TryUseSkill(0,b.Enemies[0].Position,out _));
            Assert.IsFalse(b.Skills[4].IsReady);
        }
    }
}
