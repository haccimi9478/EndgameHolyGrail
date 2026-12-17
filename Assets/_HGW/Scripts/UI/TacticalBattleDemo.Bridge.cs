using System.Collections;
using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        readonly Dictionary<BattleUnitState,Transform> pieces = new Dictionary<BattleUnitState,Transform>();
        Text planText, phaseText, guardLife;
        readonly List<LineRenderer> borders = new List<LineRenderer>();
        int visibleBorders;
        Material borderMaterial;

        void ClearBorders()
        {
            ClearLights();
            foreach (var r in borders) r.enabled=false;
            visibleBorders=0;
        }

        void Border(GridPosition p, Color color)
        {
            if (visibleBorders==borders.Count)
            {
                var r = new GameObject("TileOutline").AddComponent<LineRenderer>();
                r.transform.SetParent(arenaRoot.transform,false);
                r.sharedMaterial=borderMaterial;
                r.useWorldSpace=false;
                r.loop=true;
                r.positionCount=4;
                r.widthMultiplier=.056f;
                r.SetPosition(0,new Vector3(-.429f,0,-.429f));
                r.SetPosition(1,new Vector3(-.429f,0,.429f));
                r.SetPosition(2,new Vector3(.429f,0,.429f));
                r.SetPosition(3,new Vector3(.429f,0,-.429f));
                borders.Add(r);
            }
            var border=borders[visibleBorders++];
            border.transform.position=Ground(p)+Vector3.up*.07f;
            border.startColor=border.endColor=color;
            border.enabled=true;
        }
        RectTransform guardMeter;
        CanvasGroup commands;
        Button summonButton;
        bool resolving;
        RectTransform modal;
        TacticalBattleState.GuardIntent plan;
        bool Busy => resolving || modal != null;

        static string Cell(GridPosition p) => $"{(char)('A'+p.X)}{p.Y+1}";
        static Vector3 Ground(GridPosition p) => ToWorld(p.X,p.Y,0);
        static string Who(BattleUnitState u) => u.DisplayName;

        void BridgeHud(Transform root)
        {
            borders.Clear();
            var hud=Panel(root,"GuardIntent",Vector2.up,462,-16,710,62,Navy);
            CardSurface.Depth(hud,CardSurface.Rose);
            phaseText=Caption(hud,"",19,17,3,115,53,CardSurface.Mint);
            phaseText.fontStyle=FontStyle.Bold;
            Panel(hud,"Rule",Vector2.up,126,-13,2,36,Blue);
            planText=Caption(hud,"",18,144,3,415,52,TextColor);
            guardLife=Caption(hud,"",17,560,0,138,49,CardSurface.Rose);
            guardLife.alignment=TextAnchor.MiddleCenter;
            Panel(hud,"Track",Vector2.up,571,-45,115,5,Blue);
            guardMeter=Panel(hud,"GuardHP",Vector2.up,571,-45,115,5,Coral);
        }

        void BridgeInfo()
        {
            var guard=battle.Enemies[0];
            var unit=selectedUnit;
            phaseText.text=battle.DeploymentComplete?"我方行动":"部署阶段";
            guardLife.text=$"{guard.Health} / {guard.MaxHealth}";
            guardMeter.sizeDelta=new Vector2(115f*guard.Health/guard.MaxHealth,5);
            titleText.text=$"赤甲守卫   /   {battle.MaxRounds} 回合内击败守卫";
            if(battle.IsFinished)
            {
                phaseText.text="战斗结束";
                planText.text=EndMessage(battle.EndReason);
                return;
            }
            if(!battle.DeploymentComplete)
            {
                planText.text="金框为黑车，红框为预计落点   ·   保护白王";
                selectedText.text="部署区    /    A、B 列\n\n"+(unit==null?"点击友军，再点击青点调整站位。":"已选 "+Who(unit)+"    /    点击青点部署。")+"\n也可以直接开始战斗。";
            }
            else
            {
                string to=plan?.Target==null?"":Who(plan.Target);
                int loss=plan?.Target==null?0:Mathf.Clamp(guard.Attack-plan.Target.DamageReduction-plan.Target.Shield,0,plan.Target.Health);
                string march=plan==null || plan.Steps.Length==0?"":"移动至 "+Cell(plan.Destination)+"，";
                planText.text=plan?.Target==null?"守卫本回合无法接近":
                    "黑车   /   "+march+(plan.Strikes?$"攻击{to}  生命 −{loss}":"追击"+to);
                if(unit==null)
                    selectedText.text="选择主角或英灵\n\n每人可以移动一次、普攻一次。\n技能牌独立结算，每回合最多三张。";
                else if(unit.IsAutomatic)
                    selectedText.text=PawnInfo(unit);
                else
                {
                    var bonus=battle.BonusMove(unit);
                    var move=unit.HasMoved && bonus==0?"已移动":$"可走 {Mathf.Min(unit.MoveDistance,(unit.HasMoved?0:unit.MoveDistance)+bonus)} 格";
                    var attack=unit.HasAttacked?"已攻击":battle.CanAttack(unit,guard)?"点击守卫普攻":"普攻距离不足";
                    selectedText.text=$"{RoleName(unit)}   {Cell(unit.Position)}   /   {Rule(unit)}\n生命 {unit.Health}/{unit.MaxHealth}    护盾 {unit.Shield}\n攻击 {unit.Attack}    射程 {unit.AttackRange}\n\n{move}    ·    {attack}";
                }
            }
        }

        static IEnumerator Pause(float seconds)
        {
            for(float t=0;t<seconds;t+=MotionDelta) yield return null;
        }

        IEnumerator FloatNumber(Transform piece,string value,Color color)
        {
            var label=Caption(battleRoot.transform,value,32,0,0,265,49,color);
            label.fontStyle=FontStyle.Bold;
            label.alignment=TextAnchor.MiddleCenter;
            var rect=label.rectTransform;
            rect.pivot=Vector2.one*.5f;
            label.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(2,-2);
            var point=piece.position;
            for(float t=0;t<1 && piece;t+=MotionDelta/.48f)
            {
                rect.localScale=Vector3.one*(1+.22f*Mathf.Sin(Mathf.Min(1,t*2.8f)*Mathf.PI));
                AtBoardPoint(rect,point,new Vector2(0,91+37*Out(t)));
                label.color=Color.Lerp(color,new Color(color.r,color.g,color.b,0),Mathf.InverseLerp(.68f,1,t));
                yield return null;
            }
            Destroy(label.gameObject);
        }

        void ShowDebrief(bool retreat)
        {
            if(modal) return;
            Reveal(null);
            bool won=battle.PlayerWon;
            var color=won?CardSurface.Mint:CardSurface.Rose;
            modal=Panel(battleRoot.transform,"BattleResult",Vector2.one*.5f,0,0,1,1,new Color(.02f,.04f,.08f,.72f));
            modal.anchorMin=Vector2.zero;modal.anchorMax=Vector2.one;
            modal.offsetMin=modal.offsetMax=Vector2.zero;
            var panel=Panel(modal,"ResultPanel",Vector2.one*.5f,0,0,584,320,Navy);
            CardSurface.Depth(panel,color,9);
            Caption(panel,$"赤甲守卫    /    第 {battle.Round} 回合",18,34,20,510,38,color);
            string heading=retreat?"确认撤退？":won?"战斗胜利":battle.EndReason==BattleEndReason.RoundLimit?"回合耗尽":"主角倒下";
            Caption(panel,heading,35,33,66,510,62,TextColor).fontStyle=FontStyle.Bold;
            string description=won?(run.Kit.HasScale?"龙牙 × 1":"龙牙 × 1      龙鳞护符 × 1"):
                "本场没有奖励，守卫会留在桥头，可再次挑战。";
            Caption(panel,description,20,34,132,520,68,TextColor);
            var back=CreateButton(panel,retreat?"确认撤退":"返回地图",()=>{
                if(active && modal) Finish(won,retreat?BattleEndReason.ProtagonistRetreated:battle.EndReason);
            },new Vector2(retreat?240:510,60),retreat?Blue:Gilt);
            Anchor((RectTransform)back.transform,Vector2.zero,Vector2.zero,new Vector2(36,34));
            if(!retreat) return;
            var resume=CreateButton(panel,"继续战斗",DismissRetreat,new Vector2(251,60),Gilt);
            Anchor((RectTransform)resume.transform,Vector2.zero,Vector2.zero,new Vector2(296,34));
        }

        void DismissRetreat()
        {
            if(!modal || battle.IsFinished) return;
            Destroy(modal.gameObject);
            modal=null;
        }
    }
}
