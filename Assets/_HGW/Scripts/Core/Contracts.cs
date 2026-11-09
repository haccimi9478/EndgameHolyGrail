using HGW.Cards;
using HGW.Events;

namespace HGW.Core
{
    public interface IGameCommand { }

    public interface IGameRule<in T>
    {
        RuleResult Evaluate(T input, GameState state);
    }

    public interface IContentRepository
    {
        CardDefinition GetCard(string id);
        EventDefinition GetEvent(string id);
    }

}
