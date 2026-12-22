using System;
using System.IO;
using HGW.Challenge;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public class ExpeditionSaveTests
    {
        string folder;
        ExpeditionStore store;

        [SetUp]
        public void OpenEmptySlot()
        {
            folder=Path.Combine(Path.GetTempPath(),"Qiling-"+Guid.NewGuid().ToString("N"));
            store=new ExpeditionStore(folder);
        }

        [TearDown]
        public void CloseSlot()
        {
            if(!Directory.Exists(folder)) return;
            foreach(string suffix in new[]{"",".bak",".tmp"})
                File.Delete(Path.Combine(folder,"expedition.json"+suffix));
            Directory.Delete(folder);
        }

        [Test]
        public void FreshRunAndUnclaimedRewardSurviveReload()
        {
            Assert.IsNull(store.Load());
            var run=new ChallengeRunState();
            Assert.IsTrue(store.Save(ExpeditionSave.Capture(run,113,0,Array.Empty<string>(),0)));
            Assert.IsFalse(store.Load().summoned);
            run.ServantSummoned=true;
            run.DragonTeeth=1;
            run.Kit.Award();
            Assert.IsTrue(store.Save(ExpeditionSave.Capture(run,135,1,new[]{"Combat_1"},1)));
            var save=new ExpeditionStore(folder).Load();
            Assert.AreEqual(1,save.pendingHex);
            Assert.AreEqual(135,save.cell);
            Assert.AreEqual(1,save.region);
            Assert.IsTrue(save.TryRestore(out var copy));
            Assert.AreEqual(1,copy.DragonTeeth);
            Assert.IsTrue(copy.Kit.HasScale);
            Assert.IsTrue(copy.Kit.ClaimHex(1,HexPath.Thorn));
            Assert.IsFalse(copy.Kit.ClaimHex(1,HexPath.Edge));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LoadoutInventoryAndWorldRoundTrip(bool council)
        {
            var run=new ChallengeRunState { ServantSummoned=true, DragonTeeth=4, Bones=2, Potions=1,
                SaintSand=10, Scrolls=2, ManaGearBonus=10, MordredRecruited=true,BossDefeated=true };
            var kit=run.Kit;
            kit.Councillor=council;
            kit.Award();
            kit.Equip(1);
            kit.StartInCannon=true;
            kit.ClaimHex(1,HexPath.Thorn);
            kit.ClaimHex(3,HexPath.Gale);
            kit.ClaimHex(5,HexPath.Thorn);
            kit.Hex.Equip(HexPath.Gale);
            Assert.IsTrue(kit.ToggleCouncil(1));
            Assert.IsTrue(kit.ToggleCouncil(4));
            var deck=kit.Deck(run.EffectiveManaCap);
            Assert.IsTrue(deck.TryChangeCount("servant_step",-1,out _));
            Assert.IsTrue(deck.TryChangeCount("master_missile",1,out _));
            string[] cleared={"Intel_2","Intel_3","Mordred","Boss","Combat_1"};
            Assert.IsTrue(store.Save(ExpeditionSave.Capture(run,1,10,cleared,0)));
            var save=store.Load();
            CollectionAssert.AreEquivalent(cleared,save.completed);
            Assert.IsTrue(save.TryRestore(out var copy));
            Assert.AreEqual(2,copy.Scrolls);
            Assert.AreEqual(10,copy.ManaGearBonus);
            Assert.IsTrue(copy.MordredRecruited && copy.BossDefeated);
            Assert.AreEqual(4,copy.DragonTeeth);
            Assert.AreEqual(10,copy.SaintSand);
            Assert.AreEqual(2,copy.Bones);
            Assert.AreEqual(1,copy.Potions);
            Assert.AreEqual(council,copy.Kit.Councillor);
            Assert.IsTrue(copy.Kit.StartInCannon);
            Assert.AreEqual(1,copy.Kit.Equipped);
            Assert.AreEqual(2,copy.Kit.Hex.Rank(HexPath.Thorn));
            Assert.AreEqual(HexPath.Gale,copy.Kit.Hex.Equipped);
            Assert.IsFalse(copy.Kit.Hex.CanClaim(3));
            for(int i=0;i<5;i++) Assert.AreEqual(kit.Chosen(i),copy.Kit.Chosen(i));
            var loaded=copy.Kit.Deck(copy.EffectiveManaCap);
            foreach(var card in deck.Available) Assert.AreEqual(deck.GetCount(card.Id),loaded.GetCount(card.Id));
        }

        [Test]
        public void CorruptPrimaryFallsBackWithoutPoisoningBackup()
        {
            var save=ExpeditionSave.Capture(new ChallengeRunState(),113,0,Array.Empty<string>(),0);
            Assert.IsTrue(store.Save(save));
            save.cell=114;
            Assert.IsTrue(store.Save(save));
            string path=Path.Combine(folder,"expedition.json");
            File.WriteAllText(path,"{");
            var copy=store.Load();
            Assert.IsTrue(store.Recovered);
            Assert.AreEqual(113,copy.cell);
            Assert.IsTrue(store.Save(copy));
            File.WriteAllText(path,"{}");
            Assert.AreEqual(113,store.Load().cell);
            File.WriteAllText(path+".bak","null");
            Assert.IsNull(store.Load());
        }

        [Test]
        public void InvalidCardOrAlreadyClaimedRewardCannotOverwriteGoodSave()
        {
            var run=new ChallengeRunState {ServantSummoned=true};
            run.Kit.ClaimHex(1,HexPath.Heart);
            var save=ExpeditionSave.Capture(run,135,1,new[]{"Combat_1"},0);
            Assert.IsTrue(store.Save(save));
            save.pendingHex=1;
            Assert.IsFalse(store.Save(save));
            save.pendingHex=0;
            save.cards[0].id=null;
            Assert.IsFalse(store.Save(save));
            Assert.IsNotNull(store.Load());
        }
    }
}
