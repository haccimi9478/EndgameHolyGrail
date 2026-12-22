using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        Text teethCount, scrollCount;
        readonly IvoryRelief[] hexMarks=new IvoryRelief[5];

        RectTransform MapMedallion(string id,string caption,string key,int pageId)
        {
            var host=Box(shortcuts,id,0,0,112,125);
            host.anchorMin=host.anchorMax=host.pivot=Vector2.zero;
            host.anchoredPosition=new Vector2(27+(pageId==4?2:pageId-1)*123,26);
            var button=host.gameObject.AddComponent<Button>();
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>OpenPage(pageId));
            var face=CardSurface.Bind(host,IvoryRelief.Ivory,IvoryRelief.Bronze,IvoryRelief.Cut.Gem);
            IvoryRelief.Add(face,IvoryRelief.Cut.Gem,6,5,100,104,IvoryRelief.Stone,Slate,0);
            IvoryRelief.Add(face,IvoryRelief.Cut.Badge,-2,91,116,36,IvoryRelief.Ivory,IvoryRelief.Bronze,2);
            Label(face,caption,0,91,112,35,18,Ink,true).fontStyle=FontStyle.Bold;
            GuideGraphic.Key(face,font,key,81,1,32,hints:mapHints);
            return face;
        }

        void BuildMapShortcuts()
        {
            var bag=MapMedallion("Backpack","背包","B",1);
            var model=Box(bag,"Model",12,8,87,87).gameObject.AddComponent<RawImage>();
            model.raycastTarget=false;
            model.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-3);
            bag.parent.gameObject.AddComponent<BackpackPreview>().Setup(model);

            var hero=MapMedallion("Roster","英灵","C",2);
            // Clip the actual portrait, keeping the frame and key outside the mask.
            rosterFace=IvoryRelief.Add(hero,IvoryRelief.Cut.Gem,17,14,78,78,Ink,Brass,0).rectTransform;
            rosterFace.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            rosterFace.SetSiblingIndex(3);
            RefreshEmblem();

            var hex=MapMedallion("Hexes","海克斯","H",4);
            CardSurface.Icon(hex,5,20,12,72);
            for(int i=0;i<hexMarks.Length;i++)
                hexMarks[i]=IvoryRelief.Add(hex,IvoryRelief.Cut.Inlay,24+i*13,76,12,12,IvoryRelief.Ivory,Slate,0);

            var supplies=Box(shortcuts,"Supplies",0,0,300,54);
            supplies.anchorMin=supplies.anchorMax=supplies.pivot=Vector2.one;
            supplies.anchoredPosition=new Vector2(-26,-24);
            IvoryRelief.Mount(supplies,IvoryRelief.Cut.Badge,IvoryRelief.Ivory,IvoryRelief.Bronze,3).raycastTarget=true;
            CardSurface.Icon(supplies,0,21,7,40);
            Label(supplies,"龙牙",64,0,44,54,17,Slate);
            teethCount=Label(supplies,"",104,0,37,54,20,Ink,true);
            teethCount.fontStyle=FontStyle.Bold;
            GuideGraphic.Step(supplies,145,26);
            CardSurface.Icon(supplies,1,156,7,40);
            Label(supplies,"密卷",198,0,43,54,17,Slate);
            scrollCount=Label(supplies,"",238,0,43,54,18,Ink,true);
            RefreshSupplies();

            var guide=Box(shortcuts,"MapView",0,0,339,114);
            guide.anchorMin=guide.anchorMax=guide.pivot=Vector2.right;
            guide.anchoredPosition=new Vector2(-26,27);
            IvoryRelief.Mount(guide,IvoryRelief.Cut.Tablet,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            GuideGraphic.Shortcut(guide,font,22,16,"右键",46,"旋转");
            GuideGraphic.Shortcut(guide,font,125,16,"中键",46,"平移");
            GuideGraphic.Shortcut(guide,font,228,16,"滚轮",46,"缩放");
            GuideGraphic.Shortcut(guide,font,22,50,"Shift",46,"俯视");
            GuideGraphic.Shortcut(guide,font,125,50,"空格",46,"跟随");
            GuideGraphic.Shortcut(guide,font,228,50,"R",46,"复位");
            Label(guide,"按住 Alt 查看操作   /   P 暂停",34,77,271,28,15,Brass,true);
            mapHints.Track(guide);
        }

        void RefreshSupplies()
        {
            teethCount.text=run.DragonTeeth.ToString();
            scrollCount.text=run.Scrolls+"/3";
            for(int i=0;i<hexMarks.Length;i++)
                hexMarks[i].color=i<run.Kit.Hex.Picks ? IvoryRelief.Gold : IvoryRelief.Ivory;
        }
    }
}
