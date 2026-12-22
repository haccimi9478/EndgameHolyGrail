using HGW.Challenge;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        int pendingHex;
        string hexLoot;
        static readonly string[] Paths = { "疾风", "锋刃", "生机", "荆棘" };
        static readonly string[] Traits = {
            "英灵速度 +10\n更快行动，逐风箭随速度增强",
            "英灵普攻 +10\n断锋随普攻提高伤害",
            "英灵生命 +36，主角生命 +16\n命脉护盾取英灵生命的 25%",
            "英灵减伤 +3，反击 +10\n承受普攻后存活即反击"
        };

        void HexPage()
        {
            var kit=run.Kit;
            var hex=kit.Hex;
            bool draft=pendingHex!=0;
            if (draft)
            {
                IvoryRelief.Piece(content,0,660,-4,65);
                Label(content,hexLoot,34,22,280,52,18,Brass,true);
                Label(content,$"{IslandCampaign.Names[pendingHex]}    /    已肃清",1006,22,280,52,18,Brass,true);
                Label(content,"选 择 海 克 斯",350,26,620,54,29,Ink,true).fontStyle=FontStyle.Bold;
                Label(content,"选择一项本次探索的永久加成，首次选择该流派还会解锁专属牌。",174,76,972,34,18,PaperTone,true);
            }
            else
            {
                Label(content,"海克斯    /    流派与专属牌",440,21,440,54,23,Ink,true);
                Label(content,$"已强化 {hex.Picks} 次    /    英灵速度 {kit.ServantSpeed}    普攻 +{hex.Attack}    生命 +{hex.Health}    减伤 {hex.Reduction}    反击 {hex.Retaliation}    主角生命 +{hex.KingHealth}",75,90,1170,34,19,PaperTone,true);
            }
            for(int i=0;i<4;i++)
            {
                var path=(HexPath)i;
                int level=hex.Rank(path);
                bool full=level==HexProgression.MaxRank;
                bool worn=hex.Equipped==path;
                Color accent=i switch { 0=>IvoryRelief.Blue,1=>IvoryRelief.Wine,2=>new Color32(47,96,80,255),_=>Brass };
                var p=Box(content,Paths[i],34+317*i,158,301,535);
                IvoryRelief.Mount(p,IvoryRelief.Cut.Arch,worn ? new Color32(255,243,215,255) : IvoryRelief.Ivory,accent,7);
                IvoryRelief.Piece(p,i switch {0=>3,1=>1,2=>4,_=>2},150,-1,63);
                Label(p,Paths[i],37,33,110,43,27,accent).fontStyle=FontStyle.Bold;
                for (int j=0;j<HexProgression.MaxRank;j++)
                    IvoryRelief.Add(p,IvoryRelief.Cut.Gem,186+j*27,46,17,17,j<level?accent:IvoryRelief.Stone,j<level?IvoryRelief.Bronze:Slate,1);
                Label(p,Traits[i],18,74,265,52,17,Ink,true);
                bool final=frontier==IslandCampaign.Tower;
                var card=hex.Card(path,kit.ServantSpeed,final?42:40,final?180:160,draft || level==0);
                var host=Box(p,card.Id,39,132,222,313);
                host.gameObject.AddComponent<Image>().color=Color.clear;
                SkillFace.Build(host,font,card,false);
                if (!draft && level==0) host.gameObject.AddComponent<CanvasGroup>().alpha=.54f;
                string caption=draft ? full?"已满级":level==0?"选择并解锁":"强化至 "+(level+1)+" 级" :
                    worn?"已携带":level==0?"选择该流派解锁":"携带此牌";
                bool enabled=draft ? !full : level!=0 && !worn;
                if (enabled)
                    Control(p,caption,29,463,243,51,()=>ChoosePath(path,draft),draft);
                else Label(p,caption,24,463,253,51,20,worn?Brass:IvoryRelief.Quiet,true);
            }
            string footer=draft ? "可混搭，每项上限 3 级。首张专属牌自动携带，之后按 H 换牌。" :
                "清空第 1、3、5、7、9 座外岛时获得强化。所有加成同时生效，专属牌限带一张，每战可用两次。";
            Label(content,footer,35,716,1250,56,18,PaperTone,true);
        }

        void ChoosePath(HexPath path,bool draft)
        {
            if (page!=4) return;
            if (!draft)
            {
                if (pendingHex==0 && run.Kit.Hex.Equip(path)) { Checkpoint(); OpenPage(4); }
                return;
            }
            if (!run.Kit.ClaimHex(pendingHex,path)) return;
            pendingHex=0;
            Checkpoint();
            OpenPage(0);
            string skill=run.Kit.Hex.Picks switch {
                1=>run.Kit.Councillor?"雷霆一击 / 加速之门":"灵子步",
                2=>run.Kit.Councillor?"墨丘利之锤 / 炮":"守护壁垒",
                3=>run.Kit.Councillor?"未来守护者":"誓约胜利之剑",
                _=>null
            };
            Notify(Paths[(int)path]+" "+run.Kit.Hex.Rank(path)+" 级  ·  "+(skill==null?"H 查看海克斯":"解锁 "+skill+"   [C] 整备"));
        }
    }
}
