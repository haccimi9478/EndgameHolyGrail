using System.Collections.Generic;
using System.Linq;
using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class InitiativeTests
    {
        internal static void Step(TacticalBattleState b)
        {
            if (b.PlayerActing) b.EndPlayerTurn();
            else b.ResolveEnemyTurn();
        }

        internal static void AdvanceTo(TacticalBattleState b, BattleUnitState target)
        {
            for(int i=0;i<32 && !b.IsFinished && b.ActiveUnit!=target;i++) Step(b);
            Assert.AreSame(target,b.ActiveUnit,target.Id);
        }

        [Test]
        public void ActualTimelineMatchesPreviewAcrossLapsAndEndsAfterEightKingActions()
        {
            var b=new TacticalBattleState();
            var pieces=new[]{ChessPiece.Knight,ChessPiece.Rook,ChessPiece.Queen,ChessPiece.Pawn,ChessPiece.Bishop,ChessPiece.King};
            for (int i=0;i<pieces.Length;i++)
                b.AddUnit(new BattleUnitState("a"+i,"ally",BattleTeam.Ally,new GridPosition(i,0),100,1,1,1,piece:pieces[i]));
            var foe=new BattleUnitState("foe","enemy",BattleTeam.Enemy,new GridPosition(7,7),100,0,1,0,piece:ChessPiece.Pawn);
            b.AddUnit(foe);
            var preview=new List<TacticalBattleState.InitiativeSlot>();
            b.PreviewInitiative(preview,100);
            CollectionAssert.AreEqual(new[]{130,120,110,100,90,80},b.Allies.Select(u=>u.Speed));
            CollectionAssert.AreEqual(new[]{"a0","a1","a2","a3","foe","a4","a5"},preview.Take(7).Select(s=>s.Unit.Id));
            Assert.IsNull(b.ActiveUnit);
            b.CompleteDeployment();
            Assert.AreEqual(80f/130,b.ActionGauge(b.Allies[5]),.0001);
            foreach(var s in preview)
            {
                Assert.AreSame(s.Unit,b.ActiveUnit);
                Assert.AreEqual(s.Cycle,b.Round);
                Assert.AreEqual(1,b.ActionGauge(s.Unit),.0001);
                Step(b);
            }
            CollectionAssert.AreEqual(new[]{13,12,11,10,9,8},b.Allies.Select(u=>u.TurnsTaken));
            Assert.AreEqual(BattleEndReason.RoundLimit,b.EndReason);
            Assert.IsNull(b.ActiveUnit);
            b.PreviewInitiative(preview,5);
            Assert.IsEmpty(preview);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EquipmentChangesTheOpenerOnlyForTheSummonedServant(bool council)
        {
            var run=new ChallengeRunState();
            run.Kit.Councillor=council;
            run.Kit.Award();
            foreach(var (index,speed,first) in new[]{(-1,110,false),(0,125,true),(1,115,false),(1,110,false)})
            {
                if(index>=0) run.Kit.Equip(index);
                var b=SaberBattleFactory.Create(run,new MapEventState("Combat_1",MapEventType.Combat,"","",Vector2.zero));
                run.Kit.Apply(b,100);
                b.CompleteDeployment();
                Assert.AreEqual(speed,b.Allies[1].Speed);
                Assert.AreEqual(80,b.Allies[0].Speed);
                Assert.AreEqual(120,b.Enemies[0].Speed);
                Assert.AreEqual(first,b.PlayerActing);
            }
        }

        [Test]
        public void OnlyCurrentPieceMayMoveAttackOrCastAndDeadPiecesLeaveTheOrder()
        {
            var run=new ChallengeRunState();
            run.Kit.Councillor=true;
            var b=SaberBattleFactory.Create(run,new MapEventState("Combat_2",MapEventType.Combat,"","",Vector2.zero));
            run.Kit.Apply(b,100);
            var king=b.Allies[0];
            var queen=b.Allies[1];
            var pawn=b.Enemies[0];
            pawn.Position=new GridPosition(2,3);
            b.CompleteDeployment();
            Assert.AreSame(queen,b.ActiveUnit);
            b.ResolveEnemyTurn();
            Assert.AreSame(queen,b.ActiveUnit);
            Assert.False(b.TryMove(king,new GridPosition(1,2)));
            Assert.False(b.CanAttack(king,pawn));
            Assert.False(b.TryAttack(king,pawn));
            int missile=b.Skills.ToList().FindIndex(s=>s.Definition.Id=="master_missile");
            Assert.GreaterOrEqual(missile,0);
            Assert.False(b.TryUseSkill(missile,pawn.Position,out _));
            Assert.AreEqual(100,b.Mana);
            Assert.AreEqual(0,b.SkillCardsUsedThisTurn);
            pawn.TakeDamage(100);
            b.EndPlayerTurn();
            Assert.AreSame(b.Enemies[1],b.ActiveUnit);
            b.EndPlayerTurn();
            Assert.AreSame(b.Enemies[1],b.ActiveUnit);
            b.ResolveEnemyTurn();
            Assert.AreSame(b.Enemies[2],b.ActiveUnit);
            b.ResolveEnemyTurn();
            Assert.AreSame(king,b.ActiveUnit);
            Assert.False(b.TryMove(queen,new GridPosition(0,4)));
            Assert.False(b.CouncilTarget(1,new GridPosition(2,4)));
        }

        [Test]
        public void FastEnemyCanLapKingAndSimultaneousArrivalsResolveFasterPieceFirst()
        {
            var b=new TacticalBattleState(3);
            var king=new BattleUnitState("master","王",BattleTeam.Ally,new GridPosition(0,0),200,5,1,1,true);
            var rook=new BattleUnitState("gawain","车",BattleTeam.Enemy,new GridPosition(5,5),100,1,1,1);
            b.AddUnit(king);
            b.AddUnit(rook);
            b.CompleteDeployment();
            foreach(var next in new[]{rook,king,rook,rook,king,rook,king})
            {
                Assert.AreSame(next,b.ActiveUnit);
                Step(b);
            }
            Assert.IsTrue(b.IsFinished);
        }
    }
}
