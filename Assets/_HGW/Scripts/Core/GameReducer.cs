using System;

namespace HGW.Core
{
    public static class GameReducer
    {
        public static void Apply(GameState state, GameEvent gameEvent)
        {
            switch (gameEvent)
            {
                case DayStartedEvent dayStarted:
                    state.Day = dayStarted.Day;
                    state.MasterActionPoints = dayStarted.MasterActionPoints;
                    state.ServantActionPoints = dayStarted.ServantActionPoints;
                    state.Mana = dayStarted.Mana;
                    break;

                case ResourcesSpentEvent spent:
                    state.MasterActionPoints -= spent.MasterActionPoints;
                    state.ServantActionPoints -= spent.ServantActionPoints;
                    state.Mana -= spent.Mana;
                    break;
                case StoryFlagSetEvent flag:
                    state.Flags.Add(flag.Flag);
                    break;
                case HistoryAppendedEvent history:
                    state.History.Add(history.Entry);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(gameEvent));
            }
        }
    }
}
