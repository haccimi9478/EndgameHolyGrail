using HGW.Challenge;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public class ExpeditionKitTests
    {
        [Test]
        public void ExplorationChoicesCarryAcrossBattlesAndManaGains()
        {
            var run = new ChallengeRunState();
            var kit = run.Kit;
            kit.Equip(1);
            Assert.AreEqual(0,kit.Shield);
            kit.Equip(0);
            Assert.AreEqual(12,kit.Shield);
            Assert.IsTrue(kit.Award());
            Assert.IsFalse(kit.Award());
            kit.Equip(1);
            Assert.IsTrue(kit.Deck(100).TryChangeCount("master_missile",1,out _));
            foreach (int cap in new[]{100,105})
            {
                var battle = SaberBattleFactory.Create(run,ChallengeContentFactory.CreateBossEvent());
                kit.Apply(battle,cap);
                Assert.AreEqual(24,battle.Allies[1].Shield);
                Assert.AreEqual(cap,battle.Mana);
                Assert.AreEqual(2,battle.Skills[0].UsesRemaining);
                battle.Skills[0].Consume();
            }
            kit.Equip(1);
            Assert.AreEqual(0,kit.Shield);
        }

        [Test]
        public void EveryRegionHasItsOriginalTitle()
        {
            for (int i=0;i<=10;i++)
            {
                var image=Resources.Load<Texture2D>("RegionTitles/Area"+i);
                Assert.AreEqual(1920,image.width);
                Assert.AreEqual(1080,image.height);
            }
        }
    }
}
