using System.Collections.Generic;
using HGW.Challenge;
using HGW.ChallengeUI;
using HGW.Tactical;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HGW.Tests
{
    public class IslandCampaignTests
    {
        static TacticalBattleState Create(string id)
        {
            var run=new ChallengeRunState { ServantSummoned=true };
            var battle=SaberBattleFactory.Create(run,new MapEventState(id,MapEventType.Combat,id,"",Vector2.zero));
            run.Kit.Apply(battle,run.EffectiveManaCap);
            Assert.True(battle.CompleteDeployment());
            return battle;
        }

        [Test]
        public void EveryIslandHasOneFocusAndReachableSwordCells()
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json");
            var grid=JsonUtility.FromJson<ExplorationGrid>(asset.text);
            var spots=new HashSet<int>{grid.spawn,117,153,234,324,50,57};
            var ids=new HashSet<string>();
            var roles=new Dictionary<int,ChessPiece>();
            foreach (var group in IslandCampaign.Battles)
            {
                Assert.IsTrue(ids.Add(group.Id));
                Assert.IsTrue(spots.Add(group.Cell));
                var cell=grid.cells[group.Cell];
                Assert.AreEqual(group.Stage,cell.stage);
                Assert.False(cell.occupied);
                Assert.IsEmpty(grid.Route(grid.spawn,group.Cell,spots.Contains,group.Stage-1));
                Assert.IsNotEmpty(grid.Route(grid.spawn,group.Cell,spots.Contains,group.Stage));
                Assert.IsNotEmpty(grid.Route(group.Cell,grid.spawn,spots.Contains,group.Stage));
                if (!roles.ContainsKey(group.Stage)) roles.Add(group.Stage,group.Focus);
                Assert.AreEqual(roles[group.Stage],group.Focus);
                Assert.IsNotEmpty(group.Hint);
            }
            for(int i=1;i<IslandCampaign.Tower;i++) Assert.True(roles.ContainsKey(i));
            Assert.AreEqual(6,new HashSet<ChessPiece>(roles.Values).Count);
        }

        [Test]
        public void FallbackMayCrossSceneryButNeverALockedIsland()
        {
            var grid=new ExplorationGrid { cells=new[] {
                new ExplorationGrid.Cell { links=new[]{1} },
                new ExplorationGrid.Cell { links=new[]{0,2}, stage=1 },
                new ExplorationGrid.Cell { links=new[]{1} }
            }};
            Assert.IsEmpty(grid.Route(0,2,i=>true,0));
            CollectionAssert.AreEqual(new[]{1,2},grid.Route(0,2,i=>true,1));
        }

        [Test]
        public void EveryPatrolSpawnsLegallyAndUsesThePredictedOpening()
        {
            foreach (var group in IslandCampaign.Battles)
            {
                var b=Create(group.Id);
                var positions=new HashSet<GridPosition>();
                var ids=new HashSet<string>();
                foreach(var ally in b.Allies) positions.Add(ally.Position);
                foreach(var u in b.Enemies)
                {
                    Assert.True(b.IsInsideBoard(u.Position) && positions.Add(u.Position),group.Id);
                    Assert.True(ids.Add(u.Id));
                    Assert.AreNotEqual(ChessPiece.None,u.Piece);
                    Assert.False(u.IsBoss);
                }
                var lead=b.Enemies[0];
                Assert.AreEqual(group.Focus,lead.Piece);
                InitiativeTests.AdvanceTo(b,lead);
                var intent=b.PreviewEnemy(lead);
                Assert.NotNull(intent.Target,group.Id);
                b.ResolveEnemyTurn();
                Assert.AreEqual(intent.Destination,lead.Position,group.Id);
                Assert.False(b.IsFinished,group.Id);
            }
        }

        [Test]
        public void BlackKingDoesNotEndAnOrdinaryEncounterWithEscortsAlive()
        {
            var b=Create("Cape");
            b.Enemies[0].TakeDamage(999);
            InitiativeTests.Step(b);
            Assert.False(b.IsFinished);
            b.Enemies[1].TakeDamage(999);
            InitiativeTests.Step(b);
            Assert.AreEqual(BattleEndReason.EnemiesDefeated,b.EndReason);
        }

        [Test]
        public void EliteSkillsFollowTheFinalGuardsCadence()
        {
            var heal=Create("East");
            var pawn=heal.Enemies[1];
            pawn.TakeDamage(20);
            InitiativeTests.AdvanceTo(heal,heal.Enemies[0]);
            heal.ResolveEnemyTurn();
            Assert.AreEqual(pawn.MaxHealth-20,pawn.Health);
            InitiativeTests.AdvanceTo(heal,heal.Enemies[0]);
            heal.ResolveEnemyTurn();
            Assert.AreEqual(pawn.MaxHealth-8,pawn.Health);
            var ward=Create("Shoal");
            InitiativeTests.AdvanceTo(ward,ward.Enemies[0]);
            ward.ResolveEnemyTurn();
            InitiativeTests.AdvanceTo(ward,ward.Enemies[0]);
            ward.ResolveEnemyTurn();
            foreach(var u in ward.Enemies) Assert.AreEqual(10,u.Shield);
            var burst=Create("North");
            int afterBurst=0;
            burst.ActionResolved+=(kind,u,p,skill)=>{
                if (kind==TacticalBattleState.ActionKind.Burst) afterBurst=burst.Allies[1].Health;
            };
            burst.ResolveEnemyTurn();
            Assert.AreEqual(burst.Allies[1].MaxHealth-12,afterBurst);
        }
    }
}
