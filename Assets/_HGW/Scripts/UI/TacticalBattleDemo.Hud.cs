using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        GuideVisibility battleHints;
        Text vitality,aimLabel;
        RectTransform lifeBar;
        CanvasGroup toast;
        float dismissAt;

        string Message
        {
            set
            {
                logText.text=value;
                dismissAt=Time.time+2.1f;
                toast.alpha=string.IsNullOrEmpty(value) ? 0 : 1;
            }
        }

        void TickGuidance()
        {
            battleHints.Tick();
            TickInitiative();
            if (toast.alpha>0)
                toast.alpha=Mathf.Clamp01((dismissAt-Time.time)/.35f);
        }

        void BuildCommands(Transform root)
        {
            battleHints=new GuideVisibility();
            if (battle.IsBridgeBattle) BridgeHud(root);
            BuildLesson(root);
            BuildInitiative(root);

            var info=GuideGraphic.Group(root,"SelectedPiece",0,0,347,148);
            Anchor(info,Vector2.zero,Vector2.zero,new Vector2(6,16));
            IvoryRelief.Add(info,IvoryRelief.Cut.Tablet,8,2,333,144,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            InitChess(root,info);
            vitality=Caption(info,"",17,114,52,210,29,IvoryRelief.Letter);
            Panel(info,"LifeTrack",Vector2.up,114,-89,185,4,IvoryRelief.Stone);
            lifeBar=Panel(info,"Life",Vector2.up,114,-89,185,4,FriendRing);
            selectedText=GuideGraphic.Print(info,uiFont,"",27,100,302,30,17);
            selectedText.resizeTextForBestFit=true;
            selectedText.resizeTextMinSize=14;
            selectedText.resizeTextMaxSize=17;

            var orders=GuideGraphic.Group(root,"TurnControls",0,0,345,148);
            Anchor(orders,Vector2.right,Vector2.right,new Vector2(-6,16));
            IvoryRelief.Add(orders,IvoryRelief.Cut.Tablet,13,0,319,140,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            metrics=GuideGraphic.Print(orders,uiFont,"",23,15,299,34,17,true);
            metrics.resizeTextForBestFit=true;
            metrics.resizeTextMinSize=14;
            metrics.resizeTextMaxSize=17;
            Panel(orders,"ResourceTrack",Vector2.up,33,-51,279,3,IvoryRelief.Stone);
            manaBar=Panel(orders,"Resource",Vector2.up,33,-51,279,3,IvoryRelief.Blue);
            actionButton=CreateButton(orders,"开始战斗",EndTurn,new Vector2(169,53),Gilt);
            actionButtonText=actionButton.GetComponentInChildren<Text>();
            actionButtonText.color=Color.white;
            actionButtonText.fontSize=20;
            Anchor((RectTransform)actionButton.transform,Vector2.up,Vector2.up,new Vector2(143,-69));
            var retreat=CreateButton(orders,"主角撤退",Retreat,new Vector2(101,53),Blue);
            Anchor((RectTransform)retreat.transform,Vector2.up,Vector2.up,new Vector2(33,-69));
            summonButton=CreateButton(orders,"召唤龙牙棋子",OpenRoster,new Vector2(279,43),Blue);
            Anchor((RectTransform)summonButton.transform,Vector2.up,Vector2.up,new Vector2(33,50));

            var round=GuideGraphic.Group(root,"Round",0,0,290,78);
            Anchor(round,Vector2.one,Vector2.one,new Vector2(-5,-4));
            IvoryRelief.Add(round,IvoryRelief.Cut.Badge,13,11,265,52,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            roundText=GuideGraphic.Print(round,uiFont,"",30,5,230,67,19,true);

            var guide=GuideGraphic.Group(root,"ViewControls",0,0,394,217);
            Anchor(guide,Vector2.one,Vector2.one,new Vector2(-4,-97));
            IvoryRelief.Add(guide,IvoryRelief.Cut.Tablet,21,9,358,190,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            battleHints.Track(guide);
            GuideGraphic.Print(guide,uiFont,"按住 Alt 查看引导   /   P 暂停",39,30,320,36,19,true).color=IvoryRelief.Gold;
            GuideGraphic.Shortcut(guide,uiFont,52,77,"右键",48,"环绕");
            GuideGraphic.Shortcut(guide,uiFont,161,77,"滚轮",48,"俯角");
            GuideGraphic.Shortcut(guide,uiFont,270,77,"Q / E",49,"旋转");
            GuideGraphic.Shortcut(guide,uiFont,52,117,"Shift",48,"俯视");
            GuideGraphic.Shortcut(guide,uiFont,161,117,"R",48,"复位");
            GuideGraphic.Shortcut(guide,uiFont,270,117,"Esc",49,"取消");
            GuideGraphic.Print(guide,uiFont,"数字键选牌，点击白光目标释放",33,152,326,33,16,true);

            var aim=GuideGraphic.Group(root,"TargetPreview",0,0,365,163);
            Anchor(aim,Vector2.right,Vector2.right,new Vector2(-3,167));
            GuideGraphic.Strip(aim);
            aimLabel=GuideGraphic.Print(aim,uiFont,"",36,21,293,121,18,true);
            var note=GuideGraphic.Group(root,"ActionNotice",0,0,288,133);
            Anchor(note,Vector2.zero,Vector2.zero,new Vector2(137,162));
            GuideGraphic.Strip(note);
            logText=GuideGraphic.Print(note,uiFont,"",29,22,231,89,16,true);
            toast=note.gameObject.AddComponent<CanvasGroup>();
            toast.alpha=0;
            toast.blocksRaycasts=false;
            battleHints.Show();
        }
    }
}
