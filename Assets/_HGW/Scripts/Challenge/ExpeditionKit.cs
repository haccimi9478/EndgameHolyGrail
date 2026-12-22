using HGW.Tactical;
using System;
using System.Linq;

namespace HGW.Challenge
{
    public sealed class ExpeditionKit
    {
        public bool HasScale { get; private set; }
        public int Equipped { get; private set; } = -1;
        public int Shield => Equipped == 1 ? 24 : Equipped == 0 ? 12 : 0;
        public bool Councillor { get; set; }
        public int CouncilAttack => Equipped == 1 ? 12 : Equipped == 0 ? 8 : 6;
        public static int SpeedBonus(int index) => index switch { 0 => 15, 1 => 5, _ => 0 };
        public HexProgression Hex { get; } = new HexProgression();
        public int ServantSpeed => BattleSpeed.Queen + SpeedBonus(Equipped) + Hex.Speed;
        public int CouncilPower => Math.Min(CouncilAttack, Hex.Picks>=3 ? 12 : Hex.Picks>=1 ? 8 : 6);
        public int CouncilSlots => Math.Min(4,2+Hex.Picks);
        public static int CouncilRequirement(int slot) => slot switch { 0 or 2=>0, 1=>1, 3=>2, _=>3 };
        int councilMask = 5;
        public int CouncilCount => Enumerable.Range(0,5).Count(Chosen);
        public bool Chosen(int slot) => (councilMask & (1<<slot))!=0;
        public bool ToggleCouncil(int slot)
        {
            if (slot<1 || slot>4 || Hex.Picks<CouncilRequirement(slot) ||
                !Chosen(slot) && CouncilCount>=CouncilSlots) return false;
            councilMask ^= 1<<slot;
            return true;
        }

        public bool ClaimHex(int stage, HexPath path)
        {
            if (!Hex.Choose(stage,path)) return false;
            if (Hex.Picks<=2) councilMask |= 1<<(Hex.Picks==1?1:3);
            return true;
        }

#if UNITY_EDITOR
        public void PrepareTrial(int stage)
        {
            if (stage<2) return;
            Award();
            Equip(1);
            for (int i=1;i<stage && i<IslandCampaign.Tower;i+=2)
                ClaimHex(i,(HexPath)((i/2)%4));
        }
#endif
        public bool StartInCannon { get; set; }
        SkillLoadoutState deck;

        public bool Award()
        {
            if (HasScale) return false;
            HasScale = true;
            return true;
        }

        public void Equip(int index)
        {
            if (index == 0 || index == 1 && HasScale)
                Equipped = Equipped == index ? -1 : index;
        }

        public SkillLoadoutState Deck(int cap)
        {
            int size=Math.Min(SaberSkillCatalog.All.Count,2+Hex.Picks);
            if (deck != null && deck.BattleManaCap == cap && deck.Available.Count==size) return deck;
            var next = new SkillLoadoutState(cap, SaberSkillCatalog.All.Take(size).ToArray(),keepCore:true);
            if (deck != null)
            {
                foreach (var card in deck.Available)
                    next.TryChangeCount(card.Id, deck.GetCount(card.Id), out _);
                foreach (var card in next.Available.Skip(deck.Available.Count))
                    next.TryChangeCount(card.Id,1,out _);
            }
            if (!next.IsValid) next.SetRecommendedLoadout();
            return deck = next;
        }

        public void Apply(TacticalBattleState battle, int cap)
        {
            if (Councillor) battle.ConfigureCouncil(CouncilPower, StartInCannon, councilMask);
            else
            {
                var cards = Deck(cap);
                if (!cards.IsValid) cards.SetRecommendedLoadout();
                battle.ConfigureSkillLoadout(cards);
            }
            battle.ApplyHex(Hex,ServantSpeed);
            battle.ConfigureFormation(cap);
            foreach (var ally in battle.Allies)
                if (ally.Id == "servant")
                {
                    ally.Speed = ServantSpeed;
                    ally.AddShield(Shield);
                }
        }
    }
}
