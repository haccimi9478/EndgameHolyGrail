using System.Collections.Generic;
using HGW.Tactical;
using HGW.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        readonly Dictionary<BattleUnitState,TacticalBattleState.GuardIntent> forecasts =
            new Dictionary<BattleUnitState,TacticalBattleState.GuardIntent>();
        BattleUnitState watched;
        Text forecastText, lessonTitle, lessonBody, battleGoal;
        IslandCampaign.Encounter lesson;
        int lastBeamWarning;

        void BuildLesson(Transform root)
        {
            watched=null;
            lastBeamWarning=0;
            lesson=mapEvent.Encounter ?? IslandCampaign.Find(mapEvent.Id);
            var notes=GuideGraphic.Group(root,"EnemyLesson",199,221,237,242);
            IvoryRelief.Mount(notes,IvoryRelief.Cut.Tablet,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            battleHints.Track(notes);
            GuideGraphic.Step(notes,22,39);
            lessonTitle=GuideGraphic.Print(notes,uiFont,"",35,22,195,33,18);
            lessonTitle.color=IvoryRelief.Gold;
            lessonBody=GuideGraphic.Print(notes,uiFont,"",13,56,211,94,14);
            GuideGraphic.Print(notes,uiFont,"菱形移动 · 光环选取 · 黑角威胁",13,146,211,31,14);
            GuideGraphic.Print(notes,uiFont,"到顶即可行动，速度越高\n行动越快。点棋子查看详情。",13,174,211,50,15).color=IvoryRelief.Blue;
            if (battle.IsBridgeBattle) return;
            var bar=GuideGraphic.Group(root,"EnemyIntent",0,0,820,78);
            Anchor(bar,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-4));
            IvoryRelief.Add(bar,IvoryRelief.Cut.Badge,46,3,728,69,IvoryRelief.Ivory,IvoryRelief.Bronze,2);
            GuideGraphic.Step(bar,70,38);
            forecastText=GuideGraphic.Print(bar,uiFont,"",87,5,515,66);
            var next=GuideGraphic.Action(bar,uiFont,614,21,146,"Tab",46,"切换敌人",CycleEnemy,battleHints);
            next.gameObject.SetActive(battle.Enemies.Count>1);
        }

        void CycleEnemy()
        {
            if (Busy || !active || battle.IsFinished || battle.Enemies.Count<2) return;
            var units=battle.Enemies;
            int index=0;
            while (index<units.Count && units[index]!=watched) index++;
            for (int i=1;i<=units.Count;i++)
            {
                var u=units[(index+i)%units.Count];
                if (!u.IsAlive) continue;
                watched=u;
                Refresh();
                Reveal(u);
                return;
            }
        }

        bool BeamReady(BattleUnitState u) => u.Id=="arthur" &&
            battle.BossCharge+1>=TacticalBattleState.BossChargeTurns;

        string Mechanic(BattleUnitState u)
        {
            if (BeamReady(u))
            {
                var target=battle.BeamTarget(u,out bool column);
                if (target==null) return "王炮蓄满，当前没有目标";
                string line=column ? $"{(char)('A'+target.Position.X)} 列" : $"第 {target.Position.Y+1} 行";
                return $"王炮将贯穿 {line}，分散站位或借掩体抵挡";
            }
            return u.Ability switch {
                EnemyAbility.Heal => u.TurnsTaken%2==1 ? "行动时全队回血 12" : "再行动两次后回血 12",
                EnemyAbility.Ward => u.TurnsTaken%2==0 ? "行动时全队护盾 +10" : "再行动两次后加盾 10",
                EnemyAbility.Burst => "移动前两步内剑气 12 伤害",
                _ => Rule(u)+"，攻击 "+u.Attack
            };
        }

        void RefreshLesson()
        {
            if (battle.IsFinished) return;
            if (battle.Scenario==BattleScenarioType.SaberFinal && BeamReady(battle.Enemies[0]) &&
                lastBeamWarning!=battle.Round)
            {
                lastBeamWarning=battle.Round;
                watched=battle.Enemies[0];
            }
            if (watched==null || !watched.IsAlive)
            {
                foreach (var enemy in battle.Enemies)
                    if (enemy.IsAlive) { watched=enemy; break; }
            }
            if (watched==null || !watched.IsAlive) return;

            if (battle.Scenario==BattleScenarioType.SaberFinal)
            {
                lessonTitle.text="决战   /   黑王与近卫";
                lessonBody.text="两格内每名近卫减伤 20。\n黑王每三次行动发射王炮。";
            }
            else if (battle.Scenario==BattleScenarioType.MordredTrial)
            {
                lessonTitle.text="试炼   /   黑马";
                lessonBody.text="黑马能跳过前排，别让白王落单。\n击破一条血或坚持五轮即可。";
            }
            else if (lesson!=null && battle.Enemies[0].IsAlive)
            {
                lessonTitle.text=IslandCampaign.Topics[lesson.Stage];
                lessonBody.text=lesson.Hint;
                // Keep each sentence on its own line, including the closing punctuation.
                lessonBody.fontSize=lesson.Hint.IndexOf('\n')>=16 || lesson.Hint.Length-lesson.Hint.LastIndexOf('\n')>16 ? 13 : 14;
            }
            else
            {
                lessonTitle.text="敌情   /   "+RoleName(watched);
                lessonBody.text=$"{watched.DisplayName}   ·   {Rule(watched)}\n看预判落点，避开它的攻击范围。";
            }
            if (selectedSkillIndex<0) Border(watched.Position,new Color32(54,57,64,255));
            if (!forecasts.TryGetValue(watched,out var order) || order==null)
            {
                if (!battle.IsBridgeBattle) forecastText.text=watched.DisplayName+"   /   "+Mechanic(watched);
                return;
            }
            if (selectedSkillIndex<0 && order.Steps.Length>0) Border(order.Destination,Silver);
            if (battle.IsBridgeBattle) return;
            string action=order.Target==null ? "当前无可追击目标" :
                (order.Steps.Length>0 ? "至 "+Cell(order.Destination)+"，" : "原地")+
                (order.Strikes ? "攻击 " : "追击 ")+Who(order.Target);
            string detail=Mechanic(watched);
            if (watched.Ability==EnemyAbility.None)
                detail+="   /   "+(watched.Piece==ChessPiece.Knight ? "日字攻击" : $"射程 {watched.AttackRange}");
            forecastText.text=$"{Cell(watched.Position)}  {watched.DisplayName}   ·   {detail}\n预计   {action}";
        }
    }
}
