using System;
using System.Collections.Generic;
using HGW.Challenge;
using HGW.ChallengeUI;
using UnityEngine;

namespace HGW.Tactical
{
    [Serializable]
    public sealed class IslandLevel
    {
        [Serializable]
        public sealed class Unit
        {
            public ChessPiece piece;
            public int x, y;
            public Unit(ChessPiece piece, int x, int y)
            {
                this.piece = piece;
                this.x = x;
                this.y = y;
            }
        }

        public string id, title, hint;
        public int stage, cell, rounds = 8;
        public List<Unit> units = new();
        public List<Vector2Int> cover = new();

        public MapEventState CreateEvent() =>
            new MapEventState(id, MapEventType.Combat, title, "", Vector2.zero, new IslandCampaign.Encounter(this));

        public string CheckBoard()
        {
            if (stage < 1 || stage >= IslandCampaign.Tower) return "岛屿编号无效";
            if (rounds < 1 || rounds > 99) return "轮次上限应在 1 到 99 之间";
            if (units == null || units.Count == 0 || units[0] == null || cover == null) return "阵型缺少主棋或掩体数据";
            if (stage == 1 && units.Count != 1) return "西岸守卫使用单车教学规则";
            if (units[0].piece != Focus(stage)) return "教学主棋与本岛机制不符";
            var occupied = new HashSet<Vector2Int>();
            foreach (var unit in units)
            {
                if (unit == null || unit.piece == ChessPiece.None || !Enum.IsDefined(typeof(ChessPiece),unit.piece))
                    return "存在无效棋子";
                if (!occupied.Add(new Vector2Int(unit.x,unit.y))) return "棋子位置重叠";
            }
            foreach (var p in cover)
                if (!occupied.Add(p)) return "掩体与棋子或其他掩体重叠";
            foreach (var p in occupied)
                if (p.x < 2 || p.x >= TacticalBattleState.BoardSize || p.y < 0 || p.y >= TacticalBattleState.BoardSize)
                    return "棋子与掩体须放在 C 至 H 列的棋盘内";
            return null;
        }

        public static ChessPiece Focus(int stage)
        {
            foreach (var group in IslandCampaign.Battles)
                if (group.Stage == stage) return group.Focus;
            return ChessPiece.None;
        }
    }

    [Serializable]
    public sealed class IslandLevelBook
    {
        public const string Resource = "IslandLevels";
        public int version = 1;
        public List<IslandLevel> levels = new();

        public static IslandLevelBook Defaults()
        {
            var book = new IslandLevelBook();
            foreach (var encounter in IslandCampaign.Battles) book.levels.Add(encounter.ToLevel());
            return book;
        }

        // Fixed sockets on the current GrailMap, including altar, intel and tower.
        public static bool CanPlace(ExplorationGrid grid, int stage, int index)
        {
            if (index < 0 || index >= grid.cells.Length || index == grid.spawn ||
                index is 117 or 153 or 234 or 324 or 50 or 57) return false;
            var c = grid.cells[index];
            return !c.occupied && c.stage == stage;
        }

        public string Validate(ExplorationGrid grid)
        {
            if (version != 1 || levels == null) return "不支持的关卡文件版本或结构";
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "SummoningAltar", "Intel_1", "Intel_2", "Intel_3", "Boss" };
            var cells = new HashSet<int>();
            var stages = new HashSet<int>();
            foreach (var level in levels)
            {
                if (level == null || string.IsNullOrWhiteSpace(level.id) || !ids.Add(level.id))
                    return "关卡标识缺失、重复或占用了固定事件标识";
                if (string.IsNullOrWhiteSpace(level.title) || string.IsNullOrWhiteSpace(level.hint))
                    return level.id + " 缺少名称或教学提示";
                string error = level.CheckBoard();
                if (error != null) return level.title + " · " + error;
                if (!CanPlace(grid,level.stage,level.cell) || !cells.Add(level.cell))
                    return level.title + " · 双剑落点重复、被占用或跨岛";
                if (grid.Route(grid.spawn,level.cell,null,level.stage).Count == 0 ||
                    grid.Route(level.cell,grid.spawn,null,level.stage).Count == 0 ||
                    grid.Route(grid.spawn,level.cell,null,level.stage-1).Count != 0)
                    return level.title + " · 落点未通过通路检查";
                stages.Add(level.stage);
            }
            for (int i=1;i<IslandCampaign.Tower;i++)
                if (!stages.Contains(i)) return IslandCampaign.Names[i] + " 至少需要一场战斗";
            return null;
        }

        public static IslandLevelBook Parse(string json, ExplorationGrid grid, out string error)
        {
            try
            {
                var book = JsonUtility.FromJson<IslandLevelBook>(json);
                error = book == null ? "关卡文件为空" : book.Validate(grid);
                return error == null ? book : null;
            }
            catch (ArgumentException ex) { error = ex.Message; return null; }
        }

        public static IReadOnlyList<IslandCampaign.Encounter> Load(ExplorationGrid grid)
        {
            var file = Resources.Load<TextAsset>(Resource);
            if (!file) return IslandCampaign.Battles;
            var book = Parse(file.text,grid,out string error);
            if (book != null) return book.levels.ConvertAll(level => new IslandCampaign.Encounter(level));
            Debug.LogWarning("群岛关卡无效，已使用内置关卡。"+error);
            return IslandCampaign.Battles;
        }
    }
}
