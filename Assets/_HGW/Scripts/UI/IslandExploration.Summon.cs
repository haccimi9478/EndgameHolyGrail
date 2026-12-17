using HGW.Tactical;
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
            emblemImage = Emblem(rosterFace,4,4,54,54);
        }

        void Summon(bool council)
        {
            if (page != 3 || !AtAltar || run.ServantSummoned) return;
            run.Kit.Councillor = council;
            run.ServantSummoned = true;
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
                Color color=council?CardSurface.Mint:Brass;
                var p=Plate(content,36+i*638,164,610,578,Ink).rectTransform;
                CardSurface.Depth(p,color,8);
                var print=CardSurface.Bind(Box(p,"Portrait",12,12,366,554),Ink,color);
                if(council) SkillFace.CouncilArt(print,0,4,4,358,546);
                else SkillFace.Print(print,5,4,4,358,546);
                Label(p,council?"01   /   COUNCILLOR":"02   /   SABER",402,26,202,42,16,color,true);
                Label(p,council?"皮城议员":"剑士",388,84,214,64,34,Pearl,true).fontStyle=FontStyle.Bold;
                Label(p,council?"双形态   ·   控场":"近战   ·   防护",388,145,214,40,19,color,true);
                Plate(p,404,205,178,2,Row);
                Label(p,council?"锤击近身击退，炮击远程压制。每回合可变形一次，变形后获得额外移动。":"以魔力驱动战技，兼顾突进与守护。积蓄宝具能量，释放强力一击。",404,215,181,184,19,Pearl);
                Label(p,council?"6 张初始卡  +  2 张装备卡":"自由配置技能张数",384,417,222,45,16,CardSurface.Grey,true);
                Control(p,AtAltar ? (council?"召唤议员":"召唤剑士") : "需靠近祭坛",397,493,194,62,()=>Summon(council),true).interactable=AtAltar;
            }
        }

        void CouncilDeck()
        {
            var kit=run.Kit;
            CardSurface.Depth(Plate(content,34,108,614,200,Ink).rectTransform,CardSurface.Mint);
            SkillFace.CouncilArt(content,0,34,108,188,200);
            Plate(content,222,108,4,200,CardSurface.Mint);
            Label(content,"01    /    COUNCILLOR",244,119,360,30,16,CardSurface.Mint);
            Label(content,"皮城议员",242,151,195,55,32,Pearl).fontStyle=FontStyle.Bold;
            Label(content,$"攻击  {kit.CouncilAttack}    护盾  {kit.Shield}",437,157,205,41,19,Pearl);
            Label(content,"每回合变形一次   /   1 点伤害 = 20 生命",244,207,402,39,17,CardSurface.Grey);
            Control(content,kit.StartInCannon?"起始形态    炮    ›":"起始形态    锤    ›",244,253,208,41,()=>{
                kit.StartInCannon=!kit.StartInCannon;
                previewCannon=kit.StartInCannon;
                gearPage=false;
                OpenPage(2);
            });
            Label(content,"下场战斗生效",472,253,171,41,16,Brass);
            Gear(680,108,606,true);
            Label(content,"战斗卡组",34,321,175,57,25,Pearl).fontStyle=FontStyle.Bold;
            Label(content,"预览",219,322,75,55,18,CardSurface.Grey);
            Control(content,"锤形态",283,327,134,44,()=>{gearPage=false;previewCannon=false;OpenPage(2);},!gearPage&&!previewCannon);
            Control(content,"炮形态",427,327,134,44,()=>{gearPage=false;previewCannon=true;OpenPage(2);},!gearPage&&previewCannon);
            Control(content,"被动与装备",571,327,167,44,()=>{gearPage=true;OpenPage(2);},gearPage);
            Label(content,gearPage?"达到攻击门槛后自动加入卡组":previewCannon?"变形入场    /    本回合射程 +1":"变形入场    /    本回合护甲 +1",812,323,462,51,18,CardSurface.Mint,true);
            int slot=0;
            foreach(int n in gearPage?new[]{7,12,13}:CouncilCards.Active(previewCannon))
            {
                int x=34+slot++*254;
                var c=Box(content,"Council_"+n,x,390,230,324);
                c.gameObject.AddComponent<Image>().color=Color.clear;
                SkillFace.Build(c,font,CouncilCards.Get(n),false);
                int need=n==12?8:n==13?12:0;
                bool unlocked=kit.CouncilAttack>=need;
                Plate(content,x,722,230,39,Ink);
                Label(content,need>0?(unlocked?"已解锁":"未解锁")+"    /    攻击 "+need:n==7?"固有被动":CouncilCards.Limited(n)?"每场一次":"每回合一次",x,722,230,39,17,unlocked?CardSurface.Mint:Brass,true);
            }
            if(!gearPage) return;
            var guide=Plate(content,796,390,490,371,Ink).rectTransform;
            CardSurface.Depth(guide,Brass);
            Label(guide,"装备联动",30,21,422,60,26,Pearl);
            Label(guide,"基础攻击 6。装备巡礼徽章后，攻击达到 8，解锁过载。首次战胜普通敌人可获得龙鳞护符。",30,91,425,107,20,Pearl);
            Plate(guide,30,213,430,2,Row);
            Label(guide,"换上龙鳞护符后，攻击达到 12，两张装备卡同时生效。卸下装备会重新计算解锁状态。",30,228,425,112,19,CardSurface.Grey);
        }
    }
}
