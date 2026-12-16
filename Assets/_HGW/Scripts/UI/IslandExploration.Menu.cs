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
        static readonly Color Ink = new Color32(21,44,66,255);
        static readonly Color Row = new Color32(37,71,96,255);
        static readonly Color Pearl = new Color32(249,244,228,255);
        static readonly Color Slate = new Color32(74,100,119,255);
        static readonly Color Brass = new Color32(236,190,104,255);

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

        void Icon(Transform parent,string id,float x,float y,float size)
        {
            HGWArt.ApplyIcon(Plate(parent,x,y,size,size,Brass),id,Brass);
        }

        Button Control(Transform parent,string caption,float x,float y,float w,float h,UnityAction click,bool gold=false)
        {
            var bg = Plate(parent,x,y,w,h,gold ? Brass : Row);
            bg.name = caption;
            bg.raycastTarget = true;
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            var colors = b.colors;
            colors.highlightedColor = new Color(.76f,.88f,1);
            colors.disabledColor = new Color(.55f,.62f,.72f,.45f);
            b.colors = colors;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(click);
            Label(bg.transform,caption,0,0,w,h,19,gold ? Ink : Pearl,true);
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
            var roster = Box(shortcuts,"Roster",0,0,132,52);
            roster.anchorMin = roster.anchorMax = roster.pivot = Vector2.one;
            roster.anchoredPosition = new Vector2(-26,-24);
            Control(roster,"英灵   C",0,0,132,52,()=>OpenPage(2));
            Plate(roster,0,50,132,2,Brass);

            var bag = Box(shortcuts,"Backpack",0,0,144,176);
            bag.anchorMin = bag.anchorMax = bag.pivot = Vector2.zero;
            bag.anchoredPosition = new Vector2(24,22);
            var hit = bag.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = bag.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(()=>OpenPage(1));
            button.targetGraphic = Plate(bag,13,138,118,36,Ink);
            Plate(bag,13,172,118,2,Brass);
            Label(bag,"背包   B",13,138,118,36,19,Pearl,true);
            var icon = Box(bag,"Model",0,0,144,144).gameObject.AddComponent<RawImage>();
            icon.rectTransform.pivot = Vector2.one*.5f;
            icon.rectTransform.anchoredPosition = new Vector2(72,-72);
            icon.raycastTarget = false;
            icon.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-4);
            bag.gameObject.AddComponent<BackpackPreview>().Setup(icon);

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
            else if (Input.GetKeyDown(KeyCode.C)) OpenPage(page == 2 ? 0 : 2);
            return page != 0 || closedFrame == Time.frameCount;
        }

        void OpenPage(int next)
        {
            if (fighting) return;
            page = next;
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
            Texture(content,"Marble",4,82,1312,698);
            Plate(content,4,79,1312,3,Brass);
            Control(content,"背包",24,15,130,50,()=>OpenPage(1),page==1);
            Control(content,"英灵",164,15,130,50,()=>OpenPage(2),page==2);
            Label(content,page==1?"群岛行囊":"英灵整备",490,12,340,54,26,Pearl,true);
            Control(content,"返回地图   Esc",1108,15,188,50,()=>OpenPage(0));
            if (page == 1) Bag(); else Servant();
        }

        RawImage Texture(Transform parent,string id,float x,float y,float w,float h)
        {
            var img = Box(parent,id,x,y,w,h).gameObject.AddComponent<RawImage>();
            img.texture = Resources.Load<Texture2D>("AtlasUI/"+id);
            img.raycastTarget = false;
            return img;
        }

        void Seal(Transform parent,string icon,float x,float y,float size)
        {
            Texture(parent,"Hex",x,y,size,size).color = Brass;
            Texture(parent,"Hex",x+2,y+2,size-4,size-4).color = Row;
            Icon(parent,icon,x+size*.26f,y+size*.26f,size*.48f);
        }

        void Bag()
        {
            Label(content,"探索物资",43,100,500,58,27,Ink);
            Item(0,"tooth","龙牙",run.DragonTeeth,"战斗中消耗 1 枚，召唤龙牙兵");
            Item(1,"scroll","骑士密卷",run.Scrolls,"每份提升 5 点魔力上限");
            Item(2,"sand","圣砂",run.SaintSand,"教会流通的货币");
            Item(3,"bone","枯骨",run.Bones,"探索材料");
            Item(4,"potion","治疗药剂",run.Potions,"恢复物品");
            Plate(content,780,122,1,615,new Color(.2f,.35f,.45f,.3f));
            Label(content,"装备收藏",818,100,420,58,27,Ink);
            Gear(818,174,458,false);
            Plate(content,818,410,458,224,Ink);
            Texture(content,"Codex",832,428,174,174);
            Label(content,"骑士密卷",1010,454,242,46,24,Brass);
            Label(content,run.MordredRecruited ? "莫德雷德已加入" :
                run.Scrolls>=2 ? "中心岛挑战已解锁" : "收集两份解锁挑战",1010,505,256,42,19,Pearl);
            Label(content,run.Scrolls+"  /  3",1010,552,222,42,22,Brass);
            Control(content,"查看英灵与卡组",818,672,458,64,()=>OpenPage(2));
        }

        void Item(int index,string icon,string name,int amount,string detail)
        {
            int y=174+index*116;
            Plate(content,40,y,698,100,new Color(1,1,1,.7f));
            Plate(content,40,y,4,100,amount>0 ? Brass : new Color(.72f,.78f,.82f));
            Seal(content,"ui_icon_"+icon,59,y+10,80);
            Label(content,name,164,y+12,380,38,23,Ink);
            Label(content,detail,164,y+52,440,34,18,Slate);
            Label(content,"× "+amount,602,y,116,100,26,amount>0 ? Ink : Slate,true);
        }

        void Gear(int x,int y,int width,bool edit)
        {
            for (int i=0;i<2;i++)
            {
                int k=i, top=y+i*106;
                bool owned=i==0 || run.Kit.HasScale;
                bool worn=run.Kit.Equipped==i;
                Plate(content,x,top,width,94,worn?Ink:new Color(1,1,1,.78f));
                Seal(content,i==0 ? "ui_icon_shield" : "ui_icon_special",x+8,top+13,68);
                Label(content,i==0 ? "巡礼徽章" : "龙鳞护符",x+88,top+12,190,34,21,worn?Brass:Ink);
                Label(content,owned ? "入场护盾  +"+(i==0?12:24) : "首次击败普通敌人获得",x+88,top+48,220,31,17,worn?Pearl:Slate);
                if (edit && owned)
                    Control(content,worn?"卸下":"装备",x+width-110,top+22,96,50,()=>{run.Kit.Equip(k); OpenPage(2);},worn);
                else Label(content,!owned?"未获得":worn?"已装备":"可装备",x+width-112,top,106,94,18,worn?Brass:Slate,true);
            }
        }

        void Servant()
        {
            var deck = run.Kit.Deck(run.EffectiveManaCap);
            Plate(content,34,108,614,200,Ink);
            Texture(content,"Hex",37,110,196,196).color=Row;
            Texture(content,"Vanguard",16,82,236,236);
            Label(content,"S A B E R",244,126,360,34,17,Brass);
            Label(content,"剑士",242,160,360,55,33,Pearl);
            Label(content,$"魔力上限  {deck.BattleManaCap}      入场护盾  {run.Kit.Shield}",244,224,395,34,19,Pearl);
            Label(content,run.MordredRecruited?"决战援军   /   莫德雷德":"装备栏   /   "+(run.Kit.Equipped<0?"未装备":run.Kit.Equipped==0?"巡礼徽章":"龙鳞护符"),244,259,380,32,17,Brass);
            Gear(680,108,606,true);
            Label(content,"战斗卡组",36,324,180,56,26,Ink);
            Label(content,$"{deck.TotalCards} 张     配置魔力   {deck.ConfiguredCost} / {deck.ManaBudget}",226,324,360,56,19,Slate);
            Plate(content,554,349,490,7,new Color(.76f,.81f,.84f));
            Plate(content,554,349,490f*deck.ConfiguredCost/deck.ManaBudget,7,Row);
            Control(content,"恢复推荐",1114,329,172,46,()=>{deck.SetRecommendedLoadout(); OpenPage(2);});
            int i=0;
            foreach (var card in deck.Available)
            {
                int count=deck.GetCount(card.Id);
                int x=34+i*254;
                bool special=card.IsNoblePhantasm;
                var rim=special ? (Color)new Color32(187,133,52,255) : Ink;
                Plate(content,x+3,396,236,342,new Color(.05f,.16f,.24f,.21f));
                var c=Plate(content,x,390,236,342,rim).rectTransform;
                c.name=card.Id;
                var art=Plate(c,5,5,226,121,Color.white);
                art.sprite=HGWArt.Get("ui_event_"+Illustration(card.Id));
                Plate(c,5,126,226,3,Brass);
                Texture(c,"Hex",7,5,57,57).color=Ink;
                Label(c,card.ManaCost.ToString(),7,4,57,57,21,Brass,true);
                Plate(c,5,129,226,148,Pearl);
                Label(c,card.DisplayName,6,135,224,36,21,Ink,true).fontStyle=FontStyle.Bold;
                Label(c,$"{(special?"宝具":card.OwnerId=="master"?"主角":"英灵")}   /   冷却 {card.CooldownRounds} 回合",6,170,224,29,16,Slate,true);
                Label(c,Effect(card),16,201,204,69,17,Ink,true);
                void Adjust(int delta)
                {
                    if (deck.TryChangeCount(card.Id,delta,out _)) OpenPage(2);
                }
                Control(c,"−",9,285,52,48,()=>Adjust(-1)).interactable=count>0 && deck.TotalCards>1;
                Label(c,count+" / "+card.MaxCopies,62,285,112,48,22,Pearl,true);
                Control(c,"+",175,285,52,48,()=>Adjust(1),true).interactable=count<card.MaxCopies &&
                    deck.ConfiguredCost+card.ManaCost<=deck.ManaBudget;
                i++;
            }
            Label(content,"变更自动应用于下一场战斗    ·    至少保留一张卡",34,740,1252,34,16,Slate,true);
        }

        static string Illustration(string id) => id switch
        {
            "master_missile"=>"special_01", "servant_burst"=>"combat_01",
            "servant_step"=>"intel_01", "servant_guard"=>"church_01", _=>"combat_03"
        };

        static string Effect(HGW.Tactical.BattleSkillDefinition card)
        {
            if (card.IsNoblePhantasm)
                return $"消耗 100 宝具能量\n{card.Range} 格内造成 {card.Damage} 伤害";
            if (card.MoveDistance>0) return $"英灵移动 {card.MoveDistance} 格以内\n不消耗普通移动次数";
            if (card.ShieldAmount>0) return $"为 {card.Range} 格内友军\n提供 {card.ShieldAmount} 点护盾";
            return $"对 {card.Range} 格内敌人\n造成 {card.Damage} 点伤害";
        }
    }
}

