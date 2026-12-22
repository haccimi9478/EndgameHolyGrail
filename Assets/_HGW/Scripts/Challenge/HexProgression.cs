using HGW.Tactical;

namespace HGW.Challenge
{
    public enum HexPath { Gale, Edge, Heart, Thorn }

    // Each expedition owns its choices. Battle stacks are created anew for every encounter.
    public sealed class HexProgression
    {
        public const int MaxRank = 3;
        readonly int[] ranks = new int[4];
        int cleared;
        public int Picks { get; private set; }
        public HexPath? Equipped { get; private set; }
        public int Rank(HexPath path) => ranks[(int)path];
        public int Speed => Rank(HexPath.Gale)*10;
        public int Attack => Rank(HexPath.Edge)*10;
        public int Health => Rank(HexPath.Heart)*36;
        public int KingHealth => Rank(HexPath.Heart)*16;
        public int Reduction => Rank(HexPath.Thorn)*3;
        public int Retaliation => Rank(HexPath.Thorn)*10;

        public bool CanClaim(int stage) => stage>0 && stage<IslandCampaign.Tower &&
            stage%2==1 && (cleared & (1<<stage))==0;

        internal bool Choose(int stage, HexPath path)
        {
            if (!CanClaim(stage) || (uint)path>=ranks.Length || Rank(path)>=MaxRank) return false;
            cleared |= 1<<stage;
            ranks[(int)path]++;
            Picks++;
            Equipped ??= path;
            return true;
        }

        public bool Equip(HexPath path)
        {
            if ((uint)path>=ranks.Length || Rank(path)==0) return false;
            Equipped = path;
            return true;
        }

        public BattleSkillDefinition Card(HexPath path, int speed, int baseAttack, int baseHealth, bool preview=false)
        {
            int level = Rank(path)+(preview && Rank(path)<MaxRank ? 1 : 0);
            int wind = 30+(speed+(level-Rank(path))*10-100)/2;
            int blade = 24+baseAttack+level*10;
            int ward = (baseHealth+level*36)/4;
            int needle = 26+level*8;
            return path switch
            {
                HexPath.Gale => new BattleSkillDefinition("hex_gale","逐风箭",$"对五格内敌人造成 {wind} 点伤害，随速度提高。","ui_icon_staff",12,5,2,2,BattleSkillTarget.Enemy,damage:wind),
                HexPath.Edge => new BattleSkillDefinition("hex_edge","断锋",$"对相邻敌人造成 {blade} 点伤害，随普攻提高。","ui_icon_sword",16,1,2,2,BattleSkillTarget.Enemy,damage:blade),
                HexPath.Heart => new BattleSkillDefinition("hex_heart","命脉共鸣",$"为三格内友军提供 {ward} 点护盾，等于英灵生命上限的四分之一。","ui_icon_shield",14,3,2,2,BattleSkillTarget.Ally,shieldAmount:ward),
                _ => new BattleSkillDefinition("hex_thorn","荆刺穿甲",$"对三格内敌人造成 {needle} 点伤害，忽略减伤。","ui_icon_sword",14,3,2,2,BattleSkillTarget.Enemy,damage:needle)
            };
        }
    }
}
