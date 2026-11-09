using System;
using System.Collections.Generic;
using HGW.Core;

namespace HGW.Turns
{
    public sealed class AdvanceDayCommand : IGameCommand
    {
    }

    public readonly struct AdvanceDayResult
    {
        public bool IsValid { get; }
        public string Message { get; }
        public IReadOnlyList<GameEvent> EmittedEvents { get; }

        public AdvanceDayResult(bool isValid, string message, IReadOnlyList<GameEvent> emittedEvents)
        {
            IsValid = isValid;
            Message = message;
            EmittedEvents = emittedEvents;
        }
    }

    public sealed class AdvanceDayCommandHandler
    {
        public const int DailyMasterActionPoints = 2;
        public const int DailyServantActionPoints = 2;
        public const int DailyManaRestore = 2;
        public const int MaxMana = 10;

        public AdvanceDayResult Handle(AdvanceDayCommand command, GameState state, int closingDay)
        {
            if (state == null)
            {
                return Invalid("游戏状态不存在。");
            }

            if (state.Day >= closingDay)
            {
                return Invalid("本轮已经到达最后一日。");
            }

            var nextDay = state.Day + 1;
            var nextMana = Math.Min(MaxMana, state.Mana + DailyManaRestore);
            var emitted = new List<GameEvent>
            {
                new DayStartedEvent(
                    nextDay,
                    DailyMasterActionPoints,
                    DailyServantActionPoints,
                    nextMana),
                new HistoryAppendedEvent($"Day {nextDay}: 新的一日开始，行动点已恢复。")
            };

            foreach (var gameEvent in emitted)
            {
                GameReducer.Apply(state, gameEvent);
            }

            return new AdvanceDayResult(true, $"第 {nextDay} 日开始。", emitted);
        }

        private static AdvanceDayResult Invalid(string message)
        {
            return new AdvanceDayResult(false, message, Array.Empty<GameEvent>());
        }
    }
}
