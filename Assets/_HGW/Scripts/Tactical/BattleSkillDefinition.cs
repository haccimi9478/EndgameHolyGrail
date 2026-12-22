using System;
using System.Collections.Generic;

namespace HGW.Tactical
{
    public enum BattleSkillTarget
    {
        Enemy,
        Ally,
        EmptyTile
    }

    [Serializable]
    public sealed class BattleSkillDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string IconName { get; }
        public int ManaCost { get; }
        public int Range { get; }
        public int CooldownRounds { get; }
        public int Damage { get; }
        public int ShieldAmount { get; }
        public int MoveDistance { get; }
        public int MaxCopies { get; }
        public bool IsNoblePhantasm { get; }
        public BattleSkillTarget Target { get; }
        public string OwnerId { get; }

        public BattleSkillDefinition(
            string id,
            string displayName,
            string description,
            string iconName,
            int manaCost,
            int range,
            int cooldownRounds,
            int maxCopies,
            BattleSkillTarget target,
            int damage = 0,
            int shieldAmount = 0,
            int moveDistance = 0,
            bool isNoblePhantasm = false,
            string ownerId = "servant")
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            IconName = iconName;
            ManaCost = manaCost;
            Range = range;
            CooldownRounds = cooldownRounds;
            MaxCopies = maxCopies;
            Target = target;
            Damage = damage;
            ShieldAmount = shieldAmount;
            MoveDistance = moveDistance;
            IsNoblePhantasm = isNoblePhantasm;
            OwnerId = string.IsNullOrEmpty(ownerId) ? "servant" : ownerId;
        }
    }

    public sealed class BattleSkillStack
    {
        public BattleSkillDefinition Definition { get; }
        public int CardCount { get; }
        public int UsesRemaining { get; private set; }
        public int CooldownRemaining { get; private set; }

        public bool IsReady => UsesRemaining > 0 && CooldownRemaining <= 0;

        public BattleSkillStack(BattleSkillDefinition definition, int cardCount)
        {
            Definition = definition;
            CardCount = Math.Max(0, cardCount);
            UsesRemaining = CardCount;
        }

        public void Consume()
        {
            UsesRemaining = Math.Max(0, UsesRemaining - 1);
            CooldownRemaining = Math.Max(0, Definition.CooldownRounds);
        }

        public void TickCooldown()
        {
            CooldownRemaining = Math.Max(0, CooldownRemaining - 1);
        }
    }

    public sealed class SkillLoadoutState
    {
        private readonly Dictionary<string, int> cardCounts =
            new Dictionary<string, int>(StringComparer.Ordinal);

        public IReadOnlyList<BattleSkillDefinition> Available { get; }
        readonly bool keepCore;
        public int BattleManaCap { get; }
        public int ManaBudget => Math.Max(1, BattleManaCap * 3 / 2);
        public int ConfiguredCost { get; private set; }
        public int TotalCards { get; private set; }
        public bool IsValid => TotalCards > 0 && ConfiguredCost <= ManaBudget;

        public SkillLoadoutState(
            int battleManaCap,
            IReadOnlyList<BattleSkillDefinition> available, bool keepCore=false)
        {
            BattleManaCap = Math.Max(1, battleManaCap);
            Available = available ?? Array.Empty<BattleSkillDefinition>();
            this.keepCore=keepCore;
        }

        public int GetCount(string skillId)
        {
            return cardCounts.TryGetValue(skillId, out var count) ? count : 0;
        }

        public bool TryChangeCount(string skillId, int delta, out string reason)
        {
            reason = string.Empty;
            var definition = FindDefinition(skillId);
            if (definition == null)
            {
                reason = "技能不存在。";
                return false;
            }

            var current = GetCount(skillId);
            if (keepCore && (skillId=="master_missile" || skillId=="servant_burst") && current+delta<1)
            {
                reason="核心技能至少保留一张。";
                return false;
            }
            var next = Math.Max(0, Math.Min(definition.MaxCopies, current + delta));
            if (next == current)
            {
                return false;
            }

            var nextCost = ConfiguredCost + (next - current) * definition.ManaCost;
            if (nextCost > ManaBudget)
            {
                reason = "配置总魔力超过战中魔力上限的 1.5 倍。";
                return false;
            }

            cardCounts[skillId] = next;
            ConfiguredCost = nextCost;
            TotalCards += next - current;
            return true;
        }

        public void SetRecommendedLoadout()
        {
            cardCounts.Clear();
            ConfiguredCost = 0;
            TotalCards = 0;
            for (var index = 0; index < Available.Count; index++)
            {
                var definition = Available[index];
                TryChangeCount(definition.Id, 1, out _);
            }
            TryChangeCount("servant_burst",1,out _);
        }

        public List<BattleSkillStack> BuildStacks()
        {
            var stacks = new List<BattleSkillStack>();
            for (var index = 0; index < Available.Count; index++)
            {
                var definition = Available[index];
                var count = GetCount(definition.Id);
                if (count > 0)
                {
                    stacks.Add(new BattleSkillStack(definition, count));
                }
            }
            return stacks;
        }

        private BattleSkillDefinition FindDefinition(string skillId)
        {
            for (var index = 0; index < Available.Count; index++)
            {
                if (string.Equals(Available[index].Id, skillId, StringComparison.Ordinal))
                {
                    return Available[index];
                }
            }
            return null;
        }
    }

    public static class SaberSkillCatalog
    {
        public static readonly BattleSkillDefinition Missile = new BattleSkillDefinition(
                "master_missile",
                "魔法飞弹",
                "对四格内敌人造成 26 点伤害。小技能冷却两回合。",
                "ui_icon_mana",
                12,
                4,
                2,
                3,
                BattleSkillTarget.Enemy,
                damage: 26,
                ownerId: "master");

        private static readonly BattleSkillDefinition[] Skills =
        {
            Missile,
            new BattleSkillDefinition(
                "servant_burst",
                "魔力放出",
                "对两格内敌人造成 42 点伤害，剑士获得 16 点护盾。冷却两次行动。",
                "ui_icon_sword",
                18,
                2,
                2,
                3,
                BattleSkillTarget.Enemy,
                damage: 42),
            new BattleSkillDefinition(
                "servant_step",
                "灵子步",
                "指定英灵移动至两格内空格，不消耗普通移动次数。",
                "ui_icon_staff",
                14,
                2,
                2,
                2,
                BattleSkillTarget.EmptyTile,
                moveDistance: 2),
            new BattleSkillDefinition(
                "servant_guard",
                "守护壁垒",
                "为两格内友军提供 24 点护盾。小技能冷却两回合。",
                "ui_icon_shield",
                16,
                2,
                2,
                2,
                BattleSkillTarget.Ally,
                shieldAmount: 24),
            new BattleSkillDefinition(
                "saber_excalibur",
                "誓约胜利之剑",
                "宝具。消耗 38 点魔力与 100 点宝具能量，对五格内敌人造成 120 点伤害。",
                "ui_icon_boss",
                38,
                5,
                4,
                1,
                BattleSkillTarget.Enemy,
                damage: 120,
                isNoblePhantasm: true)
        };

        public static IReadOnlyList<BattleSkillDefinition> All => Skills;
    }
}
