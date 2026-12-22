using System.Collections.Generic;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;
using Kind=HGW.Tactical.TacticalBattleState.ActionKind;

namespace HGW.Tests
{
    public class BattlePlaybackTests
    {
        static GridPosition At(int x)=>new GridPosition(x,3);

        [TestCase(18,false)]
        [TestCase(50,true)]
        public void EnemyEntryResolvesPawnBeforeRetaliation(int hp,bool survives)
        {
            var battle=new TacticalBattleState();
            var pawn=FormationCards.Create(ChessPiece.Pawn,1,At(1));
            var rook=new BattleUnitState(TacticalBattleState.GuardId,"guard",BattleTeam.Enemy,At(3),hp,24,1,2);
            battle.AddUnit(pawn);
            battle.AddUnit(rook);
            var events=new List<string>();
            battle.ActionResolved+=(kind,actor,aim,card)=>
                events.Add($"{kind} {actor.Piece} {actor.Position.X} {aim.X} {rook.Health}");
            battle.CompleteDeployment();
            battle.ResolveEnemyTurn();
            var expected=new List<string>{
                $"Move Rook 2 2 {hp}",$"Strike Pawn 1 2 {hp-18}"};
            if(survives) expected.Add("Strike Rook 2 1 32");
            CollectionAssert.AreEqual(expected,events);
            Assert.AreEqual(!survives,battle.PlayerWon);
            Assert.AreEqual(survives?46:70,pawn.Health);
        }

        [Test]
        public void TransformComboKeepsBothImpactsAndOriginalPrint()
        {
            var battle=new TacticalBattleState();
            var queen=new BattleUnitState("servant","queen",BattleTeam.Ally,At(2),100,20,1,2);
            var target=new BattleUnitState("enemy","guard",BattleTeam.Enemy,At(4),100,24,1,1);
            battle.AddUnit(queen);
            battle.AddUnit(target);
            battle.ConfigureCouncil(12);
            battle.CompleteDeployment();
            var events=new List<(Kind,int,int)>();
            battle.ActionResolved+=(kind,actor,aim,card)=>events.Add((kind,target.Health,CouncilCards.Print(card)));
            Assert.IsFalse(battle.TryUseSkill(5,At(7),out _));
            Assert.IsTrue(battle.TryUseSkill(5,At(4),out _));
            CollectionAssert.AreEqual(new[]{(Kind.ComboStart,80,13),(Kind.ComboFinish,20,13)},events);
            Assert.AreEqual(1,battle.SkillCardsUsedThisTurn);
        }

        [Test]
        public void CombatLightCompilesAndExposesAnimationProperties()
        {
            var shader=Resources.Load<Shader>("Chess/CombatLight");
            Assert.IsTrue(shader.isSupported);
            foreach(var property in new[]{"_Phase","_Shape","_Tint"})
                Assert.GreaterOrEqual(shader.FindPropertyIndex(property),0);
        }
    }
}
