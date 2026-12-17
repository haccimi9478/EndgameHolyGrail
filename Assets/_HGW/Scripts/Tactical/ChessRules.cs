using System;
using System.Collections.Generic;

namespace HGW.Tactical
{
    public enum ChessPiece { None, King, Queen, Rook, Knight, Bishop, Pawn }

    public static class ChessRules
    {
        public static ChessPiece Role(string id) => id switch
        {
            "master" or "arthur" => ChessPiece.King,
            "servant" => ChessPiece.Queen,
            TacticalBattleState.GuardId or "gawain" => ChessPiece.Rook,
            "mordred" or "mordred_ally" or "lancelot" or "enemy_extra" => ChessPiece.Knight,
            "enemy_ranged" or "agravain" => ChessPiece.Bishop,
            "enemy_melee" => ChessPiece.Pawn,
            _ when id?.StartsWith("dragon_Rook_",StringComparison.Ordinal)==true => ChessPiece.Rook,
            _ when id?.StartsWith("dragon_Bishop_",StringComparison.Ordinal)==true => ChessPiece.Bishop,
            _ when id?.StartsWith("dragon_Knight_",StringComparison.Ordinal)==true => ChessPiece.Knight,
            _ when id != null && id.StartsWith("dragon_",StringComparison.Ordinal) => ChessPiece.Pawn,
            _ => ChessPiece.None
        };

        public static int Distance(GridPosition a, GridPosition b) =>
            Math.Max(Math.Abs(a.X-b.X), Math.Abs(a.Y-b.Y));

        public static bool Allows(ChessPiece role, GridPosition a, GridPosition b, int limit, bool attack=false)
        {
            int x=Math.Abs(a.X-b.X), y=Math.Abs(a.Y-b.Y);
            if (limit<=0 || x+y==0) return false;
            return role switch
            {
                ChessPiece.King => Math.Max(x,y)==1,
                ChessPiece.Queen => (x==0 || y==0 || x==y) && Math.Max(x,y)<= (attack ? limit : Math.Min(limit,2)),
                ChessPiece.Rook => (x==0 || y==0) && x+y<=limit,
                ChessPiece.Knight => x*y==2,
                ChessPiece.Bishop => x==y && x<=limit,
                // Soldiers can turn to pursue a target on a board without promotion.
                ChessPiece.Pawn => x+y==1,
                _ => x+y<=limit
            };
        }
    }

    public sealed partial class TacticalBattleState
    {
        bool ClearLine(BattleUnitState unit, GridPosition start, GridPosition end, bool phase=false)
        {
            if (unit.Piece is ChessPiece.Knight or ChessPiece.None) return true;
            int dx=Math.Sign(end.X-start.X), dy=Math.Sign(end.Y-start.Y);
            for (int i=1; i<ChessRules.Distance(start,end); i++)
            {
                var p=new GridPosition(start.X+i*dx,start.Y+i*dy);
                var block=FindUnit(p);
                if (IsCover(p) || block!=null && block!=unit && !(phase && block.Team!=unit.Team)) return false;
            }
            return true;
        }

        public bool CanStrikeFrom(BattleUnitState unit, GridPosition from, GridPosition aim)
        {
            int extra=unit==councillor && Cannon && Through(from,aim) ? 2 : 0;
            return IsInsideBoard(aim) && !IsCover(aim) &&
                ChessRules.Allows(unit.Piece,from,aim,unit.AttackRange+extra,true) && ClearLine(unit,from,aim);
        }

        bool CanSlide(BattleUnitState unit, GridPosition start, GridPosition end) =>
            IsInsideBoard(end) && !IsCover(end) && !IsOccupied(end,unit) &&
            ChessRules.Allows(unit.Piece,start,end,unit.MoveDistance) && ClearLine(unit,start,end);

        // Search by whole legal moves. The first edge is the only move committed this turn.
        public GuardIntent PreviewEnemy(BattleUnitState enemy)
        {
            if (IsFinished || !enemy.IsAlive || enemy.Team!=BattleTeam.Enemy) return null;
            var start=enemy.Position;
            var queue=new Queue<GridPosition>();
            var seen=new HashSet<GridPosition> {start};
            var first=new GridPosition[BoardSize,BoardSize];
            first[start.X,start.Y]=start;
            var turns=new int[BoardSize,BoardSize];
            var cost=new int[BoardSize,BoardSize];
            GuardIntent best=null;
            int bestTurns=int.MaxValue, bestCost=int.MaxValue;
            queue.Enqueue(start);
            while (queue.Count>0)
            {
                var cell=queue.Dequeue();
                int t=turns[cell.X,cell.Y];
                if (t>bestTurns) break;
                foreach (var target in allies)
                {
                    if (!target.IsAlive || target.IsProtagonist && HasProtectedAdjacentAlly(target)) continue;
                    if (!CanStrikeFrom(enemy,cell,target.Position)) continue;
                    int travel=cost[cell.X,cell.Y];
                    if (travel>=bestCost) continue;
                    bestCost=travel;
                    bestTurns=t;
                    var end=first[cell.X,cell.Y];
                    var steps=new List<GridPosition>();
                    if (enemy.Piece==ChessPiece.Knight && !end.Equals(start)) steps.Add(end);
                    else
                        for (int i=1;i<=ChessRules.Distance(start,end);i++)
                            steps.Add(new GridPosition(start.X+i*Math.Sign(end.X-start.X),start.Y+i*Math.Sign(end.Y-start.Y)));
                    best=new GuardIntent(target,steps.ToArray(),end,CanStrikeFrom(enemy,end,target.Position));
                }
                if (t>=bestTurns || enemy.HasMoved || enemy.MoveDistance==0) continue;
                int reach=enemy.Piece==ChessPiece.Knight ? 2 : enemy.MoveDistance;
                for (int x=cell.X-reach;x<=cell.X+reach;x++)
                for (int y=cell.Y-reach;y<=cell.Y+reach;y++)
                {
                    var next=new GridPosition(x,y);
                    if (!CanSlide(enemy,cell,next)) continue;
                    int travel=cost[cell.X,cell.Y]+ChessRules.Distance(cell,next);
                    if (seen.Contains(next) && (turns[x,y]<t+1 || cost[x,y]<=travel)) continue;
                    if (seen.Add(next)) queue.Enqueue(next);
                    turns[x,y]=t+1;
                    cost[x,y]=travel;
                    first[x,y]=cell.Equals(start) ? next : first[cell.X,cell.Y];
                }
            }
            return best ?? new GuardIntent(null,Array.Empty<GridPosition>(),start,false);
        }
    }
}
