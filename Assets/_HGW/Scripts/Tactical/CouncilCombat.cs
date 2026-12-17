using System;
using System.Collections.Generic;

namespace HGW.Tactical
{
    public sealed partial class TacticalBattleState
    {
        const int Point = 20;
        BattleUnitState councillor;
        public bool Council => councillor != null;
        public bool Cannon { get; private set; }
        public bool Transformed { get; private set; }
        public GridPosition? Gate { get; private set; }
        public bool Charged { get; private set; }
        public bool Overload => councilPower >= 8;
        int councilPower, armor;
        bool ultimateUsed, comboUsed, hammerPrimed, cannonPrimed;
        readonly HashSet<int> played = new HashSet<int>();
        readonly Dictionary<BattleUnitState,int> movement = new Dictionary<BattleUnitState,int>();
        readonly HashSet<BattleUnitState> boosted = new HashSet<BattleUnitState>();

        public void ConfigureCouncil(int power, bool cannon = false)
        {
            councillor = FindUnitById("servant");
            if (!Council) throw new InvalidOperationException("Missing servant");
            councillor.DisplayName = "皮城议员";
            councilPower = power;
            Cannon = cannon;
            ResetCouncilTurn();
        }

        void ResetCouncilTurn()
        {
            councillor.DamageReduction -= armor;
            armor = 0;
            councillor.AttackRange = Cannon ? 4 : 1;
            Transformed = false;
            movement.Clear();
            boosted.Clear();
            played.Clear();
            DealCouncil();
        }

        public bool CouncilLocked(int slot) => Transformed && !comboUsed &&
            CouncilCards.Print(skills[slot].Definition)==13;

        void DealCouncil()
        {
            // Only replace the queen's leading slots. Other pieces retain their own cooldowns.
            int old=0;
            while(old<skills.Count && CouncilCards.Print(skills[old].Definition)>0) old++;
            skills.RemoveRange(0,old);
            int index=0;
            foreach (int n in CouncilCards.Active(Cannon)) AddFace(n);
            if (councilPower >= 12) AddFace(13);

            void AddFace(int n)
            {
                var stack = new BattleSkillStack(CouncilCards.Get(n),1);
                if (played.Contains(index) || Transformed && CouncilCards.Transforms(n) ||
                    ultimateUsed && (n == 8 || n == 11) || comboUsed && n == 13) stack.Consume();
                skills.Insert(index++,stack);
            }
        }

        public int BonusMove(BattleUnitState unit) => movement.TryGetValue(unit,out int bonus) ? bonus : 0;

        bool Through(GridPosition a, GridPosition b) => Gate.HasValue &&
            (a.X == b.X || a.Y == b.Y) &&
            a.ManhattanDistance(Gate.Value) + Gate.Value.ManhattanDistance(b) == a.ManhattanDistance(b);

        // Use the same path check for the board highlight and the actual move.
        public bool CanMoveAlly(BattleUnitState unit, GridPosition end) =>
            unit!=null && unit.Team==BattleTeam.Ally && unit.IsAlive &&
            DeploymentComplete && !IsFinished && AllyMoveCost(unit,end) >= 0;

        int AllyMoveCost(BattleUnitState unit, GridPosition end)
        {
            int distance = unit.Position.ManhattanDistance(end);
            int budget = (unit.HasMoved ? 0 : unit.MoveDistance) + BonusMove(unit);
            if (Council && Through(unit.Position,end) && !boosted.Contains(unit)) budget++;
            if (unit.Piece!=ChessPiece.None)
            {
                if (!IsInsideBoard(end) || IsOccupied(end) || IsCover(end) ||
                    !ChessRules.Allows(unit.Piece,unit.Position,end,budget) ||
                    !ClearLine(unit,unit.Position,end,unit==councillor && Transformed)) return -1;
                return ChessRules.Distance(unit.Position,end);
            }
            if (distance == 0 || distance > budget || IsOccupied(end) || IsCover(end) || !IsInsideBoard(end)) return -1;
            if (!Council) return distance;
            var queue = new Queue<(GridPosition cell,int steps)>();
            var visited = new HashSet<GridPosition> {unit.Position};
            queue.Enqueue((unit.Position,0));
            while (queue.Count > 0)
            {
                var (cell,steps) = queue.Dequeue();
                if (steps >= budget) continue;
                foreach (var d in AutoDirections)
                {
                    var next = new GridPosition(cell.X+d.X,cell.Y+d.Y);
                    if (!IsInsideBoard(next) || !visited.Add(next) || IsCover(next)) continue;
                    if (next.Equals(end)) return steps+1;
                    var other = FindUnit(next);
                    if (other == null || other.Team == BattleTeam.Ally || unit == councillor && Transformed)
                        queue.Enqueue((next,steps+1));
                }
            }
            return -1;
        }

        bool MoveThroughGate(BattleUnitState unit, GridPosition end)
        {
            int cost = AllyMoveCost(unit,end);
            if (cost<0) return false;
            int bonus = BonusMove(unit);
            if (Through(unit.Position,end) && boosted.Add(unit)) bonus++;
            if (!unit.HasMoved)
            {
                cost = Math.Max(0,cost-unit.MoveDistance);
                unit.MarkMoved();
            }
            movement[unit] = bonus-cost;
            unit.Position = end;
            return true;
        }

        void AddArmor()
        {
            councillor.DamageReduction += Point;
            armor += Point;
        }

        void TransformCouncil()
        {
            Cannon = !Cannon;
            Transformed = true;
            councillor.AttackRange = Cannon ? 5 : 1;
            if (!Cannon) AddArmor();
            movement[councillor] = BonusMove(councillor)+1;
        }

        int ExtraDamage(bool gate) => Point * ((Charged ? 1 : 0) + (Cannon ? (Overload ? 1 : 0) + (gate ? 1 : 0) : hammerPrimed ? 1 : 0));
        int Pierce => Point * ((Charged ? 1 : 0) + (Cannon && cannonPrimed ? 1 : 0));

        void AfterHits(int hits)
        {
            if (hits == 0) return;
            if (Cannon && Overload) movement[councillor] = BonusMove(councillor)+hits;
            Charged = false;
            if (Cannon) cannonPrimed = false;
            else hammerPrimed = false;
        }

        bool CouncilAttack(BattleUnitState unit,BattleUnitState target)
        {
            bool gate = Cannon && Through(unit.Position,target.Position);
            if (!unit.IsAlive || !unit.TryAttack(target,ExtraDamage(gate),Pierce,gate ? 2 : 0)) return false;
            AfterHits(1);
            return true;
        }

        GridPosition? Landing(GridPosition target)
        {
            GridPosition? best = null;
            int distance = int.MaxValue;
            foreach (var d in AutoDirections)
            {
                var cell = new GridPosition(target.X+d.X,target.Y+d.Y);
                int cost = cell.ManhattanDistance(councillor.Position);
                if (IsInsideBoard(cell) && !IsOccupied(cell,councillor) && !IsCover(cell) && cost < distance)
                {
                    best = cell;
                    distance = cost;
                }
            }
            return best;
        }

        List<BattleUnitState> Line(GridPosition aim, bool first)
        {
            var from = councillor.Position;
            int dx = Math.Sign(aim.X-from.X), dy = Math.Sign(aim.Y-from.Y);
            var list = new List<BattleUnitState>();
            if (Math.Abs(dx)+Math.Abs(dy) != 1) return list;
            for (int i=1;i<BoardSize;i++)
            {
                var p = new GridPosition(from.X+dx*i,from.Y+dy*i);
                if (!IsInsideBoard(p) || IsCover(p)) break;
                if (first && i > councillor.AttackRange + (Through(from,p) ? 2 : 0)) break;
                var unit = FindUnit(p);
                if (unit == null) continue;
                list.Add(unit);
                if (first) break;
            }
            return list;
        }

        public int BaseSkillDamage(int slot)
        {
            var card=skills[slot].Definition;
            return CouncilCards.Print(card) switch
            {
                1 or 2 or 3 or 5 or 8 or 9 or 10 => Point,
                11 => 2*Point,
                13 => 3*Point,
                _ => card.Damage
            };
        }

        // Range is geometric. Only CanUseSkill can confirm an occupied target.
        public bool InAttackArea(int slot, GridPosition aim)
        {
            if (!IsInsideBoard(aim) || IsCover(aim) || !SkillReady(slot,out _)) return false;
            var card=skills[slot].Definition;
            var actor=FindUnitById(card.OwnerId);
            if (FormationCards.Tile(card)>=0) return FormationArea(card,actor,aim);
            var from=actor.Position;
            int distance=from.ManhattanDistance(aim);
            if (distance==0) return false;
            int print=CouncilCards.Print(card);
            if (print==5) return distance==1;
            if (card.Target!=BattleSkillTarget.Enemy) return false;
            if (print==2 || print==8 || print==11)
            {
                if (from.X!=aim.X && from.Y!=aim.Y) return false;
                if (print==2 && distance>actor.AttackRange+(Through(from,aim)?2:0)) return false;
                for (int i=1;i<distance;i++)
                {
                    var p=new GridPosition(from.X+Math.Sign(aim.X-from.X)*i,from.Y+Math.Sign(aim.Y-from.Y)*i);
                    if (IsCover(p) || print==2 && IsOccupied(p)) return false;
                }
                return true;
            }
            return distance<=(print==10 ? actor.AttackRange+1+(Through(from,aim)?2:0) : card.Range);
        }

        public bool CouncilTarget(int slot, GridPosition aim)
        {
            if (!Council || !councillor.IsAlive || !DeploymentComplete || IsFinished ||
                slot < 0 || slot >= skills.Count || !skills[slot].IsReady ||
                !IsInsideBoard(aim) || SkillCardsUsedThisRound >= MaxSkillCardsPerRound) return false;
            var from = councillor.Position;
            int distance = from.ManhattanDistance(aim);
            var unit = FindUnit(aim);
            bool enemy = unit != null && unit.Team == BattleTeam.Enemy;
            switch (CouncilCards.Print(skills[slot].Definition))
            {
                case 1: return enemy && distance <= 3 && Landing(aim).HasValue;
                case 2: return enemy && Line(aim,true).Contains(unit);
                case 3: case 9: return enemy && distance == 1;
                case 4: return distance <= 3 && unit == null && !IsCover(aim);
                case 5: return distance == 0 && enemies.Exists(u=>u.IsAlive && from.ManhattanDistance(u.Position)==1);
                case 6: return distance == 0 && !Charged;
                case 8: case 11: return unit != null && Line(aim,false).Contains(unit);
                case 10: return enemy && distance <= councillor.AttackRange+1+(Through(from,aim)?2:0);
                case 13: return enemy && distance <= 3;
                default: return false;
            }
        }

        // Report the actual area and landing before committing the card.
        public void SkillFootprint(int slot, GridPosition aim, List<GridPosition> victims, out GridPosition? landing)
        {
            victims.Clear();
            landing=null;
            if (!CanUseSkill(slot,aim,out _)) return;
            var card=skills[slot].Definition;
            if (FormationCards.Tile(card)>=0)
            {
                FormationFootprint(card,aim,victims);
                if (card.MoveDistance>0) landing=aim;
                return;
            }
            int print=CouncilCards.Print(card);
            if (print==1) landing=Landing(aim);
            if (print==8 || print==11)
            {
                foreach (var u in Line(aim,false)) victims.Add(u.Position);
            }
            else if (print==2 || print==5)
            {
                foreach (var u in enemies)
                    if (u.IsAlive && u.Position.ManhattanDistance(aim)<=1) victims.Add(u.Position);
            }
            else if (card.Target==BattleSkillTarget.Enemy) victims.Add(aim);
        }

        void Push(BattleUnitState unit,int steps)
        {
            var origin = councillor.Position;
            for (int i=0;unit.IsAlive && i<steps;i++)
            {
                var p = unit.Position;
                var next = new GridPosition(p.X+Math.Sign(p.X-origin.X),p.Y+Math.Sign(p.Y-origin.Y));
                if (!IsInsideBoard(next) || IsOccupied(next) || IsCover(next)) break;
                unit.Position = next;
            }
        }

        bool CastCouncil(int slot, GridPosition aim, out string message)
        {
            if (!CouncilTarget(slot,aim))
            {
                message = "请选择白光环标出的目标，检查射程和变形次数。";
                return false;
            }
            RefreshBossLinks();
            var card = skills[slot].Definition;
            int n = CouncilCards.Print(card);
            var victim = FindUnit(aim);
            var origin = councillor.Position;
            int hits = 0;
            void Hit(BattleUnitState unit,int points,bool through=false)
            {
                unit.TakeDamage(Point*points + ExtraDamage(through),Pierce);
                hits++;
            }
            switch (n)
            {
                case 1:
                    councillor.Position = Landing(aim).Value;
                    Hit(victim,1);
                    Push(victim,1);
                    break;
                case 2:
                    foreach (var unit in enemies)
                        if (unit.IsAlive && unit.Position.ManhattanDistance(aim)<=1) Hit(unit,1,Through(origin,aim));
                    break;
                case 3: Hit(victim,1); Push(victim,2); break;
                case 4: Gate = aim; break;
                case 5:
                    foreach (var unit in enemies)
                        if (unit.IsAlive && unit.Position.ManhattanDistance(origin)==1) Hit(unit,1);
                    break;
                case 6: Charged = true; break;
                case 8: case 11:
                    var line = Line(aim,false);
                    line.Reverse();
                    foreach (var unit in line)
                    {
                        Hit(unit,Cannon?2:1,Cannon && Through(origin,unit.Position));
                        Push(unit,Cannon?1:2);
                    }
                    ultimateUsed = true;
                    break;
                case 9: AddArmor(); Hit(victim,1); cannonPrimed = true; break;
                case 10: Hit(victim,1,Through(origin,aim)); hammerPrimed = true; break;
                case 13:
                    Hit(victim,1,Cannon && Through(origin,aim));
                    comboUsed = true;
                    break;
            }
            AfterHits(hits);
            if (CouncilCards.Transforms(n)) TransformCouncil();
            if (n == 13 && victim.IsAlive)
            {
                Report(ActionKind.ComboStart,councillor,aim,card);
                Hit(victim,2,Cannon && Through(origin,aim));
                AfterHits(1);
                Report(ActionKind.ComboFinish,councillor,aim,card);
            }
            else Report(ActionKind.Cast,councillor,aim,card);
            played.Add(slot);
            SkillCardsUsedThisRound++;
            DealCouncil();
            EvaluateBattleEnd();
            message = card.DisplayName + (CouncilCards.Transforms(n) ? (Cannon ? "  /  切换至炮形态" : "  /  切换至锤形态") : "") + "\n" + card.Description;
            return true;
        }
    }
}
