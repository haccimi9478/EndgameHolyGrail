using HGW.Tactical;
using HGW.Challenge;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        int altarIndex = -1;
        RectTransform rosterFace;
        RawImage emblemImage;
        bool gearPage, previewCannon;
        bool AtAltar => !fighting && route.Count == 0 && InReach(altarIndex);

        RawImage Emblem(Transform parent, float x, float y, float w, float h)
        {
            if (!run.ServantSummoned) return SkillFace.CouncilArt(parent,14,x,y,w,h);
            return run.Kit.Councillor ? SkillFace.CouncilArt(parent,0,x,y,w,h) : SkillFace.Print(parent,5,x,y,w,h);
        }

        void RefreshEmblem()
        {
            if (emblemImage) Destroy(emblemImage.gameObject);
            emblemImage = Emblem(rosterFace,0,0,78,78);
        }

        void Summon(bool council)
        {
            if (page != 3 || !AtAltar || run.ServantSummoned) return;
            run.Kit.Councillor = council;
            run.ServantSummoned = true;
            Checkpoint();
            RefreshObjective();
            RefreshEmblem();
            OpenPage(2);
        }

        void SummonPage()
        {
            Label(content,"苏醒的教堂    /    召唤祭坛",38,95,650,60,26,Pearl).fontStyle=FontStyle.Bold;
            Label(content,AtAltar ? "选择一位初始英灵，本次探索中无法更换。" : "请回到教堂岛，靠近祭坛后按 E 召唤。",738,99,552,52,20,Brass,true);
            for (int i=0;i<2;i++)
            {
                bool council=i==0;
                Color color=council?IvoryRelief.Blue:Brass;
                var p=Plate(content,36+i*638,164,610,578,Ink).rectTransform;
                CardSurface.Depth(p,color,8);
                var print=CardSurface.Bind(Box(p,"Portrait",12,12,366,554),IvoryRelief.Stone,color);
                if(council) SkillFace.CouncilArt(print,0,11,11,344,532);
                else SkillFace.Print(print,5,11,11,344,532);
                Label(p,council?"01   /   COUNCILLOR":"02   /   SABER",402,26,202,42,16,color,true);
                Label(p,council?"皮城议员":"剑士",388,84,214,64,34,Pearl,true).fontStyle=FontStyle.Bold;
                Label(p,council?"双形态   ·   控场":"近战   ·   防护",388,145,214,40,19,color,true);
                IvoryRelief.Rule(p,404,205,178);
                Label(p,council?"锤击近身击退，炮击远程压制。每回合可变形一次，变形后获得额外移动。":"以魔力驱动战技，兼顾突进与守护。积蓄宝具能量，释放强力一击。",404,215,181,184,19,Pearl);
                Label(p,council?"初始 2 组双形态战技":"初始飞弹与魔力放出",384,417,222,45,16,IvoryRelief.Quiet,true);
                Control(p,AtAltar ? (council?"召唤议员":"召唤剑士") : "需靠近祭坛",397,493,194,62,()=>Summon(council),true).interactable=AtAltar;
            }
        }

        void CouncilDeck()
        {
            var kit=run.Kit;
            CardSurface.Depth(Plate(content,34,108,614,200,Ink).rectTransform,IvoryRelief.Blue);
            SkillFace.CouncilArt(content,0,46,120,168,176);

            Label(content,"01    /    COUNCILLOR",244,119,360,30,16,IvoryRelief.Blue);
            Label(content,"皮城议员",242,151,195,55,32,Pearl).fontStyle=FontStyle.Bold;
            Label(content,$"装备攻击 {kit.CouncilAttack}   盾 {kit.Shield}",437,157,205,41,19,Pearl);
            Label(content,"每次行动可变形一次   /   伤害按生命值显示",244,207,402,39,17,IvoryRelief.Quiet);
            Control(content,kit.StartInCannon?"起始形态    炮    ›":"起始形态    锤    ›",244,253,208,41,()=>{
                kit.StartInCannon=!kit.StartInCannon;
                Checkpoint();
                previewCannon=kit.StartInCannon;
                gearPage=false;
                OpenPage(2);
            });
            Label(content,$"速度  {kit.ServantSpeed}",472,253,171,41,19,Brass);
            Gear(680,108,606,true);
            Label(content,"战斗卡组",34,321,175,57,25,Pearl).fontStyle=FontStyle.Bold;
            Label(content,"预览",219,322,75,55,18,IvoryRelief.Quiet);
            Control(content,"锤形态",283,327,134,44,()=>{gearPage=false;previewCannon=false;OpenPage(2);},!gearPage&&!previewCannon);
            Control(content,"炮形态",427,327,134,44,()=>{gearPage=false;previewCannon=true;OpenPage(2);},!gearPage&&previewCannon);
            Control(content,"被动与装备",571,327,167,44,()=>{gearPage=true;OpenPage(2);},gearPage);
            Label(content,gearPage?"装备与海克斯次数同时满足后生效":$"双形态共用  {kit.CouncilCount} / {kit.CouncilSlots}    ·    更换前先卸下",762,323,524,51,18,IvoryRelief.Blue,true);
            int slot=0;
            foreach(int n in gearPage?new[]{7,12,13}:CouncilCards.Active(previewCannon))
            {
                int x=34+slot++*254;
                var c=Box(content,"Council_"+n,x,390,230,324);
                c.gameObject.AddComponent<Image>().color=Color.clear;
                var card=CouncilCards.Get(n);
                var face=SkillFace.Build(c,font,card,false);
                if (kit.CouncilPower>=8 && n is 2 or 10 or 11 or 13)
                    face.ShowDamage(card.Damage+CouncilCards.Point);
                int pair=slot-1;
                int need=gearPage ? n==12?1:n==13?3:0 : ExpeditionKit.CouncilRequirement(pair);
                int power=n==12?8:n==13?12:0;
                bool unlocked=kit.Hex.Picks>=need && kit.CouncilPower>=power;
                if (!unlocked) c.gameObject.AddComponent<CanvasGroup>().alpha=.48f;
                if (gearPage || !unlocked || pair==0)
                {
                    IvoryRelief.Add(content,IvoryRelief.Cut.Badge,x,722,230,39,IvoryRelief.Stone,Slate,2);
                    string text=unlocked ? n==7?"固有被动":gearPage?"已激活":"核心战技" :
                        power>0?$"攻击 {power}  ·  海克斯 {need} 次":$"获得 {need} 次海克斯解锁";
                    Label(content,text,x,722,230,39,17,unlocked?IvoryRelief.Blue:Brass,true);
                }
                else
                {
                    bool active=kit.Chosen(pair);
                    bool full=!active && kit.CouncilCount>=kit.CouncilSlots;
                    Control(content,active?"已携带  ·  卸下":full?"卡槽已满":"携带战技",x,722,230,39,
                        ()=>{ if (kit.ToggleCouncil(pair)) { Checkpoint(); OpenPage(2); } },!active&&!full).interactable=!full;
                }
            }
            if(!gearPage) return;
            var guide=Plate(content,796,390,490,371,Ink).rectTransform;
            CardSurface.Depth(guide,Brass);
            Label(guide,"装备联动",30,21,422,60,26,Pearl);
            Label(guide,"巡礼徽章可将装备攻击提升至 8。首次获得海克斯后，攻击达到 8 即可激活过载。",30,91,425,107,20,Pearl);
            IvoryRelief.Rule(guide,30,213,430);
            Label(guide,"首胜获得龙鳞护符。装备后攻击达到 12，累计获得 3 次海克斯即可激活连携。锋刃只提高普攻伤害。",30,228,425,112,19,IvoryRelief.Quiet);
        }
    }
}
