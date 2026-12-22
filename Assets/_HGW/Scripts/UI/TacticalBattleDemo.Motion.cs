using System.Collections;
using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;
using Kind=HGW.Tactical.TacticalBattleState.ActionKind;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        // Gameplay commits synchronously. Capture each boundary, including chained reactions,
        // rather than reading the final board while animating an earlier strike.
        readonly struct Before
        {
            public readonly GridPosition cell;
            public readonly int hp,shield,bars;
            public Before(BattleUnitState u)
            { cell=u.Position; hp=u.Health; shield=u.Shield; bars=u.HealthBars; }
        }

        readonly struct Change
        {
            public readonly BattleUnitState unit;
            public readonly Before start,end;
            public Change(BattleUnitState u,Before from,Before to) { unit=u; start=from; end=to; }
        }

        sealed class Beat
        {
            public Kind kind;
            public BattleUnitState actor;
            public BattleSkillDefinition card;
            public GridPosition from,to,aim;
            public bool cannon;
            public readonly List<Change> changes=new(6);
            public bool Pawn => kind==Kind.Strike && actor.IsAutomatic;
        }

        readonly Dictionary<BattleUnitState,Before> before=new();
        readonly List<Beat> sequence=new();
        readonly Stack<Beat> spare=new();
        bool wasCannon;
        static float MotionDelta => Mathf.Min(Time.deltaTime,.05f)*DemoSettings.Current.ActionScale;
        static float Ease(float t) => t*t*(3-2*t);
        static float Out(float t) => 1-(1-t)*(1-t)*(1-t);
        static float Arch(float t) => 4*t*(1-t);
        static Vector3 Chest(GridPosition p) => Ground(p)+Vector3.up*.57f;

        void Snapshot()
        {
            foreach(var action in sequence) spare.Push(action);
            sequence.Clear();
            before.Clear();
            wasCannon=battle.Cannon;
            foreach(var u in pieces.Keys) before.Add(u,new Before(u));
        }

        void RecordAction(Kind kind,BattleUnitState actor,GridPosition aim,BattleSkillDefinition card)
        {
            if(!before.TryGetValue(actor,out var origin)) return;
            var beat=spare.Count==0?new Beat():spare.Pop();
            beat.changes.Clear();
            beat.kind=kind;
            beat.actor=actor;
            beat.from=origin.cell;
            beat.to=actor.Position;
            beat.aim=aim;
            beat.card=card;
            beat.cannon=wasCannon;
            wasCannon=battle.Cannon;
            foreach(var u in pieces.Keys)
            {
                var a=before[u];
                var b=new Before(u);
                if(a.hp==b.hp && a.bars==b.bars && a.shield==b.shield && a.cell.Equals(b.cell)) continue;
                beat.changes.Add(new Change(u,a,b));
                before[u]=b;
            }
            sequence.Add(beat);
        }

        void Present(string message,bool advance=false)
        {
            resolving=true;
            ClearBorders();
            commands.interactable=false;
            actionButtonText.text=advance?"行动交接":"行动中";
            Message=null;
            aimLabel.transform.parent.gameObject.SetActive(false);
            StartCoroutine(Playback(advance,message));
        }

        void Announce(Beat beat)
        {
            bool ally=beat.actor.Team==BattleTeam.Ally;
            string verb=beat.kind switch {
                Kind.Move=>"移动",Kind.Strike=>beat.Pawn?"自动普攻":"普攻",Kind.Counter=>"荆棘反击",
                Kind.Heal=>"治疗",Kind.Ward=>"护盾",Kind.Beam=>"王炮",Kind.Burst=>"剑气",
                Kind.ComboFinish=>"变形追击",_=>beat.card.DisplayName
            };
            string note=beat.actor.DisplayName+"   /   "+verb+"    "+Cell(beat.aim);
            actionButtonText.text=ally?"行动中":"敌方行动";
            if(battle.IsBridgeBattle)
            {
                phaseText.text=ally?"我方行动":"敌方行动";
                phaseText.color=ally?IvoryRelief.Blue:IvoryRelief.Wine;
                planText.text=note;
            }
            if (!battle.IsBridgeBattle) forecastText.text=note;
        }

        IEnumerator PlaySequence()
        {
            foreach(var beat in sequence)
            {
                Announce(beat);
                DemoMenu.Sound(beat.kind==Kind.Move, beat.card!=null);
                var piece=pieces[beat.actor];
                if(beat.kind==Kind.Move)
                {
                    yield return Travel(piece,beat.from,beat.to,beat.actor.Piece,false);
                    continue;
                }
                yield return Perform(beat,piece);
            }
        }

        IEnumerator Playback(bool advance,string message)
        {
            if (sequence.Count>0) yield return PlaySequence();
            if (advance)
            {
                while (!battle.IsFinished && !battle.PlayerActing)
                {
                    var enemy = battle.ActiveUnit;
                    UpdateInitiative();
                    RefreshUnits();
                    FocusPortrait(enemy);
                    LightCell(enemy.Position,Field.Selected);
                    actionButtonText.text="敌方行动";
                    if (battle.IsBridgeBattle) phaseText.text="黑车行动";
                    else forecastText.text=enemy.DisplayName+"   /   行动中";
                    yield return Pause(TravelTime);
                    Snapshot();
                    battle.ResolveEnemyTurn();
                    if (sequence.Count>0) yield return PlaySequence();
                    ClearLights();
                }
                if (!battle.IsFinished)
                {
                    selectedUnit=battle.ActiveUnit;
                    UpdateInitiative();
                    yield return Pause(TravelTime);
                }
            }
            if(battle.IsFinished) yield return Pause(.21f);
            resolving=false;
            commands.interactable=true;
            if(battle.IsBridgeBattle) phaseText.color=IvoryRelief.Blue;
            if(selectedUnit!=null && !selectedUnit.IsAlive) selectedUnit=null;
            if(!advance && sequence.Count==1 && !sequence[0].Pawn) Message=message;
            Refresh();
            if(battle.IsFinished)
            {
                if(battle.IsBridgeBattle) ShowDebrief(false);
                else EvaluateFinish();
            }
        }

        static Quaternion Lean(Vector3 direction,float degrees) =>
            direction.sqrMagnitude<.001f ? Quaternion.identity :
            Quaternion.AngleAxis(degrees,Vector3.Cross(Vector3.up,direction));

        IEnumerator Travel(Transform piece,GridPosition start,GridPosition end,ChessPiece role,bool spell)
        {
            var a=Ground(start);
            var b=Ground(end);
            var dir=(b-a).normalized;
            bool jump=role==ChessPiece.Knight || spell;
            var startPose=piece.position;
            var startTilt=piece.rotation;
            float lift=jump?(spell?1.27f:1.02f):role==ChessPiece.Pawn?.22f:.12f;
            float duration=jump?.365f:Mathf.Min(.35f,.16f+.053f*Vector3.Distance(a,b));
            var tint=spell?Aqua:Color.white;
            if(jump) Ring(a,tint,1.18f);
            float last=0;
            for(float t=0;t<1;t+=MotionDelta/duration)
            {
                float u=jump?Mathf.Lerp(t,Ease(t),.38f):Ease(t);
                piece.position=Vector3.Lerp(startPose,b,u)+Vector3.up*(lift*Arch(t));
                piece.rotation=Lean(dir,(jump?13:6)*Mathf.Sin(2*t*Mathf.PI))*
                    Quaternion.Slerp(startTilt,Quaternion.identity,Out(t));
                if(jump && t-last>.13f)
                {
                    Flash(piece.position+Vector3.up*.14f,tint,.42f,.19f);
                    last=t;
                }
                yield return null;
            }
            piece.position=b;
            piece.rotation=Quaternion.identity;
            Ring(b,tint,jump?1.42f:.94f);
            if(jump)
            {
                for(float t=0;t<1;t+=MotionDelta/.09f)
                {
                    piece.position=b+Vector3.up*(.07f*Arch(t));
                    yield return null;
                }
                piece.position=b;
            }
        }

        IEnumerator Perform(Beat beat,Transform piece)
        {
            var a=Ground(beat.from);
            var b=Ground(beat.aim);
            var dir=(b-a).normalized;
            var style=Style(beat);
            var color=Hue(style,beat);
            bool jump=!beat.from.Equals(beat.to);
            bool ranged=IsRanged(style);
            float cast=style switch {
                Effect.Rain=>.44f,Effect.Missile=>.32f,Effect.Arrow=>.21f,
                Effect.Orb=>.29f,Effect.Shot=>.18f,Effect.Field or Effect.Gate=>.28f,
                Effect.Beam or Effect.Excalibur=>.22f,Effect.Charge=>.25f,
                Effect.Lance=>.18f,Effect.Pawn=>.135f,_=>.115f
            };
            float wind=beat.Pawn?.17f:style is Effect.Beam or Effect.Excalibur or Effect.Quake?.2f:.105f;
            float thrust=beat.Pawn?.48f:style==Effect.Lance?.76f:ranged?-.115f:.29f;
            if(beat.Pawn) StartCoroutine(PawnCallout(piece));
            Cue(beat,style,color,wind+cast);
            for(float t=0;t<1;t+=MotionDelta/wind)
            {
                float u=Ease(t);
                piece.position=a-dir*(u*(beat.Pawn?.15f:.07f))+Vector3.up*(.055f*u);
                piece.rotation=Lean(dir,-u*(beat.Pawn?18:9));
                yield return null;
            }
            if(jump)
            {
                yield return Travel(piece,beat.from,beat.to,beat.actor.Piece,true);
                a=Ground(beat.to);
            }
            else
            {
                Release(beat,style,color,cast);
                var back=piece.position;
                var tilt=piece.rotation;
                float height=beat.Pawn?.25f:style==Effect.Lance?.64f:ranged?.06f:.12f;
                for(float t=0;t<1;t+=MotionDelta/cast)
                {
                    float u=ranged?Out(t):Ease(t);
                    piece.position=Vector3.Lerp(back,a+dir*thrust,u)+Vector3.up*height*Arch(t);
                    piece.rotation=Quaternion.Slerp(tilt,Lean(dir,beat.Pawn?27:ranged?-6:14),u);
                    yield return null;
                }
            }
            var tip=jump?a:a+dir*thrust;
            piece.position=tip;
            Impact(beat,style,color);
            if(beat.Pawn && shown!=null && selectedUnit==beat.actor && faces.Count==1)
                faces[0].State(battle.Skills[slots[0]],false,false,false,true,true);
            if(beat.Pawn) Message="龙牙兵自动出击   /   "+Cell(beat.from)+"  →  "+Cell(beat.aim);
            foreach(var change in beat.changes) ApplyHit(change,beat,color);
            float hold=beat.Pawn?.072f:.035f;
            yield return Pause(hold);
            var angle=piece.rotation;
            float recover=beat.Pawn?.255f:.205f;
            for(float t=0;t<1;t+=MotionDelta/recover)
            {
                float u=Out(t);
                piece.position=Vector3.Lerp(tip,a,u)+Vector3.up*Arch(t)*(beat.Pawn?.15f:.04f);
                piece.rotation=Quaternion.Slerp(angle,Quaternion.identity,u)*Lean(dir,-4*Arch(t));
                yield return null;
            }
            piece.rotation=Quaternion.identity;
            piece.position=a;
            if(beat.Pawn) Ring(a,Gilt,.96f);
            if(beat.card!=null && CouncilCards.Transforms(CouncilCards.Print(beat.card)) && beat.kind!=Kind.ComboFinish)
            {
                Shift(a,!beat.cannon);
                yield return Pause(.135f);
            }
            if(beat.Pawn) yield return Pause(.09f);
        }

        void ApplyHit(Change hit,Beat beat,Color color)
        {
            var u=hit.unit;
            var tr=pieces[u];
            int loss=hit.start.hp-hit.end.hp+(hit.start.bars-hit.end.bars)*u.MaxHealth;
            int shield=hit.end.shield-hit.start.shield;
            var badge=badges[u];
            if(loss!=0)
            {
                badge.hp=hit.end.hp;
                badge.label.text=u.DisplayName+"  "+badge.hp;
                badge.bar.sizeDelta=new Vector2(138f*badge.hp/u.MaxHealth,4);
                badges[u]=badge;
                if(battle.IsBridgeBattle && u.Id==TacticalBattleState.GuardId)
                {
                    guardLife.text=$"{badge.hp} / {u.MaxHealth}";
                    guardMeter.sizeDelta=new Vector2(115f*badge.hp/u.MaxHealth,5);
                }
            }
            if(loss!=0 || shield!=0)
            {
                string value=loss==0?"":loss>0?"−"+loss:"+"+(-loss);
                if(shield!=0) value+=(loss!=0?"  ":"")+"盾 "+(shield>0?"+":"−")+Mathf.Abs(shield);
                StartCoroutine(FloatNumber(tr,value,loss>0?Coral:Aqua));
            }
            if(shield>0) Ward(Ground(hit.end.cell),Aqua);
            if(loss<0) Seal(Ground(hit.end.cell),CardSurface.Mint,1.28f,.52f);
            if(beat.actor!=u && (loss>0 || shield<0 || !hit.start.cell.Equals(hit.end.cell)))
            {
                Flash(Chest(hit.start.cell),color,beat.Pawn?1.75f:1.22f,.32f);
                StartCoroutine(React(tr,hit,Ground(beat.to),beat.Pawn));
            }
        }

        IEnumerator React(Transform piece,Change hit,Vector3 source,bool heavy)
        {
            var a=Ground(hit.start.cell);
            var b=Ground(hit.end.cell);
            var dir=(a-source).normalized;
            bool pushed=!hit.start.cell.Equals(hit.end.cell);
            for(float t=0;t<1;t+=MotionDelta/.215f)
            {
                float k=Mathf.Sin(Mathf.PI*Out(t));
                piece.position=Vector3.Lerp(a,b,Out(t))+dir*k*(pushed?.045f:heavy?.23f:.13f)
                    +Vector3.up*Arch(t)*(pushed?.26f:.07f);
                piece.rotation=Lean(dir,k*(heavy?23:14));
                yield return null;
            }
            piece.position=b;
            piece.rotation=Quaternion.identity;
            if(hit.end.hp==0) piece.gameObject.SetActive(false);
        }

        void AtBoardPoint(RectTransform rect,Vector3 point,Vector2 offset)
        {
            var viewport=battleCamera.WorldToViewportPoint(point);
            var bounds=((RectTransform)battleRoot.transform).rect;
            rect.anchorMin=rect.anchorMax=Vector2.zero;
            rect.anchoredPosition=new Vector2(
                Mathf.Clamp(viewport.x*bounds.width+offset.x,80,bounds.width-455),
                Mathf.Clamp(viewport.y*bounds.height+offset.y,226,bounds.height-104));
        }

        IEnumerator PawnCallout(Transform pawn)
        {
            var panel=Panel(battleRoot.transform,"PawnResponse",Vector2.one*.5f,0,0,142,34,Navy);
            CardSurface.Depth(panel,Gilt,3);
            var label=Caption(panel,"龙牙兵  ·  自动普攻",14,0,0,142,34,IvoryRelief.Letter);
            label.alignment=TextAnchor.MiddleCenter;
            label.fontStyle=FontStyle.Bold;
            var fade=panel.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts=false;
            Vector3 point=pawn.position;
            for(float t=0;t<1;t+=MotionDelta/.67f)
            {
                AtBoardPoint(panel,point,new Vector2(0,-59+10*Out(t)));
                fade.alpha=Mathf.Min(1,Mathf.Min(t*10,(1-t)*5));
                panel.localScale=Vector3.one*(.86f+.14f*Out(Mathf.Min(1,t*5)));
                yield return null;
            }
            Destroy(panel.gameObject);
        }
    }
}
