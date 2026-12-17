using HGW.Challenge;

namespace HGW.Tactical
{
    public static class SaberBattleFactory
    {
        public static TacticalBattleState Create(
            ChallengeRunState run,
            MapEventState mapEvent)
        {
            if (mapEvent.Type == MapEventType.MordredChallenge)
            {
                return CreateMordredTrial();
            }

            if (mapEvent.Type == MapEventType.Boss)
            {
                return CreateSaberFinal(run);
            }

            return CreateStandardBattle(run, mapEvent.Type == MapEventType.Combat ? IslandCampaign.Find(mapEvent.Id) : null);
        }

        private static TacticalBattleState CreateStandardBattle(ChallengeRunState run, IslandCampaign.Encounter group)
        {
            var battle = new TacticalBattleState(8, BattleScenarioType.Standard);
            battle.AddUnit(new BattleUnitState(
                "master",
                "主角",
                BattleTeam.Ally,
                new GridPosition(1, 3),
                120,
                30,
                3,
                2,
                true));
            battle.AddUnit(new BattleUnitState(
                "servant",
                "英灵",
                BattleTeam.Ally,
                new GridPosition(1, 4),
                160,
                40,
                2,
                2));

            if (group!=null)
            {
                group.Deploy(battle);
                battle.BeginDeployment();
                return battle;
            }

            var phantom = run.Day >= 4;
            battle.AddUnit(new BattleUnitState(
                "enemy_melee",
                phantom ? "幻影剑士" : "敌对使魔",
                BattleTeam.Enemy,
                new GridPosition(6, 3),
                100,
                22,
                1,
                1));
            battle.AddUnit(new BattleUnitState(
                "enemy_ranged",
                phantom ? "幻影弓手" : "哨戒魔兽",
                BattleTeam.Enemy,
                new GridPosition(5, 5),
                80,
                18,
                2,
                1));
            if (phantom)
            {
                battle.AddUnit(new BattleUnitState(
                    "enemy_extra",
                    "幻影枪兵",
                    BattleTeam.Enemy,
                    new GridPosition(6, 1),
                    115,
                    24,
                    2,
                    1));
            }

            battle.BeginDeployment();
            return battle;
        }

        private static TacticalBattleState CreateMordredTrial()
        {
            var battle = new TacticalBattleState(5, BattleScenarioType.MordredTrial);
            battle.AddUnit(new BattleUnitState(
                "master",
                "主角",
                BattleTeam.Ally,
                new GridPosition(1, 3),
                120,
                30,
                3,
                2,
                true));
            battle.AddUnit(new BattleUnitState(
                "servant",
                "英灵",
                BattleTeam.Ally,
                new GridPosition(1, 4),
                160,
                40,
                2,
                2));
            battle.AddUnit(new BattleUnitState(
                "mordred",
                "莫德雷德",
                BattleTeam.Enemy,
                new GridPosition(5, 3),
                150,
                32,
                2,
                2,
                false,
                2,
                true));
            battle.BeginDeployment();
            return battle;
        }

        private static TacticalBattleState CreateSaberFinal(ChallengeRunState run)
        {
            var battle = new TacticalBattleState(8, BattleScenarioType.SaberFinal);
            battle.AddUnit(new BattleUnitState(
                "master",
                "主角",
                BattleTeam.Ally,
                new GridPosition(1, 3),
                140,
                30,
                3,
                2,
                true));
            battle.AddUnit(new BattleUnitState(
                "servant",
                "英灵",
                BattleTeam.Ally,
                new GridPosition(1, 4),
                180,
                42,
                2,
                2));

            if (run.MordredRecruited)
            {
                battle.AddUnit(new BattleUnitState(
                    "mordred_ally",
                    "莫德雷德",
                    BattleTeam.Ally,
                    new GridPosition(1, 5),
                    170,
                    40,
                    2,
                    2));
            }

            battle.AddUnit(new BattleUnitState(
                "arthur",
                "亚瑟王",
                BattleTeam.Enemy,
                new GridPosition(4, 4),
                320,
                36,
                2,
                1,
                false,
                2,
                true));
            battle.AddUnit(new BattleUnitState(
                "gawain",
                "高文",
                BattleTeam.Enemy,
                new GridPosition(5, 3),
                170,
                28,
                2,
                2,
                false,
                1,
                false,
                true, ability:EnemyAbility.Heal));
            battle.AddUnit(new BattleUnitState(
                "lancelot",
                "兰斯洛特",
                BattleTeam.Enemy,
                new GridPosition(5, 5),
                160,
                30,
                2,
                2,
                false,
                1,
                false,
                true, ability:EnemyAbility.Burst));
            battle.AddUnit(new BattleUnitState(
                "agravain",
                "阿格规文",
                BattleTeam.Enemy,
                new GridPosition(3, 5),
                175,
                24,
                2,
                1,
                false,
                1,
                false,
                true, ability:EnemyAbility.Ward));

            battle.AddCover(new GridPosition(3, 1));
            battle.AddCover(new GridPosition(3, 3));
            battle.AddCover(new GridPosition(3, 6));
            battle.AddCover(new GridPosition(3, 7));
            battle.BeginDeployment();
            return battle;
        }
    }
}
