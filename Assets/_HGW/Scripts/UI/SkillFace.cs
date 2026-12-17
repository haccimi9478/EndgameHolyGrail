using HGW.Tactical;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    // Full-size design units are shared by the deck editor and the hand.
    public sealed class SkillFace : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        static readonly Color Paper = new Color32(240,241,236,255);
        static readonly Color Ink = new Color32(23,29,37,255);
        static readonly Color[] Stripe = {
            new Color32(181,147,255,255), new Color32(255,150,65,255),
            new Color32(45,227,184,255), new Color32(97,164,255,255), new Color32(255,85,112,255)
        };
        static readonly string[] Kinds = { "远攻", "爆发", "位移", "防护", "宝具" };
        RectTransform face, hit;
        RawImage art;
        Image edge;
        CardSheen shine;
        float sweep;
        bool pressed;
        Text status, detail;
        string compact, full;
        CanvasGroup group;
        Font font;
        bool over, hand, chosen;
        float normal;
        Camera events;
        Color accent;

        public static RawImage Print(Transform parent,int id,float x,float y,float w,float h)
        {
            var image = Place(parent,"Illustration",x,y,w,h).gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("AtlasUI/Spells");
            float a=Mathf.Min(1,w/h)*.979f,b=Mathf.Min(1,h/w)*.979f;
            image.uvRect = new Rect((id%3+.5f-a/2)/3,(1-id/3+.5f-b/2)/2,a/3,b/2);
            image.raycastTarget = false;
            return image;
        }

        public static Rect FormationUV(int tile,float aspect=1)
        {
            float w=Mathf.Min(1,aspect)*.968f,h=Mathf.Min(1,1/aspect)*.968f;
            return new Rect((tile%3+.5f-w/2)/3,(2-tile/3+.5f-h/2)/3,w/3,h/3);
        }

        public static RawImage FormationArt(Transform parent,int tile,float x,float y,float w,float h)
        {
            var image=Place(parent,"FormationArt",x,y,w,h).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("AtlasUI/Formation");
            image.uvRect=FormationUV(tile,w/h);
            image.raycastTarget=false;
            return image;
        }

        public static RawImage CouncilArt(Transform parent,int print,float x,float y,float w,float h)
        {
            var image=Place(parent,"CouncilArt",x,y,w,h).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            if(print==0)
            {
                image.texture=Resources.Load<Texture2D>("AtlasUI/CouncilPortrait");
                image.uvRect=w/h<.8f ? new Rect(0,0,1,1) : new Rect(.14f,.54f,.61f,.41f);
                return image;
            }
            image.texture=Resources.Load<Texture2D>("AtlasUI/CouncilPrints");
            int tile=print-1;
            float a=Mathf.Min(1,w/h)*.968f,b=Mathf.Min(1,h/w)*.968f;
            image.uvRect=new Rect((tile%4+.5f-a/2)/4,(3-tile/4+.5f-b/2)/4,a/4,b/4);
            return image;
        }

        static readonly string[] Rules = {
            "",
            "跃至 3 格内敌人身旁\n造成 1 伤害，击退 1 格",
            "直线首个敌人及邻敌\n各受 1 点伤害",
            "打击相邻敌人\n造成 1 伤害，击退 2 格",
            "3 格内设门，穿门移动 +1\n炮击伤害 +1，射程 +2",
            "周围 1 格内所有敌人\n各受 1 点伤害",
            "下次攻击伤害 +1\n无视 1 点护甲",
            "变形后获得 1 移动力\n本回合可穿过敌人",
            "直线敌我全体\n造成 1 伤害，击退 2 格",
            "相邻伤害 1，护甲 +1\n下次炮击无视 1 护甲",
            "射程 +1，造成 1 伤害\n下次锤击伤害 +1",
            "直线敌我全体\n造成 2 伤害，击退 1 格",
            "炮击伤害 +1\n每次命中获得 1 移动力",
            "3 格内先造成 1 伤害\n变形后追击 2 伤害",
        };
        static readonly string[] Short = { "", "跃击 1  /  退 1", "直线溅射 1", "近击 1  /  退 2", "穿门强化", "周围伤害 1", "增伤 1  /  穿甲", "变形移动 +1", "直线 1  /  退 2", "护甲 +1  /  近击", "射程 +1  /  炮击", "直线 2  /  退 1", "炮击增伤 +1", "连携 1 + 2" };
        static readonly string[] Foot = { "", "变形   /   切至炮", "变形   /   切至锤", "变形   /   切至炮", "变形   /   切至锤", "保持   /   选择自身", "保持   /   选择自身", "常驻   /   自动触发", "保持   /   每场一次", "变形   /   切至炮", "变形   /   切至锤", "保持   /   每场一次", "装备   /   攻击 ≥ 8", "变形   /   每场一次" };
        static RectTransform Place(Transform parent,string id,float x,float y,float w,float h)
        {
            var r = new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
            return r;
        }

        Image Slab(float x,float y,float w,float h,Color color,float angle=0)
        {
            var i = Place(face,"Layer",x,y,w,h).gameObject.AddComponent<Image>();
            i.color=color;
            i.raycastTarget=false;
            i.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            return i;
        }

        Text Type(string s,float x,float y,float width,float height,int size,Color color,bool bold=false)
        {
            var t=Place(face,"Label",x,y,width,height).gameObject.AddComponent<Text>();
            t.font=font;
            t.text=s;
            t.fontSize=size;
            t.color=color;
            t.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment=TextAnchor.MiddleLeft;
            t.raycastTarget=false;
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=13;
            t.resizeTextMaxSize=size;
            return t;
        }

        public static SkillFace Build(RectTransform root,Font font,BattleSkillDefinition card,bool hand)
        {
            var c=root.gameObject.AddComponent<SkillFace>();
            c.hit=root;
            c.font=font;
            c.hand=hand;
            c.normal=root.sizeDelta.x/220;
            c.Construct(card);
            return c;
        }

        void Construct(BattleSkillDefinition card)
        {
            int n=card.IsNoblePhantasm?4:card.ShieldAmount>0?3:card.MoveDistance>0?2:card.OwnerId=="master"?0:1;
            int print=CouncilCards.Print(card);
            if(print>0) n=print switch {1 or 4 or 7=>2,2 or 10=>0,6 or 9 or 12=>3,8 or 11 or 13=>4,_=>1};
            int tile=FormationCards.Tile(card);
            if(tile>=0) n=tile switch {0 or 2=>0,1 or 4=>3,6=>2,_=>1};
            accent=tile==8?CardSurface.Amber:Stripe[n];
            face=Place(hit,"Card",0,0,220,310);
            face.pivot=new Vector2(.5f,0);
            face.anchorMin=face.anchorMax=new Vector2(.5f,0);
            face.anchoredPosition=Vector2.zero;
            face.localScale=Vector3.one*normal;
            group=face.gameObject.AddComponent<CanvasGroup>();
            Slab(5,9,220,310,new Color(0,0,0,.32f));
            Slab(2,4,220,310,new Color32(6,9,14,255));
            edge=Slab(0,0,220,310,accent);
            Slab(2,2,216,306,Ink);
            art=tile>=0?FormationArt(face,tile,7,7,206,159):print>0?CouncilArt(face,print,7,7,206,159):Print(face,n,7,7,206,159);
            // Role-specific silhouettes on the rim, independent of color.
            switch(n)
            {
                case 0:
                    Slab(177,0,43,43,Ink);
                    Slab(183,20,31,3,accent); Slab(197,6,3,31,accent);
                    Slab(191,14,15,15,Ink); Slab(195,18,7,7,accent);
                    break;
                case 1:
                    for(int i=0;i<6;i++) Slab(218,2,5,33,accent,-i*16);
                    break;
                case 2:
                    Slab(168,0,52,43,Ink);
                    for(int i=0;i<2;i++)
                    {
                        Slab(175+i*17,12,6,20,accent,45);
                        Slab(189+i*17,18,6,20,accent,-45);
                    }
                    Slab(2,157,84,5,accent);
                    break;
                case 3:
                    Slab(180,2,38,8,accent); Slab(210,2,8,39,accent);
                    Slab(2,129,8,37,accent); Slab(2,158,42,8,accent);
                    break;
                default:
                    Slab(8,8,204,3,accent); Slab(209,9,3,155,accent);
                    Slab(183,1,22,22,accent,-45); Slab(189,0,13,13,Ink,-45);
                    break;
            }
            Slab(0,0,51,50,Ink);
            Slab(0,0,51,5,accent);
            string corner=print switch {0=>card.ManaCost.ToString(),7 or 12=>"◆",13=>"双",2 or 4 or 6 or 10 or 11=>"炮",_=>"锤"};
            if(tile==8) corner="兵";
            Type(corner,0,3,51,46,28,Paper,true).alignment=TextAnchor.MiddleCenter;
            Slab(0,166,220,4,accent);
            Type(card.DisplayName,13,172,144,41,23,Paper,true);
            string kind=print switch {0=>Kinds[n],7 or 12=>"被动",8 or 11=>"终极",13=>"连携",4=>"布置",6=>"强化",9=>"防护",_=>Kinds[n]};
            if(tile>=0) kind=tile switch {1=>"阵地",3=>"群攻",5=>"击退",7=>"突刺",8=>"被动",_=>Kinds[n]};
            Type(kind,155,172,52,41,18,accent,true).alignment=TextAnchor.MiddleRight;
            Slab(7,216,206,87,Paper);
            string effect=card.IsNoblePhantasm?$"{card.Range} 格内造成 {card.Damage} 伤害\n消耗 100 宝具能量":
                card.MoveDistance>0?$"英灵移动至 {card.MoveDistance} 格内\n不消耗普通移动次数":
                card.ShieldAmount>0?$"为 {card.Range} 格内友军\n提供 {card.ShieldAmount} 点护盾":
                $"对 {card.Range} 格内敌人\n造成 {card.Damage} 点伤害";
            full=effect;
            compact=card.MoveDistance>0?$"位移  {card.MoveDistance} 格":card.ShieldAmount>0?$"护盾  +{card.ShieldAmount}":$"{card.Range} 格   /   {card.Damage} 伤害";
            if(print>0) { full=Rules[print]; compact=Short[print]; }
            if(tile>0)
            {
                full=card.Description;
                compact=tile switch {
                    1=>"九格护盾  +20",2=>"直射 34  /  穿甲",3=>"十字群伤  22",
                    4=>"斜线护盾  +32",5=>"盾击 24  /  退 1",6=>"越子  /  跳日字",
                    7=>"日字突刺  36",_=>"自动近击  18"
                };
            }
            detail=Type(hand?compact:full,16,219,191,50,hand?24:17,Ink);
            status=Type((card.OwnerId=="master"?"主角":"英灵")+"    /    冷却 "+card.CooldownRounds+" 回合",16,272,190,27,16,Ink,true);
            if(print>0)
            {
                status.text=Foot[print];
                detail.resizeTextMinSize=12;
                detail.rectTransform.sizeDelta=new Vector2(191,54);
            }
            if(tile>=0)
            {
                detail.resizeTextMinSize=12;
                status.text=tile==8?"自动   /   每回合一次":$"魔力 {card.ManaCost}   /   冷却 {card.CooldownRounds} 回合";
            }
            shine=CardSheen.Add(art.transform);
        }

        public void State(BattleSkillStack stack,bool ready,bool selected,bool formLocked=false,bool deployed=true,bool struck=false)
        {
            chosen=selected;
            edge.color=selected ? Color.white : accent;
            group.alpha=ready ? 1 : .72f;
            if(stack.Definition.Id==FormationCards.Passive)
            {
                group.alpha=struck?.7f:1;
                status.text=struck?"本回合已自动攻击":"自动   /   每回合一次";
                return;
            }
            if(!deployed) { group.alpha=1; status.text="部署中   /   预览"; return; }
            int print=CouncilCards.Print(stack.Definition);
            if(print>0)
            {
                group.alpha=ready?1:.61f;
                status.text=stack.UsesRemaining==0 ? (CouncilCards.Limited(print)&&!formLocked?"本场已使用":"本回合已锁定") :
                    !ready?"暂不可用":selected?"已选择   /   选目标":Foot[print];
                return;
            }
            if(FormationCards.Tile(stack.Definition)>=0)
            {
                status.resizeTextMaxSize=18;
                status.text=stack.UsesRemaining==0?"本场已用尽":stack.CooldownRemaining>0?$"冷却中   /   {stack.CooldownRemaining} 回合":
                    !ready?"魔力或次数不足":selected?"已选择   /   选目标":$"余 {stack.UsesRemaining} 次   /   冷却 {stack.Definition.CooldownRounds} 回合";
                return;
            }
            status.resizeTextMaxSize=22;
            status.text=stack.UsesRemaining==0?"本场已用尽":stack.CooldownRemaining>0?"冷却 "+stack.CooldownRemaining+" 回合":
                !ready?"资源或次数不足":(selected?"已选择   /   ":"剩余   ")+stack.UsesRemaining+" / "+stack.CardCount;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            events=e.enterEventCamera;
            over=true;
            sweep=0;
            hit.SetAsLastSibling();
            if(hand) { detail.text=full; detail.resizeTextMaxSize=17; }
        }

        public void OnPointerDown(PointerEventData e) {pressed=e.button==PointerEventData.InputButton.Left;}
        public void OnPointerUp(PointerEventData e) {pressed=false;}
        public void OnPointerExit(PointerEventData e) { over=pressed=false; if(hand) { detail.text=compact; detail.resizeTextMaxSize=24; } }
        void OnDisable() { over=pressed=false; if(hand) { detail.text=compact; detail.resizeTextMaxSize=24; } }

        void Update()
        {
            float blend=1-Mathf.Exp(-20*Time.unscaledDeltaTime);
            Vector2 dir=Vector2.zero;
            if(over && RectTransformUtility.ScreenPointToLocalPointInRectangle(hit,Input.mousePosition,events,out var p))
                dir=Vector2.ClampMagnitude((p-hit.rect.center)*2/hit.rect.width,1);
            var tilt=Quaternion.Euler(-dir.y*8,dir.x*12,dir.x*-2);
            face.localRotation=Quaternion.Slerp(face.localRotation,tilt,blend);
            float target=over ? (hand?1.03f:normal*1.035f) : normal;
            if(pressed) target*=.95f;
            face.localScale=Vector3.Lerp(face.localScale,Vector3.one*target,blend);
            face.anchoredPosition=Vector2.Lerp(face.anchoredPosition,Vector2.up*(pressed?2:over?10:chosen?23:0),blend);
            art.rectTransform.anchoredPosition=new Vector2(7,-7)-dir*3;
            if(over) sweep=Mathf.Min(1,sweep+Time.unscaledDeltaTime*2.15f);
            shine.Show(sweep,dir.x,over?1:0);
        }
    }
}
