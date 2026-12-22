using System.Collections.Generic;
using System.Linq;
using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using Kind=HGW.Tactical.TacticalBattleState.ActionKind;

namespace HGW.Tests
{
    public class HexProgressionTests
    {
        static TacticalBattleState Duel(ExpeditionKit kit,int hp=300)
        {
            var b=new TacticalBattleState();
            b.AddUnit(new BattleUnitState("servant","英灵",BattleTeam.Ally,new GridPosition(2,3),160,40,2,2));
            b.AddUnit(new BattleUnitState("master","主角",BattleTeam.Ally,new GridPosition(0,3),120,30,1,1,true));
            b.AddUnit(new BattleUnitState("foe","黑兵",BattleTeam.Enemy,new GridPosition(3,3),hp,20,1,1,piece:ChessPiece.Pawn));
            kit.Apply(b,100);
            b.CompleteDeployment();
            return b;
        }

        [Test]
        public void OneClaimPerMilestoneAndMaxRankDoesNotConsumeReward()
        {
            var k=new ExpeditionKit();
            Assert.False(k.ClaimHex(0,HexPath.Gale));
            Assert.False(k.ClaimHex(2,HexPath.Gale));
            Assert.False(k.ClaimHex(10,HexPath.Gale));
            Assert.False(k.Hex.Equip(HexPath.Gale));
            foreach (int stage in new[]{1,3,5})
            {
                Assert.True(k.ClaimHex(stage,HexPath.Gale));
                Assert.False(k.ClaimHex(stage,HexPath.Edge));
            }
            Assert.False(k.ClaimHex(7,HexPath.Gale));
            Assert.True(k.ClaimHex(7,HexPath.Edge));
            Assert.True(k.ClaimHex(9,HexPath.Heart));
            Assert.AreEqual(5,k.Hex.Picks);
            Assert.AreEqual(HexPath.Gale,k.Hex.Equipped);
            Assert.True(k.Hex.Equip(HexPath.Edge));
            var b=Duel(k);
            Assert.AreEqual(140,b.Allies[0].Speed);
            Assert.AreEqual(50,b.Allies[0].Attack);
            Assert.AreEqual(196,b.Allies[0].Health);
            Assert.AreEqual(136,b.Allies[1].Health);
            CollectionAssert.AreEqual(new[]{"hex_edge"},b.Skills.Select(s=>s.Definition.Id).Where(id=>id.StartsWith("hex_")));
            Assert.Zero(new ExpeditionKit().Hex.Picks);
        }

        [Test]
        public void SaberProgressionKeepsManualCounts()
        {
            var kit=new ExpeditionKit();
            var deck=kit.Deck(100);
            Assert.AreEqual(2,deck.Available.Count);
            Assert.False(deck.TryChangeCount("saber_excalibur",1,out _));
            Assert.True(deck.TryChangeCount("servant_burst",-1,out _));
            Assert.False(deck.TryChangeCount("servant_burst",-1,out _));
            Assert.False(deck.TryChangeCount("master_missile",-1,out _));
            kit.ClaimHex(1,HexPath.Gale);
            Assert.AreEqual(1,kit.Deck(100).GetCount("servant_step"));
            Assert.Zero(kit.Deck(100).GetCount("servant_guard"));
            kit.ClaimHex(3,HexPath.Edge);
            Assert.AreEqual(1,kit.Deck(105).GetCount("servant_guard"));
            Assert.Zero(kit.Deck(105).GetCount("saber_excalibur"));
            kit.ClaimHex(5,HexPath.Edge);
            Assert.AreEqual(1,kit.Deck(105).GetCount("saber_excalibur"));
            Assert.AreEqual(1,kit.Deck(105).GetCount("servant_burst"));
        }

        [Test]
        public void CouncilKeepsPairsAndConsumedHexOnTransform()
        {
            var k=new ExpeditionKit { Councillor=true };
            Assert.False(k.ToggleCouncil(0));
            Assert.False(k.ToggleCouncil(1));
            Assert.AreEqual(2,k.CouncilCount);
            k.ClaimHex(1,HexPath.Gale);
            k.ClaimHex(3,HexPath.Edge);
            k.ClaimHex(5,HexPath.Heart);
            Assert.False(k.ToggleCouncil(4));
            Assert.True(k.ToggleCouncil(1));
            Assert.True(k.ToggleCouncil(4));
            var b=Duel(k);
            var target=b.Enemies[0].Position;
            var stack=b.Skills[4];
            Assert.True(b.TryUseSkill(4,target,out _));
            Assert.True(b.TryUseSkill(0,target,out _));
            Assert.True(b.Cannon);
            CollectionAssert.AreEqual(new[]{2,6,10,11},b.Skills.Take(4).Select(s=>CouncilCards.Print(s.Definition)));
            Assert.AreSame(stack,b.Skills[4]);
            Assert.AreEqual(1,stack.UsesRemaining);
            Assert.AreEqual(2,stack.CooldownRemaining);
            Assert.False(b.TryUseSkill(1,b.Allies[0].Position,out _));
            Assert.AreEqual(2,Duel(k).Skills[4].UsesRemaining);
        }

        [TestCase(HexPath.Gale,40)]
        [TestCase(HexPath.Edge,74)]
        [TestCase(HexPath.Thorn,34)]
        [TestCase(HexPath.Heart,49)]
        public void SignatureCardResolvesAsPreviewed(HexPath path,int amount)
        {
            var kit=new ExpeditionKit();
            kit.ClaimHex(1,path);
            var b=Duel(kit);
            var ally=b.Allies[0];
            var foe=b.Enemies[0];
            if (path==HexPath.Thorn) foe.DamageReduction=99;
            var at=path==HexPath.Heart?ally.Position:foe.Position;
            int slot=b.Skills.ToList().FindIndex(s=>s.Definition.Id.StartsWith("hex_"));
            var hits=new List<GridPosition>();
            b.SkillFootprint(slot,at,hits,out _);
            CollectionAssert.AreEqual(new[]{at},hits);
            Assert.True(b.TryUseSkill(slot,at,out _));
            Assert.AreEqual(amount,path==HexPath.Heart?ally.Shield:foe.MaxHealth-foe.Health);
            Assert.AreEqual(15,b.NoblePhantasmEnergy);
        }

        [Test]
        public void SaberBurstProtectsCasterAndChargesUltimate()
        {
            var b=Duel(new ExpeditionKit());
            Assert.True(b.TryUseSkill(1,b.Enemies[0].Position,out _));
            Assert.AreEqual(16,b.Allies[0].Shield);
            Assert.AreEqual(258,b.Enemies[0].Health);
            Assert.AreEqual(15,b.NoblePhantasmEnergy);
        }

        [Test]
        public void CannonOverloadOnlyAmplifiesSignatureShots()
        {
            var k=new ExpeditionKit { Councillor=true, StartInCannon=true };
            k.Equip(0);
            k.ClaimHex(1,HexPath.Gale);
            var b=Duel(k);
            Assert.True(b.Overload);
            Assert.True(b.TryAttack(b.Allies[0],b.Enemies[0]));
            Assert.AreEqual(260,b.Enemies[0].Health);
            Assert.True(b.TryUseSkill(0,b.Enemies[0].Position,out _));
            Assert.AreEqual(220,b.Enemies[0].Health);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CounterRequiresSurvivalAndCanEndBattle(bool lethal)
        {
            var k=new ExpeditionKit();
            k.ClaimHex(1,HexPath.Thorn);
            var b=Duel(k,10);
            var hero=b.Allies[0];
            if (lethal) hero.TakeDamage(153);
            var beats=new List<Kind>();
            b.ActionResolved+=(kind,actor,at,card)=>beats.Add(kind);
            b.EndPlayerTurn();
            b.ResolveEnemyTurn();
            Assert.AreEqual(lethal?0:143,hero.Health);
            Assert.AreEqual(!lethal,b.PlayerWon);
            CollectionAssert.AreEqual(lethal ? new[]{Kind.Strike} : new[]{Kind.Strike,Kind.Counter},beats);
        }
    }
}
