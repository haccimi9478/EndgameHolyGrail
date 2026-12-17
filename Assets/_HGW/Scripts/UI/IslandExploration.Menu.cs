using HGW.UI;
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
        static readonly Color Ink = CardSurface.Ink;
        static readonly Color Row = new Color32(47,61,72,255);
        static readonly Color Pearl = CardSurface.Paper;
        static readonly Color Slate = new Color32(72,85,98,255);
        static readonly Color Brass = CardSurface.Amber;

        static readonly Color PaperTone = new Color32(218,224,223,255);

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
            var face=CardSurface.Bind(host,gold?Brass:Row,gold?Ink:CardSurface.Mint);
            Label(face,caption,0,0,w,h,19,gold?Ink:Pearl,true).fontStyle=FontStyle.Bold;
            return b;
        }

        void BuildMenus()
        {
            var scaler = feedback.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            feedback.gameObject.AddComponent<GraphicRaycaster>();
            shortcuts = Box(feedback.transform,"Shortcuts",0,0,0,0);
            Stretch(shortcuts);
            var roster = Box(shortcuts,"Roster",0,0,178,62);
            roster.anchorMin = roster.anchorMax = roster.pivot = Vector2.one;
            roster.anchoredPosition = new Vector2(-26,-24);
            var rosterButton=roster.gameObject.AddComponent<Button>();
            rosterButton.navigation=new Navigation {mode=Navigation.Mode.None};
            rosterButton.onClick.AddListener(()=>OpenPage(2));
            var tab=CardSurface.Bind(roster,Ink,CardSurface.Mint);
            rosterFace=tab;
            RefreshEmblem();
            Label(tab,"英灵",68,0,56,62,21,Pearl,true);
            Plate(tab,133,15,32,32,CardSurface.Mint);
            Label(tab,"C",133,15,32,32,19,Ink,true).fontStyle=FontStyle.Bold;

            var bag = Box(shortcuts,"Backpack",0,0,144,176);
            bag.anchorMin = bag.anchorMax = bag.pivot = Vector2.zero;
            bag.anchoredPosition = new Vector2(24,22);
            var button = bag.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(()=>OpenPage(1));
            var bagFace=CardSurface.Bind(bag,new Color32(21,29,37,218),Brass);
            Plate(bagFace,4,135,136,37,Brass);
            Label(bagFace,"背包     B",4,135,136,37,19,Ink,true).fontStyle=FontStyle.Bold;
            var icon = Box(bagFace,"Model",0,0,132,132).gameObject.AddComponent<RawImage>();
            icon.rectTransform.pivot = Vector2.one*.5f;
            icon.rectTransform.anchoredPosition = new Vector2(72,-67);
            icon.raycastTarget = false;
            icon.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-4);
            bag.gameObject.AddComponent<BackpackPreview>().Setup(icon);

            var guide = Box(shortcuts,"MapView",0,0,395,43);
            guide.anchorMin = guide.anchorMax = guide.pivot = Vector2.right;
            guide.anchoredPosition = new Vector2(-22,22);
            CardSurface.Depth(Plate(guide,0,0,395,43,new Color32(14,21,29,226)).rectTransform,CardSurface.Mint,3);
            Plate(guide,0,0,3,43,Brass);
            Label(guide,"右键旋转    中键平移    滚轮缩放    R 复位",0,0,395,43,17,Pearl,true);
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

            var veil = Plate(feedback.transform,0,0,0,0,new Color(.02f,.03f,.08f,.64f));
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
            arrival = Time.unscaledTime;
            titleGroup.alpha = 0;
            titleGroup.gameObject.SetActive(true);
        }

        bool MenuInput()
        {
            float elapsed = Time.unscaledTime-arrival;
            if (titleGroup.gameObject.activeSelf)
            {
                titleGroup.alpha = Mathf.SmoothStep(0,1,Mathf.Min(elapsed/.25f,(1.55f-elapsed)/.3f));
                if (elapsed >= 1.55f) titleGroup.gameObject.SetActive(false);
            }
            if (Input.GetKeyDown(KeyCode.Escape) && page != 0) OpenPage(0);
            else if (Input.GetKeyDown(KeyCode.B)) OpenPage(page == 1 ? 0 : 1);
            else if (Input.GetKeyDown(KeyCode.C)) OpenPage(page >= 2 ? 0 : 2);
            return page != 0 || closedFrame == Time.frameCount;
        }

        void OpenPage(int next)
        {
            if (fighting) return;
            page = next==2 && !run.ServantSummoned ? 3 : next;
            titleGroup.gameObject.SetActive(false);
            dragging = false;
            prompt.enabled = false;
            hover.enabled = false;
            popup.gameObject.SetActive(page != 0);
            shortcuts.gameObject.SetActive(page == 0);
            if (page == 0) { closedFrame = Time.frameCount; return; }
            if (content) { content.gameObject.SetActive(false); Destroy(content.gameObject); }
            content = Plate(popup,0,0,1320,784,Ink).rectTransform;
            content.anchorMin = content.anchorMax = content.pivot = Vector2.one*.5f;
            content.anchoredPosition = Vector2.zero;
            CardSurface.Depth(content,CardSurface.Mint,11);
            Plate(content,4,82,1312,698,new Color32(42,52,62,255));
            Plate(content,4,79,1312,3,Row);
            Control(content,"背包",24,15,130,50,()=>OpenPage(1),page==1);
            Control(content,"英灵",164,15,130,50,()=>OpenPage(2),page>=2);
            Label(content,page==1?"群岛行囊    /    INVENTORY":page==3?"初始召唤    /    SUMMON":"英灵整备    /    LOADOUT",406,12,508,54,22,Pearl,true);
            Control(content,"返回地图   Esc",1108,15,188,50,()=>OpenPage(0));
            if (page == 1) Bag(); else if (page==3) SummonPage(); else if(run.Kit.Councillor) CouncilDeck(); else Servant();
        }

        void Bag()
        {
            Label(content,"探索物资",36,100,260,57,26,Pearl).fontStyle=FontStyle.Bold;
            Label(content,"01    /    SUPPLIES",620,105,225,48,16,CardSurface.Grey,true);
            Label(content,"装备收藏",865,100,400,57,26,Pearl).fontStyle=FontStyle.Bold;
            Item(0,"龙牙",run.DragonTeeth,"每枚可召唤车、象、马或兵",Brass);
            Item(1,"骑士密卷",run.Scrolls,"每份提升 5 点魔力上限",CardSurface.Mint);
            Item(2,"圣砂",run.SaintSand,"教会流通的货币",Brass);
            Item(3,"枯骨",run.Bones,"探索材料",new Color32(181,147,255,255));
            Item(4,"治疗药剂",run.Potions,"恢复物品",CardSurface.Rose);
            var book=CardSurface.Bind(Box(content,"Codex",574,464,253,284),Ink,CardSurface.Mint);
            Plate(book,6,6,241,153,Pearl);
            CardSurface.Icon(book,7,61,15,132);
            Label(book,"密卷进度",15,162,150,47,21,Pearl).fontStyle=FontStyle.Bold;
            Label(book,run.Scrolls+" / 3",171,162,73,47,20,CardSurface.Mint,true);
            Label(book,run.MordredRecruited?"莫德雷德已加入":run.Scrolls>=2?"中心岛挑战已解锁":"收集两份解锁挑战",15,211,229,34,17,Pearl);
            for(int i=0;i<3;i++) Plate(book,15+i*76,258,70,5,i<run.Scrolls?CardSurface.Mint:Row);

            var profile=Plate(content,865,168,419,228,Ink).rectTransform;
            CardSurface.Depth(profile,CardSurface.Mint);
            Emblem(profile,6,6,207,216);
            Label(profile,!run.ServantSummoned?"待召唤":run.Kit.Councillor?"皮城议员":"剑士",234,30,180,56,31,Pearl).fontStyle=FontStyle.Bold;
            Label(profile,!run.ServantSummoned?"教堂祭坛":run.Kit.Councillor?"COUNCILLOR":"S A B E R",236,85,150,28,15,CardSurface.Mint);
            Label(profile,"入场护盾   +"+run.Kit.Shield,234,150,182,35,18,Pearl);
            Gear(865,414,419,false);
            Control(content,"查看英灵与卡组",865,682,419,62,()=>OpenPage(2),true);
        }

        void Item(int index,string name,int amount,string detail,Color accent)
        {
            int x=36+index%3*269, y=168+index/3*296;
            var c=CardSurface.Bind(Box(content,name,x,y,253,284),Ink,accent);
            Plate(c,6,6,241,153,Pearl);
            CardSurface.Icon(c,index,58,12,136);
            Plate(c,6,159,241,4,accent);
            Plate(c,6,6,43,33,Ink);
            Label(c,"0"+(index+1),6,6,43,33,16,accent,true);
            Label(c,name,15,166,158,46,22,Pearl).fontStyle=FontStyle.Bold;
            Label(c,"× "+amount,158,166,80,46,22,accent,true);
            Plate(c,6,216,241,61,PaperTone);
            Label(c,detail,16,216,225,61,17,Ink);
        }

        void Gear(int x,int y,int width,bool edit)
        {
            for(int i=0;i<2;i++)
            {
                int k=i;
                bool owned=i==0 || run.Kit.HasScale;
                bool worn=run.Kit.Equipped==i;
                var edge=i==0?CardSurface.Mint:(Color)new Color32(181,147,255,255);
                var c=Plate(content,x,y+i*108,width,92,Ink).rectTransform;
                CardSurface.Depth(c,worn?edge:Slate,4);
                Plate(c,6,6,80,80,Pearl);
                CardSurface.Icon(c,5+i,13,13,66);
                Label(c,i==0?"巡礼徽章":"龙鳞护符",100,11,180,34,21,worn?edge:Pearl).fontStyle=FontStyle.Bold;
                Label(c,owned?"入场护盾  +"+(i==0?12:24)+(run.Kit.Councillor?"    攻击 +"+(i==0?2:6):""):"首次击败普通敌人获得",100,48,205,32,16,CardSurface.Grey);
                if(edit && owned)
                    Control(c,worn?"卸下":"装备",width-114,20,98,50,()=>{run.Kit.Equip(k); OpenPage(2);},!worn);
                else Label(c,!owned?"未获得":worn?"已装备":"可装备",width-110,0,106,92,17,owned?edge:CardSurface.Grey,true);
            }
        }

        void Servant()
        {
            var deck = run.Kit.Deck(run.EffectiveManaCap);
            CardSurface.Depth(Plate(content,34,108,614,200,Ink).rectTransform,CardSurface.Mint,5);
            SkillFace.Print(content,5,34,108,188,200);
            Plate(content,222,108,4,200,Brass);
            Label(content,"S A B E R",244,126,360,34,17,Brass);
            Label(content,"剑士",242,160,360,55,33,Pearl);
            Label(content,$"魔力上限  {deck.BattleManaCap}      入场护盾  {run.Kit.Shield}",244,224,395,34,19,Pearl);
            Label(content,run.MordredRecruited?"决战援军   /   莫德雷德":"装备栏   /   "+(run.Kit.Equipped<0?"未装备":run.Kit.Equipped==0?"巡礼徽章":"龙鳞护符"),244,259,380,32,17,Brass);
            Gear(680,108,606,true);
            Label(content,"战斗卡组",36,324,180,56,26,Pearl).fontStyle=FontStyle.Bold;
            Label(content,$"{deck.TotalCards} 张     配置魔力   {deck.ConfiguredCost} / {deck.ManaBudget}",226,324,360,56,19,Pearl);
            Plate(content,554,349,277,7,Slate);
            Plate(content,554,349,277f*deck.ConfiguredCost/deck.ManaBudget,7,CardSurface.Mint);
            Label(content,"下场生效   /   最少保留一张",851,324,254,56,17,CardSurface.Grey);
            Control(content,"恢复推荐",1114,329,172,46,()=>{deck.SetRecommendedLoadout(); OpenPage(2);});
            int i=0;
            foreach (var card in deck.Available)
            {
                int count=deck.GetCount(card.Id);
                int x=34+i*254;
                var c=Box(content,card.Id,x,385,230,324);
                var hit=c.gameObject.AddComponent<Image>();
                hit.color=Color.clear;
                SkillFace.Build(c,font,card,false);
                var controls=Plate(content,x,714,230,50,Ink).rectTransform;
                void Adjust(int delta)
                {
                    if (deck.TryChangeCount(card.Id,delta,out _)) OpenPage(2);
                }
                Control(controls,"−",0,0,55,50,()=>Adjust(-1)).interactable=count>0 && deck.TotalCards>1;
                Label(controls,count+" / "+card.MaxCopies,55,0,120,50,21,Pearl,true);
                Control(controls,"+",175,0,55,50,()=>Adjust(1),true).interactable=count<card.MaxCopies &&
                    deck.ConfiguredCost+card.ManaCost<=deck.ManaBudget;
                i++;
            }
        }
    }
}
