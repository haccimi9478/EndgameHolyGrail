namespace HGW.Tactical
{
    public sealed partial class TacticalBattleState
    {
        public const string GuardId = "bridge_guard";
        public bool IsBridgeBattle => enemies.Count == 1 && enemies[0].Id == GuardId;

        public bool CanAttack(BattleUnitState attacker, BattleUnitState target) =>
            attacker != null && attacker == ActiveUnit && !attacker.IsAutomatic && ValidStrike(attacker, target);

        private bool ValidStrike(BattleUnitState attacker, BattleUnitState target)
        {
            if (IsFinished || !DeploymentComplete || attacker == null || !attacker.IsAlive ||
                attacker.HasAttacked || target == null || !target.IsAlive || attacker.Team == target.Team) return false;
            return CanStrikeFrom(attacker,attacker.Position,target.Position);
        }

        public sealed class GuardIntent
        {
            public BattleUnitState Target { get; }
            public GridPosition[] Steps { get; }
            public GridPosition Destination { get; }
            public bool Strikes { get; }

            internal GuardIntent(BattleUnitState target, GridPosition[] steps, GridPosition destination, bool strikes)
            {
                Target=target;
                Steps=steps;
                Destination=destination;
                Strikes=strikes;
            }
        }

        public GuardIntent LastGuardTurn { get; private set; }
        public GuardIntent PreviewGuard() => IsBridgeBattle ? PreviewEnemy(enemies[0]) : null;

        void PerformGuardTurn(BattleUnitState guard)
        {
            LastGuardTurn = PreviewGuard();
            if (LastGuardTurn == null) return;
            if (LastGuardTurn.Steps.Length > 0 && !TryMove(guard,LastGuardTurn.Destination)) return;
            if (LastGuardTurn.Strikes) TryAttack(guard,LastGuardTurn.Target);
        }
    }
}
