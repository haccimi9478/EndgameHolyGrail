using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        // A single clock for both teams. Dots on the rail are exact. Only the
        // icons fan out when two pieces reach the same part of the track.
        const float RailX=29, RailTop=218, RailBottom=690, DockY=137;
        const float IconX=94, IconSize=56;
        const float TravelTime=.34f;
        static readonly Color Silver=new Color32(223,224,225,255);
        static readonly Color FriendRing=new Color32(253,250,242,255);
        static readonly Color FoeRing=new Color32(202,205,210,255);

        sealed class Runner
        {
            public BattleUnitState unit;
            public RectTransform head, link, pin, frame;
            public Text label;
            public CanvasGroup fade;
            public InitiativeMedallion face;
            public float railY, y, oldY, oldRailY, oldScale;
            public bool current, returning;
        }

        readonly List<Runner> runners=new(9);
        readonly List<Runner> waiting=new(9);
        readonly List<TacticalBattleState.InitiativeSlot> preview=new(1);
        RectTransform rail, links;
        Text actingName, actingSpeed;
        int lastTurn;
        BattleUnitState lastActor;
        bool liveTrack;
        float trackTime;

        void BuildInitiative(Transform root)
        {
            runners.Clear();
            waiting.Clear();
            lastActor=null;
            liveTrack=false;
            rail=GuideGraphic.Group(root,"Initiative",0,0,250,720);
            links=GuideGraphic.Group(rail,"Leaders",0,0,IconX,720);
            var dock=GuideGraphic.Group(rail,"Active piece",4,DockY-46,302,92);
            GuideGraphic.Strip(dock);
            actingName=GuideGraphic.Print(dock,uiFont,"",100,14,197,32,20);
            actingName.fontStyle=FontStyle.Bold;
            actingSpeed=GuideGraphic.Print(dock,uiFont,"",100,46,174,28,16);
            actingSpeed.color=IvoryRelief.Quiet;

            void Line(string id,float x,float y,float w,float h,Color c) =>
                Panel(rail,id,Vector2.up,x,-y,w,h,c).GetComponent<Image>().raycastTarget=false;
            float h=RailBottom-RailTop;
            Line("Ink",RailX-3,RailTop-29,6,h+57,new Color32(31,33,38,212));
            Line("Ivory",RailX-1,RailTop-29,2,h+57,new Color32(223,223,218,255));
            for(int i=0;i<=20;i++)
            {
                float y=RailTop+i*h/20;
                if (i%5==0) GuideGraphic.Seal(rail,RailX,y,10,Silver);
                else Line("Tick",RailX-6,y-1,5,2,new Color32(35,38,43,210));
            }
            GuideGraphic.Seal(rail,RailX,RailBottom+28,17,Silver);
            GuideGraphic.Seal(rail,RailX,RailTop-29,17,Silver);
        }

        void AddRunner(BattleUnitState u)
        {
            Color edge=u.Team==BattleTeam.Ally?FriendRing:FoeRing;
            var r=new Runner{unit=u};
            r.link=Panel(links,"Leader",Vector2.up,0,0,1,1.5f,new Color32(39,41,45,183));
            r.link.GetComponent<Image>().raycastTarget=false;
            r.link.pivot=new Vector2(0,.5f);
            r.pin=GuideGraphic.Seal(rail,RailX,0,14,edge).rectTransform;
            r.head=GuideGraphic.Group(rail,"Runner_"+u.Id,0,0,0,0);
            r.fade=r.head.gameObject.AddComponent<CanvasGroup>();
            var tag=GuideGraphic.Group(r.head,"Cell",11,-21,93,42);
            IvoryRelief.Add(tag,IvoryRelief.Cut.Badge,0,4,89,34,IvoryRelief.Ivory,IvoryRelief.Bronze,2);
            r.label=GuideGraphic.Print(tag,uiFont,"",15,0,68,42,16,true);
            r.label.color=IvoryRelief.Letter;
            r.label.fontStyle=FontStyle.Bold;
            r.frame=GuideGraphic.Group(r.head,"Token",0,0,0,0);
            var face=CreateRect("PieceIcon",r.frame,Vector2.one*IconSize).gameObject.AddComponent<InitiativeMedallion>();
            r.face=face;
            face.material=medallionInk;
            face.Bind(pieceIcons,u);
            var button=face.gameObject.AddComponent<Button>();
            button.targetGraphic=face;
            button.transition=Selectable.Transition.None;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>InspectRunner(u));
            runners.Add(r);
        }

        void InspectRunner(BattleUnitState u)
        {
            if (Busy || !active || battle.IsFinished || !u.IsAlive) return;
            selectedSkillIndex=-1;
            if(u.Team==BattleTeam.Ally) selectedUnit=u;
            else watched=u;
            Message=null;
            Refresh();
            Reveal(u);
        }

        void UpdateInitiative()
        {
            if (battle.IsFinished) { rail.gameObject.SetActive(false); return; }
            battle.PreviewInitiative(preview,1);
            if (preview.Count==0) return;
            var slot=preview[0];
            var actor=slot.Unit;
            bool advance=liveTrack && (actor!=lastActor || lastTurn!=slot.Number);
            bool start=!liveTrack && battle.DeploymentComplete;
            bool rebuild=start || advance || runners.Count!=battle.Allies.Count+battle.Enemies.Count;
            if (runners.Count==0)
            {
                foreach (var ally in battle.Allies) AddRunner(ally);
                foreach (var enemy in battle.Enemies) AddRunner(enemy);
            }
            // Summons can only join during setup. Their registration order follows the enemies.
            while (runners.Count<battle.Allies.Count+battle.Enemies.Count)
                AddRunner(battle.Allies[runners.Count-battle.Enemies.Count]);
            waiting.Clear();
            foreach (var r in runners)
            {
                var u=r.unit;
                if (!u.IsAlive)
                {
                    if (r.head.gameObject.activeSelf) rebuild=true;
                    r.head.gameObject.SetActive(false);
                    r.link.gameObject.SetActive(false);
                    r.pin.gameObject.SetActive(false);
                    continue;
                }
                string role=u.Piece==ChessPiece.Queen?"后":u.Piece==ChessPiece.King?"王":RoleName(u);
                r.label.text=role+" "+Cell(u.Position);
                if (actor!=u) waiting.Add(r);
            }
            actingName.text=actor.DisplayName+"  ·  "+Cell(actor.Position);
            actingName.color=actor.Team==BattleTeam.Ally ? IvoryRelief.Blue : IvoryRelief.Letter;
            string phase=!battle.DeploymentComplete?"预计先手":actor.Team==BattleTeam.Ally?"我方行动":"敌方行动";
            actingSpeed.text=$"{phase}    速 {actor.Speed}";
            if (!rebuild) return;

            foreach (var r in runners)
            {
                if(!r.unit.IsAlive) continue;
                r.oldY=-r.head.anchoredPosition.y;
                r.oldRailY=-r.pin.anchoredPosition.y;
                r.oldScale=r.frame.localScale.x;
                r.returning=advance && r.unit==lastActor;
                r.current=r.unit==actor;
                float fill=battle.DeploymentComplete?battle.ActionGauge(r.unit):(float)r.unit.Speed/actor.Speed;
                r.railY=Mathf.Lerp(RailBottom,RailTop,fill);
                r.y=r.current?DockY:r.railY;
                r.face.SetActing(r.current);
                r.label.transform.parent.gameObject.SetActive(!r.current);
                r.link.gameObject.SetActive(!r.current);
                r.pin.gameObject.SetActive(!r.current);
                if (r.current) r.head.SetAsLastSibling();
            }
            // Stable sort preserves entry order for identical gauges and speeds.
            for (int i=1;i<waiting.Count;i++)
            {
                int j=i;
                var next=waiting[i];
                while (j>0 && (waiting[j-1].railY>next.railY ||
                    waiting[j-1].railY==next.railY && waiting[j-1].unit.Speed<next.unit.Speed))
                {
                    waiting[j]=waiting[j-1];
                    j--;
                }
                waiting[j]=next;
            }
            float spacing=Mathf.Min(61,(RailBottom-RailTop)/Mathf.Max(1,waiting.Count-1));
            for(int i=0;i<waiting.Count;i++)
            {
                float min=i==0?RailTop:waiting[i-1].y+spacing;
                float max=RailBottom-(waiting.Count-1-i)*spacing;
                waiting[i].y=Mathf.Clamp(waiting[i].railY,min,max);
            }
            lastTurn=slot.Number;
            lastActor=actor;
            liveTrack=battle.DeploymentComplete;
            trackTime=advance?0:TravelTime;
            DrawTrack();
        }

        void TickInitiative()
        {
            if (trackTime>=TravelTime) return;
            trackTime=Mathf.Min(TravelTime,trackTime+MotionDelta);
            DrawTrack();
        }

        void DrawTrack()
        {
            float t=trackTime/TravelTime;
            foreach (var r in runners)
            {
                if (!r.unit.IsAlive) continue;
                float p=r.returning?Ease(Mathf.Clamp01((t-.24f)/.76f)):Ease(t);
                float y=Mathf.Lerp(r.returning?RailBottom:r.oldY,r.y,p);
                float pinY=Mathf.Lerp(r.returning?RailBottom:r.oldRailY,r.railY,p);
                r.fade.alpha=r.returning?Mathf.Clamp01(t*5-1):1;
                float scale=Mathf.Lerp(r.returning?.74f:r.oldScale,r.current?1.38f:1,p);
                r.frame.localScale=Vector3.one*scale;
                float x=r.current?Mathf.Lerp(IconX,61,p):IconX;
                r.head.anchoredPosition=new Vector2(x,-y);
                if (r.current) continue;
                r.pin.anchoredPosition=new Vector2(RailX,-pinY);
                r.link.anchoredPosition=r.pin.anchoredPosition;
                // Terminate at the left edge so tall stacks cannot cross other pieces.
                var delta=r.head.anchoredPosition-Vector2.right*(IconSize*.46f*scale)-r.pin.anchoredPosition;
                r.link.sizeDelta=new Vector2(delta.magnitude,1.5f);
                r.link.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            }
        }
    }
}
