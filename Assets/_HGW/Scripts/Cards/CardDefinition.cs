using System;
using System.Collections.Generic;
using UnityEngine;

namespace HGW.Cards
{
    public enum CardType
    {
        Character,
        Spell,
        Item,
        Intel,
        Relic,
        Fate
    }

    [Serializable]
    public struct StatModifier
    {
        public string Stat;
        public int Value;

        public StatModifier(string stat, int value)
        {
            Stat = stat;
            Value = value;
        }
    }

    [CreateAssetMenu(menuName = "HGW/Card Definition", fileName = "Card_")]
    public sealed class CardDefinition : ScriptableObject
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private int version = 1;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private CardType type;
        [SerializeField] private List<string> tags = new List<string>();
        [SerializeField] private int masterActionPointCost;
        [SerializeField] private int servantActionPointCost;
        [SerializeField] private int manaCost;
        [SerializeField] private List<StatModifier> modifiers = new List<StatModifier>();

        public string Id => id;
        public int Version => version;
        public string DisplayName => displayName;
        public CardType Type => type;
        public IReadOnlyList<string> Tags => tags;
        public int MasterActionPointCost => masterActionPointCost;
        public int ServantActionPointCost => servantActionPointCost;
        public int ManaCost => manaCost;
        public IReadOnlyList<StatModifier> Modifiers => modifiers;

        public bool HasTag(string value) => tags.Contains(value);

        public int GetModifier(string stat)
        {
            var total = 0;
            foreach (var modifier in modifiers)
            {
                if (string.Equals(modifier.Stat, stat, StringComparison.OrdinalIgnoreCase))
                {
                    total += modifier.Value;
                }
            }
            return total;
        }

        public void Initialize(
            string stableId,
            string name,
            CardType cardType,
            IEnumerable<string> cardTags,
            int masterAp,
            int servantAp,
            int mana,
            IEnumerable<StatModifier> statModifiers)
        {
            id = stableId;
            displayName = name;
            type = cardType;
            tags = new List<string>(cardTags);
            masterActionPointCost = masterAp;
            servantActionPointCost = servantAp;
            manaCost = mana;
            modifiers = new List<StatModifier>(statModifiers);
        }

        private void OnValidate()
        {
            id = id.Trim();
            displayName = displayName.Trim();
            masterActionPointCost = Mathf.Max(0, masterActionPointCost);
            servantActionPointCost = Mathf.Max(0, servantActionPointCost);
            manaCost = Mathf.Max(0, manaCost);
        }
    }
}
