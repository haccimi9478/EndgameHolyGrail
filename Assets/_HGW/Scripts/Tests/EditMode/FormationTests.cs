using System.Collections.Generic;
using System.Linq;
using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public class FormationTests
    {
        static GridPosition P(int x,int y=3)=>new GridPosition(x,y);
        static TacticalBattleState Battle(bool council=true)
        {
            var run=new ChallengeRunState();
            run.Kit.Councillor=council;
            var b=SaberBattleFactory.Create(run,new MapEventState("test",MapEventType.Combat,"","",Vector2.zero));
            run.Kit.Apply(b,100);
            return b;
        }

        static int Slot(TacticalBattleState b,BattleUnitState u,int n=0) =>
            Enumerable.Range(0,b.Skills.Count).Where(i=>b.Skills[i].Definition.OwnerId==u.Id).ElementAt(n);

        static BattleUnitState Add(TacticalBattleState b,ChessPiece piece)
        {
            Assert.IsTrue(b.TrySummonDragon(new ChallengeRunState{DragonTeeth=1},piece,out _));
            return b.Allies.Last();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KingCardsShareCapAndPreviewDoesNotSpend(bool council)
        {
            var b=Battle(council);
            var king=b.Allies[0];
            var queen=b.Allies[1];
            int missile=Slot(b,king),field=Slot(b,king,1);
            Assert.AreEqual(2,b.Skills.Count(s=>s.Definition.OwnerId==king.Id));
            Assert.IsFalse(b.TryUseSkill(field,king.Position,out _));
            b.CompleteDeployment();
            InitiativeTests.AdvanceTo(b,king);
            b.Enemies[0].Position=P(6);
            var forecast=new List<GridPosition>();
            b.SkillFootprint(field,king.Position,forecast,out _);
            CollectionAssert.AreEquivalent(new[]{king.Position,queen.Position},forecast);
            Assert.AreEqual(0,king.Shield);
            Assert.IsTrue(b.TryUseSkill(field,king.Position,out _));
            Assert.AreEqual(20,king.Shield);
            Assert.AreEqual(20,queen.Shield);
            Assert.IsFalse(b.TryUseSkill(missile,b.Enemies[0].Position,out _));
            b.Enemies[0].Position=P(4);
            Assert.IsTrue(b.TryUseSkill(missile,P(4),out _));
            Assert.AreEqual(74,b.Enemies[0].Health);
            Assert.AreEqual(70,b.Mana);
            Assert.IsFalse(b.SkillReady(missile,out _));
        }

        [Test]
        public void DuplicateRooksAndKingKeepCooldownsThroughTransformAndRedeal()
        {
            var b=Battle();
            var a=Add(b,ChessPiece.Rook);
            var other=Add(b,ChessPiece.Rook);
            var run=new ChallengeRunState{DragonTeeth=1};
            Assert.IsFalse(b.TrySummonDragon(run,ChessPiece.Knight,out _));
            Assert.AreEqual(1,run.DragonTeeth);
            Assert.AreNotEqual(a.Id,other.Id);
            b.CompleteDeployment();
            b.Enemies[0].Position=P(3,0);
            b.Enemies[1].Position=P(3,4);
            int shot=Slot(b,a),ward=Slot(b,b.Allies[0],1);
            Assert.IsTrue(b.TryUseSkill(shot,P(3,0),out _));
            Assert.IsFalse(b.SkillReady(Slot(b,other),out _));
            b.EndPlayerTurn();
            Assert.IsTrue(b.SkillReady(Slot(b,other),out _));
            b.EndPlayerTurn();
            Assert.IsTrue(b.TryUseSkill(0,P(3,4),out _));
            Assert.IsTrue(b.Cannon);
            Assert.AreEqual(2,b.Skills[shot].CooldownRemaining);
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            Assert.IsTrue(b.TryUseSkill(ward,P(1),out _));
            b.EndPlayerTurn();
            Assert.AreSame(a,b.ActiveUnit);
            Assert.AreEqual(1,b.Skills[shot].CooldownRemaining);
            Assert.AreEqual(3,b.Skills[ward].CooldownRemaining);
            b.EndPlayerTurn();
            Assert.IsTrue(b.SkillReady(Slot(b,other),out _));
            InitiativeTests.AdvanceTo(b,b.Allies[0]);
            Assert.AreEqual(2,b.Skills[ward].CooldownRemaining);
        }

        [Test]
        public void ArrowAndVolleyForecastUseDifferentPierceAndPerVictimDefences()
        {
            var b=Battle();
            var rook=Add(b,ChessPiece.Rook);
            b.CompleteDeployment();
            var front=b.Enemies[0];
            var back=b.Enemies[1];
            front.Position=P(3,0);
            back.Position=P(3,1);
            front.DamageReduction=24;
            back.AddShield(5);
            var volley=Slot(b,rook,1);
            Assert.AreEqual(30,b.PreviewHealthLoss(Slot(b,rook),front.Position,front,out _));
            Assert.AreEqual(0,b.PreviewHealthLoss(volley,front.Position,front,out _));
            Assert.AreEqual(17,b.PreviewHealthLoss(volley,front.Position,back,out int shield));
            Assert.AreEqual(5,shield);
            Assert.IsTrue(b.TryUseSkill(volley,front.Position,out _));
            Assert.AreEqual(100,front.Health);
            Assert.AreEqual(63,back.Health);
        }

        [Test]
        public void ArrowRequiresOpenFileButVolleyPassesCover()
        {
            var b=Battle();
            var rook=Add(b,ChessPiece.Rook);
            b.CompleteDeployment();
            b.Enemies[0].Position=P(3,0);
            b.Enemies[1].Position=P(3,1);
            b.AddCover(P(2,0));
            Assert.IsFalse(b.TryUseSkill(Slot(b,rook),P(3,0),out _));
            Assert.IsTrue(b.TryUseSkill(Slot(b,rook,1),P(3,0),out _));
            Assert.AreEqual(78,b.Enemies[0].Health);
            Assert.AreEqual(58,b.Enemies[1].Health);
        }

        [Test]
        public void BishopGuardsOnDiagonalAndPushesIntoPawnReaction()
        {
            var b=Battle();
            var bishop=Add(b,ChessPiece.Bishop);
            var pawn=Add(b,ChessPiece.Pawn);
            b.CompleteDeployment();
            InitiativeTests.AdvanceTo(b,bishop);
            bishop.Position=P(2,2);
            pawn.Position=P(5,2);
            b.Enemies[0].Position=P(3,2);
            Assert.IsFalse(b.TryUseSkill(Slot(b,bishop),P(1,4),out _));
            Assert.IsTrue(b.TryUseSkill(Slot(b,bishop),P(1),out _));
            Assert.AreEqual(32,b.Allies[0].Shield);
            Assert.IsTrue(b.TryUseSkill(Slot(b,bishop,1),P(3,2),out _));
            Assert.AreEqual(P(4,2),b.Enemies[0].Position);
            Assert.AreEqual(58,b.Enemies[0].Health);
            Assert.IsTrue(pawn.HasAttacked);
            Assert.AreEqual(2,b.SkillCardsUsedThisTurn);
        }

        [Test]
        public void KnightVaultRetainsMoveAndLanceUsesLShape()
        {
            var b=Battle();
            var knight=Add(b,ChessPiece.Knight);
            b.AddCover(P(1,0));
            b.Enemies[0].Position=P(4,2);
            b.CompleteDeployment();
            Assert.IsFalse(b.TryUseSkill(Slot(b,knight),P(2,0),out _));
            Assert.IsTrue(b.TryUseSkill(Slot(b,knight),P(2,1),out _));
            Assert.IsFalse(knight.HasMoved);
            Assert.IsTrue(b.TryUseSkill(Slot(b,knight,1),P(4,2),out _));
            Assert.AreEqual(64,b.Enemies[0].Health);
            Assert.IsTrue(b.TryMove(knight,P(3,3)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SinglePassiveReactsFromEitherSideOnce(bool movePawn)
        {
            var b=Battle();
            var pawn=Add(b,ChessPiece.Pawn);
            var enemy=b.Enemies[0];
            // The enemy pawn wins the speed tie by entry order. Let it approach first.
            enemy.Position=P(movePawn?3:2,0);
            Assert.AreEqual(1,b.Skills.Count(s=>s.Definition.OwnerId==pawn.Id));
            b.CompleteDeployment();
            InitiativeTests.AdvanceTo(b,movePawn?pawn:enemy);
            Assert.IsFalse(b.TryUseSkill(Slot(b,pawn),enemy.Position,out _));
            Assert.IsTrue(b.TryMove(movePawn?pawn:enemy,P(1,0)));
            Assert.AreEqual(82,enemy.Health);
            Assert.IsFalse(b.TryAttack(pawn,enemy));
            Assert.AreEqual(0,b.SkillCardsUsedThisTurn);
            Assert.AreEqual(100,b.Mana);
            b.EndPlayerTurn();
            Assert.AreEqual(82,enemy.Health);
        }

        [Test]
        public void AllNinePrintsExist()
        {
            var tex=Resources.Load<Texture2D>("AtlasUI/Formation");
            Assert.IsNotNull(tex);
            Assert.AreEqual(tex.width,tex.height);
            var roles=new[]{ChessPiece.King,ChessPiece.Rook,ChessPiece.Bishop,ChessPiece.Knight,ChessPiece.Pawn};
            CollectionAssert.AreEquivalent(Enumerable.Range(0,9),
                roles.SelectMany(p=>FormationCards.For(p,"owner")).Select(FormationCards.Tile));
        }
    }
}
