using System.Collections.Generic;
using HGW.Core;
using UnityEngine;

namespace HGW.Challenge
{
    public static class ChallengeContentFactory
    {
        private static readonly Vector2[] MapPositions =
        {
            new Vector2(0.08f, 0.76f),
            new Vector2(0.22f, 0.84f),
            new Vector2(0.38f, 0.79f),
            new Vector2(0.54f, 0.72f),
            new Vector2(0.06f, 0.54f),
            new Vector2(0.27f, 0.57f),
            new Vector2(0.48f, 0.57f),
            new Vector2(0.14f, 0.34f),
            new Vector2(0.35f, 0.38f),
            new Vector2(0.55f, 0.31f)
        };

        public static ChallengeRunState CreateSaberRun()
        {
            return new ChallengeRunState
            {
                Phase = ChallengePhase.Setup,
                BossClass = ServantClass.Saber
            };
        }

        public static List<MapEventState> CreateSaberDayEvents(
            ChallengeRunState run,
            SeededRandomSource random)
        {
            if (run.Day >= ChallengeRunState.FinalDay)
            {
                return new List<MapEventState> { CreateBossEvent() };
            }

            var events = CreateDailyEvents(run.Day, random);
            if (run.MordredUnlocked && !run.MordredRecruited)
            {
                events.Add(CreateMordredChallenge());
            }
            return events;
        }

        public static List<MapEventState> CreateDailyEvents(
            int day,
            SeededRandomSource random)
        {
            var events = new List<MapEventState>(10);
            var isPhantomDay = day >= 4 && day <= 5;

            for (var index = 0; index < 5; index++)
            {
                var combatTitle = isPhantomDay
                    ? $"幻影讨伐 {index + 1}"
                    : $"街区肃清 {index + 1}";
                events.Add(new MapEventState(
                    $"d{day}_combat_{index + 1}",
                    MapEventType.Combat,
                    combatTitle,
                    isPhantomDay
                        ? "幻影骑士在废墟中重组。胜利后获得圣砂，并有机会取得战斗礼装。"
                        : "敌对使魔封锁了街区。胜利后获得召唤材料与圣砂。",
                    MapPositions[events.Count]));
            }

            var intelNames = new[] { "失踪的侍从", "钟楼密谈", "被篡改的名册" };
            for (var index = 0; index < 3; index++)
            {
                events.Add(new MapEventState(
                    $"d{day}_intel_{index + 1}",
                    MapEventType.Intel,
                    intelNames[index],
                    "调查圆桌骑士的异常动向。成功后可能获得“骑士的不忠”线索。",
                    MapPositions[events.Count]));
            }

            events.Add(new MapEventState(
                $"d{day}_church",
                MapEventType.Church,
                "灰烬教会",
                "消耗一次行动进入教会，可用圣砂购买治疗药剂或魔力护符；库存本轮不会刷新。",
                MapPositions[events.Count]));

            events.Add(new MapEventState(
                $"d{day}_special_{random.NextInt(1, 4)}",
                MapEventType.Special,
                "不稳定的异象",
                "一次随机遭遇，可能获得治疗道具、稀有奕子、契约或伏击。",
                MapPositions[events.Count]));

            return events;
        }

        public static MapEventState CreateMordredChallenge()
        {
            return new MapEventState(
                "mordred_trial",
                MapEventType.MordredChallenge,
                "骑士的不忠",
                "莫德雷德独自守在钟楼。坚持五回合或击破她的一条生命条即可招募。",
                new Vector2(0.50f, 0.50f));
        }

        public static MapEventState CreateBossEvent()
        {
            return new MapEventState(
                "saber_boss",
                MapEventType.Boss,
                "王座上的亚瑟",
                "在八回合内击杀亚瑟王。两格半径内的圆桌骑士会提供叠加减伤。",
                new Vector2(0.50f, 0.50f));
        }
    }
}
