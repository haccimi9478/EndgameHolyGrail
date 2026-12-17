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
        Text forecastText, lessonTitle, lessonBody;
        IslandCampaign.Encounter lesson;
        int lastBeamWarning;

        void BuildLesson(Transform root)
        {
            watched=null;
            lastBeamWarning=0;
            lesson=IslandCampaign.Find(mapEvent.Id);
            var notes=Panel(root,"EnemyLesson",Vector2.one,-22,-797,354,89,Navy);
            CardSurface.Depth(notes,Gilt);
            lessonTitle=Caption(notes,"",17,17,5,320,26,Gilt);
            lessonTitle.fontStyle=FontStyle.Bold;
            lessonBody=Caption(notes,"",16,17,30,320,54,TextColor);
            if (battle.IsBridgeBattle) return;
            var bar=Panel(root,"EnemyIntent",Vector2.up,462,-16,710,62,Navy);
            CardSurface.Depth(bar,CardSurface.Rose);
            forecastText=Caption(bar,"",18,16,2,553,58,TextColor);
            var next=CreateButton(bar,"切换敌人  Tab",CycleEnemy,new Vector2(125,42),Blue);
            Anchor((RectTransform)next.transform,Vector2.one,Vector2.one,new Vector2(-12,-10));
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
                EnemyAbility.Heal => battle.Round%2==0 ? "本轮全队回血 12" : "下轮全队回血 12",
                EnemyAbility.Ward => battle.Round%2==1 ? "本轮全队护盾 +10" : "下轮全队护盾 +10",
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
                lessonBody.text="两步内每名近卫让黑王少受 20 伤害。\n每三轮一次王炮，留意红色行列。";
            }
            else if (battle.Scenario==BattleScenarioType.MordredTrial)
            {
                lessonTitle.text="试炼   /   黑马";
                lessonBody.text="黑马能跳过前排，别让白王落单。\n击破一条血或坚持五回合即可。";
            }
            else if (lesson!=null && battle.Enemies[0].IsAlive)
            {
                lessonTitle.text="应对   /   "+IslandCampaign.Topics[lesson.Stage];
                lessonBody.text=lesson.Hint;
            }
            else
            {
                lessonTitle.text="敌情   /   "+RoleName(watched);
                lessonBody.text=$"{watched.DisplayName}   ·   {Rule(watched)}\n看预判落点，避开它的攻击范围。";
            }
            if (selectedSkillIndex<0) Border(watched.Position,Gilt);
            if (!forecasts.TryGetValue(watched,out var order) || order==null)
            {
                if (!battle.IsBridgeBattle) forecastText.text=watched.DisplayName+"   /   "+Mechanic(watched);
                return;
            }
            if (selectedSkillIndex<0 && order.Steps.Length>0) Border(order.Destination,Coral);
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
