using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace HGW.Tests
{
    public class ChessTests
    {
        static GridPosition P(int x,int y) => new GridPosition(x,y);
        static TacticalBattleState First(bool council=false)
        {
            var run=new ChallengeRunState { ServantSummoned=true };
            run.Kit.Councillor=council;
            var b=SaberBattleFactory.Create(run,new MapEventState("Combat_1",MapEventType.Combat,"赤甲守卫","",Vector2.zero));
            run.Kit.Apply(b,100);
            b.CompleteDeployment();
            return b;
        }

        [Test]
        public void SixMeshesAndTwoShadersAreAvailable()
        {
            foreach (var name in new[]{"King","Queen","Rook","Knight","Bishop","Pawn"})
            {
                var root=Resources.Load<GameObject>("Chess/"+name);
                Assert.IsNotNull(root,name);
                var mesh=root.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.Greater(mesh.vertexCount,0);
                Assert.AreEqual(0,root.GetComponentInChildren<Renderer>().bounds.min.y,.001f);
            }
            foreach (var name in new[]{"Porcelain","Echo","LightField"})
                Assert.IsTrue(Resources.Load<Shader>("Chess/"+name).isSupported);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KingAndQueenUseStraightRaysAndSeparateActions(bool council)
        {
            var b=First(council);
            var k=b.Allies[0];
            var q=b.Allies[1];
            Assert.AreEqual(ChessPiece.King,k.Piece);
            Assert.AreEqual(ChessPiece.Queen,q.Piece);
            Assert.IsFalse(b.TryMove(k,P(3,3)));
            Assert.IsFalse(b.TryMove(q,P(3,5)));
            Assert.IsFalse(b.TryMove(q,P(4,4)));
            Assert.IsFalse(b.TryMove(q,P(1,2)));
            b.AddCover(P(2,5));
            Assert.IsFalse(b.TryMove(q,P(3,6)));
            Assert.IsTrue(b.TryMove(q,P(3,2)));
            Assert.IsTrue(b.TryMove(k,P(2,4)));
            Assert.IsFalse(b.TryMove(k,P(2,5)));
            b.Enemies[0].Position=P(3,5);
            Assert.IsTrue(b.TryAttack(k,b.Enemies[0]));
            Assert.AreEqual(130,b.Enemies[0].Health);
        }

        [Test]
        public void RookDoesNotBendOrJumpAndPreviewMatchesTurn()
        {
            var b=First();
            var r=b.Enemies[0];
            Assert.AreEqual(ChessPiece.Rook,r.Piece);
            b.AddCover(P(5,4));
            Assert.IsFalse(b.TryMove(r,P(4,4)));
            Assert.IsFalse(b.TryMove(r,P(5,3)));
            var order=b.PreviewGuard();
            Assert.AreEqual(6,order.Destination.X);
            b.EndPlayerTurn();
            Assert.AreEqual(order.Destination,r.Position);
        }

        [Test]
        public void SkillPreviewLeavesActionsAndHealthUntouched()
        {
            var b=First(true);
            var q=b.Allies[1];
            var r=b.Enemies[0];
            Assert.IsTrue(b.TryMove(q,P(3,4)));
            var cells=new List<GridPosition>();
            b.SkillFootprint(0,r.Position,cells,out var landing);
            Assert.AreEqual(P(5,4),landing);
            CollectionAssert.AreEqual(new[]{r.Position},cells);
            Assert.IsFalse(b.TryUseSkill(0,P(4,4),out _));
            Assert.AreEqual(0,b.SkillCardsUsedThisRound);
            Assert.AreEqual(160,r.Health);
            Assert.IsTrue(b.TryUseSkill(0,r.Position,out _));
            Assert.AreEqual(landing,q.Position);
            Assert.IsFalse(b.CanUseSkill(1,P(5,5),out _));
            Assert.IsTrue(b.CanUseSkill(2,q.Position,out _));
        }

        [Test]
        public void LightFieldDistinguishesRangeFromAvailableTarget()
        {
            var b=First(true);
            Assert.IsTrue(b.InAttackArea(0,P(3,4)));
            Assert.IsFalse(b.CanUseSkill(0,P(3,4),out _));
            Assert.IsFalse(b.InAttackArea(0,P(6,4)));
            Assert.IsTrue(b.TryMove(b.Allies[1],P(3,4)));
            Assert.IsTrue(b.InAttackArea(0,P(6,4)));
            Assert.IsTrue(b.CanUseSkill(0,P(6,4),out _));
            Assert.IsFalse(b.InAttackArea(4,P(4,5)));
            b.AddCover(P(5,4));
            Assert.IsFalse(b.InAttackArea(4,P(6,4)));
            Assert.IsFalse(b.CanUseSkill(4,P(6,4),out _));
        }

        [Test]
        public void BishopSlidesKnightJumpsAndPawnSteps()
        {
            var b=First();
            b.AddCover(P(4,4));
            var bishop=new BattleUnitState("enemy_ranged","象",BattleTeam.Enemy,P(3,3),60,10,2,2);
            var knight=new BattleUnitState("enemy_extra","马",BattleTeam.Enemy,P(4,3),60,10,2,2);
            var pawn=new BattleUnitState("enemy_melee","兵",BattleTeam.Enemy,P(6,6),60,10,1,1);
            b.AddUnit(bishop); b.AddUnit(knight); b.AddUnit(pawn);
            Assert.IsFalse(b.TryMove(bishop,P(5,5)));
            Assert.IsTrue(b.TryMove(bishop,P(5,1)));
            Assert.IsFalse(b.TryMove(knight,P(3,4)));
            Assert.IsTrue(b.TryMove(knight,P(5,5)));
            Assert.IsFalse(b.TryMove(pawn,P(5,7)));
            Assert.IsTrue(b.TryMove(pawn,P(5,6)));
        }
    }
}
