using System;
using System.Collections.Generic;
using UnityEngine;

namespace HGW.Challenge
{
    public enum ServantClass
    {
        Saber,
        Archer,
        Lancer,
        Rider,
        Caster,
        Assassin
    }

    public enum ChallengePhase
    {
        Setup,
        Planning,
        Battle,
        Completed
    }

    public enum MapEventType
    {
        Combat,
        Intel,
        Special,
        Church,
        MordredChallenge,
        Boss
    }

    public enum ActorRole
    {
        Master,
        Servant
    }

    [Serializable]
    public sealed class MapEventState
    {
        public string Id { get; }
        public MapEventType Type { get; }
        public string Title { get; }
        public string Description { get; }
        public Vector2 MapPosition { get; }
        public Tactical.IslandCampaign.Encounter Encounter { get; }
        public bool IsUsed { get; private set; }

        public MapEventState(
            string id,
            MapEventType type,
            string title,
            string description,
            Vector2 mapPosition,
            Tactical.IslandCampaign.Encounter encounter = null)
        {
            Id = id;
            Type = type;
            Title = title;
            Description = description;
            MapPosition = mapPosition;
            Encounter = encounter;
        }

        public void MarkUsed()
        {
            IsUsed = true;
        }
    }

    [Serializable]
    public sealed class PlannedAction
    {
        public ActorRole Actor { get; }
        public int Slot { get; }
        public string EventId { get; }

        public PlannedAction(ActorRole actor, int slot, string eventId)
        {
            Actor = actor;
            Slot = slot;
            EventId = eventId;
        }
    }

    public sealed class ChallengeRunState
    {
        public const int BaseManaCap = 100;
        public const int BattleManaCost = 10;
        public const int NonCombatManaRestore = 10;
        public const int DailyActionSlots = 5;
        public const int FinalDay = 6;
        public const int MaxMordredClues = 2;

        private readonly List<MapEventState> dayEvents = new List<MapEventState>();
        private readonly List<PlannedAction> plan = new List<PlannedAction>();
        private readonly bool[,] spentSlots = new bool[2, DailyActionSlots];

        public int Day { get; private set; } = 1;
        public ChallengePhase Phase { get; set; } = ChallengePhase.Setup;
        public ServantClass BossClass { get; set; } = ServantClass.Saber;
        public int RelicChoice { get; set; } = -1;
        public int SummonSite { get; set; } = -1;
        public bool ServantSummoned { get; set; }
        public int ManaPenalty { get; private set; }
        public int ManaGearBonus { get; set; }
        public int HeavyInjuryDays { get; private set; }
        public int SaintSand { get; set; }
        public int DragonTeeth { get; set; }
        public ExpeditionKit Kit { get; } = new ExpeditionKit();
        public int Scrolls { get; set; }
        public int Bones { get; set; }
        public int Potions { get; set; }
        public int MordredClues { get; private set; }
        public bool MordredUnlocked { get; private set; }
        public bool MordredRecruited { get; set; }
        public bool BossDefeated { get; set; }
        public int ChurchPotionsRemaining { get; private set; } = 3;
        public bool ChurchManaCharmAvailable { get; private set; } = true;

        public bool TryBuyChurchPotion(out string reason)
        {
            if (ChurchPotionsRemaining <= 0) { reason = "治疗药剂已售罄。"; return false; }
            if (SaintSand < 15) { reason = "圣砂不足，需要 15 圣砂。"; return false; }
            SaintSand -= 15;
            ChurchPotionsRemaining--;
            Potions++;
            reason = "获得治疗药剂。";
            return true;
        }

        public bool TryBuyChurchManaCharm(out string reason)
        {
            if (!ChurchManaCharmAvailable) { reason = "魔力护符已售罄。"; return false; }
            if (SaintSand < 30) { reason = "圣砂不足，需要 30 圣砂。"; return false; }
            SaintSand -= 30;
            ChurchManaCharmAvailable = false;
            ManaGearBonus += 20;
            reason = "获得魔力护符，魔力上限提高 20。";
            return true;
        }

        public IReadOnlyList<MapEventState> DayEvents => dayEvents;
        public IReadOnlyList<PlannedAction> Plan => plan;
        public bool IsHeavyInjured => HeavyInjuryDays > 0;

        public int RawManaCap => Math.Max(0, BaseManaCap + ManaGearBonus - ManaPenalty);

        public int EffectiveManaCap =>
            IsHeavyInjured ? Mathf.FloorToInt(RawManaCap * 0.5f) : RawManaCap;

        public int EffectiveActionSlots(ActorRole actor)
        {
            return actor == ActorRole.Master && IsHeavyInjured ? 4 : DailyActionSlots;
        }

        public void BeginDay(IEnumerable<MapEventState> events)
        {
            dayEvents.Clear();
            dayEvents.AddRange(events);
            plan.Clear();
            Array.Clear(spentSlots, 0, spentSlots.Length);
            Phase = ChallengePhase.Planning;
        }

        public MapEventState FindEvent(string eventId)
        {
            for (var index = 0; index < dayEvents.Count; index++)
            {
                if (string.Equals(dayEvents[index].Id, eventId, StringComparison.Ordinal))
                {
                    return dayEvents[index];
                }
            }
            return null;
        }

        public bool AddDayEvent(MapEventState mapEvent)
        {
            if (mapEvent == null || FindEvent(mapEvent.Id) != null)
            {
                return false;
            }

            dayEvents.Add(mapEvent);
            return true;
        }

        public bool TryAssign(ActorRole actor, int slot, string eventId, out string reason)
        {
            reason = string.Empty;
            if (Phase != ChallengePhase.Planning)
            {
                reason = "当前不在行动规划阶段。";
                return false;
            }

            if (slot < 1 || slot > EffectiveActionSlots(actor))
            {
                reason = "行动序号超出当前角色的可用次数。";
                return false;
            }

            if (IsSlotSpent(actor, slot))
            {
                reason = "该行动槽今天已经使用。";
                return false;
            }

            var mapEvent = FindEvent(eventId);
            if (mapEvent == null)
            {
                reason = "事件不存在。";
                return false;
            }

            if (mapEvent.IsUsed)
            {
                reason = "事件已经被处理。";
                return false;
            }

            if (HasActorEvent(actor, eventId, out _))
            {
                reason = "该角色已经安排了这一事件。";
                return false;
            }

            var otherActor = actor == ActorRole.Master ? ActorRole.Servant : ActorRole.Master;
            if (HasActorEvent(otherActor, eventId, out var otherAction) && otherAction.Slot != slot)
            {
                reason = "同一事件只能安排在同一序号作为联合行动。";
                return false;
            }

            if (HasSlot(actor, slot, out var existing))
            {
                plan.Remove(existing);
            }

            plan.Add(new PlannedAction(actor, slot, eventId));
            return true;
        }

        public bool TryClearSlot(ActorRole actor, int slot)
        {
            if (!HasSlot(actor, slot, out var action))
            {
                return false;
            }
            plan.Remove(action);
            return true;
        }

        public void ClearResolvedAction(int slot, string eventId)
        {
            for (var index = plan.Count - 1; index >= 0; index--)
            {
                if (plan[index].Slot == slot && string.Equals(plan[index].EventId, eventId, StringComparison.Ordinal))
                {
                    spentSlots[(int)plan[index].Actor, slot - 1] = true;
                    plan.RemoveAt(index);
                }
            }
        }

        public bool IsSlotSpent(ActorRole actor, int slot)
        {
            return slot >= 1 && slot <= DailyActionSlots && spentSlots[(int)actor, slot - 1];
        }

        public bool HasSlot(ActorRole actor, int slot, out PlannedAction action)
        {
            for (var index = 0; index < plan.Count; index++)
            {
                if (plan[index].Actor == actor && plan[index].Slot == slot)
                {
                    action = plan[index];
                    return true;
                }
            }
            action = null;
            return false;
        }

        public bool IsJointAction(int slot, string eventId)
        {
            var master = false;
            var servant = false;
            for (var index = 0; index < plan.Count; index++)
            {
                var action = plan[index];
                if (action.Slot != slot || !string.Equals(action.EventId, eventId, StringComparison.Ordinal))
                {
                    continue;
                }
                master |= action.Actor == ActorRole.Master;
                servant |= action.Actor == ActorRole.Servant;
            }
            return master && servant;
        }

        public void ResolveEvent(string eventId, bool success, bool protagonistKnockedOut = false)
        {
            var mapEvent = FindEvent(eventId);
            if (mapEvent == null || mapEvent.IsUsed)
            {
                return;
            }

            mapEvent.MarkUsed();
            if (mapEvent.Type == MapEventType.Combat)
            {
                ManaPenalty = Math.Min(BaseManaCap, ManaPenalty + BattleManaCost);
                if (!success && protagonistKnockedOut)
                {
                    ApplyHeavyInjury();
                }
            }
            else if (mapEvent.Type == MapEventType.Intel ||
                     mapEvent.Type == MapEventType.Special ||
                     mapEvent.Type == MapEventType.Church)
            {
                ManaPenalty = Math.Max(0, ManaPenalty - NonCombatManaRestore);
            }
        }

        public void ApplyHeavyInjury()
        {
            HeavyInjuryDays = 2;
        }

        public bool UsePotionToHeal()
        {
            if (!IsHeavyInjured || Potions <= 0)
            {
                return false;
            }
            Potions--;
            HeavyInjuryDays = 0;
            return true;
        }

        public bool DiscoverMordredClue(int successfulIntelCount, float randomRoll)
        {
            if (MordredClues >= MaxMordredClues)
            {
                return false;
            }

            if (successfulIntelCount < 3 && randomRoll >= 0.5f)
            {
                return false;
            }

            MordredClues++;
            MordredUnlocked = MordredClues >= MaxMordredClues;
            return true;
        }

        public bool EndDay()
        {
            if (Day >= FinalDay)
            {
                return false;
            }

            plan.Clear();
            if (HeavyInjuryDays > 0)
            {
                HeavyInjuryDays--;
            }
            Day++;
            return true;
        }

        public bool HasActorEvent(ActorRole actor, string eventId, out PlannedAction action)
        {
            for (var index = 0; index < plan.Count; index++)
            {
                if (plan[index].Actor == actor &&
                    string.Equals(plan[index].EventId, eventId, StringComparison.Ordinal))
                {
                    action = plan[index];
                    return true;
                }
            }
            action = null;
            return false;
        }
    }
}
