using HGW.Core;

namespace HGW.Events
{
    public sealed class EventResolutionRule : IGameRule<ResolveEventCommand>
    {
        public RuleResult Evaluate(ResolveEventCommand input, GameState state)
        {
            if (input.Event == null)
            {
                return RuleResult.Fail("event.missing", "事件定义不存在。");
            }

            if (state.Day < input.Event.DayMin)
            {
                return RuleResult.Fail("event.too_early", "事件尚未到达触发日期。");
            }

            if (input.Cards.Count != input.Event.Slots.Count)
            {
                return RuleResult.Fail("slot.count", "卡牌数量与事件槽位数量不一致。");
            }

            var masterAp = 0;
            var servantAp = 0;
            var mana = 0;
            var score = 0;

            for (var index = 0; index < input.Cards.Count; index++)
            {
                var card = input.Cards[index];
                if (card?.Definition == null || card.IsExhausted)
                {
                    return RuleResult.Fail("card.invalid", "卡牌不存在或已耗尽。");
                }

                if (!input.Event.Slots[index].Accepts(card.Definition))
                {
                    return RuleResult.Fail("slot.reject", $"卡牌 {card.Definition.DisplayName} 不符合槽位条件。");
                }

                masterAp += card.Definition.MasterActionPointCost;
                servantAp += card.Definition.ServantActionPointCost;
                mana += card.Definition.ManaCost;
                score += card.Definition.GetModifier(input.Event.CheckStat);
            }

            if (state.MasterActionPoints < masterAp || state.ServantActionPoints < servantAp || state.Mana < mana)
            {
                return RuleResult.Fail("resource.insufficient", "行动点或魔力不足。");
            }

            var margin = score - input.Event.Difficulty;
            var message = margin >= 2 ? "优势成功" : margin >= 0 ? "一般成功" : "代价成功或失败";
            return RuleResult.Pass(margin, message);
        }
    }
}
