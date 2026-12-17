using System;
using System.Collections.Generic;

namespace HGW.Tactical
{
    public static class FormationCards
    {
        public const string Passive="pawn_attack";
        public static string Name(ChessPiece role) => role switch
        {
            ChessPiece.Rook=>"龙牙弓箭手", ChessPiece.Bishop=>"龙牙盾兵",
            ChessPiece.Knight=>"龙牙骑兵", ChessPiece.Pawn=>"龙牙兵", _=>null
        };

        public static BattleUnitState Create(ChessPiece role,int serial,GridPosition position)
        {
            var (hp,attack,reach,move)=role switch {
                ChessPiece.Rook=>(72,18,4,3), ChessPiece.Bishop=>(110,16,2,3),
                ChessPiece.Knight=>(86,24,2,2), ChessPiece.Pawn=>(70,18,1,1),
                _=>throw new ArgumentOutOfRangeException(nameof(role))
            };
            return new BattleUnitState($"dragon_{role}_{serial}",Name(role),BattleTeam.Ally,
                position,hp,attack,reach,move,isAutomatic:role==ChessPiece.Pawn);
        }

        // Zero-based cells of the shared illustration atlas.
        public static int Tile(BattleSkillDefinition d) => d.Id switch
        {
            "master_missile"=>0, "master_field"=>1, "rook_arrow"=>2, "rook_rain"=>3,
            "bishop_guard"=>4, "bishop_bash"=>5, "knight_leap"=>6, "knight_lance"=>7,
            Passive=>8, _=>-1
        };

        public static IEnumerable<BattleSkillDefinition> For(ChessPiece role,string owner)
        {
            BattleSkillDefinition Card(string id,string name,string text,int cost,int range,int cd,
                BattleSkillTarget target,int damage=0,int shield=0,int move=0) =>
                new BattleSkillDefinition(id,name,text,id,cost,range,cd,cd==3?2:3,target,
                    damage,shield,move,ownerId:owner);
            switch(role)
            {
                case ChessPiece.King:
                    yield return SaberSkillCatalog.Missile;
                    yield return Card("master_field","阵地魔法","选 3 格内友军，含自身\n其周围九格友军各获 20 盾",18,3,3,BattleSkillTarget.Ally,shield:20);
                    break;
                case ChessPiece.Rook:
                    yield return Card("rook_arrow","贯甲一箭","横竖 6 格内首敌受 34 伤害\n无视 20 点减伤",10,6,2,BattleSkillTarget.Enemy,34);
                    yield return Card("rook_rain","覆阵箭雨","选 4 格内敌人，越过阻挡\n目标及十字邻敌各受 22 伤害",16,4,3,BattleSkillTarget.Enemy,22);
                    break;
                case ChessPiece.Bishop:
                    yield return Card("bishop_guard","斜线守护","自身或斜线 3 格内友军\n获得 32 点护盾",10,3,2,BattleSkillTarget.Ally,shield:32);
                    yield return Card("bishop_bash","震荡盾击","相邻八格内单敌受 24 伤害\n向后击退 1 格，遇阻停止",10,1,2,BattleSkillTarget.Enemy,24);
                    break;
                case ChessPiece.Knight:
                    yield return Card("knight_leap","飞跃战线","跳日字至空格，可越子\n不消耗普通移动",8,2,2,BattleSkillTarget.EmptyTile,move:2);
                    yield return Card("knight_lance","破阵突刺","日字位单敌受 36 伤害\n可越过棋子与障碍",12,2,2,BattleSkillTarget.Enemy,36);
                    break;
                case ChessPiece.Pawn:
                    yield return Card(Passive,"普攻","十字相邻时自动攻击一次\n造成 18 伤害，每回合限一次",0,1,0,BattleSkillTarget.Enemy,18);
                    break;
            }
        }
    }

    public sealed partial class TacticalBattleState
    {
        public void ConfigureFormation(int manaCap)
        {
            MaxMana=Mana=Math.Max(0,manaCap);
            foreach(var ally in allies)
            {
                if (ally.Id is "master" or "mordred_ally" || ally.Id.StartsWith("dragon_",StringComparison.Ordinal))
                    AddFormationCards(ally);
            }
        }

        void AddFormationCards(BattleUnitState unit)
        {
            foreach(var card in FormationCards.For(unit.Piece,unit.Id))
            {
                if (skills.Exists(s=>s.Definition.OwnerId==unit.Id && s.Definition.Id==card.Id)) continue;
                skills.Add(new BattleSkillStack(card,card.Id==FormationCards.Passive?1:card.MaxCopies));
            }
        }

        // Shared by highlights, legal target validation and the simulation.
        bool FormationArea(BattleSkillDefinition card,BattleUnitState unit,GridPosition aim)
        {
            if (!IsInsideBoard(aim) || IsCover(aim)) return false;
            var from=unit.Position;
            return card.Id switch {
                "rook_arrow" => ChessRules.Allows(ChessPiece.Rook,from,aim,card.Range,true) && ClearLine(unit,from,aim),
                "bishop_guard" => from.Equals(aim) ||
                    ChessRules.Allows(ChessPiece.Bishop,from,aim,card.Range,true) && ClearLine(unit,from,aim),
                "bishop_bash" => ChessRules.Distance(from,aim)==1,
                "knight_leap" or "knight_lance" => ChessRules.Allows(ChessPiece.Knight,from,aim,2),
                FormationCards.Passive => false,
                _ => from.ManhattanDistance(aim)<=card.Range
            };
        }

        readonly List<GridPosition> affected=new List<GridPosition>();
        void FormationFootprint(BattleSkillDefinition card,GridPosition aim,List<GridPosition> cells)
        {
            if(card.Id=="master_field")
            {
                foreach(var u in allies)
                    if(u.IsAlive && ChessRules.Distance(aim,u.Position)<=1) cells.Add(u.Position);
            }
            else if(card.Id=="rook_rain")
            {
                foreach(var u in enemies)
                    if(u.IsAlive && aim.ManhattanDistance(u.Position)<=1) cells.Add(u.Position);
            }
            else if(card.Target!=BattleSkillTarget.EmptyTile) cells.Add(aim);
        }

        string CastFormation(BattleSkillDefinition card,BattleUnitState actor,GridPosition aim)
        {
            affected.Clear();
            FormationFootprint(card,aim,affected);
            RefreshBossLinks();
            int total=0;
            if (card.Target==BattleSkillTarget.EmptyTile)
            {
                actor.Position=aim;
                return card.DisplayName+"   /   跳跃完成，保留原有移动次数。";
            }
            foreach(var p in affected)
            {
                var target=FindUnit(p);
                if (card.ShieldAmount>0) target.AddShield(card.ShieldAmount);
                else
                {
                    total+=target.TakeDamage(card.Damage,card.Id=="rook_arrow"?20:0);
                    if(card.Id=="bishop_bash" && target.IsAlive)
                    {
                        var end=new GridPosition(2*p.X-actor.Position.X,2*p.Y-actor.Position.Y);
                        if(IsInsideBoard(end) && !IsCover(end) && !IsOccupied(end)) target.Position=end;
                    }
                }
            }
            return card.ShieldAmount>0 ? $"{card.DisplayName}   /   {affected.Count} 名友军各获得 {card.ShieldAmount} 护盾" :
                $"{card.DisplayName}   /   命中 {affected.Count} 名敌军，合计 {total} 伤害";
        }

        public event Action<BattleUnitState,BattleUnitState> PawnStruck;
        void CheckPawnReactions()
        {
            if(!DeploymentComplete || IsFinished) return;
            foreach(var pawn in allies)
            {
                if(!pawn.IsAutomatic || !pawn.IsAlive || pawn.HasAttacked) continue;
                foreach(var enemy in enemies)
                {
                    if(!TryAttack(pawn,enemy)) continue;
                    if(IsFinished) return;
                    break;
                }
            }
        }
    }
}
