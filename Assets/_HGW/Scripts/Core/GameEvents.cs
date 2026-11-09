namespace HGW.Core
{
    public abstract class GameEvent { }
    public sealed class DayStartedEvent : GameEvent
    {
        public int Day { get; }
        public int MasterActionPoints { get; }
        public int ServantActionPoints { get; }
        public int Mana { get; }

        public DayStartedEvent(int day, int masterActionPoints, int servantActionPoints, int mana)
        {
            Day = day;
            MasterActionPoints = masterActionPoints;
            ServantActionPoints = servantActionPoints;
            Mana = mana;
        }
    }


    public sealed class ResourcesSpentEvent : GameEvent
    {
        public int MasterActionPoints { get; }
        public int ServantActionPoints { get; }
        public int Mana { get; }

        public ResourcesSpentEvent(int masterActionPoints, int servantActionPoints, int mana)
        {
            MasterActionPoints = masterActionPoints;
            ServantActionPoints = servantActionPoints;
            Mana = mana;
        }
    }

    public sealed class StoryFlagSetEvent : GameEvent
    {
        public string Flag { get; }

        public StoryFlagSetEvent(string flag)
        {
            Flag = flag;
        }
    }

    public sealed class HistoryAppendedEvent : GameEvent
    {
        public string Entry { get; }

        public HistoryAppendedEvent(string entry)
        {
            Entry = entry;
        }
    }
}
