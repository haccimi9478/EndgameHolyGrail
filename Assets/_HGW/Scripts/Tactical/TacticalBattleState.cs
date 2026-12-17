using System;
using System.Collections.Generic;
using HGW.Challenge;
using UnityEngine;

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
        BossDefeated,
        MordredBarBroken,
        MordredSurvived,
        ProtagonistRetreated,
        RoundLimit
    }

    public enum BattleScenarioType
    {
        Standard,
        MordredTrial,
        SaberFinal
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

    public enum EnemyAbility { None, Heal, Ward, Burst }

    [Serializable]
    public sealed class BattleUnitState
    {
        public string Id { get; }
        public ChessPiece Piece { get; }
        public EnemyAbility Ability { get; }
        public string DisplayName { get; internal set; }
        public BattleTeam Team { get; }
        public GridPosition Position { get; set; }
        public int MaxHealth { get; }
        public int Health { get; private set; }
        public int Attack { get; }
        public int AttackRange { get; internal set; }
        public int MoveDistance { get; }
        public bool IsProtagonist { get; }
        public bool IsBoss { get; }
        public bool IsKnight { get; }
        public bool IsAutomatic { get; }
        public int InitialHealthBars { get; }
        public int HealthBars { get; private set; }
        public int Shield { get; private set; }
        public int DamageReduction { get; set; }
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
            bool isProtagonist = false,
            int healthBars = 1,
            bool isBoss = false,
            bool isKnight = false,
            bool isAutomatic = false,
            ChessPiece? piece = null,
            EnemyAbility ability = EnemyAbility.None)
        {
            Id = id;
            Piece = piece ?? ChessRules.Role(id);
            Ability = ability;
            DisplayName = displayName;
            Team = team;
            Position = position;
            MaxHealth = maxHealth;
            Health = maxHealth;
            Attack = attack;
            AttackRange = Piece==ChessPiece.King ? 1 : attackRange;
            MoveDistance = Piece switch
            {
                ChessPiece.King => 1,
                ChessPiece.Queen => Math.Min(2,moveDistance),
                ChessPiece.Knight => 2,
                _ => moveDistance
            };
            IsProtagonist = isProtagonist;
            InitialHealthBars = Math.Max(1, healthBars);
            HealthBars = InitialHealthBars;
            IsBoss = isBoss;
            IsKnight = isKnight;
            IsAutomatic = isAutomatic;
        }

        public int TakeDamage(int amount, int pierce = 0)
        {
            if (!IsAlive)
            {
                return 0;
            }

            var incoming = Math.Max(0, amount - Math.Max(0, DamageReduction - pierce));
            var absorbed = Math.Min(Shield, incoming);
            Shield -= absorbed;
            incoming -= absorbed;
            if (incoming <= 0)
            {
                return absorbed;
            }

            var before = Health;
            Health = Math.Max(0, Health - incoming);
            if (Health == 0 && HealthBars > 1)
            {
                HealthBars--;
                Health = MaxHealth;
            }
            return absorbed + before - Health;
        }

        public void AddShield(int amount)
        {
            Shield = Math.Max(0, Shield + Math.Max(0, amount));
        }

        public void Heal(int amount)
        {
            if (IsAlive)
            {
                Health = Math.Min(MaxHealth, Health + Math.Max(0, amount));
            }
        }

        public bool TryMove(GridPosition target)
        {
            if (!IsAlive || HasMoved || !ChessRules.Allows(Piece,Position,target,MoveDistance))
            {
                return false;
            }
            Position = target;
            HasMoved = true;
            return true;
        }

        public bool TryAttack(BattleUnitState target, int bonus = 0, int pierce = 0, int extraRange = 0)
        {
            if (HasAttacked || target == null || !target.IsAlive ||
                !IsAlive || target.Team==Team || !ChessRules.Allows(Piece,Position,target.Position,AttackRange+extraRange,true))
            {
                return false;
            }
            var damage = Attack;
            if (Id == "mordred_ally" && target.IsKnight)
            {
                damage = Mathf.CeilToInt(damage * 1.2f);
            }
            target.TakeDamage(damage + bonus, pierce);
            HasAttacked = true;
            return true;
        }

        internal void MarkMoved() => HasMoved=true;

        public void ResetTurn()
        {
            HasMoved = false;
            HasAttacked = false;
        }
    }

    public sealed partial class TacticalBattleState
    {
        // Emit immediately after each committed action, before any reaction changes the board.
        public enum ActionKind { Move, Strike, Cast, ComboStart, ComboFinish, Beam, Burst, Heal, Ward }
        public event Action<ActionKind,BattleUnitState,GridPosition,BattleSkillDefinition> ActionResolved;
        void Report(ActionKind kind,BattleUnitState unit,GridPosition aim,BattleSkillDefinition card=null)
            => ActionResolved?.Invoke(kind,unit,aim,card);

        public const int BoardSize = 8;
        public const int BossChargeTurns = 3;
        public const int MaxSkillCardsPerRound = 3;
        public const int MaxNoblePhantasmEnergy = 100;

        private readonly List<BattleUnitState> allies = new List<BattleUnitState>();
        private readonly List<BattleUnitState> enemies = new List<BattleUnitState>();
        private readonly HashSet<GridPosition> covers = new HashSet<GridPosition>();
        private readonly List<BattleSkillStack> skills = new List<BattleSkillStack>();
        private static readonly GridPosition[] AutoDirections =
        {
            new GridPosition(1, 0), new GridPosition(0, 1),
            new GridPosition(0, -1), new GridPosition(-1, 0)
        };

        public int Round { get; private set; } = 1;
        public int MaxRounds { get; }
        public BattleScenarioType Scenario { get; }
        public bool IsFinished { get; private set; }
        public BattleEndReason EndReason { get; private set; }
        public bool PlayerWon =>
            EndReason == BattleEndReason.EnemiesDefeated ||
            EndReason == BattleEndReason.BossDefeated ||
            EndReason == BattleEndReason.MordredBarBroken ||
            EndReason == BattleEndReason.MordredSurvived;
        public bool DeploymentComplete { get; private set; } = true;
        public int BossCharge { get; private set; }
        public int MaxMana { get; private set; }
        public int Mana { get; private set; }
        public int SkillCardsUsedThisRound { get; private set; }
        public int NoblePhantasmEnergy { get; private set; }
        public IReadOnlyList<BattleUnitState> Allies => allies;
        public IReadOnlyList<BattleUnitState> Enemies => enemies;
        public IReadOnlyCollection<GridPosition> Covers => covers;
        public IReadOnlyList<BattleSkillStack> Skills => skills;

        public int DragonCount { get; private set; }
        public const int DragonLimit=2;
        public bool TrySummonDragonSoldier(ChallengeRunState run, out string message) =>
            TrySummonDragon(run,ChessPiece.Pawn,out message);

        public bool TrySummonDragon(ChallengeRunState run, ChessPiece piece, out string message)
        {
            if (run == null || DeploymentComplete || IsFinished || Scenario == BattleScenarioType.MordredTrial)
            {
                message = "当前战斗不能召唤龙牙兵。";
                return false;
            }
            if (DragonCount >= DragonLimit) { message = "龙牙棋子已达上限（2）。"; return false; }
            if (FormationCards.Name(piece)==null) { message="无效兵种。"; return false; }
            if (run.DragonTeeth < 1) { message = "龙牙不足，需要 1 枚龙牙。"; return false; }
            for (var x = 0; x < 2; x++)
            for (var y = 0; y < BoardSize; y++)
            {
                var position = new GridPosition(x, y);
                if (IsOccupied(position) || IsCover(position)) continue;
                var unit=FormationCards.Create(piece,++DragonCount,position);
                AddUnit(unit);
                AddFormationCards(unit);
                run.DragonTeeth--;
                message = $"已召唤{unit.DisplayName}，点击 A、B 列空格调整位置。";
                return true;
            }
            message = "部署区域没有空位。";
            return false;
        }

        public TacticalBattleState(
            int maxRounds = 8,
            BattleScenarioType scenario = BattleScenarioType.Standard)
        {
            MaxRounds = maxRounds;
            Scenario = scenario;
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

        public void BeginDeployment()
        {
            DeploymentComplete = false;
        }

        public bool CompleteDeployment()
        {
            if (DeploymentComplete || IsFinished)
            {
                return false;
            }

            DeploymentComplete = true;
            for (var index = 0; index < allies.Count; index++)
            {
                allies[index].ResetTurn();
            }
            CheckPawnReactions();
            return true;
        }

        public bool TryDeploy(BattleUnitState unit, GridPosition target)
        {
            if (DeploymentComplete || IsFinished || unit == null ||
                unit.Team != BattleTeam.Ally || !unit.IsAlive ||
                target.X < 0 || target.X > 1 ||
                !IsInsideBoard(target) || IsOccupied(target, unit) || IsCover(target))
            {
                return false;
            }

            unit.Position = target;
            unit.ResetTurn();
            Report(ActionKind.Move,unit,target);
            return true;
        }

        public void AddCover(GridPosition position)
        {
            if (IsInsideBoard(position) && !IsOccupied(position))
            {
                covers.Add(position);
            }
        }

        public bool IsCover(GridPosition position)
        {
            return covers.Contains(position);
        }

        public void ConfigureSkillLoadout(SkillLoadoutState loadout)
        {
            skills.Clear();
            if (loadout != null)
            {
                skills.AddRange(loadout.BuildStacks());
                MaxMana = loadout.BattleManaCap;
            }
            else
            {
                MaxMana = 0;
            }
            Mana = MaxMana;
            SkillCardsUsedThisRound = 0;
            NoblePhantasmEnergy = 0;
        }

        public bool SkillReady(int skillIndex, out string message)
        {
            message = string.Empty;
            if (IsFinished || !DeploymentComplete)
            {
                message = "当前阶段不能使用技能卡。";
                return false;
            }
            if (skillIndex < 0 || skillIndex >= skills.Count)
            {
                message = "技能卡不存在。";
                return false;
            }
            if (SkillCardsUsedThisRound >= MaxSkillCardsPerRound)
            {
                message = "本回合已经使用三张技能卡。";
                return false;
            }

            var stack = skills[skillIndex];
            var definition = stack.Definition;
            if (definition.Id==FormationCards.Passive)
            {
                message="被动普攻，敌人进入相邻十字格时自动触发。";
                return false;
            }
            if (stack.UsesRemaining <= 0)
            {
                message = Council && Transformed && CouncilCards.Transforms(CouncilCards.Print(definition)) ? "本回合已经变形。" : "这张技能牌已用完。";
                return false;
            }
            if (stack.CooldownRemaining > 0)
            {
                message = $"技能冷却中，还需 {stack.CooldownRemaining} 回合。";
                return false;
            }
            if (Mana < definition.ManaCost)
            {
                message = "战中魔力不足。";
                return false;
            }
            if (definition.IsNoblePhantasm && NoblePhantasmEnergy < MaxNoblePhantasmEnergy)
            {
                message = $"宝具能量不足：{NoblePhantasmEnergy}/{MaxNoblePhantasmEnergy}。";
                return false;
            }

            var actor = FindUnitById(definition.OwnerId);
            if (actor == null || !actor.IsAlive)
            {
                message = "技能所属单位无法行动。";
                return false;
            }
            return true;
        }

        public bool CanUseSkill(int skillIndex, GridPosition targetPosition, out string message)
        {
            if (!SkillReady(skillIndex,out message)) return false;
            var definition=skills[skillIndex].Definition;
            if (CouncilCards.Print(definition)>0)
            {
                if (CouncilTarget(skillIndex,targetPosition)) return true;
                message="请选择白光环标出的目标，按 Esc 取消瞄准。";
                return false;
            }
            var actor=FindUnitById(definition.OwnerId);
            var target = FindUnit(targetPosition);
            if (FormationCards.Tile(definition)>=0)
            {
                if (FormationArea(definition,actor,targetPosition) && (definition.Target switch {
                    BattleSkillTarget.Enemy => target?.Team==BattleTeam.Enemy,
                    BattleSkillTarget.Ally => target?.Team==BattleTeam.Ally,
                    _ => target==null })) return true;
                message="请选择白光标出的合法目标，或按 Esc 取消。";
                return false;
            }
            if (definition.Target == BattleSkillTarget.Enemy)
            {
                if (target == null || target.Team != BattleTeam.Enemy ||
                    actor.Position.ManhattanDistance(target.Position) > definition.Range)
                {
                    message = "目标不在技能范围内。";
                    return false;
                }
            }
            else if (definition.Target == BattleSkillTarget.Ally)
            {
                if (target == null || target.Team != BattleTeam.Ally ||
                    actor.Position.ManhattanDistance(target.Position) > definition.Range)
                {
                    message = "必须选择范围内的友军。";
                    return false;
                }
            }
            else
            {
                if (target != null || !IsInsideBoard(targetPosition) ||
                    IsCover(targetPosition) ||
                    actor.Position.ManhattanDistance(targetPosition) > definition.MoveDistance)
                {
                    message = "必须选择技能范围内的空格。";
                    return false;
                }
            }

            return true;
        }

        public bool TryUseSkill(int skillIndex, GridPosition targetPosition, out string message)
        {
            if (!CanUseSkill(skillIndex,targetPosition,out message)) return false;
            var stack=skills[skillIndex];
            var definition=stack.Definition;
            if (CouncilCards.Print(definition)>0)
            {
                if (!CastCouncil(skillIndex,targetPosition,out message)) return false;
                CheckPawnReactions();
                return true;
            }
            var actor=FindUnitById(definition.OwnerId);
            var target=FindUnit(targetPosition);
            Mana -= definition.ManaCost;
            SkillCardsUsedThisRound++;
            stack.Consume();
            if (definition.IsNoblePhantasm)
            {
                NoblePhantasmEnergy = 0;
            }

            if (FormationCards.Tile(definition)>=0)
                message=CastFormation(definition,actor,targetPosition);
            else if (definition.Target == BattleSkillTarget.Enemy)
            {
                RefreshBossLinks();
                var damage = target.TakeDamage(definition.Damage);
                message = $"{definition.DisplayName}命中{target.DisplayName}，造成 {damage} 点伤害。";
            }
            else if (definition.Target == BattleSkillTarget.Ally)
            {
                target.AddShield(definition.ShieldAmount);
                message = $"{definition.DisplayName}为{target.DisplayName}提供 {definition.ShieldAmount} 点护盾。";
            }
            else
            {
                actor.Position = targetPosition;
                message = $"{actor.DisplayName}通过{definition.DisplayName}移动到 ({targetPosition.X + 1}, {targetPosition.Y + 1})。";
            }

            Report(ActionKind.Cast,actor,targetPosition,definition);
            EvaluateBattleEnd();
            CheckPawnReactions();
            return true;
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
            if (IsFinished || !DeploymentComplete || unit == null || !unit.IsAlive ||
                !IsInsideBoard(target) || IsOccupied(target, unit) || IsCover(target))
            {
                return false;
            }
            bool moved=Council && unit.Team==BattleTeam.Ally ? MoveThroughGate(unit,target) :
                CanSlide(unit,unit.Position,target) && unit.TryMove(target);
            if (moved)
            {
                Report(ActionKind.Move,unit,target);
                CheckPawnReactions();
            }
            return moved;
        }

        public bool TryAttack(BattleUnitState attacker, BattleUnitState target)
        {
            if (!CanAttack(attacker, target))
            {
                return false;
            }
            RefreshBossLinks();
            var success = Council && attacker.Id == "servant" ? CouncilAttack(attacker, target) : attacker.TryAttack(target);
            if (success)
            {
                Report(ActionKind.Strike,attacker,target.Position);
                if (attacker.Team == BattleTeam.Ally)
                {
                    AddNoblePhantasmEnergy(15);
                    if(attacker.IsAutomatic) PawnStruck?.Invoke(attacker,target);
                }
                else if (target.Team == BattleTeam.Ally)
                {
                    AddNoblePhantasmEnergy(8);
                }
            }
            EvaluateBattleEnd();
            return success;
        }

        public void EndPlayerTurn()
        {
            if (IsFinished || !DeploymentComplete)
            {
                return;
            }

            LastGuardTurn = null;
            foreach (var ally in allies)
            {
                if (ally.IsAlive && ally.IsAutomatic) PerformAutomaticAllyTurn(ally);
                EvaluateBattleEnd();
                if (IsFinished) return;
            }
            RefreshBossLinks();
            foreach (var enemy in enemies)
            {
                if (IsFinished) return;
                if (!enemy.IsAlive)
                {
                    continue;
                }

                if (enemy.Id == GuardId)
                {
                    PerformGuardTurn(enemy);
                    continue;
                }

                if (enemy.Id == "arthur")
                {
                    PerformArthurTurn(enemy);
                    continue;
                }

                if (enemy.Ability == EnemyAbility.Heal && Round % 2 == 0)
                {
                    HealLivingEnemies(12);
                    Report(ActionKind.Heal,enemy,enemy.Position);
                }
                if (enemy.Ability == EnemyAbility.Ward && Round % 2 == 1)
                {
                    ShieldLivingEnemies(10);
                    Report(ActionKind.Ward,enemy,enemy.Position);
                }
                if (enemy.Ability == EnemyAbility.Burst)
                {
                    PerformBurst(enemy);
                    Report(ActionKind.Burst,enemy,enemy.Position);
                }

                PerformStandardEnemyTurn(enemy);
            }

            EvaluateBattleEnd();
            if (IsFinished)
            {
                return;
            }

            if (Round >= MaxRounds)
            {
                Finish(Scenario == BattleScenarioType.MordredTrial
                    ? BattleEndReason.MordredSurvived
                    : BattleEndReason.RoundLimit);
                return;
            }

            Round++;
            if (Council) ResetCouncilTurn();
            SkillCardsUsedThisRound = 0;
            var manaRestore = Mathf.CeilToInt(MaxMana * 0.1f);
            Mana = Math.Min(MaxMana, Mana + manaRestore);
            for (var index = 0; index < skills.Count; index++)
            {
                skills[index].TickCooldown();
            }
            BossCharge = Math.Min(BossCharge, BossChargeTurns);
            for (var index = 0; index < allies.Count; index++) allies[index].ResetTurn();
            for (var index = 0; index < enemies.Count; index++) enemies[index].ResetTurn();
        }

        private void AddNoblePhantasmEnergy(int amount)
        {
            NoblePhantasmEnergy = Math.Min(
                MaxNoblePhantasmEnergy,
                NoblePhantasmEnergy + Math.Max(0, amount));
        }

        private void PerformAutomaticAllyTurn(BattleUnitState ally)
        {
            if (ally.HasAttacked || ally.HasMoved) return;
            var visited = new bool[BoardSize, BoardSize];
            var firstStep = new GridPosition[BoardSize, BoardSize];
            var queue = new Queue<GridPosition>();
            var start = ally.Position;
            visited[start.X, start.Y] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var position = queue.Dequeue();
                foreach (var enemy in enemies)
                {
                    if (!enemy.IsAlive || position.ManhattanDistance(enemy.Position) > ally.AttackRange) continue;
                    if (position.ManhattanDistance(start) > 0 && ally.TryMove(firstStep[position.X, position.Y]))
                        Report(ActionKind.Move,ally,ally.Position);
                    if (ally.Position.ManhattanDistance(enemy.Position) <= ally.AttackRange) TryAttack(ally, enemy);
                    return;
                }
                foreach (var direction in AutoDirections)
                {
                    var next = new GridPosition(position.X + direction.X, position.Y + direction.Y);
                    if (!IsInsideBoard(next) || visited[next.X, next.Y] || IsOccupied(next, ally) || IsCover(next)) continue;
                    visited[next.X, next.Y] = true;
                    firstStep[next.X, next.Y] = position.ManhattanDistance(start) == 0 ? next : firstStep[position.X, position.Y];
                    queue.Enqueue(next);
                }
            }
        }

        private void PerformStandardEnemyTurn(BattleUnitState enemy)
        {
            var order=PreviewEnemy(enemy);
            if (order==null) return;
            if (order.Steps.Length>0 && !TryMove(enemy,order.Destination)) return;
            if (order.Strikes) TryAttack(enemy,order.Target);
        }

        private void PerformArthurTurn(BattleUnitState arthur)
        {
            if (BossCharge < BossChargeTurns)
            {
                BossCharge++;
            }

            if (BossCharge >= BossChargeTurns)
            {
                ExecuteArthurBeam(arthur);
                BossCharge = 0;
                return;
            }

            PerformStandardEnemyTurn(arthur);
        }

        public BattleUnitState BeamTarget(BattleUnitState arthur, out bool column)
        {
            var target = FindEnemyTarget(arthur, BoardSize);
            column = target!=null && Math.Abs(target.Position.X - arthur.Position.X) >=
                            Math.Abs(target.Position.Y - arthur.Position.Y);
            return target;
        }

        private void ExecuteArthurBeam(BattleUnitState arthur)
        {
            var target=BeamTarget(arthur,out var useColumn);
            if (target==null) return;
            foreach (var ally in allies)
            {
                if (!ally.IsAlive)
                {
                    continue;
                }

                var onBeam = useColumn
                    ? ally.Position.X == target.Position.X
                    : ally.Position.Y == target.Position.Y;
                if (!onBeam)
                {
                    continue;
                }

                if (ConsumeCoverBetween(arthur.Position, ally.Position))
                {
                    continue;
                }
                ally.TakeDamage(55);
            }
            Report(ActionKind.Beam,arthur,target.Position);
        }

        private void PerformBurst(BattleUnitState knight)
        {
            foreach (var ally in allies)
            {
                if (ally.IsAlive && knight.Position.ManhattanDistance(ally.Position) <= 2)
                {
                    ally.TakeDamage(12);
                }
            }
        }

        private void HealLivingEnemies(int amount)
        {
            foreach (var enemy in enemies)
            {
                if (enemy.IsAlive)
                {
                    enemy.Heal(amount);
                }
            }
        }

        private void ShieldLivingEnemies(int amount)
        {
            foreach (var enemy in enemies)
            {
                if (enemy.IsAlive)
                {
                    enemy.AddShield(amount);
                }
            }
        }

        private void RefreshBossLinks()
        {
            foreach (var enemy in enemies)
            {
                if (!enemy.IsBoss)
                {
                    continue;
                }

                var linkedKnights = 0;
                foreach (var knight in enemies)
                {
                    if (knight.IsAlive && knight.IsKnight &&
                        enemy.Position.ManhattanDistance(knight.Position) <= 2)
                    {
                        linkedKnights++;
                    }
                }

                enemy.DamageReduction = Math.Min(60, linkedKnights * 20);
            }
        }

        private bool ConsumeCoverBetween(GridPosition from, GridPosition to)
        {
            if (from.X == to.X)
            {
                var start = Math.Min(from.Y, to.Y) + 1;
                var end = Math.Max(from.Y, to.Y);
                for (var y = start; y < end; y++)
                {
                    var position = new GridPosition(from.X, y);
                    if (covers.Remove(position))
                    {
                        return true;
                    }
                }
            }

            if (from.Y == to.Y)
            {
                var start = Math.Min(from.X, to.X) + 1;
                var end = Math.Max(from.X, to.X);
                for (var x = start; x < end; x++)
                {
                    var position = new GridPosition(x, from.Y);
                    if (covers.Remove(position))
                    {
                        return true;
                    }
                }
            }
            return false;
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

        private BattleUnitState FindUnit(GridPosition position)
        {
            foreach (var ally in allies)
            {
                if (ally.IsAlive && ally.Position.X == position.X && ally.Position.Y == position.Y)
                {
                    return ally;
                }
            }
            foreach (var enemy in enemies)
            {
                if (enemy.IsAlive && enemy.Position.X == position.X && enemy.Position.Y == position.Y)
                {
                    return enemy;
                }
            }
            return null;
        }

        private BattleUnitState FindUnitById(string unitId)
        {
            foreach (var ally in allies)
            {
                if (ally.IsAlive && string.Equals(ally.Id, unitId, StringComparison.Ordinal))
                {
                    return ally;
                }
            }
            foreach (var enemy in enemies)
            {
                if (enemy.IsAlive && string.Equals(enemy.Id, unitId, StringComparison.Ordinal))
                {
                    return enemy;
                }
            }
            return null;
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

            if (Scenario == BattleScenarioType.MordredTrial)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy.Id == "mordred" && enemy.HealthBars < enemy.InitialHealthBars)
                    {
                        Finish(BattleEndReason.MordredBarBroken);
                        return;
                    }
                }
            }

            var bossAlive = false;
            var hasBoss = false;
            var enemyAlive = false;
            foreach (var enemy in enemies)
            {
                enemyAlive |= enemy.IsAlive;
                if (enemy.IsBoss)
                {
                    hasBoss = true;
                    bossAlive |= enemy.IsAlive;
                }
            }

            if (hasBoss && !bossAlive)
            {
                Finish(BattleEndReason.BossDefeated);
                return;
            }

            if (!enemyAlive)
            {
                Finish(BattleEndReason.EnemiesDefeated);
            }
        }

        private void Finish(BattleEndReason reason)
        {
            IsFinished = true;
            EndReason = reason;
        }
    }
}
