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
            var hud=GuideGraphic.Group(root,"GuardIntent",0,0,810,66);
            Anchor(hud,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-9));
            GuideGraphic.Strip(hud);
            phaseText=GuideGraphic.Print(hud,uiFont,"",66,5,98,54,18);
            phaseText.fontStyle=FontStyle.Bold;
            GuideGraphic.Step(hud,170,33);
            planText=GuideGraphic.Print(hud,uiFont,"",185,4,426,56);
            guardLife=GuideGraphic.Print(hud,uiFont,"",610,0,138,49,17);
            guardLife.alignment=TextAnchor.MiddleCenter;
            Panel(hud,"Track",Vector2.up,621,-45,115,3,Blue);
            guardMeter=Panel(hud,"GuardHP",Vector2.up,621,-45,115,3,FoeRing);
        }

        void BridgeInfo()
        {
            var guard=battle.Enemies[0];
            phaseText.text=battle.PlayerActing?RoleName(battle.ActiveUnit)+"行动":"敌方意图";
            guardLife.text=$"{guard.Health} / {guard.MaxHealth}";
            guardMeter.sizeDelta=new Vector2(115f*guard.Health/guard.MaxHealth,3);
            battleGoal.text=$"{battle.MaxRounds} 轮内击败守卫，保护白王";
            if(battle.IsFinished)
            {
                phaseText.text="战斗结束";
                planText.text=EndMessage(battle.EndReason);
                return;
            }
            string to=plan?.Target==null?"":Who(plan.Target);
            int loss=plan?.Target==null?0:Mathf.Clamp(guard.Attack-plan.Target.DamageReduction-plan.Target.Shield,0,plan.Target.Health);
            string march=plan==null || plan.Steps.Length==0?"":"移动至 "+Cell(plan.Destination)+"，";
            planText.text=plan?.Target==null?"守卫本回合无法接近":
                "黑车   /   "+march+(plan.Strikes?$"攻击{to}  生命 −{loss}":"追击"+to);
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
            var color=won?IvoryRelief.Blue:IvoryRelief.Wine;
            modal=Panel(battleRoot.transform,"BattleResult",Vector2.one*.5f,0,0,1,1,new Color(.19f,.25f,.34f,.5f));
            modal.anchorMin=Vector2.zero;modal.anchorMax=Vector2.one;
            modal.offsetMin=modal.offsetMax=Vector2.zero;
            var panel=Panel(modal,"ResultPanel",Vector2.one*.5f,0,0,584,320,Navy);
            CardSurface.Depth(panel,color,9);
            IvoryRelief.Piece(panel,won?0:5,515,72,89);
            IvoryRelief.Rule(panel,31,130,522);
            Caption(panel,$"{mapEvent.Title}    /    第 {battle.Round} 轮",18,34,20,510,38,color);
            string heading=retreat?"确认撤退？":won?"战斗胜利":battle.EndReason==BattleEndReason.RoundLimit?"轮次耗尽":"主角倒下";
            Caption(panel,heading,35,33,66,422,62,IvoryRelief.Letter).fontStyle=FontStyle.Bold;
            string description=won?(run.Kit.HasScale?"龙牙 × 1":"龙牙 × 1      龙鳞护符 × 1"):
                "本场没有奖励，守卫会留在桥头，可再次挑战。";
            Caption(panel,description,20,34,132,520,68,IvoryRelief.Letter);
            if(won && !retreat) bridgeVictory?.Invoke();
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
