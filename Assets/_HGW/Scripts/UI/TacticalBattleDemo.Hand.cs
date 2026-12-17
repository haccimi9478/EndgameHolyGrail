using System.Collections;
using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        sealed class Hand
        {
            public RectTransform root;
            public CanvasGroup group;
            public readonly List<Button> buttons=new List<Button>();
            public readonly List<SkillFace> faces=new List<SkillFace>();
            public Coroutine motion;
        }

        readonly Dictionary<(BattleUnitState,bool),Hand> hands=new Dictionary<(BattleUnitState,bool),Hand>();
        Hand shown;

        void InitializeHands()
        {
            commands=battleCanvasObject.AddComponent<CanvasGroup>();
            shown=null;
            hands.Clear();
            battle.ActionResolved+=RecordAction;
            InitMotion();
            foreach(var ally in battle.Allies) CacheHand(ally);
        }

        Hand CacheHand(BattleUnitState owner)
        {
            var key=(owner,owner.Id=="servant" && battle.Cannon);
            if(hands.TryGetValue(key,out var hand)) return hand;
            var bar=CreateRect("BattleSkillBar_"+owner.Id,battleRoot.transform,Vector2.zero);
            Anchor(bar,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-195,9));
            hand=new Hand { root=bar, group=bar.gameObject.AddComponent<CanvasGroup>() };
            hands.Add(key,hand);
            hand.group.alpha=0;
            for(int i=0;i<battle.Skills.Count;i++)
            {
                var def=battle.Skills[i].Definition;
                if(def.OwnerId!=owner.Id) continue;
                int local=hand.buttons.Count;
                var r=Panel(bar,def.Id,Vector2.zero,local*152,-44,138,194,Color.clear);
                var btn=r.gameObject.AddComponent<Button>();
                btn.transition=Selectable.Transition.None;
                btn.navigation=new Navigation {mode=Navigation.Mode.None};
                var face=SkillFace.Build(r,uiFont,def,true);
                hand.faces.Add(face);
                if(def.Id!=FormationCards.Passive)
                {
                    btn.onClick.AddListener(()=>{ if(shown==hand) SelectSkill(slots[local]); });
                    var keycap=Panel(r.Find("Card"),"Hotkey",Vector2.up,92,-3,36,31,Navy);
                    keycap.GetComponent<Image>().raycastTarget=false;
                    Caption(keycap,(local+1).ToString(),21,0,0,36,31,TextColor).alignment=TextAnchor.MiddleCenter;
                }
                hand.buttons.Add(btn);
            }
            bar.sizeDelta=new Vector2(Mathf.Max(0,hand.buttons.Count*152-14),194);
            bar.gameObject.SetActive(false);
            return hand;
        }

        void SwitchHand(Hand hand,bool enter)
        {
            if(hand==null) return;
            if(hand.motion!=null) StopCoroutine(hand.motion);
            hand.group.blocksRaycasts=enter;
            hand.group.interactable=enter;
            if(enter)
            {
                hand.root.gameObject.SetActive(true);
                hand.root.SetAsLastSibling();
            }
            hand.motion=StartCoroutine(Deal(hand,enter));
        }

        IEnumerator Deal(Hand hand,bool enter)
        {
            float alpha=hand.group.alpha;
            float duration=enter?.21f:.14f;
            int count=hand.buttons.Count;
            float delay=enter?.016f:0;
            var start=new float[count];
            for(int i=0;i<count;i++) start[i]=((RectTransform)hand.buttons[i].transform).anchoredPosition.y;
            for(float t=0;;t+=Time.unscaledDeltaTime)
            {
                hand.group.alpha=Mathf.SmoothStep(alpha,enter?1:0,t/duration);
                for(int i=0;i<count;i++)
                {
                    float p=Mathf.Clamp01((t-i*delay)/duration);
                    float ease=enter?1-Mathf.Pow(1-p,3):p*p;
                    var rect=(RectTransform)hand.buttons[i].transform;
                    rect.anchoredPosition=new Vector2(i*152,Mathf.Lerp(start[i],enter?0:-52,ease));
                }
                if(t>=duration+delay*count) break;
                yield return null;
            }
            if(!enter) hand.root.gameObject.SetActive(false);
            hand.motion=null;
        }

        void RefreshSkillBar()
        {
            var owner=selectedUnit ?? FindUnitById("servant") ?? FindUnitById("master");
            if(owner==null) return;
            var next=CacheHand(owner);
            if(next!=shown)
            {
                SwitchHand(shown,false);
                shown=next;
                SwitchHand(next,true);
                skillButtons.Clear();
                skillButtons.AddRange(next.buttons);
                faces.Clear();
                faces.AddRange(next.faces);
            }
            slots.Clear();
            for(int i=0;i<battle.Skills.Count;i++)
            {
                var stack=battle.Skills[i];
                if(stack.Definition.OwnerId!=owner.Id) continue;
                int local=slots.Count;
                slots.Add(i);
                skillButtons[local].interactable=battle.DeploymentComplete && !battle.IsFinished &&
                    stack.Definition.Id!=FormationCards.Passive;
                faces[local].State(stack,battle.SkillReady(i,out _),i==selectedSkillIndex,
                    battle.Council && battle.CouncilLocked(i),battle.DeploymentComplete,owner.HasAttacked);
            }
        }

        static string PawnInfo(BattleUnitState unit) =>
            $"龙牙兵   /   {Cell(unit.Position)}   生命 {unit.Health}/{unit.MaxHealth}\n十字相邻时自动普攻 18，每回合一次。\n未移动则回合末自动追敌。\n\n"+
            (unit.HasMoved?"已移动":"可走 1 格")+"   ·   "+(unit.HasAttacked?"已攻击":"警戒中");

        void UpdateRoster()
        {
            bool can=!battle.DeploymentComplete && battle.Scenario!=BattleScenarioType.MordredTrial;
            summonButton.interactable=can && battle.DragonCount<TacticalBattleState.DragonLimit && run.DragonTeeth>0;
            summonButton.GetComponentInChildren<Text>().text=battle.Scenario==BattleScenarioType.MordredTrial?
                "试炼不可召唤":!can?$"龙牙 {run.DragonTeeth}    /    仅部署时可召唤":
                $"召唤龙牙棋子   {battle.DragonCount}/{TacticalBattleState.DragonLimit}     ·     龙牙 {run.DragonTeeth}";
        }

        void OpenRoster()
        {
            if(Busy || !active || battle.DeploymentComplete) return;
            Reveal(null);
            modal=Panel(battleRoot.transform,"DragonRoster",Vector2.zero,0,0,0,0,new Color(.02f,.04f,.08f,.76f));
            modal.anchorMax=Vector2.one;
            var panel=Panel(modal,"Formation",Vector2.one*.5f,0,0,1160,536,Navy);
            CardSurface.Depth(panel,CardSurface.Mint);
            Caption(panel,"龙牙召唤",30,30,16,260,54,TextColor).fontStyle=FontStyle.Bold;
            Caption(panel,$"持有 {run.DragonTeeth} 枚龙牙     /     还可部署 {TacticalBattleState.DragonLimit-battle.DragonCount} 枚棋子",20,265,18,650,50,CardSurface.Mint);
            var close=CreateButton(panel,"返回   Esc",DismissRetreat,new Vector2(142,44),Blue);
            Anchor((RectTransform)close.transform,Vector2.one,Vector2.one,new Vector2(-29,-21));
            int i=0;
            foreach(var role in new[]{ChessPiece.Rook,ChessPiece.Bishop,ChessPiece.Knight,ChessPiece.Pawn})
            {
                var model=FormationCards.Create(role,0,default);
                var host=Panel(panel,role.ToString(),Vector2.up,28+i*280,-88,264,420,Blue);
                var art=SkillFace.FormationArt(host,2+i*2,0,0,264,155);
                art.uvRect=new Rect(art.uvRect.x,art.uvRect.y+.047f,art.uvRect.width,art.uvRect.height);
                var title=Caption(host,RoleName(model)+"   /   "+model.DisplayName,22,14,163,242,39,TextColor);
                title.fontStyle=FontStyle.Bold;
                Caption(host,Rule(model),17,14,201,240,30,CardSurface.Mint);
                Caption(host,$"生命 {model.Health}   ·   普攻 {model.Attack}",17,14,232,240,30,TextColor);
                string detail=role switch {
                    ChessPiece.Rook=>"贯甲一箭   /   覆阵箭雨\n直线穿甲与十字群攻",
                    ChessPiece.Bishop=>"斜线守护   /   震荡盾击\n为友军加盾，击退近敌",
                    ChessPiece.Knight=>"飞跃战线   /   破阵突刺\n跳过阻挡，突袭日字位",
                    _=>"普攻   /   自动触发\n十字相邻出手，回合末追敌"
                };
                Caption(host,detail,17,14,269,240,65,TextColor);
                var choose=CreateButton(host,"召唤   ·   1 龙牙",()=>SummonDragon(role),new Vector2(236,52),Gilt);
                Anchor((RectTransform)choose.transform,Vector2.zero,Vector2.zero,new Vector2(14,15));
                i++;
            }
        }

        void SummonDragon(ChessPiece role)
        {
            if(!active || !modal || battle.DeploymentComplete) return;
            DismissRetreat();
            if(battle.TrySummonDragon(run,role,out var message))
            {
                selectedUnit=battle.Allies[battle.Allies.Count-1];
                Reveal(selectedUnit);
            }
            logText.text=message;
            Refresh();
        }

    }
}
