using System.Collections.Generic;
using HGW.Core;

namespace HGW.Events
{
    public sealed class EventCommandHandler
    {
        private readonly EventResolutionRule rule = new EventResolutionRule();

        public CommandResult Handle(ResolveEventCommand command, GameState state)
        {
            var validation = rule.Evaluate(command, state);
            if (!validation.IsValid)
            {
                return new CommandResult(validation, new List<GameEvent>());
            }

            var masterAp = 0;
            var servantAp = 0;
            var mana = 0;
            foreach (var card in command.Cards)
            {
                masterAp += card.Definition.MasterActionPointCost;
                servantAp += card.Definition.ServantActionPointCost;
                mana += card.Definition.ManaCost;
            }

            var resultFlag = validation.Score >= 0 ? command.Event.SuccessFlag : command.Event.FallbackFlag;
            var emitted = new List<GameEvent>
            {
                new ResourcesSpentEvent(masterAp, servantAp, mana),
                new StoryFlagSetEvent(resultFlag),
                new HistoryAppendedEvent($"Day {state.Day}: {command.Event.Id} -> {validation.Message} ({validation.Score:+#;-#;0})")
            };

            foreach (var gameEvent in emitted)
            {
                GameReducer.Apply(state, gameEvent);
            }

            foreach (var card in command.Cards)
            {
                card.ConsumeCharge();
            }

            return new CommandResult(validation, emitted);
        }
    }

    public readonly struct CommandResult
    {
        public RuleResult RuleResult { get; }
        public IReadOnlyList<GameEvent> EmittedEvents { get; }

        public CommandResult(RuleResult ruleResult, IReadOnlyList<GameEvent> emittedEvents)
        {
            RuleResult = ruleResult;
            EmittedEvents = emittedEvents;
        }
    }
}
