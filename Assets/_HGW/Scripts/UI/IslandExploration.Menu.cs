using HGW.Challenge;
using HGW.UI;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        RectTransform popup, content, shortcuts;
        RawImage title;
        CanvasGroup titleGroup;
        float arrival;
        int region = -1, page, closedFrame = -1;
        static readonly Color Ink = IvoryRelief.Letter;
        static readonly Color Row = new Color32(164,177,189,255);
        static readonly Color Pearl = IvoryRelief.Letter;
        static readonly Color Slate = new Color32(72,85,98,255);
        static readonly Color Brass = IvoryRelief.Gold;

        static readonly Color PaperTone = IvoryRelief.Quiet;

        RectTransform Box(Transform parent,string id,float x,float y,float w,float h)
        {
            var r = new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
            return r;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        Image Plate(Transform parent,float x,float y,float w,float h,Color color)
        {
            var img = Box(parent,"Plate",x,y,w,h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color tint,bool centered=false)
        {
            var t = Box(parent,"Text",x,y,w,h).gameObject.AddComponent<Text>();
            t.text = value;
            t.font = font;
            t.fontSize = size;
            t.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            t.color = tint;
            t.raycastTarget = false;
            return t;
        }

        Button Control(Transform parent,string caption,float x,float y,float w,float h,UnityAction click,bool gold=false)
        {
            var host=Box(parent,caption,x,y,w,h);
            var b=host.gameObject.AddComponent<Button>();
            b.navigation=new Navigation {mode=Navigation.Mode.None};
            b.onClick.AddListener(click);
            var face=CardSurface.Bind(host,gold?IvoryRelief.Blue:IvoryRelief.Ivory,gold?IvoryRelief.Bronze:Slate);
            Label(face,caption,0,0,w,h,18,gold?Color.white:Pearl,true).fontStyle=FontStyle.Bold;
            return b;
        }

        readonly GuideVisibility mapHints=new GuideVisibility();

        void BuildMenus()
        {
            var scaler = feedback.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            feedback.gameObject.AddComponent<GraphicRaycaster>();
            shortcuts = Box(feedback.transform,"Shortcuts",0,0,0,0);
            Stretch(shortcuts);
            BuildMapShortcuts();
            var shade = Plate(feedback.transform,0,0,0,0,new Color(.02f,.03f,.08f,.38f));
            Stretch(shade.rectTransform);
            titleGroup = shade.gameObject.AddComponent<CanvasGroup>();
            titleGroup.blocksRaycasts = false;
            title = Box(shade.transform,"RegionTitle",0,0,0,0).gameObject.AddComponent<RawImage>();
            Stretch(title.rectTransform);
            var fit = title.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f/9;
            title.raycastTarget = false;
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2,-4);

            var veil = Plate(feedback.transform,0,0,0,0,new Color(.19f,.25f,.34f,.45f));
            veil.raycastTarget = true;
            popup = veil.rectTransform;
            popup.name = "ExpeditionMenu";
            Stretch(popup);
            popup.gameObject.SetActive(false);
        }

        void EnterRegion(int stage)
        {
            if (region == stage) return;
            region = stage;
            RefreshObjective();
            title.texture = Resources.Load<Texture2D>("RegionTitles/Area"+stage);
            arrival = Time.time;
            if(stage==0 && !run.ServantSummoned) mapHints.Show();
            objectiveGroup.alpha=0;
            objectiveGroup.blocksRaycasts=false;
            titleGroup.alpha = 0;
            titleGroup.gameObject.SetActive(true);
        }

        bool MenuInput()
        {
            if(page==0 && !titleGroup.gameObject.activeSelf) mapHints.Tick();
            float elapsed = Time.time-arrival;
            if (titleGroup.gameObject.activeSelf)
            {
                titleGroup.alpha = Mathf.SmoothStep(0,1,Mathf.Min(elapsed/.25f,(1.55f-elapsed)/.3f));
                objectiveGroup.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.18f,1.55f,elapsed));
                objectiveGroup.blocksRaycasts=objectiveGroup.alpha>.6f;
                if (elapsed >= 1.55f) titleGroup.gameObject.SetActive(false);
            }
            if (pendingHex!=0) return true;
            if (Input.GetKeyDown(KeyCode.Escape) && page != 0) OpenPage(0);
            else if (Input.GetKeyDown(KeyCode.H)) OpenPage(page==4 ? 0 : 4);
            else if (Input.GetKeyDown(KeyCode.B)) OpenPage(page == 1 ? 0 : 1);
            else if (Input.GetKeyDown(KeyCode.C)) OpenPage(page is 2 or 3 ? 0 : 2);
            else if (Input.GetKeyDown(KeyCode.G)) GuideToObjective();
            return page != 0 || closedFrame == Time.frameCount;
        }

        void OpenPage(int next)
        {
            if (fighting || pendingHex!=0 && next!=4) return;
            page = next==2 && !run.ServantSummoned ? 3 : next;
            titleGroup.gameObject.SetActive(false);
            objectiveGroup.alpha=1;
            objectiveGroup.blocksRaycasts=true;
            dragging = false;
            HideMapPrompts();
            hover.enabled = false;
            popup.gameObject.SetActive(page != 0);
            shortcuts.gameObject.SetActive(page == 0);
            if (page == 0) { RefreshSupplies(); closedFrame = Time.frameCount; return; }
            if (content) { content.gameObject.SetActive(false); Destroy(content.gameObject); }
            content = Plate(popup,0,0,1320,784,Ink).rectTransform;
            content.anchorMin = content.anchorMax = content.pivot = Vector2.one*.5f;
            content.anchoredPosition = Vector2.zero;
            if(pendingHex!=0)
            {
                content.GetComponent<Image>().color=Color.clear;
                IvoryRelief.Mount(Box(content,"Crest",325,-6,670,127),IvoryRelief.Cut.Tablet,IvoryRelief.Ivory,IvoryRelief.Bronze,5);
                IvoryRelief.Mount(Box(content,"Loot",34,22,280,52),IvoryRelief.Cut.Badge,IvoryRelief.Ivory,IvoryRelief.Bronze);
                IvoryRelief.Mount(Box(content,"Island",1006,22,280,52),IvoryRelief.Cut.Badge,IvoryRelief.Ivory,IvoryRelief.Bronze);
                IvoryRelief.Mount(Box(content,"Legend",236,720,848,50),IvoryRelief.Cut.Badge,IvoryRelief.Ivory,IvoryRelief.Bronze);
                HexPage();
                return;
            }
            CardSurface.Depth(content,IvoryRelief.Bronze,11);
            IvoryRelief.Rule(content,45,87,1230);
            Control(content,"背包",45,26,109,46,()=>OpenPage(1),page==1);
            Control(content,"英灵",164,26,122,46,()=>OpenPage(2),page is 2 or 3);
            Control(content,"海克斯  H",296,26,130,46,()=>OpenPage(4),page==4);
            Control(content,"返回地图   Esc",1088,26,188,46,()=>OpenPage(0));
            if (page==4) { HexPage(); return; }
            Label(content,page==1?"群岛行囊    /    INVENTORY":page==3?"初始召唤    /    SUMMON":"英灵整备    /    LOADOUT",436,21,448,54,23,Pearl,true);
            if (page == 1) Bag(); else if (page==3) SummonPage(); else if(run.Kit.Councillor) CouncilDeck(); else Servant();
        }

        void Bag()
        {
            Label(content,"探索物资",36,100,260,57,26,Pearl).fontStyle=FontStyle.Bold;
            Label(content,"01    /    SUPPLIES",620,105,225,48,16,IvoryRelief.Quiet,true);
            Label(content,"装备收藏",865,100,400,57,26,Pearl).fontStyle=FontStyle.Bold;
            Item(0,"龙牙",run.DragonTeeth,"每枚可召唤车、象、马或兵",Brass);
            Item(1,"骑士密卷",run.Scrolls,"每份提升 5 点魔力上限",IvoryRelief.Blue);
            Item(2,"圣砂",run.SaintSand,"教会流通的货币",Brass);
            Item(3,"枯骨",run.Bones,"探索材料",new Color32(100,79,128,255));
            Item(4,"治疗药剂",run.Potions,"恢复物品",IvoryRelief.Wine);
            var book=CardSurface.Bind(Box(content,"Codex",574,464,253,284),IvoryRelief.Ivory,IvoryRelief.Blue);
            IvoryRelief.Rule(book,16,160,221);
            CardSurface.Icon(book,7,61,15,132);
            Label(book,"密卷进度",15,162,150,47,21,Pearl).fontStyle=FontStyle.Bold;
            Label(book,run.Scrolls+" / 3",171,162,73,47,20,IvoryRelief.Blue,true);
            Label(book,run.MordredRecruited?"莫德雷德已加入":run.Scrolls>=2?"中心岛挑战已解锁":"收集两份解锁挑战",15,211,229,34,17,Pearl);
            for(int i=0;i<3;i++) Plate(book,15+i*76,258,70,5,i<run.Scrolls?IvoryRelief.Blue:Row);

            var profile=Plate(content,865,168,419,228,Ink).rectTransform;
            CardSurface.Depth(profile,IvoryRelief.Blue);
            Emblem(profile,12,12,195,204);
            Label(profile,!run.ServantSummoned?"待召唤":run.Kit.Councillor?"皮城议员":"剑士",234,30,180,56,31,Pearl).fontStyle=FontStyle.Bold;
            Label(profile,!run.ServantSummoned?"教堂祭坛":run.Kit.Councillor?"COUNCILLOR":"S A B E R",236,85,150,28,15,IvoryRelief.Blue);
            Label(profile,$"速度  {run.Kit.ServantSpeed}",234,120,182,35,18,IvoryRelief.Blue);
            Label(profile,"入场护盾   +"+run.Kit.Shield,234,158,182,35,18,Pearl);
            Gear(865,414,419,false);
            Control(content,"查看英灵与卡组",865,682,419,62,()=>OpenPage(2),true);
        }

        void Item(int index,string name,int amount,string detail,Color accent)
        {
            int x=36+index%3*269, y=168+index/3*296;
            var c=CardSurface.Bind(Box(content,name,x,y,253,284),IvoryRelief.Ivory,accent);

            CardSurface.Icon(c,index,58,12,136);
            IvoryRelief.Rule(c,16,160,221);

            Label(c,"0"+(index+1),14,13,43,33,16,accent,true);
            Label(c,name,15,166,158,46,22,Pearl).fontStyle=FontStyle.Bold;
            Label(c,"× "+amount,158,166,80,46,22,accent,true);

            Label(c,detail,16,216,225,61,17,Ink);
        }

        void Gear(int x,int y,int width,bool edit)
        {
            for(int i=0;i<2;i++)
            {
                int k=i;
                bool owned=i==0 || run.Kit.HasScale;
                bool worn=run.Kit.Equipped==i;
                var edge=i==0?IvoryRelief.Blue:(Color)new Color32(100,79,128,255);
                var c=Plate(content,x,y+i*108,width,92,Ink).rectTransform;
                CardSurface.Depth(c,worn?edge:Slate,4);
                IvoryRelief.Add(c,IvoryRelief.Cut.Gem,13,10,71,71,IvoryRelief.Stone,edge,2);
                CardSurface.Icon(c,5+i,18,16,60);
                Label(c,i==0?"巡礼徽章":"龙鳞护符",100,11,180,34,21,worn?edge:Pearl).fontStyle=FontStyle.Bold;
                string stats=$"速度 +{ExpeditionKit.SpeedBonus(i)}   盾 +{(i==0?12:24)}"+(run.Kit.Councillor?"   攻 +"+(i==0?2:6):"");
                Label(c,owned?stats:"首次击败普通敌人获得",100,48,width-213,32,16,IvoryRelief.Quiet);
                if(edit && owned)
                    Control(c,worn?"卸下":"装备",width-114,20,98,50,()=>{run.Kit.Equip(k); Checkpoint(); OpenPage(2);},!worn);
                else Label(c,!owned?"未获得":worn?"已装备":"可装备",width-110,0,106,92,17,owned?edge:IvoryRelief.Quiet,true);
            }
        }

        void Servant()
        {
            var deck = run.Kit.Deck(run.EffectiveManaCap);
            CardSurface.Depth(Plate(content,34,108,614,200,Ink).rectTransform,IvoryRelief.Blue,5);
            SkillFace.Print(content,5,46,120,168,176);

            Label(content,"S A B E R",244,126,360,34,17,Brass);
            Label(content,"剑士",242,160,360,55,33,Pearl);
            Label(content,$"魔力  {deck.BattleManaCap}    护盾  {run.Kit.Shield}    速度  {run.Kit.ServantSpeed}",244,224,395,34,19,Pearl);
            Label(content,run.MordredRecruited?"决战援军   /   莫德雷德":"装备栏   /   "+(run.Kit.Equipped<0?"未装备":run.Kit.Equipped==0?"巡礼徽章":"龙鳞护符"),244,259,380,32,17,Brass);
            Gear(680,108,606,true);
            Label(content,"战斗卡组",36,324,180,56,26,Pearl).fontStyle=FontStyle.Bold;
            Label(content,$"{deck.TotalCards} 张     配置魔力   {deck.ConfiguredCost} / {deck.ManaBudget}",226,324,360,56,19,Pearl);
            Plate(content,554,349,277,7,Slate);
            Plate(content,554,349,277f*deck.ConfiguredCost/deck.ManaBudget,7,IvoryRelief.Blue);
            Label(content,"飞弹、放出各保留一张",851,324,254,56,17,IvoryRelief.Quiet);
            Control(content,"恢复推荐",1114,329,172,46,()=>{deck.SetRecommendedLoadout(); Checkpoint(); OpenPage(2);});
            int i=0;
            foreach (var card in SaberSkillCatalog.All)
            {
                int count=deck.GetCount(card.Id);
                int x=34+i*254;
                var c=Box(content,card.Id,x,385,230,324);
                var hit=c.gameObject.AddComponent<Image>();
                hit.color=Color.clear;
                SkillFace.Build(c,font,card,false);
                var controls=Box(content,"Copies",x,714,230,48);
                IvoryRelief.Mount(controls,IvoryRelief.Cut.Badge,IvoryRelief.Stone,Slate,2);
                if (i>=deck.Available.Count)
                {
                    c.gameObject.AddComponent<CanvasGroup>().alpha=.48f;
                    Label(controls,$"获得 {i-1} 次海克斯解锁",0,0,230,50,17,Brass,true);
                    i++;
                    continue;
                }
                void Adjust(int delta)
                {
                    if (deck.TryChangeCount(card.Id,delta,out _)) { Checkpoint(); OpenPage(2); }
                }
                int required=i<2 ? 1 : 0;
                if (count>required) Control(controls,"−",0,0,55,50,()=>Adjust(-1));
                else Label(controls,i<2?"核心":"−",0,0,55,50,16,IvoryRelief.Quiet,true);
                Label(controls,count+" / "+card.MaxCopies,55,0,120,50,21,Pearl,true);
                Control(controls,"+",175,0,55,50,()=>Adjust(1),true).interactable=count<card.MaxCopies &&
                    deck.ConfiguredCost+card.ManaCost<=deck.ManaBudget;
                i++;
            }
        }
    }
}
