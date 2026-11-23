using System;
using System.Collections.Generic;
using HGW.Challenge;

namespace HGW.Tactical
{
    public enum BattleTeam
    {
        Ally,
        Enemy
    }

    public enum BattleEndReason
    {
        None,
        EnemiesDefeated,
        ProtagonistRetreated,
        RoundLimit
    }

    [Serializable]
    public readonly struct GridPosition
    {
        public int X { get; }
        public int Y { get; }

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int ManhattanDistance(GridPosition other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
        }
    }

    [Serializable]
    public sealed class BattleUnitState
    {
        public string Id { get; }
        public string DisplayName { get; }
        public BattleTeam Team { get; }
        public GridPosition Position { get; set; }
        public int MaxHealth { get; }
        public int Health { get; private set; }
        public int Attack { get; }
        public int AttackRange { get; }
        public int MoveDistance { get; }
        public bool IsProtagonist { get; }
        public bool IsAlive => Health > 0;
        public bool HasMoved { get; private set; }
        public bool HasAttacked { get; private set; }

        public BattleUnitState(
            string id,
            string displayName,
            BattleTeam team,
            GridPosition position,
            int maxHealth,
            int attack,
            int attackRange,
            int moveDistance,
            bool isProtagonist = false)
        {
            Id = id;
            DisplayName = displayName;
            Team = team;
            Position = position;
            MaxHealth = maxHealth;
            Health = maxHealth;
            Attack = attack;
            AttackRange = attackRange;
            MoveDistance = moveDistance;
            IsProtagonist = isProtagonist;
        }

        public void TakeDamage(int amount)
        {
            Health = Math.Max(0, Health - Math.Max(0, amount));
        }

        public bool TryMove(GridPosition target)
        {
            if (HasMoved || Position.ManhattanDistance(target) > MoveDistance)
            {
                return false;
            }
            Position = target;
            HasMoved = true;
            return true;
        }

        public bool TryAttack(BattleUnitState target)
        {
            if (HasAttacked || target == null || !target.IsAlive ||
                Position.ManhattanDistance(target.Position) > AttackRange)
            {
                return false;
            }
            target.TakeDamage(Attack);
            HasAttacked = true;
            return true;
        }

        public void ResetTurn()
        {
            HasMoved = false;
            HasAttacked = false;
        }
    }

    public sealed class TacticalBattleState
    {
        public const int BoardSize = 8;

        private readonly List<BattleUnitState> allies = new List<BattleUnitState>();
        private readonly List<BattleUnitState> enemies = new List<BattleUnitState>();

        public int Round { get; private set; } = 1;
        public int MaxRounds { get; }
        public bool IsFinished { get; private set; }
        public BattleEndReason EndReason { get; private set; }
        public IReadOnlyList<BattleUnitState> Allies => allies;
        public IReadOnlyList<BattleUnitState> Enemies => enemies;

        public TacticalBattleState(int maxRounds = 8)
        {
            MaxRounds = maxRounds;
        }

        public void AddUnit(BattleUnitState unit)
        {
            if (unit.Team == BattleTeam.Ally)
            {
                allies.Add(unit);
            }
            else
            {
                enemies.Add(unit);
            }
        }

        public bool IsInsideBoard(GridPosition position)
        {
            return position.X >= 0 && position.X < BoardSize &&
                   position.Y >= 0 && position.Y < BoardSize;
        }

        public bool IsOccupied(GridPosition position, BattleUnitState ignored = null)
        {
            for (var index = 0; index < allies.Count; index++)
            {
                var unit = allies[index];
                if (unit.IsAlive && unit != ignored && unit.Position.X == position.X && unit.Position.Y == position.Y)
                {
                    return true;
                }
            }
            for (var index = 0; index < enemies.Count; index++)
            {
                var unit = enemies[index];
                if (unit.IsAlive && unit != ignored && unit.Position.X == position.X && unit.Position.Y == position.Y)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryMove(BattleUnitState unit, GridPosition target)
        {
            if (IsFinished || unit == null || !unit.IsAlive || !IsInsideBoard(target) || IsOccupied(target, unit))
            {
                return false;
            }
            return unit.TryMove(target);
        }

        public bool TryAttack(BattleUnitState attacker, BattleUnitState target)
        {
            if (IsFinished || attacker == null || target == null || attacker.Team == target.Team)
            {
                return false;
            }
            var success = attacker.TryAttack(target);
            EvaluateBattleEnd();
            return success;
        }

        public void EndPlayerTurn()
        {
            if (IsFinished)
            {
                return;
            }

            foreach (var enemy in enemies)
            {
                if (!enemy.IsAlive)
                {
                    continue;
                }

                var target = FindEnemyTarget(enemy, Math.Max(enemy.MoveDistance, enemy.AttackRange));
                if (target == null)
                {
                    continue;
                }

                if (enemy.Position.ManhattanDistance(target.Position) > enemy.AttackRange && !enemy.HasMoved)
                {
                    var next = StepToward(enemy.Position, target.Position);
                    if (IsInsideBoard(next) && !IsOccupied(next, enemy))
                    {
                        enemy.TryMove(next);
                    }
                }

                if (enemy.Position.ManhattanDistance(target.Position) <= enemy.AttackRange)
                {
                    enemy.TryAttack(target);
                }
            }

            EvaluateBattleEnd();
            if (IsFinished)
            {
                return;
            }

            if (Round >= MaxRounds)
            {
                Finish(BattleEndReason.RoundLimit);
                return;
            }

            Round++;
            for (var index = 0; index < allies.Count; index++) allies[index].ResetTurn();
            for (var index = 0; index < enemies.Count; index++) enemies[index].ResetTurn();
        }

        private BattleUnitState FindEnemyTarget(BattleUnitState enemy, int searchRange)
        {
            BattleUnitState best = null;
            var bestDistance = int.MaxValue;
            foreach (var ally in allies)
            {
                if (!ally.IsAlive)
                {
                    continue;
                }
                if (ally.IsProtagonist && HasProtectedAdjacentAlly(ally))
                {
                    continue;
                }
                var distance = enemy.Position.ManhattanDistance(ally.Position);
                if (distance <= searchRange && distance < bestDistance)
                {
                    best = ally;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private bool HasProtectedAdjacentAlly(BattleUnitState protagonist)
        {
            foreach (var ally in allies)
            {
                if (ally != protagonist && ally.IsAlive &&
                    protagonist.Position.ManhattanDistance(ally.Position) == 1)
                {
                    return true;
                }
            }
            return false;
        }

        private static GridPosition StepToward(GridPosition from, GridPosition target)
        {
            var dx = target.X - from.X;
            var dy = target.Y - from.Y;
            if (Math.Abs(dx) >= Math.Abs(dy) && dx != 0)
            {
                return new GridPosition(from.X + Math.Sign(dx), from.Y);
            }
            if (dy != 0)
            {
                return new GridPosition(from.X, from.Y + Math.Sign(dy));
            }
            return from;
        }

        private void EvaluateBattleEnd()
        {
            if (IsFinished)
            {
                return;
            }

            foreach (var ally in allies)
            {
                if (ally.IsProtagonist && !ally.IsAlive)
                {
                    Finish(BattleEndReason.ProtagonistRetreated);
                    return;
                }
            }

            foreach (var enemy in enemies)
            {
                if (enemy.IsAlive)
                {
                    return;
                }
            }
            Finish(BattleEndReason.EnemiesDefeated);
        }

        private void Finish(BattleEndReason reason)
        {
            IsFinished = true;
            EndReason = reason;
        }
    }
}
