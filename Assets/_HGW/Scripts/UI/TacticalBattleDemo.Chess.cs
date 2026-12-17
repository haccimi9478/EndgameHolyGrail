using System.Collections;
using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        enum Field { Range, Target, Move, Threat, Selected }
        readonly Material[] fieldMaterials=new Material[5];
        readonly List<GameObject> lights=new List<GameObject>();
        int lightCount;

        void ClearLights()
        {
            for (int i=0;i<lightCount;i++) lights[i].SetActive(false);
            lightCount=0;
        }

        void LightCell(GridPosition cell,Field mode)
        {
            if (lightCount==lights.Count)
            {
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name="BoardLight";
                var hit=quad.GetComponent<Collider>();
                hit.enabled=false;
                Destroy(hit);
                quad.transform.SetParent(arenaRoot.transform,false);
                quad.transform.localRotation=Quaternion.Euler(90,0,0);
                quad.transform.localScale=Vector3.one*1.18f;
                var renderer=quad.GetComponent<Renderer>();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                lights.Add(quad);
            }
            var q=lights[lightCount++];
            q.transform.position=Ground(cell)+Vector3.up*(.053f+.002f*(int)mode);
            q.GetComponent<Renderer>().sharedMaterial=fieldMaterials[(int)mode];
            q.SetActive(true);
        }

        Material white, black, echoInk;
        RawImage echo, portrait;
        Text portraitName;
        BattleUnitState inspected;
        readonly Dictionary<Transform,float> headroom = new Dictionary<Transform,float>();
        readonly List<GridPosition> hits = new List<GridPosition>();
        GridPosition? pointed;
        int baseBorders;
        string aimText;
        float echoStart;

        static string RoleName(BattleUnitState unit) => unit.Piece switch
        {
            ChessPiece.King=>"国王", ChessPiece.Queen=>"王后", ChessPiece.Rook=>"车",
            ChessPiece.Knight=>"马", ChessPiece.Bishop=>"象", _=>"兵"
        };

        static string Rule(BattleUnitState u) => u.Piece switch
        {
            ChessPiece.King=>"八方向 1 格",
            ChessPiece.Queen=>"横、竖、斜线最多 2 格",
            ChessPiece.Rook=>$"横竖直走最多 {u.MoveDistance} 格",
            ChessPiece.Bishop=>$"斜线最多 {u.MoveDistance} 格",
            ChessPiece.Knight=>"跳日字，可越子",
            _=>"上下左右 1 格"
        };

        void InitChess(Transform root,Transform side)
        {
            var glow=Resources.Load<Shader>("Chess/LightField");
            for (int i=0;i<fieldMaterials.Length;i++)
            {
                fieldMaterials[i]=new Material(glow);
                fieldMaterials[i].SetFloat("_Mode",i);
            }
            var shader=Resources.Load<Shader>("Chess/Porcelain");
            white=new Material(shader);
            black=new Material(shader);
            black.SetColor("_Light",new Color32(66,72,87,255));
            black.SetColor("_Shade",new Color32(18,19,29,255));
            black.SetColor("_Edge",new Color32(7,8,13,255));
            borderMaterial=new Material(Shader.Find("Sprites/Default"));
            echoInk=new Material(Resources.Load<Shader>("Chess/Echo"));
            inspected=null;
            pointed=null;
            echo=CreateRect("PieceEcho",root,new Vector2(260,340)).gameObject.AddComponent<RawImage>();
            echo.material=echoInk;
            echo.raycastTarget=false;
            echo.enabled=false;
            echo.transform.SetAsFirstSibling();
            portrait=CreateRect("Portrait",side,new Vector2(101,100)).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget=false;
            Anchor(portrait.rectTransform,Vector2.up,Vector2.up,new Vector2(8,-8));
            portraitName=Caption(side,"",23,122,13,224,42,TextColor);
            portraitName.fontStyle=FontStyle.Bold;
        }

        void DisposeChess()
        {
            foreach (var mat in fieldMaterials) if (mat) Destroy(mat);
            lights.Clear();
            lightCount=0;
            if (echoInk) Destroy(echoInk);
            if (white) Destroy(white);
            if (black) Destroy(black);
            headroom.Clear();
            inspected=null;
        }

        float MakePiece(BattleUnitState unit,Transform root)
        {
            var kind=unit.Piece==ChessPiece.None ? ChessPiece.Pawn : unit.Piece;
            var model=Instantiate(Resources.Load<GameObject>("Chess/"+kind),root,false);
            bool ally=unit.Team==BattleTeam.Ally;
            model.name=(ally?"White":"Black")+kind;
            model.transform.localRotation=Quaternion.Euler(0,kind==ChessPiece.Knight && !ally ? 180 : 0,0);
            model.transform.localScale*=kind switch
            {
                ChessPiece.King=>.77f, ChessPiece.Queen=>.79f, ChessPiece.Pawn=>.86f, _=>.88f
            };
            var rend=model.GetComponentInChildren<Renderer>();
            var slots=rend.sharedMaterials;
            for (int i=0;i<slots.Length;i++) slots[i]=i==0 ? (ally?white:black) : (ally?black:white);
            rend.sharedMaterials=slots;
            model.transform.position+=Vector3.up*(root.position.y+.055f-rend.bounds.min.y);
            return rend.bounds.size.y+.055f;
        }

        // Portraits use the summon illustrations and a two-cell transparent atlas.
        void Art(BattleUnitState u, out Texture2D texture, out Rect uv, out Rect face, out bool paper)
        {
            paper=false;
            uv=new Rect(0,0,1,1);
            face=new Rect(.24f,.48f,.52f,.52f);
            string path;
            switch(u.Id)
            {
                case "master":
                    path="Chess/Regents";
                    uv=new Rect(0,0,.5f,1);
                    face=new Rect(.092f,.60f,.26f,.39f);
                    break;
                case "servant" when battle.Council:
                    path="AtlasUI/CouncilPortrait";
                    face=new Rect(.14f,.54f,.61f,.41f);
                    paper=true;
                    break;
                case "servant":
                    path="AtlasUI/Spells";
                    uv=face=new Rect(.669f,.003f,.328f,.49f);
                    paper=true;
                    break;
                case "mordred": case "mordred_ally": path="AtlasUI/Thorn"; break;
                case string _ when u.Team==BattleTeam.Enemy && u.Piece==ChessPiece.Bishop:
                    path="HGWArt/char_standee_enemy_ranged"; break;
                case string id when id.StartsWith("dragon_",System.StringComparison.Ordinal):
                    path="AtlasUI/Formation";
                    uv=face=SkillFace.FormationUV(u.Piece switch {
                        ChessPiece.Rook=>2, ChessPiece.Bishop=>4, ChessPiece.Knight=>6, _=>8
                    });
                    paper=true;
                    break;
                default:
                    path="Chess/Regents";
                    uv=new Rect(1,0,-.5f,1);
                    face=new Rect(.906f,.61f,-.25f,.375f);
                    break;
            }
            texture=Resources.Load<Texture2D>(path);
        }

        void FocusPortrait(BattleUnitState u)
        {
            if (u==null) return;
            Art(u,out var tex,out _,out var face,out _);
            portrait.texture=tex;
            portrait.uvRect=face;
            portraitName.text=RoleName(u)+"  /  "+u.DisplayName;
        }

        void Reveal(BattleUnitState u)
        {
            inspected=u;
            if (u==null) {echo.enabled=false; return;}
            Art(u,out var tex,out var uv,out _,out bool paper);
            echo.texture=tex;
            echoInk.SetVector("_Crop",new Vector4(uv.x,uv.y,uv.width,uv.height));
            echoInk.SetFloat("_Key",paper ? 1 : 0);
            float aspect=tex.width*Mathf.Abs(uv.width)/(tex.height*uv.height);
            echo.rectTransform.sizeDelta=new Vector2(234,234/aspect);
            echo.enabled=true;
            echoStart=Time.unscaledTime;
            FocusPortrait(u);
            PlaceEcho();
        }

        void PlaceEcho()
        {
            if (!echo || !echo.enabled || inspected==null) return;
            float t=Time.unscaledTime-echoStart;
            if (t>2.6f || !inspected.IsAlive || modal) { echo.enabled=false; return; }
            var side=inspected.Team==BattleTeam.Ally ? -1 : 1;
            var canvasRect=((RectTransform)battleRoot.transform).rect;
            float x=side<0 ? -canvasRect.width*.5f+124 : canvasRect.width*.5f-505;
            echo.rectTransform.anchoredPosition=new Vector2(x,45+Mathf.SmoothStep(0,30,Mathf.Clamp01(t*3)));
            var c=inspected.Team==BattleTeam.Ally ? new Color(.43f,1,1) : new Color(1,.43f,.4f);
            c.a=.84f*Mathf.Clamp01(.27f+t*6)*Mathf.Clamp01((2.6f-t)*1.8f);
            echo.color=c;
        }

        void AimAt(GridPosition? location)
        {
            if (selectedSkillIndex<0 || pointed.Equals(location)) return;
            pointed=location;
            while (visibleBorders>baseBorders) borders[--visibleBorders].enabled=false;
            selectedText.text=aimText;
            if (!location.HasValue || !battle.CanUseSkill(selectedSkillIndex,location.Value,out _)) return;
            var aim=location.Value;
            battle.SkillFootprint(selectedSkillIndex,aim,hits,out var landing);
            var card=battle.Skills[selectedSkillIndex].Definition;
            string result=card.ShieldAmount>0 ? $"护盾 +{card.ShieldAmount}" :
                card.MoveDistance>0 ? "位移，不消耗普通移动" :
                hits.Count>0 ? $"命中 {hits.Count} 枚" : "确认释放";
            int damage=battle.BaseSkillDamage(selectedSkillIndex);
            if (damage>0) result+=$"   基础伤害 {damage}";
            bool friendly=false;
            foreach (var cell in hits)
            {
                bool ally=FindUnit(cell)?.Team==BattleTeam.Ally;
                friendly|=ally && card.ShieldAmount==0;
                Border(cell,ally?(card.ShieldAmount>0?Aqua:Coral):Color.white);
            }
            if (landing.HasValue)
            {
                Border(landing.Value,Aqua);
                result+="\n落点 "+Cell(landing.Value);
            }
            if (card.ShieldAmount>0) result+=$"   共 {hits.Count} 枚";
            if (hits.Count==0 && !landing.HasValue) Border(aim,Color.white);
            selectedText.text=card.DisplayName+"    /    "+Cell(aim)+"\n"+result+
                (friendly?"\n注意，会命中己方棋子！":"")+"\n\n单击确认    ·    Esc 取消";
        }

    }
}
