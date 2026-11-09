using System;

namespace HGW.Cards
{
    [Serializable]
    public sealed class RuntimeCard
    {
        public string InstanceId { get; }
        public CardDefinition Definition { get; }
        public int RemainingCharges { get; private set; }

        public RuntimeCard(string instanceId, CardDefinition definition, int remainingCharges = -1)
        {
            InstanceId = instanceId;
            Definition = definition;
            RemainingCharges = remainingCharges;
        }

        public bool IsExhausted => RemainingCharges == 0;

        public void ConsumeCharge()
        {
            if (RemainingCharges > 0)
            {
                RemainingCharges--;
            }
        }
    }
}
