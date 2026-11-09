using System;
using System.Collections.Generic;

namespace HGW.Core
{
    [Serializable]
    public sealed class GameState
    {
        public int Day = 1;
        public int MasterActionPoints = 2;
        public int ServantActionPoints = 2;
        public int Mana = 6;
        public int CommandSpells = 3;
        public ulong Seed = 20261108;
        public ulong RngState = 20261108;
        public readonly HashSet<string> Flags = new HashSet<string>();
        public readonly List<string> History = new List<string>();
    }
}
