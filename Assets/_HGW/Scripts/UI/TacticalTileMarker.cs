using UnityEngine;

namespace HGW.ChallengeUI
{
    public sealed class TacticalTileMarker : MonoBehaviour
    {
        public int X { get; private set; }
        public int Y { get; private set; }

        public void Initialize(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}
