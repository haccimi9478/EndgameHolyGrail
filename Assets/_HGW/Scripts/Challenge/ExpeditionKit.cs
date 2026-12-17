using HGW.Tactical;

namespace HGW.Challenge
{
    public sealed class ExpeditionKit
    {
        public bool HasScale { get; private set; }
        public int Equipped { get; private set; } = -1;
        public int Shield => Equipped == 1 ? 24 : Equipped == 0 ? 12 : 0;
        public bool Councillor { get; set; }
        public int CouncilAttack => Equipped == 1 ? 12 : Equipped == 0 ? 8 : 6;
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
            if (deck != null && deck.BattleManaCap == cap) return deck;
            var next = new SkillLoadoutState(cap, SaberSkillCatalog.All);
            if (deck != null)
                foreach (var card in deck.Available)
                    next.TryChangeCount(card.Id, deck.GetCount(card.Id), out _);
            if (!next.IsValid) next.SetRecommendedLoadout();
            return deck = next;
        }

        public void Apply(TacticalBattleState battle, int cap)
        {
            if (Councillor) battle.ConfigureCouncil(CouncilAttack, StartInCannon);
            else
            {
                var cards = Deck(cap);
                if (!cards.IsValid) cards.SetRecommendedLoadout();
                battle.ConfigureSkillLoadout(cards);
            }
            battle.ConfigureFormation(cap);
            foreach (var ally in battle.Allies)
                if (ally.Id == "servant") ally.AddShield(Shield);
        }
    }
}
