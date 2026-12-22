using System.Collections;
using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using Kind=HGW.Tactical.TacticalBattleState.ActionKind;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        enum Glyph { Wave, Star, Cut, Trail, Lightning, Beam, Circle, Shield, Gather }
        enum Effect
        {
            Pawn, Slice, Arrow, Lance, Missile, Rain, Field, Shield, Bash, Vault, SpellStep,
            Leap, Orb, Thunder, Gate, Storm, Charge, Quake, Beam, Hammer, Shot, Excalibur,
            Burst, Heal, Ward, Cross
        }

        static Effect Style(Beat beat)
        {
            if(beat.kind==Kind.Beam) return Effect.Beam;
            if(beat.kind==Kind.Burst) return Effect.Storm;
            if(beat.kind==Kind.Heal) return Effect.Heal;
            if(beat.kind==Kind.Ward) return Effect.Ward;
            if(beat.kind==Kind.Counter) return Effect.Cross;
            if(beat.kind==Kind.Strike)
            {
                if(beat.Pawn) return Effect.Pawn;
                if(beat.actor.Id=="servant" && beat.cannon) return Effect.Shot;
                if(beat.actor.Piece==ChessPiece.Knight) return Effect.Lance;
                if(ChessRules.Distance(beat.from,beat.aim)>1)
                    return beat.actor.Piece==ChessPiece.Queen ? Effect.Cross : Effect.Arrow;
                return Effect.Slice;
            }
            return beat.card.Id switch {
                "hex_gale"=>Effect.Arrow, "hex_edge"=>Effect.Thunder,
                "hex_heart"=>Effect.Shield, "hex_thorn"=>Effect.Shot,
                "master_missile"=>Effect.Missile, "master_field"=>Effect.Field,
                "rook_arrow"=>Effect.Arrow, "rook_rain"=>Effect.Rain,
                "bishop_guard"=>Effect.Shield, "bishop_bash"=>Effect.Bash,
                "knight_leap"=>Effect.Vault, "knight_lance"=>Effect.Lance,
                "servant_burst"=>Effect.Burst, "servant_step"=>Effect.SpellStep,
                "servant_guard"=>Effect.Ward, "saber_excalibur"=>Effect.Excalibur,
                "council_1"=>Effect.Leap, "council_2"=>Effect.Orb,
                "council_3"=>Effect.Thunder, "council_4"=>Effect.Gate,
                "council_5"=>Effect.Storm, "council_6"=>Effect.Charge,
                "council_8"=>Effect.Quake, "council_9"=>Effect.Hammer,
                "council_10"=>Effect.Shot, "council_11"=>Effect.Beam,
                "council_13"=>beat.cannon?Effect.Shot:Effect.Thunder,
                _=>Effect.Slice
            };
        }

        static bool IsRanged(Effect s) => s is Effect.Arrow or Effect.Shot or Effect.Missile
            or Effect.Rain or Effect.Field or Effect.Shield or Effect.Ward or Effect.Heal
            or Effect.Gate or Effect.Orb or Effect.Storm or Effect.Charge or Effect.Beam or Effect.Excalibur;

        static readonly Color Violet=new Color(.72f,.36f,1);
        static readonly Color Ice=new Color(.18f,.76f,1);
        static Color Hue(Effect s,Beat beat)
        {
            if(beat.actor.Team==BattleTeam.Enemy) return Coral;
            return s switch {
                Effect.Missile or Effect.Arrow=>Violet,
                Effect.Pawn or Effect.Rain or Effect.Lance or Effect.Excalibur or Effect.Quake
                    or Effect.Hammer or Effect.Bash=>Gilt,
                Effect.Field or Effect.Shield or Effect.Ward or Effect.Vault or Effect.SpellStep=>Aqua,
                Effect.Burst or Effect.Slice or Effect.Cross=>Color.white,
                _=>Ice
            };
        }

        Material lightMaterial;
        readonly Stack<MeshRenderer> pool=new();
        MaterialPropertyBlock properties;
        static readonly int tintId=Shader.PropertyToID("_Tint"),timeId=Shader.PropertyToID("_Phase"),
            shapeId=Shader.PropertyToID("_Shape");

        void InitMotion()
        {
            properties=new MaterialPropertyBlock();
            lightMaterial=new Material(Resources.Load<Shader>("Chess/CombatLight"));
            for(int i=0;i<16;i++) pool.Push(NewLight());
        }

        MeshRenderer NewLight()
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name="CombatLight";
            go.transform.SetParent(arenaRoot.transform,false);
            var hit=go.GetComponent<Collider>();
            hit.enabled=false;
            Destroy(hit);
            var r=go.GetComponent<MeshRenderer>();
            r.sharedMaterial=lightMaterial;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.enabled=false;
            return r;
        }

        void DisposeMotion()
        {
            Destroy(lightMaterial);
            pool.Clear();
            sequence.Clear();
            spare.Clear();
        }

        IEnumerator Draw(Glyph shape,Vector3 p,Quaternion rot,Vector3 size,Color color,
            float seconds,float delay,float growth,float rise)
        {
            if(delay>0) yield return Pause(delay);
            var r=pool.Count>0?pool.Pop():NewLight();
            var tr=r.transform;
            tr.SetPositionAndRotation(p,rot);
            r.enabled=true;
            for(float t=0;t<1;t+=MotionDelta/seconds)
            {
                tr.localScale=size*(1-growth*(1-Out(t)));
                if(rise!=0) tr.position=p+Vector3.up*(rise*Out(t));
                properties.SetFloat(timeId,t);
                properties.SetFloat(shapeId,(float)shape);
                properties.SetColor(tintId,color);
                r.SetPropertyBlock(properties);
                yield return null;
            }
            r.enabled=false;
            pool.Push(r);
        }

        void Emblem(Glyph shape,Vector3 p,Quaternion rot,Color c,float diameter,float seconds,
            float delay=0,float growth=0,float rise=0)
        {
            StartCoroutine(Draw(shape,p,rot,new Vector3(diameter,diameter,1),c,seconds,delay,growth,rise));
        }

        static readonly Quaternion Flat=Quaternion.Euler(90,0,0);
        Quaternion Facing(float angle=0) => battleCamera.transform.rotation*Quaternion.Euler(0,0,angle);
        void Ring(Vector3 p,Color c,float diameter,float delay=0) =>
            Emblem(Glyph.Wave,p+Vector3.up*.089f,Flat,c,diameter,.37f,delay);
        void Flash(Vector3 p,Color c,float diameter,float seconds,float delay=0) =>
            Emblem(Glyph.Star,p,Facing(21),c,diameter,seconds,delay);
        void Seal(Vector3 p,Color c,float diameter,float seconds) =>
            Emblem(Glyph.Circle,p+Vector3.up*.08f,Flat,c,diameter,seconds,0,.55f);
        void Ward(Vector3 p,Color c)
        {
            Emblem(Glyph.Shield,p+Vector3.up*.24f-battleCamera.transform.forward*.32f,
                Facing(),c,1.29f,.64f,0,.7f,.34f);
            Ring(p,c,1.46f);
        }

        // The strip follows the actual world-space endpoints and faces the orbit camera.
        void Ray(Vector3 a,Vector3 b,Color c,float width,float duration,
            Glyph type=Glyph.Trail,float delay=0)
        {
            var dir=b-a;
            if(dir.sqrMagnitude<.001f) return;
            var up=Vector3.Cross(battleCamera.transform.forward,dir);
            if(up.sqrMagnitude<.0001f) up=battleCamera.transform.up;
            var rot=Quaternion.LookRotation(Vector3.Cross(dir,up),up);
            StartCoroutine(Draw(type,(a+b)*.5f,rot,new Vector3(dir.magnitude,width,1),c,duration,delay,0,0));
        }

        void Slash(Vector3 target,Color c,float angle,float delay=0)
        {
            Emblem(Glyph.Cut,target-battleCamera.transform.forward*.35f,Facing(angle),c,1.94f,.32f,delay);
        }

        void Shift(Vector3 point,bool cannon)
        {
            var c=cannon?Ice:Gilt;
            Seal(point,c,1.52f,.5f);
            for(int i=0;i<3;i++)
                Emblem(Glyph.Wave,point+Vector3.up*.16f,Flat,c,1.2f-i*.14f,.35f,.044f*i,0,.65f);
        }

        void Cue(Beat beat,Effect s,Color c,float duration)
        {
            var a=Ground(beat.from);
            if(beat.Pawn)
            {
                Seal(a,c,1.35f,.56f);
                Emblem(Glyph.Gather,Chest(beat.from),Facing(),c,1.5f,duration);
            }
            else if(s==Effect.Hammer || s==Effect.Bash) Ward(a,c);
            else if(IsRanged(s) || beat.card!=null)
            {
                Emblem(Glyph.Gather,a+Vector3.up*.86f,Facing(),c,1.62f,duration*.84f);
                if(beat.card!=null) Seal(a,c,1.3f,duration+.23f);
            }
            if(s==Effect.SpellStep || s==Effect.Vault)
            {
                Seal(Ground(beat.to),c,1.48f,.72f);
                if(s==Effect.SpellStep) Shift(a,true);
            }
            if(s==Effect.Rain) Seal(Ground(beat.aim),c,1.74f,.65f);
            if(beat.kind==Kind.ComboStart) Seal(Ground(beat.aim),Gilt,1.84f,.75f);
        }

        Vector3 LineEnd(GridPosition origin,GridPosition aim)
        {
            int dx=System.Math.Sign(aim.X-origin.X),dy=System.Math.Sign(aim.Y-origin.Y);
            var end=origin;
            for(int i=1;i<TacticalBattleState.BoardSize;i++)
            {
                var p=new GridPosition(origin.X+i*dx,origin.Y+i*dy);
                if(!battle.IsInsideBoard(p) || battle.IsCover(p)) break;
                end=p;
            }
            return Chest(end);
        }

        void Release(Beat beat,Effect s,Color c,float seconds)
        {
            var a=Chest(beat.from);
            var b=Chest(beat.aim);
            var dir=(b-a).normalized;
            var side=Vector3.Cross(dir,Vector3.up)*.16f;
            float angle=Vector3.Dot(dir,battleCamera.transform.right)<0?157:24;
            switch(s)
            {
                case Effect.Missile:
                case Effect.Orb:
                    StartCoroutine(Projectile(a,b,c,seconds,s==Effect.Orb));
                    break;
                case Effect.Rain:
                    foreach(var offset in new[]{Vector3.zero,Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
                    {
                        var p=b+offset;
                        if(Mathf.Abs(p.x)>3.51f || Mathf.Abs(p.z)>3.51f) continue;
                        for(int i=-1;i<=1;i++)
                        {
                            var hit=p+new Vector3(.22f*i,-.45f,.14f*i);
                            Ray(hit+new Vector3(-1.25f,2.8f,.76f),hit,c,.34f,.34f,Glyph.Trail,.05f*(i+1));
                        }
                    }
                    break;
                case Effect.Arrow:
                    Ray(a,b+dir*.17f,c,.4f,seconds);
                    Ray(a+side,b,c,.18f,seconds);
                    Ray(a-side,b,c,.18f,seconds);
                    break;
                case Effect.Shot:
                    Flash(a+dir*.35f,c,1.05f,.23f);
                    Ray(a,b,c,.64f,seconds,Glyph.Beam);
                    Ray(a,b,Color.white,.22f,seconds,Glyph.Trail);
                    break;
                case Effect.Lance:
                    Ray(a,b+dir*.22f,c,.55f,seconds);
                    Ray(a+side,b,c,.26f,seconds);
                    break;
                case Effect.Storm:
                    foreach(var hit in beat.changes)
                        Ray(a,Chest(hit.start.cell),c,.57f,.36f,Glyph.Lightning);
                    break;
                case Effect.Beam:
                case Effect.Excalibur:
                    var end=beat.actor.Id=="servant" && s==Effect.Beam?LineEnd(beat.from,beat.aim):b;
                    Ray(a,end,c,1.04f,.48f,Glyph.Beam);
                    Ray(a+side,end+side,c,.48f,.49f,Glyph.Lightning);
                    Ray(a-side,end-side,c,.48f,.49f,Glyph.Lightning);
                    if(s==Effect.Excalibur) Ray(b+Vector3.up*2.8f,b,c,1.18f,.42f,Glyph.Beam);
                    break;
                case Effect.Quake:
                    Ray(a,LineEnd(beat.from,beat.aim),c,1.3f,.45f,Glyph.Lightning);
                    break;
                case Effect.Thunder:
                case Effect.Hammer:
                    Ray(b+Vector3.up*2.75f,b,c,.88f,.4f,Glyph.Lightning);
                    if(s==Effect.Hammer) Slash(b,c,angle);
                    break;
                case Effect.Field:
                    Seal(Ground(beat.aim),c,3.48f,.83f);
                    break;
                case Effect.Charge:
                    Emblem(Glyph.Gather,a,Facing(),c,2.45f,.48f);
                    break;
                case Effect.Ward:
                case Effect.Shield:
                    Ray(a,b,c,.48f,seconds);
                    if(s==Effect.Ward) Seal(Ground(beat.aim),c,1.77f,.65f);
                    break;
                case Effect.Gate:
                    Ray(a,b,c,.32f,seconds,Glyph.Lightning);
                    break;
                case Effect.Bash:
                    Emblem(Glyph.Shield,Vector3.Lerp(a,b,.6f),Facing(),c,1.6f,.34f,0,.6f);
                    break;
                case Effect.Burst:
                case Effect.Cross:
                    Slash(b,c,-angle,.065f);
                    Slash(b,c,angle);
                    break;
                case Effect.Pawn:
                    Slash(b,c,angle,.082f);
                    break;
                case Effect.Slice:
                    Slash(b,c,angle,.03f);
                    break;
            }
        }

        IEnumerator Projectile(Vector3 a,Vector3 b,Color c,float duration,bool electric)
        {
            var prev=a;
            var side=Vector3.Cross((b-a).normalized,Vector3.up);
            for(int i=1;i<=8;i++)
            {
                float t=i/8f;
                var p=Vector3.Lerp(a,b,t)+Arch(t)*(electric?Vector3.up*.14f:Vector3.up*.92f+side*.39f);
                Ray(prev,p,c,.46f,.14f,electric?Glyph.Lightning:Glyph.Beam,duration*(i-1)/8f);
                prev=p;
            }
            var r=pool.Count>0?pool.Pop():NewLight();
            r.enabled=true;
            r.transform.rotation=Facing(30);
            r.transform.localScale=Vector3.one*(electric?1.46f:1.12f);
            properties.SetFloat(shapeId,(float)Glyph.Star);
            properties.SetFloat(timeId,.12f);
            properties.SetColor(tintId,c);
            r.SetPropertyBlock(properties);
            for(float t=0;t<1;t+=MotionDelta/duration)
            {
                r.transform.position=Vector3.Lerp(a,b,t)+Arch(t)*(electric?Vector3.up*.14f:Vector3.up*.92f+side*.39f);
                yield return null;
            }
            r.enabled=false;
            pool.Push(r);
        }

        void Impact(Beat beat,Effect s,Color c)
        {
            var point=Ground(beat.aim);
            switch(s)
            {
                case Effect.Gate:
                    for(int i=0;i<3;i++)
                        Emblem(Glyph.Shield,point+Vector3.up*.15f,Flat,c,1.48f,.55f,i*.042f,.5f,.35f*i);
                    break;
                case Effect.Hammer:
                    Ward(Ground(beat.to),Gilt);
                    Ring(point,c,1.8f);
                    break;
                case Effect.Leap:
                    Ring(Ground(beat.to),c,2.4f);
                    Ray(Chest(beat.to),Chest(beat.aim),c,.6f,.32f,Glyph.Lightning);
                    break;
                case Effect.Vault:
                case Effect.SpellStep:
                    Ring(point,c,1.87f);
                    break;
                case Effect.Shield: case Effect.Ward: case Effect.Heal: case Effect.Field: break;
                case Effect.Orb: case Effect.Storm: case Effect.Burst:
                    Ring(point,c,3.05f);
                    Ring(point,Color.white,2.45f,.07f);
                    break;
                case Effect.Quake: case Effect.Beam:
                    foreach(var hit in beat.changes) Ring(Ground(hit.start.cell),c,1.8f);
                    break;
                case Effect.Charge:
                    Shift(point,true);
                    break;
                default:
                    Ring(point,c,s==Effect.Pawn?1.7f:1.33f);
                    break;
            }
            if(beat.Pawn || s is Effect.Bash or Effect.Lance or Effect.Thunder)
            {
                var center=Chest(beat.aim);
                for(int i=0;i<7;i++)
                {
                    float q=i*2.4f;
                    var v=new Vector3(Mathf.Cos(q),.25f+.55f*(i%2),Mathf.Sin(q));
                    Ray(center,center+v*(.53f+.17f*(i%3)),c,.17f,.24f);
                }
            }
            if(beat.cannon && battle.Overload && beat.actor.Id=="servant" && beat.changes.Count>0 &&
                (beat.kind==Kind.Strike || beat.card!=null && CouncilCards.Print(beat.card)>0))
                Emblem(Glyph.Gather,Chest(beat.to),Facing(),Ice,1.66f,.4f);
        }
    }
}
