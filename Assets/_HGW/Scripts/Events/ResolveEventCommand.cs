using System.Collections.Generic;
using HGW.Cards;
using HGW.Core;

namespace HGW.Events
{
    public sealed class ResolveEventCommand : IGameCommand
    {
        public EventDefinition Event { get; }
        public IReadOnlyList<RuntimeCard> Cards { get; }

        public ResolveEventCommand(EventDefinition eventDefinition, IReadOnlyList<RuntimeCard> cards)
        {
            Event = eventDefinition;
            Cards = cards;
        }
    }
}
