using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HGW.Tactical;
using UnityEngine;

namespace HGW.Challenge
{
    // Only stable map state belongs here. The board spends teeth provisionally until victory.
    [Serializable]
    public sealed class ExpeditionSave
    {
        const int Format = 1;
        public int version, cell, region, pendingHex;
        public long savedUtc;
        public string[] completed;
        public bool summoned, councillor, cannon, scale, mordred, boss;
        public int teeth, sand, bones, potions, gear, equippedPath, councilMask;
        public int[] ranks, claimed;
        public Card[] cards;

        [Serializable]
        public struct Card { public string id; public int count; }

        public static ExpeditionSave Capture(ChallengeRunState run, int cell, int region,
            IEnumerable<string> completed, int pendingHex)
        {
            var kit=run.Kit;
            var hex=kit.Hex;
            var deck=kit.Deck(run.EffectiveManaCap);
            return new ExpeditionSave
            {
                version=Format, savedUtc=DateTime.UtcNow.Ticks, cell=cell, region=region,
                pendingHex=pendingHex, completed=completed.ToArray(), summoned=run.ServantSummoned,
                councillor=kit.Councillor, cannon=kit.StartInCannon, scale=kit.HasScale,
                mordred=run.MordredRecruited, boss=run.BossDefeated,
                teeth=run.DragonTeeth, sand=run.SaintSand, bones=run.Bones, potions=run.Potions,
                gear=kit.Equipped, equippedPath=hex.Equipped.HasValue?(int)hex.Equipped.Value:-1,
                councilMask=Enumerable.Range(0,5).Where(kit.Chosen).Sum(i=>1<<i),
                ranks=Enumerable.Range(0,4).Select(i=>hex.Rank((HexPath)i)).ToArray(),
                claimed=Enumerable.Range(1,IslandCampaign.Tower-1).Where(i=>i%2==1 && !hex.CanClaim(i)).ToArray(),
                cards=deck.Available.Select(d=>new Card{id=d.Id,count=deck.GetCount(d.Id)}).ToArray()
            };
        }

        // Rebuild through the same unlock and budget rules as the menus. Never partially
        // mutate a live run when a file is corrupt or belongs to another format.
        public bool TryRestore(out ChallengeRunState restored)
        {
            restored=null;
            if(version!=Format || cell<0 || region<0 || region>IslandCampaign.Tower ||
               savedUtc<=0 || savedUtc>DateTime.MaxValue.Ticks || completed==null ||
               completed.Any(string.IsNullOrWhiteSpace) || completed.Distinct().Count()!=completed.Length ||
               teeth<0 || sand<0 || bones<0 || potions<0 || gear< -1 || gear>1 || gear==1 && !scale ||
               ranks==null || ranks.Length!=4 || ranks.Any(r=>r<0 || r>HexProgression.MaxRank) ||
               claimed==null || claimed.Length!=ranks.Sum() || cards==null ||
               councilMask<1 || councilMask>31 || (councilMask&1)==0) return false;

            var run=new ChallengeRunState {
                ServantSummoned=summoned, DragonTeeth=teeth, SaintSand=sand, Bones=bones, Potions=potions,
                MordredRecruited=mordred,BossDefeated=boss
            };
            run.Scrolls=Enumerable.Range(1,3).Count(i=>completed.Contains("Intel_"+i));
            run.ManaGearBonus=run.Scrolls*5;
            if(mordred && run.Scrolls<2 || boss!=completed.Contains("Boss") ||
               mordred!=completed.Contains("Mordred")) return false;

            var kit=run.Kit;
            kit.Councillor=councillor;
            kit.StartInCannon=cannon;
            if(scale) kit.Award();
            if(gear>=0) kit.Equip(gear);
            int next=0;
            for(int i=0;i<ranks.Length;i++)
                for(int n=0;n<ranks[i];n++)
                    if(!kit.ClaimHex(claimed[next++],(HexPath)i)) return false;
            if(pendingHex!=0 && !kit.Hex.CanClaim(pendingHex)) return false;
            if(next==0 ? equippedPath!=-1 : !kit.Hex.Equip((HexPath)equippedPath)) return false;

            // Remove defaults before equipping replacements so a full loadout can round-trip.
            for(int pass=0;pass<2;pass++)
                for(int i=1;i<5;i++)
                    if(kit.Chosen(i)==(pass==0) && kit.Chosen(i)!=((councilMask & (1<<i))!=0)
                        && !kit.ToggleCouncil(i)) return false;
            var deck=kit.Deck(run.EffectiveManaCap);
            if(cards.Length!=deck.Available.Count || cards.Any(c=>string.IsNullOrEmpty(c.id) || c.count<0) ||
                cards.Select(c=>c.id).Distinct().Count()!=cards.Length)
                return false;
            foreach(var card in cards.OrderBy(c=>c.count-deck.GetCount(c.id)))
            {
                var def=deck.Available.FirstOrDefault(d=>d.Id==card.id);
                if(def==null || card.count<0 || card.count>def.MaxCopies) return false;
                int delta=card.count-deck.GetCount(card.id);
                if(delta!=0 && !deck.TryChangeCount(card.id,delta,out _)) return false;
            }
            if(!deck.IsValid) return false;
            restored=run;
            return true;
        }
    }

    public sealed class ExpeditionStore
    {
        readonly string file;
        public ExpeditionStore(string folder) { file=Path.Combine(folder,"expedition.json"); }
        public bool HasFiles => File.Exists(file) || File.Exists(file+".bak");
        public bool Recovered { get; private set; }
        public static ExpeditionStore Local => new ExpeditionStore(Application.isEditor
            ? Path.Combine(Application.persistentDataPath,"Editor") : Application.persistentDataPath);

        static ExpeditionSave Read(string path)
        {
            try
            {
                if(!File.Exists(path) || new FileInfo(path).Length>1024*1024) return null;
                var data=JsonUtility.FromJson<ExpeditionSave>(File.ReadAllText(path));
                return data!=null && data.TryRestore(out _) ? data : null;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { return null; }
        }

        public ExpeditionSave Load()
        {
            var data=Read(file);
            Recovered=false;
            if(data!=null) return data;
            data=Read(file+".bak");
            Recovered=data!=null;
            return data;
        }

        public bool Save(ExpeditionSave data)
        {
            if(data==null || !data.TryRestore(out _)) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string temp=file+".tmp";
                File.WriteAllText(temp,JsonUtility.ToJson(data));
                if(File.Exists(file))
                    File.Replace(temp,file,Recovered?null:file+".bak");
                else File.Move(temp,file);
                Recovered=false;
                return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning("无法写入远征存档。"+e.Message);
                return false;
            }
        }
    }
}
