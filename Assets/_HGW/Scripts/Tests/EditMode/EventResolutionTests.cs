using System.Collections.Generic;
using HGW.Cards;
using HGW.Core;
using HGW.Events;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class EventResolutionTests
    {
        [Test]
        public void ValidCardResolvesAndReducerSpendsResources()
        {
            var state = new GameState();
            var card = CreateCard(CardType.Character, new[] { "Role.Master" }, 8);
            var eventDefinition = CreateEvent(CardType.Character, "Role.Master");
            var command = new ResolveEventCommand(eventDefinition, new List<RuntimeCard>
            {
                new RuntimeCard("master#1", card)
            });

            var result = new EventCommandHandler().Handle(command, state);

            Assert.That(result.RuleResult.IsValid, Is.True);
            Assert.That(result.RuleResult.Score, Is.EqualTo(1));
            Assert.That(state.MasterActionPoints, Is.EqualTo(1));
            Assert.That(state.Mana, Is.EqualTo(5));
            Assert.That(state.Flags, Does.Contain("chapel_open"));
        }

        [Test]
        public void InvalidSlotDoesNotSpendResources()
        {
            var state = new GameState();
            var card = CreateCard(CardType.Spell, new[] { "Magic.Barrier" }, 8);
            var eventDefinition = CreateEvent(CardType.Character, "Role.Master");
            var command = new ResolveEventCommand(eventDefinition, new List<RuntimeCard>
            {
                new RuntimeCard("spell#1", card)
            });

            var result = new EventCommandHandler().Handle(command, state);

            Assert.That(result.RuleResult.IsValid, Is.False);
            Assert.That(result.EmittedEvents, Is.Empty);
            Assert.That(state.MasterActionPoints, Is.EqualTo(2));
            Assert.That(state.Mana, Is.EqualTo(6));
            Assert.That(state.History, Is.Empty);
        }

[Test]
        public void ConfiguredInsightEventUsesInsightModifier()
        {
            var state = new GameState();
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.Initialize(
                "clue_ledger",
                "残页札记",
                CardType.Intel,
                new[] { "Investigate" },
                0,
                0,
                1,
                new[] { new StatModifier("magic", 0), new StatModifier("insight", 6) });
            var eventDefinition = ScriptableObject.CreateInstance<EventDefinition>();
            eventDefinition.Initialize(
                "clock_tower_girl",
                "钟楼少女",
                1,
                6,
                "clock_truth",
                "clock_erased",
                new[] { new EventSlotDefinition("investigation", new[] { CardType.Intel }, new[] { "Investigate" }) },
                "测试洞察检定。",
                "insight");

            var result = new EventCommandHandler().Handle(
                new ResolveEventCommand(
                    eventDefinition,
                    new List<RuntimeCard> { new RuntimeCard("clue#1", card) }),
                state);

            Assert.That(result.RuleResult.IsValid, Is.True);
            Assert.That(result.RuleResult.Score, Is.EqualTo(0));
            Assert.That(state.Mana, Is.EqualTo(5));
            Assert.That(state.Flags, Does.Contain("clock_truth"));
        }


        private static CardDefinition CreateCard(CardType type, IEnumerable<string> tags, int magic)
        {
            var card = ScriptableObject.CreateInstance<CardDefinition>();
            card.Initialize(
                "test_card",
                "测试卡",
                type,
                tags,
                1,
                0,
                1,
                new[] { new StatModifier("magic", magic) });
            return card;
        }

        private static EventDefinition CreateEvent(CardType allowedType, string requiredTag)
        {
            var definition = ScriptableObject.CreateInstance<EventDefinition>();
            definition.Initialize(
                "chapel_gate",
                "礼拜堂结界",
                1,
                7,
                "chapel_open",
                "chapel_exposed",
                new[]
                {
                    new EventSlotDefinition("actor", new[] { allowedType }, new[] { requiredTag })
                });
            return definition;
        }
    }
}
