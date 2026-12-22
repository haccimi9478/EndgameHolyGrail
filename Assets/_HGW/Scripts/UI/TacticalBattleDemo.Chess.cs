using System.Collections;
using System.Collections.Generic;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        enum Field { Range, Target, Move, Threat, Selected, Contact }
        readonly Material[] fieldMaterials=new Material[6];
        readonly List<GameObject> lights=new List<GameObject>();
        int lightCount;

        readonly List<BattleUnitState> forecastUnits=new();

        void ClearForecast()
        {
            foreach (var u in forecastUnits)
                if (badges.TryGetValue(u,out var badge) && badge.label)
                    badge.label.text=u.DisplayName+"  "+badge.hp;
            forecastUnits.Clear();
        }

        void ClearLights()
        {
            ClearForecast();
            ClearMotes();
            for (int i=0;i<lightCount;i++) lights[i].SetActive(false);
            lightCount=0;
        }

        static GameObject GroundQuad(Transform parent,string name)
        {
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name=name;
            var hit=quad.GetComponent<Collider>();
            hit.enabled=false;
            Destroy(hit);
            quad.transform.SetParent(parent,false);
            quad.transform.localRotation=Quaternion.Euler(90,0,0);
            quad.transform.localScale=Vector3.one*1.18f;
            var renderer=quad.GetComponent<Renderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return quad;
        }

        void LightCell(GridPosition cell,Field mode)
        {
            if (lightCount==lights.Count)
                lights.Add(GroundQuad(arenaRoot.transform,"BoardLight"));
            if (mode==Field.Target) AddMotes(Ground(cell));
            var q=lights[lightCount++];
            q.transform.position=Ground(cell)+Vector3.up*(.053f+.002f*(int)mode);
            q.GetComponent<Renderer>().sharedMaterial=fieldMaterials[(int)mode];
            q.SetActive(true);
        }

        Material white, black, echoInk, medallionInk;
        RawImage echo;
        InitiativeMedallion portrait;
        Texture2D pieceIcons;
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
            white.SetColor("_Shade",new Color32(105,112,135,255));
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
            pieceIcons=Resources.Load<Texture2D>("Chess/PieceIcons");
            medallionInk=new Material(Resources.Load<Shader>("Chess/Medallion"));
            portrait=CreateRect("Portrait",side,new Vector2(80,80)).gameObject.AddComponent<InitiativeMedallion>();
            portrait.material=medallionInk;
            portrait.raycastTarget=false;
            Anchor(portrait.rectTransform,Vector2.up,Vector2.up,new Vector2(24,-20));
            portraitName=Caption(side,"",21,114,19,213,33,IvoryRelief.Letter);
            portraitName.fontStyle=FontStyle.Bold;
        }

        void DisposeChess()
        {
            foreach (var mat in fieldMaterials) if (mat) Destroy(mat);
            DisposeMotes();
            forecastUnits.Clear();
            lights.Clear();
            lightCount=0;
            if (echoInk) Destroy(echoInk);
            if (medallionInk) Destroy(medallionInk);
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
            GroundQuad(root,"ContactShadow").GetComponent<Renderer>().sharedMaterial=fieldMaterials[(int)Field.Contact];
            return rend.bounds.size.y+.055f;
        }

        // The original illustrations remain exclusive to the inspection echo.
        void Art(BattleUnitState u, out Texture2D texture, out Rect uv, out bool paper)
        {
            paper=false;
            uv=new Rect(0,0,1,1);
            string path;
            switch(u.Id)
            {
                case "master":
                    path="Chess/Regents";
                    uv=new Rect(0,0,.5f,1);
                    break;
                case "servant" when battle.Council:
                    path="AtlasUI/CouncilPortrait";
                    paper=true;
                    break;
                case "servant":
                    path="AtlasUI/Spells";
                    uv=new Rect(.669f,.003f,.328f,.49f);
                    paper=true;
                    break;
                case "mordred": case "mordred_ally":
                    path="AtlasUI/Thorn";
                    break;
                case string _ when u.Team==BattleTeam.Enemy && u.Piece==ChessPiece.Bishop:
                    path="HGWArt/char_standee_enemy_ranged";
                    break;
                case string id when id.StartsWith("dragon_",System.StringComparison.Ordinal):
                    path="AtlasUI/Formation";
                    uv=SkillFace.FormationUV(u.Piece switch {
                        ChessPiece.Rook=>2, ChessPiece.Bishop=>4, ChessPiece.Knight=>6, _=>8
                    });
                    paper=true;
                    break;
                default:
                    path="Chess/Regents";
                    uv=new Rect(1,0,-.5f,1);
                    break;
            }
            texture=Resources.Load<Texture2D>(path);
        }

        void FocusPortrait(BattleUnitState u)
        {
            if (u==null) return;
            portrait.Bind(pieceIcons,u);
            portraitName.text=u.DisplayName+"   ·   "+Cell(u.Position);
            vitality.text=$"生命 {u.Health}/{u.MaxHealth}"+(u.Shield>0 ? $"   盾 {u.Shield}" : "");
            lifeBar.sizeDelta=new Vector2(185f*u.Health/u.MaxHealth,4);
            lifeBar.GetComponent<Image>().color=u.Team==BattleTeam.Ally ? IvoryRelief.Blue : IvoryRelief.Wine;
            if (u.Team==BattleTeam.Enemy)
                selectedText.text=$"{RoleName(u)}   {Rule(u)}   攻 {u.Attack}   速 {u.Speed}";
            else if (!battle.DeploymentComplete)
                selectedText.text=$"部署 A、B 列    {RoleName(u)}   速度 {u.Speed}";
            else
            {
                if (!battle.CanCommand(u))
                {
                    selectedText.text=$"{RoleName(u)}    速度 {u.Speed}    行动条 {battle.ActionGauge(u):P0}    等待行动";
                    return;
                }
                int bonus=battle.BonusMove(u);
                string move=u.HasMoved && bonus==0 ? "已移动" : bonus>0 ? $"移动 +{bonus}" : "可移动";
                string attack=u.HasAttacked?"已攻击":u.IsAutomatic?"自动警戒":"可攻击";
                selectedText.text=$"{RoleName(u)}   速 {u.Speed}   攻 {u.Attack}   距 {u.AttackRange}   {move}   {attack}";
            }
        }

        void Reveal(BattleUnitState u)
        {
            inspected=u;
            if (u==null) { ClearEcho(); return; }
            Art(u,out var tex,out var uv,out bool paper);
            echo.texture=tex;
            echoInk.SetVector("_Crop",new Vector4(uv.x,uv.y,uv.width,uv.height));
            echoInk.SetFloat("_Key",paper ? 1 : 0);
            float aspect=tex.width*Mathf.Abs(uv.width)/(tex.height*uv.height);
            echo.rectTransform.sizeDelta=new Vector2(234,234/aspect);
            echo.enabled=true;
            echoStart=Time.time;
            FocusPortrait(u);
            PlaceEcho();
        }

        void ClearEcho()
        {
            echo.enabled=false;
            inspected=null;
            FocusPortrait(selectedUnit ?? FindUnitById("servant") ?? FindUnitById("master"));
        }

        void PlaceEcho()
        {
            if (!echo || !echo.enabled || inspected==null) return;
            float t=Time.time-echoStart;
            if (t>2.6f || !inspected.IsAlive || modal) { ClearEcho(); return; }
            var side=inspected.Team==BattleTeam.Ally ? -1 : 1;
            var canvasRect=((RectTransform)battleRoot.transform).rect;
            float x=side*(canvasRect.width*.5f-(side<0?282:155));
            echo.rectTransform.anchoredPosition=new Vector2(x,45+Mathf.SmoothStep(0,30,Mathf.Clamp01(t*3)));
            var c=inspected.Team==BattleTeam.Ally ? FriendRing : FoeRing;
            c.a=.84f*Mathf.Clamp01(.27f+t*6)*Mathf.Clamp01((2.6f-t)*1.8f);
            echo.color=c;
        }

        void AimAt(GridPosition? location)
        {
            if (selectedSkillIndex<0 || pointed.Equals(location)) return;
            pointed=location;
            while (visibleBorders>baseBorders) borders[--visibleBorders].enabled=false;
            ClearForecast();
            aimLabel.text=aimText;
            if (!location.HasValue || !battle.CanUseSkill(selectedSkillIndex,location.Value,out _)) return;
            var aim=location.Value;
            battle.SkillFootprint(selectedSkillIndex,aim,hits,out var landing);
            var card=battle.Skills[selectedSkillIndex].Definition;
            string result=card.ShieldAmount>0 ? $"护盾 +{card.ShieldAmount}" :
                card.MoveDistance>0 ? "位移，不消耗普通移动" :
                hits.Count>0 ? $"命中 {hits.Count} 枚" : "确认释放";
            int loss=0,shield=0;
            bool friendly=false;
            foreach (var cell in hits)
            {
                var unit=FindUnit(cell);
                bool ally=unit?.Team==BattleTeam.Ally && card.Damage>0;
                friendly|=ally;
                Border(cell,ally ? new Color32(54,57,64,255) : FriendRing);
                if (unit==null || card.Damage<=0) continue;
                int hp=battle.PreviewHealthLoss(selectedSkillIndex,aim,unit,out int blocked);
                loss+=hp;
                shield+=blocked;
                if (!badges.TryGetValue(unit,out var badge)) continue;
                forecastUnits.Add(unit);
                badge.label.text=blocked>0 ? $"血 -{hp}  盾 -{blocked}" : $"生命 -{hp}";
            }
            if (card.Damage>0)
            {
                result=$"命中 {hits.Count} 枚   扣血 {loss}";
                if (shield>0) result+=$"   盾吸收 {shield}";
            }
            if (landing.HasValue)
            {
                Border(landing.Value,Silver);
                result+="\n落点 "+Cell(landing.Value);
            }
            if (card.ShieldAmount>0) result+=$"   共 {hits.Count} 枚";
            if (hits.Count==0 && !landing.HasValue) Border(aim,Color.white);
            aimLabel.text=card.DisplayName+"    /    "+Cell(aim)+"\n"+result+
                (friendly?"\n注意，会命中己方棋子！":"");
        }

    }
}
