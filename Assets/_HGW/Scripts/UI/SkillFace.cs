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
            new Color32(93,78,130,255), new Color32(145,73,40,255),
            new Color32(42,102,95,255), new Color32(44,86,134,255), new Color32(144,51,76,255)
        };
        static readonly string[] Kinds = { "远攻", "爆发", "位移", "防护", "宝具" };
        RectTransform face, hit;
        RawImage art;
        IvoryRelief edge;
        CardSheen shine;
        float sweep;
        bool pressed;
        Text status, detail;
        BattleSkillDefinition definition;
        int shownDamage=-1;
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

        // Keep the effect and its damage in the same sentence in both hand and deck views.
        public void ShowDamage(int damage)
        {
            if (shownDamage==damage) return;
            shownDamage=damage;
            var card=definition;
            string d=$"<b>{damage}</b>";
            (compact,full)=card.Id switch
            {
                "council_1"=>($"造成 {d} 点伤害\n击退 1 格",$"跃向 3 格内的敌人\n造成 {d} 点伤害并击退 1 格"),
                "council_2"=>($"直线溅射\n各受 {d} 点伤害",$"直线首敌及其相邻敌人\n各受 {d} 点伤害"),
                "council_3"=>($"造成 {d} 点伤害\n击退 2 格",$"对相邻敌人造成 {d} 点伤害\n击退 2 格"),
                "council_4"=>("穿门强化","3 格内设门，穿门移动 +1\n炮击伤害 +20，射程 +2"),
                "council_5"=>($"相邻敌人各受\n{d} 点伤害",$"对自身相邻的每个敌人\n造成 {d} 点伤害"),
                "council_6"=>("下次伤害 +20","下次攻击伤害 +20\n无视 20 点减伤"),
                "council_7"=>("变形后移动 +1","变形后获得 1 移动力\n本回合可穿过敌人"),
                "council_8" or "council_11"=>LineEffect(card.Id=="council_8"?2:1,d),
                "council_9"=>($"造成 {d} 点伤害\n自身减伤 +20",$"近击 {d} 点伤害，减伤 +20\n下次炮击无视 20 点减伤"),
                "council_10"=>($"造成 {d} 点伤害\n射程 +1",$"射程 +1，造成 {d} 点伤害\n下次锤击伤害 +20"),
                "council_12"=>("炮击伤害 +20","炮形态专属技伤害 +20\n每次命中获得 1 移动力"),
                "council_13"=>($"两击共造成\n{d} 点伤害",$"攻击 3 格内敌人并变形追击\n两段共造成 {d} 点伤害"),
                "master_field"=>("九格护盾 +20",card.Description),
                "rook_arrow"=>($"造成 {d} 点伤害\n穿透 20 点减伤",$"横竖 6 格内首敌受 {d} 点伤害\n无视 20 点减伤"),
                "rook_rain"=>($"十字范围内\n各受 {d} 点伤害",$"4 格内目标及其相邻敌人\n各受 {d} 点伤害，可越障"),
                "bishop_guard"=>("斜线护盾 +32",card.Description),
                "bishop_bash"=>($"造成 {d} 点伤害\n击退 1 格",$"相邻单敌受 {d} 点伤害\n击退 1 格，遇阻停止"),
                "knight_leap"=>("跳日字，可越子",card.Description),
                "knight_lance"=>($"造成 {d} 点伤害",$"对日字位敌人造成 {d} 点伤害\n可越过棋子与障碍"),
                FormationCards.Passive=>($"自动攻击造成\n{d} 点伤害",$"十字相邻时自动攻击\n造成 {d} 点伤害"),
                "servant_burst"=>($"造成 {d} 点伤害\n获得 16 点护盾",$"2 格内单敌受 {d} 点伤害\n自身获得 16 点护盾"),
                "hex_thorn"=>($"造成 {d} 点伤害\n无视减伤",$"3 格内单敌受 {d} 点伤害\n无视减伤"),
                _ when card.IsNoblePhantasm=>($"造成 {d} 点伤害",$"{card.Range} 格内造成 {d} 点伤害\n消耗 100 宝具能量"),
                _ when card.MoveDistance>0=>($"位移 {card.MoveDistance} 格",$"英灵移动至 {card.MoveDistance} 格内\n不消耗普通移动次数"),
                _ when card.ShieldAmount>0=>($"护盾 +{card.ShieldAmount}",$"为 {card.Range} 格内友军\n提供 {card.ShieldAmount} 点护盾"),
                _=>($"造成 {d} 点伤害",$"对 {card.Range} 格内敌人\n造成 {d} 点伤害")
            };
            detail.text=hand && !over ? compact : full;
        }

        static (string,string) LineEffect(int push,string damage) =>
            ($"敌我各受 {damage} 点伤害\n击退 {push} 格",$"直线敌我各受 {damage} 点伤害\n击退 {push} 格");

        void Construct(BattleSkillDefinition card)
        {
            int n=card.IsNoblePhantasm?4:card.ShieldAmount>0?3:card.MoveDistance>0?2:card.OwnerId=="master"?0:1;
            int print=CouncilCards.Print(card);
            if(print>0) n=print switch {1 or 4 or 7=>2,2 or 10=>0,6 or 9 or 12=>3,8 or 11 or 13=>4,_=>1};
            int tile=FormationCards.Tile(card);
            if(tile>=0) n=tile switch {0 or 2=>0,1 or 4=>3,6=>2,_=>1};
            int hexArt=card.Id switch { "hex_gale"=>2,"hex_edge"=>7,"hex_heart"=>4,"hex_thorn"=>5,_=>-1 };
            if (hexArt==2) n=0;
            accent=tile==8?IvoryRelief.Gold:Stripe[n];
            face=Place(hit,"Card",0,0,220,310);
            face.pivot=new Vector2(.5f,0);
            face.anchorMin=face.anchorMax=new Vector2(.5f,0);
            face.anchoredPosition=Vector2.zero;
            face.localScale=Vector3.one*normal;
            group=face.gameObject.AddComponent<CanvasGroup>();
            edge=IvoryRelief.Mount(face,IvoryRelief.Cut.Card,IvoryRelief.Ivory,accent,5);
            art=hexArt>=0?FormationArt(face,hexArt,12,12,196,152):
                tile>=0?FormationArt(face,tile,12,12,196,152):print>0?CouncilArt(face,print,12,12,196,152):Print(face,n,12,12,196,152);
            IvoryRelief.Add(face,IvoryRelief.Cut.Gem,0,0,52,52,accent,IvoryRelief.Bronze,3);
            // Different corner emblems remain distinct in monochrome.
            var crest=Place(face,"Crest",168,0,52,52);
            IvoryRelief.Add(crest,IvoryRelief.Cut.Gem,6,2,43,43,IvoryRelief.Ivory,accent,2);
            var glyph=Type(new[]{"✧","◆","»","◇","✦"}[n],174,2,43,42,27,accent,true);
            glyph.alignment=TextAnchor.MiddleCenter;
            string corner=print switch {0=>card.ManaCost.ToString(),7 or 12=>"◆",13=>"双",2 or 4 or 6 or 10 or 11=>"炮",_=>"锤"};
            if(tile==8) corner="兵";
            Type(corner,0,3,51,46,28,Paper,true).alignment=TextAnchor.MiddleCenter;
            IvoryRelief.Rule(face,14,166,192);
            Type(card.DisplayName,14,171,143,41,23,Ink,true);
            string kind=print switch {0=>Kinds[n],7 or 12=>"被动",8 or 11=>"终极",13=>"连携",4=>"布置",6=>"强化",9=>"防护",_=>Kinds[n]};
            if(tile>=0) kind=tile switch {1=>"阵地",3=>"群攻",5=>"击退",7=>"突刺",8=>"被动",_=>Kinds[n]};
            Type(kind,155,172,52,41,18,accent,true).alignment=TextAnchor.MiddleRight;
            IvoryRelief.Rule(face,12,214,196);
            definition=card;
            detail=Type("",16,215,191,55,hand?24:17,Ink);
            detail.lineSpacing=.94f;
            ShowDamage(card.Damage);
            status=Type((card.OwnerId=="master"?"主角":"英灵")+"    /    冷却 "+card.CooldownRounds+" 回合",16,268,190,27,16,accent,true);
            if(print>0)
            {
                status.text=Foot[print];
                detail.resizeTextMinSize=12;
            }
            if(tile>=0)
            {
                detail.resizeTextMinSize=12;
                status.text=tile==8?"自动   /   每回合一次":$"魔力 {card.ManaCost}   /   冷却 {card.CooldownRounds} 回合";
            }
            if (hexArt>=0) status.text="海克斯  /  每战 2 次";
            shine=CardSheen.Add(art.transform);
        }

        public void State(BattleSkillStack stack,bool ready,bool selected,bool formLocked=false,bool deployed=true,bool struck=false,bool acting=true)
        {
            chosen=selected;
            edge.color=selected ? new Color32(255,225,163,255) : IvoryRelief.Ivory;
            group.alpha=ready ? 1 : .72f;
            if(stack.Definition.Id==FormationCards.Passive)
            {
                group.alpha=struck?.7f:1;
                status.text=struck?"已自动攻击":"自动   /   警戒中";
                return;
            }
            if(!deployed) { group.alpha=1; status.text="部署中   /   预览"; return; }
            if(!acting) { group.alpha=.68f; status.text="等待行动   /   预览"; return; }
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
            art.rectTransform.anchoredPosition=new Vector2(12,-12)-dir*2;
            if(over) sweep=Mathf.Min(1,sweep+Time.unscaledDeltaTime*2.15f);
            shine.Show(sweep,dir.x,over?1:0);
        }
    }
}
