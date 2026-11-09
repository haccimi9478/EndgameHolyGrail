using System;
using System.Collections.Generic;
using HGW.Cards;
using HGW.Events;
using UnityEngine;

namespace HGW.Story
{
    [CreateAssetMenu(menuName = "HGW/Campaign Definition", fileName = "Campaign_")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        [SerializeField] private string title = "终焉圣杯战争";
        [SerializeField] private int closingDay = 3;
        [SerializeField] private CardDefinition[] startingCards = Array.Empty<CardDefinition>();
        [SerializeField] private EventDefinition[] eventSequence = Array.Empty<EventDefinition>();

        public string Title => title;
        public int ClosingDay => closingDay;
        public IReadOnlyList<CardDefinition> StartingCards => startingCards;
        public IReadOnlyList<EventDefinition> EventSequence => eventSequence;

        public void Initialize(
            string campaignTitle,
            int finalDay,
            IEnumerable<CardDefinition> cards,
            IEnumerable<EventDefinition> events)
        {
            title = campaignTitle;
            closingDay = Mathf.Max(1, finalDay);
            startingCards = new List<CardDefinition>(cards).ToArray();
            eventSequence = new List<EventDefinition>(events).ToArray();
        }

        private void OnValidate()
        {
            closingDay = Mathf.Max(1, closingDay);
        }
    }
}
