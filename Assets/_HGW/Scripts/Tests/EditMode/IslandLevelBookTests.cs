using HGW.Challenge;
using HGW.ChallengeUI;
using HGW.Tactical;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class IslandLevelBookTests
    {
        ExplorationGrid grid;
        IslandLevelBook book;

        [SetUp]
        public void Setup()
        {
            var data=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json");
            grid=JsonUtility.FromJson<ExplorationGrid>(data.text);
            book=IslandLevelBook.Defaults();
        }

        [Test]
        public void DefaultBookRoundTripsEveryPatrol()
        {
            var read=IslandLevelBook.Parse(JsonUtility.ToJson(book),grid,out var error);
            Assert.IsNull(error);
            Assert.AreEqual(IslandCampaign.Battles.Count,read.levels.Count);
            var run=new ChallengeRunState();
            foreach(var level in read.levels)
            {
                var expected=IslandCampaign.Find(level.id);
                var actual=SaberBattleFactory.Create(run,level.CreateEvent());
                Assert.AreEqual(expected.Cell,level.cell);
                Assert.AreEqual(expected.Focus,actual.Enemies[0].Piece);
                Assert.AreEqual(expected.Hint,level.hint);
                Assert.AreEqual(8,actual.MaxRounds);
                Assert.AreEqual(level.stage==1,actual.IsBridgeBattle);
            }
        }

        [Test]
        public void CustomEventKeepsItsOwnFormationAndEliteRules()
        {
            var level=book.levels.Find(l=>l.id=="East");
            level.rounds=11;
            level.hint="变更引导";
            level.cover.Add(new Vector2Int(3,6));
            level.units.Add(new IslandLevel.Unit(ChessPiece.Knight,6,7));
            Assert.IsNull(book.Validate(grid));
            var evt=level.CreateEvent();
            var battle=SaberBattleFactory.Create(new ChallengeRunState(),evt);
            Assert.AreEqual(11,battle.MaxRounds);
            Assert.IsTrue(battle.IsCover(new GridPosition(3,6)));
            Assert.AreEqual(EnemyAbility.Heal,battle.Enemies[0].Ability);
            Assert.AreEqual(ChessPiece.Knight,battle.Enemies[2].Piece);
            Assert.AreEqual("变更引导",evt.Encounter.Hint);
            Assert.AreEqual(2,IslandCampaign.Find("East").ToLevel().units.Count);
        }

        [Test]
        public void RejectsInvalidCampaignAndOverlappingPositions()
        {
            var unit=book.levels[0].units[0];
            var copy=book.levels[0];
            unit.x=1;
            Assert.NotNull(book.Validate(grid));
            unit.x=6;
            copy.cover.Add(new Vector2Int(6,unit.y));
            Assert.NotNull(book.Validate(grid));
            copy.cover.Clear();
            copy.units.Add(new IslandLevel.Unit(ChessPiece.Pawn,7,7));
            Assert.NotNull(book.Validate(grid));
            copy.units.RemoveAt(1);
            Assert.IsNull(book.Validate(grid));
            book.levels[1].cell=153;
            Assert.NotNull(book.Validate(grid));
            book.levels[1].cell=167;
            book.levels[3].cell=book.levels[2].cell;
            Assert.NotNull(book.Validate(grid));
            book.levels.RemoveAt(3);
            Assert.IsNull(book.Validate(grid));
            book.levels.RemoveAt(0);
            Assert.NotNull(book.Validate(grid));
            Assert.IsNull(IslandLevelBook.Parse("{",grid,out string why));
            Assert.NotNull(why);
        }
    }
}
