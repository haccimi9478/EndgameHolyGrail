using UnityEngine;

namespace HGW.UI
{
    public sealed class WorldEventMarker : MonoBehaviour
    {
        public int EventIndex { get; private set; }

        public void Initialize(int eventIndex)
        {
            EventIndex = eventIndex;
        }
    }
}
