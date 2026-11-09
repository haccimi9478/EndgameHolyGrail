using System;
using System.Collections.Generic;
using HGW.Cards;
using UnityEngine;

namespace HGW.Events
{
    [Serializable]
    public sealed class EventSlotDefinition
    {
        [SerializeField] private string slotId = string.Empty;
        [SerializeField] private List<CardType> allowedTypes = new List<CardType>();
        [SerializeField] private List<string> requiredTags = new List<string>();

        public string SlotId => slotId;
        public IReadOnlyList<CardType> AllowedTypes => allowedTypes;
        public IReadOnlyList<string> RequiredTags => requiredTags;

        public EventSlotDefinition(string id, IEnumerable<CardType> types, IEnumerable<string> tags)
        {
            slotId = id;
            allowedTypes = new List<CardType>(types);
            requiredTags = new List<string>(tags);
        }

        public bool Accepts(CardDefinition card)
        {
            if (!allowedTypes.Contains(card.Type))
            {
                return false;
            }

            foreach (var tag in requiredTags)
            {
                if (!card.HasTag(tag))
                {
                    return false;
                }
            }
            return true;
        }
    }

    [CreateAssetMenu(menuName = "HGW/Event Definition", fileName = "Event_")]
    public sealed class EventDefinition : ScriptableObject
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private int dayMin = 1;
        [SerializeField] private int difficulty;
        [SerializeField] private string successFlag = string.Empty;
        [SerializeField] private string fallbackFlag = string.Empty;
        [SerializeField] private string description = string.Empty;
        [SerializeField] private string checkStat = "magic";
        [SerializeField] private string mapLocation = string.Empty;
        [SerializeField] private Vector2 mapPosition = new Vector2(0.5f, 0.5f);


        [SerializeField] private List<EventSlotDefinition> slots = new List<EventSlotDefinition>();

        public string Id => id;
        public string DisplayName => displayName;
        public int DayMin => dayMin;
        public int Difficulty => difficulty;
        public string SuccessFlag => successFlag;
        public string FallbackFlag => fallbackFlag;
        public string Description => description;
        public string CheckStat => string.IsNullOrEmpty(checkStat) ? "magic" : checkStat;public string MapLocation => mapLocation;
        public Vector2 MapPosition => mapPosition;


        public IReadOnlyList<EventSlotDefinition> Slots => slots;

public void Initialize(
            string stableId,
            string name,
            int minimumDay,
            int checkDifficulty,
            string onSuccess,
            string onFallback,
            IEnumerable<EventSlotDefinition> eventSlots,
            string body = "",
            string stat = "magic",
            string locationName = "",
            Vector2? locationPosition = null)
        {
            id = stableId;
            displayName = name;
            dayMin = minimumDay;
            difficulty = checkDifficulty;
            successFlag = onSuccess;
            fallbackFlag = onFallback;
            slots = new List<EventSlotDefinition>(eventSlots);
            description = body;
            checkStat = string.IsNullOrEmpty(stat) ? "magic" : stat;
            mapLocation = string.IsNullOrEmpty(locationName) ? name : locationName;
            mapPosition = locationPosition ?? new Vector2(0.5f, 0.5f);
        }
    }
}
