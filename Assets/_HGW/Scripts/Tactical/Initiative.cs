using System;
using System.Collections.Generic;

namespace HGW.Tactical
{
    public static class BattleSpeed
    {
        public const int King = 80;
        public const int Queen = 110;

        public static int Base(ChessPiece piece) => piece switch
        {
            ChessPiece.Knight => 130,
            ChessPiece.Rook => 120,
            ChessPiece.Queen => Queen,
            ChessPiece.Pawn => 100,
            ChessPiece.Bishop => 90,
            ChessPiece.King => King,
            _ => 100
        };
    }

    public sealed partial class TacticalBattleState
    {
        // Time of activation n = n / speed. Compare fractions exactly so a tie
        // cannot drift apart after several laps. Equal speeds keep entry order.
        public readonly struct InitiativeSlot
        {
            public readonly BattleUnitState Unit;
            public readonly int Number;
            public int Speed => Unit.Speed;
            public int Cycle => (Number * BattleSpeed.King + Speed - 1) / Speed;

            internal InitiativeSlot(BattleUnitState unit, int number)
            {
                Unit = unit;
                Number = number;
            }

            internal bool Before(InitiativeSlot other)
            {
                int comparison = (Number * other.Speed).CompareTo(other.Number * Speed);
                return comparison < 0 || comparison == 0 && Speed > other.Speed;
            }
        }

        readonly List<BattleUnitState> roster = new();
        InitiativeSlot current;
        public BattleUnitState ActiveUnit => IsFinished ? null : current.Unit;
        public bool PlayerActing => ActiveUnit?.Team == BattleTeam.Ally && ActiveUnit.IsAlive;

        public bool CanCommand(BattleUnitState unit) => PlayerActing && unit == ActiveUnit;

        // The clock only jumps between activations. Thinking and animation take no game time.
        public float ActionGauge(BattleUnitState unit)
        {
            if (!DeploymentComplete || current.Unit == null || IsFinished || !unit.IsAlive) return 0;
            int filled = current.Number * unit.Speed - unit.TurnsTaken * current.Speed;
            return Math.Clamp((float)filled / current.Speed, 0, 1);
        }

        InitiativeSlot NextSlot(List<InitiativeSlot> preview = null)
        {
            InitiativeSlot best = default;
            foreach (var unit in roster)
            {
                if (!unit.IsAlive) continue;
                int number = unit.TurnsTaken + 1;
                if (preview != null)
                    foreach (var slot in preview)
                        if (unit == slot.Unit) number++;
                var candidate = new InitiativeSlot(unit, number);
                if (candidate.Cycle > MaxRounds) continue;
                if (best.Unit == null || candidate.Before(best)) best = candidate;
            }
            return best;
        }

        // Includes the active piece. A fast piece can appear twice before a slower one.
        public void PreviewInitiative(List<InitiativeSlot> result, int count)
        {
            result.Clear();
            if (IsFinished) return;
            while (result.Count < count)
            {
                var next = NextSlot(result);
                if (next.Unit == null) break;
                result.Add(next);
            }
        }

        void StartNextAction()
        {
            EvaluateBattleEnd();
            if (IsFinished) return;
            current = NextSlot();
            var actor = current.Unit;
            if (actor == null)
            {
                Finish(Scenario == BattleScenarioType.MordredTrial
                    ? BattleEndReason.MordredSurvived : BattleEndReason.RoundLimit);
                return;
            }
            if (current.Cycle > Round)
            {
                Round = current.Cycle;
                Mana = Math.Min(MaxMana, Mana + (MaxMana + 9) / 10);
            }
            // A pawn starts on watch. A reaction before its first action spends
            // that attack, so it cannot immediately hit the same target twice.
            if (actor.TurnsTaken > 0)
            {
                actor.ResetTurn();
                foreach (var stack in skills)
                    if (stack.Definition.OwnerId == actor.Id) stack.TickCooldown();
            }
            SkillCardsUsedThisTurn = 0;
            movement.Remove(actor);
            boosted.Remove(actor);
            if (actor == councillor) ResetCouncilTurn();
            if (actor.IsAutomatic) CheckPawnReactions();
        }

        void CompleteAction()
        {
            ActiveUnit.TurnsTaken++;
            StartNextAction();
        }

        public void EndPlayerTurn()
        {
            if (!PlayerActing) return;
            if (ActiveUnit.IsAutomatic) PerformAutomaticAllyTurn(ActiveUnit);
            if (!IsFinished) CompleteAction();
        }

        // Resolve one actor at a time so the UI can play its effects before the next.
        public void ResolveEnemyTurn()
        {
            var enemy = ActiveUnit;
            if (enemy == null || enemy.Team != BattleTeam.Enemy) return;
            EvaluateBattleEnd();
            if (IsFinished) return;
            if (enemy.IsAlive)
            {
                RefreshBossLinks();
                if (enemy.Id == GuardId) PerformGuardTurn(enemy);
                else if (enemy.Id == "arthur") PerformArthurTurn(enemy);
                else
                {
                    switch (enemy.Ability)
                    {
                        case EnemyAbility.Heal when current.Number % 2 == 0:
                            HealLivingEnemies(12);
                            Report(ActionKind.Heal,enemy,enemy.Position);
                            break;
                        case EnemyAbility.Ward when current.Number % 2 == 1:
                            ShieldLivingEnemies(10);
                            Report(ActionKind.Ward,enemy,enemy.Position);
                            break;
                        case EnemyAbility.Burst:
                            PerformBurst(enemy);
                            Report(ActionKind.Burst,enemy,enemy.Position);
                            EvaluateBattleEnd();
                            break;
                    }
                    if (!IsFinished) PerformStandardEnemyTurn(enemy);
                }
            }
            if (!IsFinished) CompleteAction();
        }
    }
}
