using HGW.Challenge;
using HGW.Tactical;
using HGW.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        int frontier;
        Text islandName, objective, progressText, routeLabel;
        Button guideButton;

        // Only victories remove hostile encounters. Derive the gate from the same
        // collection used for E interaction, even when revisiting an earlier island.
        int Remaining(int stage)
        {
            int count=0;
            foreach (var pair in encounters)
                if (grid.cells[pair.Key].stage==stage && Hostile(pair.Value.item.Type)) count++;
            return count;
        }

        bool Accessible(int cell) => grid.cells[cell].stage<=frontier;

        void BuildObjective()
        {
            var panel=Box(shortcuts,"IslandObjective",24,24,395,148);
            var face=Plate(panel,0,0,395,148,Ink);
            face.raycastTarget=true;
            CardSurface.Depth(face.rectTransform,CardSurface.Mint);
            islandName=Label(panel,"",18,6,363,35,21,Pearl);
            islandName.fontStyle=FontStyle.Bold;
            Plate(panel,18,46,359,1,Slate);
            objective=Label(panel,"",18,50,360,47,17,Pearl);
            progressText=Label(panel,"",18,99,202,39,17,CardSurface.Mint);
            guideButton=Control(panel,"引路",225,98,150,38,GuideToObjective,true);
            routeLabel=guideButton.GetComponentInChildren<Text>();
        }

        void RefreshObjective()
        {
            frontier=run.ServantSummoned ? 1 : 0;
            while (frontier>0 && frontier<IslandCampaign.Tower && Remaining(frontier)==0) frontier++;
            int left=Remaining(region);
            bool clear=region<frontier;
            islandName.text=$"{region:00}   {IslandCampaign.Names[region]}   /   {IslandCampaign.Topics[region]}";
            guideButton.gameObject.SetActive(!run.BossDefeated || region!=IslandCampaign.Tower);
            if (frontier==0)
            {
                objective.text="点击六角格移动，靠近祭坛后按 E。\n选择一位英灵，开启通往西岸的桥。";
                progressText.text="序章   /   在祭坛缔约";
                routeLabel.text="前往祭坛";
            }
            else if (clear)
            {
                string next=IslandCampaign.Names[region+1];
                objective.text=$"通往{next}的桥已开放。\n下一课   {IslandCampaign.Topics[region+1]}";
                progressText.text=region==0 ? "召唤完成" : "本岛已肃清";
                routeLabel.text="前往"+next;
            }
            else if (region==IslandCampaign.Tower)
            {
                objective.text=run.BossDefeated ? "亚瑟王已败，群岛主线完成。" :
                    "每名近卫在两步内为黑王提供减伤。\n拆散护卫，分开站位躲避王炮。";
                progressText.text=run.BossDefeated ? "王座已攻克" : "决战   /   击败亚瑟王";
                routeLabel.text="前往王座";
            }
            else
            {
                int total=0;
                foreach (var group in IslandCampaign.Battles) if (group.Stage==region) total++;
                objective.text="靠近交叉双剑，按 E 迎战。\n清除全部敌群后，可前往"+IslandCampaign.Names[region+1]+"。";
                progressText.text=$"清敌 {total-left}/{total} 组  ·  未通行";
                routeLabel.text="前往敌人";
            }
        }

        void GuideToObjective()
        {
            if (page!=0 || fighting) return;
            if (frontier==0) { MoveTo(altarIndex); return; }
            int stage=Mathf.Min(region+1,frontier);
            int best=-1, distance=int.MaxValue;
            foreach (var pair in encounters)
            {
                if (grid.cells[pair.Key].stage!=stage || !Hostile(pair.Value.item.Type)) continue;
                if (stage==IslandCampaign.Tower && pair.Value.item.Type!=MapEventType.Boss) continue;
                var path=grid.Route(current,pair.Key,encounters.ContainsKey,frontier);
                if (path.Count>=distance || path.Count==0 && pair.Key!=current) continue;
                distance=path.Count;
                best=pair.Key;
            }
            if (best>=0) MoveTo(best);
            else if (region<stage)
                MoveTo(System.Array.FindIndex(grid.cells,c=>c.stage==stage && !c.occupied));
        }
    }
}
