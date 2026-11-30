using UnityEngine;

namespace HGW.UI
{
    /// <summary>
    /// 全项目唯一色板（Terminal Grail Palette v2）。
    /// 规则：UI 里不要再出现 new Color(...)，一律引用本类；新增颜色先加到这里。
    /// </summary>
    public static class HGWPalette
    {
        // ===== 底色：面积最大的地方用它 =====
        public static readonly Color Ink900 = new Color(0.0157f, 0.0118f, 0.0314f, 1f);   // #040308 黑场/战斗外框
        public static readonly Color Ink800 = new Color(0.0392f, 0.0314f, 0.0706f, 1f);   // #0A0812 顶栏/按钮填充底
        public static readonly Color Ink700 = new Color(0.0706f, 0.0588f, 0.1059f, 1f);   // #120F1B 面板底（默认）
        public static readonly Color Ink600 = new Color(0.1020f, 0.0863f, 0.1490f, 1f);   // #1A1626 内嵌槽/插画槽
        public static readonly Color Ink500 = new Color(0.1412f, 0.1176f, 0.2118f, 1f);   // #241E36 页面底/地图底
        public static readonly Color Ink400 = new Color(0.1922f, 0.1569f, 0.2824f, 1f);   // #312848 悬浮底/选中底

        // ===== 描边 =====
        public static readonly Color Line1 = new Color(0.2431f, 0.2078f, 0.3216f, 1f);   // #3E3552 面板外描边
        public static readonly Color Line2 = new Color(0.4314f, 0.3529f, 0.5882f, 1f);   // #6E5A96 结构线/分隔
        public static readonly Color LineHi = new Color(0.9608f, 0.7608f, 0.3020f, 1f);   // #F5C24D 选中/高亮

        // ===== 文字 =====
        public static readonly Color TextHi = new Color(0.9647f, 0.9412f, 0.9020f, 1f);   // #F6F0E6 标题/数值
        public static readonly Color TextMid = new Color(0.7765f, 0.7412f, 0.6784f, 1f);   // #C6BDAD 正文
        public static readonly Color TextLow = new Color(0.5451f, 0.5098f, 0.5882f, 1f);   // #8B8296 辅助
        public static readonly Color TextDis = new Color(0.3490f, 0.3255f, 0.4196f, 1f);   // #59536B 禁用

        // ===== 强调：小面积，一屏最多 3 个 =====
        public static readonly Color Gold = new Color(1.0000f, 0.7725f, 0.2392f, 1f);   // #FFC53D 主色/费用/成功
        public static readonly Color GoldDeep = new Color(0.8510f, 0.5569f, 0.0000f, 1f);   // #D98E00 压边/压态
        public static readonly Color Ember = new Color(1.0000f, 0.4157f, 0.2000f, 1f);   // #FF6A33 代价/余烬
        public static readonly Color Crimson = new Color(1.0000f, 0.1765f, 0.3333f, 1f);   // #FF2D55 危险/敌方
        public static readonly Color Violet = new Color(0.6157f, 0.3608f, 1.0000f, 1f);   // #9D5CFF 魔力/令咒
        public static readonly Color Teal = new Color(0.0000f, 0.8784f, 0.7216f, 1f);   // #00E0B8 可交互/情报

        // ===== 语义底 =====
        public static readonly Color OkBg = new Color(0.1647f, 0.1412f, 0.0627f, 1f);   // #2A2410 成功标签底
        public static readonly Color CostBg = new Color(0.2196f, 0.0863f, 0.0471f, 1f);   // #38160C 代价标签底
        public static readonly Color DangerBg = new Color(0.2196f, 0.0549f, 0.1098f, 1f);   // #380E1C 危险标签底
        public static readonly Color Heal = new Color(0.2980f, 0.9412f, 0.6275f, 1f);   // #4CF0A0 治疗/恢复
        public static readonly Color Select = new Color(1.0000f, 0.9137f, 0.7216f, 1f);   // #FFE9B8 选中光/呼吸峰

        // ===== 特效：加色混合，不要当不透明色块用 =====
        public static readonly Color FxCore = new Color(1.0000f, 0.9647f, 0.8627f, 1f);   // #FFF6DC 光核
        public static readonly Color FxBeam = new Color(1.0000f, 0.6902f, 0.1255f, 1f);   // #FFB020 光束/王炮
        public static readonly Color FxShock = new Color(1.0000f, 0.3529f, 0.1490f, 1f);   // #FF5A26 冲击波
        public static readonly Color FxMagic = new Color(0.4784f, 0.3608f, 1.0000f, 1f);   // #7A5CFF 魔法阵
        public static readonly Color FxVoid = new Color(0.1059f, 0.0392f, 0.1804f, 1f);   // #1B0A2E 深渊/侵蚀
        public static readonly Color FxHit = new Color(1.0000f, 1.0000f, 1.0000f, 1f);   // #FFFFFF 命中白闪

        // ===== 旧代码兼容别名：可直接替换 SaberChallengeDemo.cs:14-19 的字段 =====
        public static readonly Color Navy = Ink400;         // 原 #142440 次级按钮底
        public static readonly Color Panel = Ink700;        // 原 #1A1C26 面板底
        public static readonly Color LegacyGold = new Color(1.0000f, 0.7725f, 0.2392f, 1f); // 旧名，等价 Gold
        public static readonly Color TextColor = TextHi;    // 原 #F2E8D4
        public static readonly Color Muted = TextMid;       // 原 #ADA89E
        public static readonly Color Success = Heal;        // 原 #478F57

        // ===== 战斗盘 =====
        public static readonly Color TileIdle = Ink600;     // 原 #242E33
        public static readonly Color TileThreat = DangerBg; // 原 #4F1A1A
        public static readonly Color TileSelect = GoldDeep; // 原 #9E6B2E
        public static readonly Color AllyColor = Teal;      // 原 #3379B3
        public static readonly Color EnemyColor = Crimson;  // 原 #AD3D33
    }
}