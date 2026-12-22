using HGW.Challenge;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        int frontier;
        Text islandName, objective, progressText, routeLabel;
        Button guideButton;
        readonly IvoryRelief[] waypoints=new IvoryRelief[IslandCampaign.Tower+1];
        CanvasGroup objectiveGroup;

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
            var panel=Box(shortcuts,"IslandObjective",36,24,363,147);
            objectiveGroup=panel.gameObject.AddComponent<CanvasGroup>();
            IvoryRelief.Mount(panel,IvoryRelief.Cut.Tablet,IvoryRelief.Ivory,IvoryRelief.Bronze,4).raycastTarget=true;
            IvoryRelief.Piece(panel,0,8,30,56);
            islandName=Label(panel,"",45,12,306,34,21,Ink);
            islandName.fontStyle=FontStyle.Bold;
            islandName.resizeTextForBestFit=true;
            islandName.resizeTextMinSize=17;
            islandName.resizeTextMaxSize=21;
            Plate(panel,51,54,280,1,IvoryRelief.Bronze);
            for(int i=0;i<waypoints.Length;i++)
            {
                var point=IvoryRelief.Add(panel,IvoryRelief.Cut.Inlay,0,0,12,12,IvoryRelief.Ivory,Slate,0);
                point.rectTransform.pivot=Vector2.one*.5f;
                point.rectTransform.anchoredPosition=new Vector2(51+i*28,-55);
                waypoints[i]=point;
            }
            objective=Label(panel,"",24,62,324,32,17,Ink);
            progressText=Label(panel,"",24,96,110,35,16,IvoryRelief.Blue);
            var host=Box(panel,"Guide",172,96,174,36);
            guideButton=host.gameObject.AddComponent<Button>();
            guideButton.navigation=new Navigation {mode=Navigation.Mode.None};
            guideButton.onClick.AddListener(GuideToObjective);
            var face=CardSurface.Bind(host,IvoryRelief.Blue,IvoryRelief.Bronze);
            routeLabel=Label(face,"",0,0,174,36,17,Color.white,true);
            GuideGraphic.Key(host,font,"G",-39,5,31,hints:mapHints);
        }

        void RefreshObjective()
        {
            frontier=run.ServantSummoned ? 1 : 0;
            while (frontier>0 && frontier<IslandCampaign.Tower && Remaining(frontier)==0) frontier++;
            for(int i=0;i<waypoints.Length;i++)
            {
                waypoints[i].color=i==region ? IvoryRelief.Gold : i<=frontier ? IvoryRelief.Blue : IvoryRelief.Ivory;
                waypoints[i].rectTransform.localScale=i==region ? Vector3.one*1.42f : Vector3.one;
            }
            int left=Remaining(region);
            bool clear=region<frontier;
            islandName.text=IslandCampaign.Names[region]+"    "+IslandCampaign.Topics[region];
            guideButton.gameObject.SetActive(!run.BossDefeated || region!=IslandCampaign.Tower);
            if (frontier==0)
            {
                islandName.text="苏醒的教堂";
                objective.text="靠近祭坛，按 E 召唤初始英灵";
                progressText.text="初始契约";
                routeLabel.text="前往祭坛";
            }
            else if (clear)
            {
                string next=IslandCampaign.Names[region+1];
                islandName.text=IslandCampaign.Names[region]+"    通路已开放";
                objective.text=$"前往{next}    {IslandCampaign.Topics[region+1]}";
                progressText.text=region==0 ? "召唤完成" : "本岛已肃清";
                routeLabel.text="前往"+next;
            }
            else if (region==IslandCampaign.Tower)
            {
                objective.text=run.BossDefeated ? "亚瑟王已败，群岛主线完成" : "拆散近卫，分开站位躲避王炮";
                progressText.text=run.BossDefeated ? "王座已攻克" : "击败亚瑟王";
                routeLabel.text="前往王座";
            }
            else
            {
                int total=0;
                foreach (var group in islandBattles) if (group.Stage==region) total++;
                objective.text=run.Kit.Hex.CanClaim(region) ? "清除全部敌群，选择海克斯强化" :
                    "清除本岛敌群，开启通往"+IslandCampaign.Names[region+1]+"的桥";
                progressText.text=$"击败 {total-left}/{total} 组";
                routeLabel.text="前往敌人";
            }
        }

        void GuideToObjective()
        {
            if (page!=0 || fighting || !guideButton.gameObject.activeInHierarchy) return;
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
