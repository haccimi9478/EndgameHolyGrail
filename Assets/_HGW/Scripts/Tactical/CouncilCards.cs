namespace HGW.Tactical
{
    public static class CouncilCards
    {
        // Print numbers correspond to the cells of CouncilPrints, from top left.
        public const int Point = 20;
        static int Damage(int print) => print switch
        {
            1 or 2 or 3 or 5 or 8 or 9 or 10 => Point,
            11 => 2*Point, 13 => 3*Point, _ => 0
        };

        static BattleSkillDefinition Face(int print, string name, string effect, int range, BattleSkillTarget target)
            => new BattleSkillDefinition("council_"+print, name, effect, print.ToString(), 0, range, 0, 1, target, damage:Damage(print));

        static readonly BattleSkillDefinition[] Cards =
        {
            null,
            Face(1, "苍穹之跃", "跃至 3 格内敌人身旁，造成 20 点伤害，击退 1 格。", 3, BattleSkillTarget.Enemy),
            Face(2, "电能震荡", "沿直线发射电球，对首个命中目标及其相邻敌人造成 20 点伤害。", 4, BattleSkillTarget.Enemy),
            Face(3, "雷霆一击", "对相邻敌人造成 20 点伤害，沿攻击方向击退 2 格。", 1, BattleSkillTarget.Enemy),
            Face(4, "加速之门", "设置一道门。友方穿门获得 1 移动力。穿门炮击伤害 +20、射程 +2。", 3, BattleSkillTarget.EmptyTile),
            Face(5, "闪电领域", "对自身周围 1 格内的所有敌人造成 20 点伤害。", 1, BattleSkillTarget.Ally),
            Face(6, "超能电荷", "下一次攻击伤害 +20，并无视目标 20 点减伤。", 0, BattleSkillTarget.Ally),
            Face(7, "海克斯科技电容", "每次变形获得 1 点移动力。本回合移动可穿过敌人，落点必须为空格。", 0, BattleSkillTarget.Ally),
            Face(8, "未来守护者", "对前方直线上的所有单位造成 20 点伤害，击退 2 格。敌我均受影响。", 7, BattleSkillTarget.Enemy),
            Face(9, "墨丘利之锤", "本回合减伤 +20，攻击相邻敌人造成 20 点伤害。下一次炮击无视 20 点减伤。", 1, BattleSkillTarget.Enemy),
            Face(10, "墨丘利之炮", "本次攻击射程 +1，造成 20 点伤害。下一次锤击伤害 +20。", 5, BattleSkillTarget.Enemy),
            Face(11, "未来守护者", "对前方直线上的所有单位造成 40 点伤害，击退 1 格。敌我均受影响。", 7, BattleSkillTarget.Enemy),
            Face(12, "海克斯核心·过载", "炮形态专属技能伤害 +20。炮形态普攻与专属技能每命中一个目标获得 1 点移动力，可叠加。", 0, BattleSkillTarget.Ally),
            Face(13, "墨丘利之怒", "对 3 格内敌人造成 20 点伤害，立即变形并追击 40 点伤害。每场限一次。", 3, BattleSkillTarget.Enemy),
        };
        public static BattleSkillDefinition Get(int print) => Cards[print];
        public static int Print(BattleSkillDefinition card) => card.Id.StartsWith("council_") ? int.Parse(card.IconName) : 0;
        public static bool Transforms(int n) => n is 1 or 2 or 3 or 4 or 9 or 10 or 13;
        public static bool Limited(int n) => n is 8 or 11 or 13;
        public static int[] Active(bool cannon) => cannon ? new[]{2,4,6,10,11} : new[]{1,3,5,9,8};
    }
}
