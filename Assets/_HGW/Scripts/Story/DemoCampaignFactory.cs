using HGW.Cards;
using HGW.Events;
using UnityEngine;

namespace HGW.Story
{
    public static class DemoCampaignFactory
    {
        public static CampaignDefinition CreateVolatileCampaign()
        {
            var master = CreateCard(
                "master_apprentice",
                "见习御主",
                CardType.Character,
                new[] { "Role.Master", "Magic.Barrier", "Investigate" },
                1,
                0,
                1,
                new[] { new StatModifier("magic", 8), new StatModifier("insight", 5) });

            var clueLedger = CreateCard(
                "clue_ledger",
                "残页札记",
                CardType.Intel,
                new[] { "Investigate", "Role.Master" },
                0,
                0,
                1,
                new[] { new StatModifier("magic", 0), new StatModifier("insight", 6) });

            var barrierSigil = CreateCard(
                "barrier_sigil",
                "破界符",
                CardType.Spell,
                new[] { "Magic.Barrier", "Role.Master" },
                0,
                0,
                2,
                new[] { new StatModifier("magic", 4), new StatModifier("insight", 0) });

            var rogueServant = CreateCard(
                "rogue_servant",
                "无主从者",
                CardType.Character,
                new[] { "Role.Servant", "Magic.Barrier" },
                0,
                1,
                2,
                new[] { new StatModifier("magic", 7), new StatModifier("insight", 3) });

            var chapel = CreateEvent(
                "chapel_gate",
                "礼拜堂结界",
                1,
                7,
                "chapel_open",
                "chapel_exposed",
                "礼拜堂外结起七层魔术屏障。卫兵已经注意到你，必须选择一张卡牌处理结界。",
                "magic",
                "圣堂区",
                new Vector2(0.22f, 0.64f),
                new EventSlotDefinition(
                    "barrier",
                    new[] { CardType.Character, CardType.Spell },
                    new[] { "Magic.Barrier" }));

            var clockTower = CreateEvent(
                "clock_tower_girl",
                "钟楼少女",
                2,
                6,
                "clock_truth",
                "clock_erased",
                "少女声称自己记得上一轮。你要从她破碎的记忆中找出能带往终局的真相。",
                "insight",
                "钟楼区",
                new Vector2(0.50f, 0.47f),
                new EventSlotDefinition(
                    "investigation",
                    new[] { CardType.Character, CardType.Intel },
                    new[] { "Investigate" }));

            var grailVigil = CreateEvent(
                "grail_vigil",
                "圣杯守夜",
                3,
                8,
                "grail_sealed",
                "grail_taken",
                "圣杯开始回应愿望。今夜的每一次保留与放弃，都会决定下一轮是否仍然存在。",
                "magic",
                "大圣堂",
                new Vector2(0.79f, 0.68f),
                new EventSlotDefinition(
                    "barrier",
                    new[] { CardType.Character, CardType.Spell },
                    new[] { "Magic.Barrier" }));

            var campaign = ScriptableObject.CreateInstance<CampaignDefinition>();
            campaign.Initialize(
                "终焉圣杯战争・三日垂直切片",
                3,
                new[] { master, clueLedger, barrierSigil, rogueServant },
                new[] { chapel, clockTower, grailVigil });
            return campaign;
        }

        public static CardDefinition CreateCard(
            string id,
            string displayName,
            CardType type,
            string[] tags,
            int masterActionPointCost,
            int servantActionPointCost,
            int manaCost,
            StatModifier[] modifiers)
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.Initialize(
                id,
                displayName,
                type,
                tags,
                masterActionPointCost,
                servantActionPointCost,
                manaCost,
                modifiers);
            return card;
        }

public static EventDefinition CreateEvent(
            string id,
            string displayName,
            int dayMin,
            int difficulty,
            string successFlag,
            string fallbackFlag,
            string description,
            string checkStat,
            string mapLocation,
            Vector2 mapPosition,
            params EventSlotDefinition[] slots)
        {
            var definition = ScriptableObject.CreateInstance<EventDefinition>();
            definition.Initialize(
                id,
                displayName,
                dayMin,
                difficulty,
                successFlag,
                fallbackFlag,
                slots,
                description,
                checkStat,
                mapLocation,
                mapPosition);
            return definition;
        }
    }
}
