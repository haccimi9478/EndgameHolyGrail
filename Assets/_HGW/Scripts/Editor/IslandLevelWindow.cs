using System;
using System.Collections.Generic;
using System.IO;
using HGW.Challenge;
using HGW.ChallengeUI;
using HGW.Tactical;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HGW.Editor
{
    public sealed class IslandLevelWindow : EditorWindow
    {
        const string PathName = "Assets/_HGW/Resources/" + IslandLevelBook.Resource + ".json";
        const string GridPath = "Assets/_HGW/Art/Locations/GrailMap/ExplorationGrid.json";
        [SerializeField] IslandLevelBook book;
        [SerializeField] string disk;
        [SerializeField] int selected, brush, watched;
        [SerializeField] bool council = true;
        ExplorationGrid grid;
        Texture2D atlas;
        Vector2 listScroll;
        string error, warning;
        TacticalBattleState preview;
        readonly List<TacticalBattleState.InitiativeSlot> queue = new();
        readonly Dictionary<int,TacticalBattleState.GuardIntent> orders = new();
        IslandLevel Level => book.levels[selected];
        static readonly string[] Roles = { "移动", "王", "后", "车", "马", "象", "兵", "掩体", "擦除" };
        static readonly Color Ink=new Color32(28,33,40,255), Panel=new Color32(39,46,55,255),
            Line=new Color32(74,84,96,255), Text=new Color32(239,238,229,255),
            Muted=new Color32(172,186,200,255), Gold=new Color32(244,202,124,255),
            Mint=new Color32(146,217,192,255), Coral=new Color32(253,155,130,255);
        GUIStyle label, field;

        [MenuItem("HGW/群岛关卡编辑器")]
        public static void Open()
        {
            var window = GetWindow<IslandLevelWindow>("群岛关卡");
            window.Show();
        }

        void OnEnable()
        {
            minSize = new Vector2(990,665);
            saveChangesMessage = "关卡草稿尚未保存。保存会应用到下次探索。";
            grid = JsonUtility.FromJson<ExplorationGrid>(AssetDatabase.LoadAssetAtPath<TextAsset>(GridPath).text);
            atlas = Resources.Load<Texture2D>("Chess/PieceIcons");
            wantsMouseMove=true;
            Undo.undoRedoPerformed += AfterUndo;
            if (book == null || book.levels == null || book.levels.Count == 0) Reload();
            else Rebuild();
        }

        void OnDisable() => Undo.undoRedoPerformed -= AfterUndo;

        void AfterUndo()
        {
            hasUnsavedChanges = true;
            Rebuild();
            Repaint();
        }

        static string Read() => File.Exists(PathName) ? File.ReadAllText(PathName) : "";
        void Reload()
        {
            Undo.ClearUndo(this);
            disk = Read();
            string why = null;
            book = File.Exists(PathName) ? IslandLevelBook.Parse(disk,grid,out why) : null;
            book ??= IslandLevelBook.Defaults();
            hasUnsavedChanges = false;
            selected = 0;
            Rebuild();
            if (why != null) EditorUtility.DisplayDialog("关卡读取失败",why+"。已载入默认关卡，原文件未改动。","知道了");
        }

        public override void SaveChanges()
        {
            Rebuild();
            if (error != null) { Notify(error); return; }
            if (disk != Read()) { Notify("关卡文件已在外部修改，请先重新载入"); return; }
            if (File.Exists(PathName) && IslandLevelBook.Parse(disk,grid,out _) == null &&
                !EditorUtility.DisplayDialog("替换损坏的关卡文件？","原文件无法读取。继续保存会替换它。","替换","取消")) return;
            string json = JsonUtility.ToJson(book,true) + "\n";
            File.WriteAllText(PathName,json,new System.Text.UTF8Encoding(false));
            disk=json;
            AssetDatabase.ImportAsset(PathName,ImportAssetOptions.ForceSynchronousImport);
            Undo.ClearUndo(this);
            base.SaveChanges();
            Notify("已保存，下次进入地图生效");
        }

        void Notify(string message) => ShowNotification(new GUIContent(message),2);
        void Change(string title, Action edit)
        {
            Undo.RegisterCompleteObjectUndo(this,title);
            edit();
            hasUnsavedChanges = true;
            Rebuild();
            Repaint();
        }

        void Rebuild()
        {
            selected = Mathf.Clamp(selected,0,book.levels.Count-1);
            watched = Mathf.Clamp(watched,0,Level.units.Count-1);
            error = book.Validate(grid);
            preview = null;
            warning = null;
            orders.Clear();
            queue.Clear();
            if (Level.CheckBoard()!=null) return;
            var run = new ChallengeRunState { ServantSummoned=true };
            run.Kit.Councillor = council;
            run.Kit.PrepareTrial(Level.stage);
            preview = SaberBattleFactory.Create(run,Level.CreateEvent());
            run.Kit.Apply(preview,run.EffectiveManaCap);
            preview.CompleteDeployment();
            preview.PreviewInitiative(queue,6);
            for (int i=0;i<preview.Enemies.Count;i++)
            {
                var order=preview.PreviewEnemy(preview.Enemies[i]);
                orders.Add(i,order);
                if (order?.Target==null) warning="部分敌人开局无法接近目标，请检查掩体或阻挡";
            }
        }

        void Select(int index)
        {
            GUI.FocusControl(null);
            selected=index;
            brush=watched=0;
            Rebuild();
            Repaint();
        }

        bool Free(int cell,int stage) => IslandLevelBook.CanPlace(grid,stage,cell) &&
            !book.levels.Exists(other=>other.cell==cell);

        void Duplicate()
        {
            int cell=-1;
            float best=float.MaxValue;
            for(int i=0;i<grid.cells.Length;i++)
            {
                if(!Free(i,Level.stage))continue;
                float distance=(grid.cells[i].Top-grid.cells[Level.cell].Top).sqrMagnitude;
                if(distance>=best)continue;
                cell=i; best=distance;
            }
            if(cell<0){Notify("本岛没有空余落点");return;}
            var copy=JsonUtility.FromJson<IslandLevel>(JsonUtility.ToJson(Level));
            copy.cell=cell;
            copy.id="Patrol_"+Guid.NewGuid().ToString("N");
            copy.title+=" · 副本";
            Change("复制遭遇",()=>{book.levels.Insert(selected+1,copy);selected++;});
            listScroll.y+=32;
            Select(selected);
        }

        void Trial()
        {
            if (SceneManager.GetActiveScene().path!="Assets/_HGW/Scenes/GameBoard.unity" ||
                !UnityEngine.Object.FindAnyObjectByType<IslandExploration>())
            { Notify("请先打开 GameBoard 场景"); return; }
            SessionState.SetString(IslandExploration.TrialKey,JsonUtility.ToJson(Level));
            SessionState.SetBool(IslandExploration.TrialKey+".Council",council);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void ClearTrialOnReturn()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if (state==PlayModeStateChange.EnteredEditMode)
                    SessionState.EraseString(IslandExploration.TrialKey);
            };
        }

        void Print(Rect rect,string text,int size,Color color,bool bold=false,bool center=false)
        {
            label.fontSize=size;
            label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=color;
            label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            GUI.Label(rect,text,label);
        }

        bool Button(Rect r,string title,bool active=false,bool enabled=true)
        {
            using var scope=new EditorGUI.DisabledScope(!enabled);
            bool hover=enabled && r.Contains(Event.current.mousePosition);
            EditorGUI.DrawRect(r,active?Gold:hover?Line:Panel);
            Print(r,title,13,!enabled?Line:active?Ink:Text,active,true);
            if(enabled)EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        void OnGUI()
        {
            label ??= new GUIStyle(EditorStyles.label) { clipping=TextClipping.Clip };
            field ??= new GUIStyle(EditorStyles.textArea) { fontSize=13, wordWrap=true, padding=new RectOffset(8,8,6,6) };
            var e=Event.current;
            if (e.type==EventType.MouseMove) Repaint();
            float w=position.width, h=position.height;
            EditorGUI.DrawRect(new Rect(0,0,w,h),Ink);
            EditorGUI.DrawRect(new Rect(0,0,w,52),Panel);
            Print(new Rect(18,8,155,34),"群岛关卡",19,Text,true);
            Print(new Rect(130,8,200,34),book.levels.Count+" 场遭遇   /   "+(hasUnsavedChanges?"未保存":File.Exists(PathName)?"已保存":"内置方案"),12,Gold);
            using var scope=new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
            if(Button(new Rect(w-506,10,82,32),"重新载入") &&
                (!hasUnsavedChanges || EditorUtility.DisplayDialog("重新载入","放弃当前未保存的改动？","载入","取消")))
            { Reload(); GUIUtility.ExitGUI(); }
            if(Button(new Rect(w-416,10,94,32),"恢复内置") && EditorUtility.DisplayDialog("恢复内置关卡","将草稿重置为原始 16 场。点击保存后才会生效。","恢复","取消"))
            { Change("恢复内置关卡",()=>{book=IslandLevelBook.Defaults();selected=0;}); GUIUtility.ExitGUI(); }
            int hero=EditorGUI.Popup(new Rect(w-309,17,101,20),council?0:1,new[]{"皮城议员","剑士"});
            if ((hero==0)!=council) { council=hero==0;Rebuild(); }
            if(Button(new Rect(w-200,10,84,32),"试战",false,preview!=null && !string.IsNullOrWhiteSpace(Level.title))) Trial();
            if(Button(new Rect(w-108,10,92,32),"保存关卡",true,error==null)) SaveChanges();
            DrawList(h);
            float side=Mathf.Floor(Mathf.Min(h-244,w-558,640)/8)*8;
            float left=204+(w-204-314-side)*.5f;
            DrawBoard(left,112,side);
            DrawInspector(w-310,h);
            EditorGUI.DrawRect(new Rect(0,h-31,w,31),Panel);
            Print(new Rect(14,h-30,w-28,28),error??warning??"校验通过    ·    试战使用当前草稿、初始卡组与 2 枚龙牙，结束后返回编辑器",12,error!=null?Coral:warning!=null?Gold:Mint);
        }

        void DrawList(float h)
        {
            EditorGUI.DrawRect(new Rect(0,52,204,h-83),new Color32(32,38,46,255));
            float height=book.levels.Count*32+9*33;
            listScroll=GUI.BeginScrollView(new Rect(0,57,204,h-142),listScroll,new Rect(0,0,185,height));
            float y=0;
            int previous=0;
            for(int i=0;i<book.levels.Count;i++)
            {
                var row=book.levels[i];
                if(previous!=row.stage)
                {
                    previous=row.stage;
                    Print(new Rect(15,y,170,32),$"{row.stage:00}    {IslandCampaign.Names[row.stage]}",12,Muted,true);
                    y+=33;
                }
                var r=new Rect(8,y,175,30);
                if(i==selected || r.Contains(Event.current.mousePosition))EditorGUI.DrawRect(r,i==selected?Line:Panel);
                if(i==selected)EditorGUI.DrawRect(new Rect(8,y,3,30),Gold);
                Print(new Rect(18,y,130,30),row.title,13,i==selected?Gold:Text);
                Print(new Rect(149,y,31,30),row.units.Count+" 枚",11,Muted);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))Select(i);
                y+=32;
            }
            GUI.EndScrollView();
            if(Button(new Rect(10,h-74,104,32),"复制为新关")){Duplicate(); GUIUtility.ExitGUI();}
            if(Button(new Rect(120,h-74,74,32),"移除",false,book.levels.FindAll(l=>l.stage==Level.stage).Count>1)
                && EditorUtility.DisplayDialog("移除遭遇",Level.title+" 将从草稿移除，可撤销。","移除","取消"))
            {
                Change("移除遭遇",()=>book.levels.RemoveAt(selected));
                Select(selected);
                GUIUtility.ExitGUI();
            }
        }

        static string Cell(GridPosition p) => $"{(char)('A'+p.X)}{p.Y+1}";

        void Icon(Rect r, ChessPiece piece, bool white)
        {
            if(atlas) GUI.DrawTextureWithTexCoords(r,atlas,new Rect(((int)piece-1)/6f,white?.5f:0,1f/6,.5f));
            else Print(r,Roles[(int)piece],18,white?Text:Ink,true,true);
        }

        void Paint(int x,int y,int tool)
        {
            if(x<2){ Notify("A、B 列为玩家部署区");return; }
            var p=new Vector2Int(x,y);
            int at=Level.units.FindIndex(u=>u.x==x && u.y==y);
            bool wall=Level.cover.Contains(p);
            if(tool==0)
            {
                if(at>=0){ watched=at;Repaint();return; }
                if(wall){Notify("先擦除掩体");return;}
                Change("移动棋子",()=>{Level.units[watched].x=x;Level.units[watched].y=y;});
                return;
            }
            if(at==0){Notify("主棋保留本岛机制，请用移动工具调整位置");return;}
            if(tool<7 && Level.stage==1){Notify("西岸教学仅有一枚黑车");return;}
            if(tool==8 && at<0 && !wall)return;
            Change("编辑棋盘",()=>{
                if(wall)Level.cover.Remove(p);
                if(at>0 && tool>=7) Level.units.RemoveAt(at);
                if(tool==7)Level.cover.Add(p);
                else if(tool<7)
                {
                    if(at>0)Level.units[at].piece=(ChessPiece)tool;
                    else Level.units.Add(new IslandLevel.Unit((ChessPiece)tool,x,y));
                    watched=at>0?at:Level.units.Count-1;
                }
            });
        }

        void DrawBoard(float left,float top,float side)
        {
            float size=side/8;
            Print(new Rect(left,62,side,26),IslandCampaign.Names[Level.stage]+"     /     "+IslandCampaign.Topics[Level.stage],15,Text,true);
            Print(new Rect(left+side-136,62,136,26),"A · B  友方部署区",12,Mint,false,true);
            if(preview==null)return;
            var order=orders[watched];
            for(int x=0;x<8;x++)
            {
                Print(new Rect(left+x*size,top-23,size,21),((char)('A'+x)).ToString(),12,Muted,false,true);
                Print(new Rect(left-22,top+x*size,20,size),(8-x).ToString(),12,Muted,false,true);
                for(int y=0;y<8;y++)
                {
                    var p=new Vector2Int(x,y);
                    var r=new Rect(left+x*size,top+(7-y)*size,size-1,size-1);
                    bool pale=(x+y)%2!=0;
                    int at=Level.units.FindIndex(u=>u.x==x && u.y==y);
                    Color bg=x<2 ? (pale?new Color32(108,143,143,255):new Color32(83,111,119,255))
                        : (pale?new Color32(192,201,209,255):new Color32(137,151,168,255));
                    bool hover=r.Contains(Event.current.mousePosition);
                    EditorGUI.DrawRect(r,at==watched?Gold:hover?Color.Lerp(bg,Color.white,.3f):bg);
                    if(x==1 && (y==3 || y==4)) Icon(r,y==3?ChessPiece.King:ChessPiece.Queen,true);
                    if(at>=0)
                    {
                        Icon(r,Level.units[at].piece,false);
                        if(at==0)
                        {
                            EditorGUI.DrawRect(new Rect(r.x+1,r.y+1,17,17),Ink);
                            Print(new Rect(r.x+1,r.y+1,17,17),"主",11,Gold,true,true);
                        }
                    }
                    else if(Level.cover.Contains(p))
                    {
                        var block=new Rect(r.x+size*.18f,r.y+size*.18f,size*.64f,size*.64f);
                        EditorGUI.DrawRect(block,Panel);
                        EditorGUI.DrawRect(new Rect(block.x,block.y,block.width,3),Gold);
                        Print(block,"障",14,Text,true,true);
                    }
                    if(order!=null && order.Destination.X==x && order.Destination.Y==y && at<0)
                    {
                        float d=size*.34f;
                        var marker=new Rect(r.center.x-d*.5f,r.center.y-d*.5f,d,d);
                        EditorGUI.DrawRect(marker,Ink);
                        Print(marker,"落",11,Gold,true,true);
                    }
                    if(hover && Event.current.type==EventType.MouseDown && Event.current.button<2)
                    {
                        GUI.FocusControl(null);
                        Paint(x,y,Event.current.button==1?8:brush);
                        Event.current.Use();
                    }
                }
            }
            float bottom=top+side;
            for(int i=0;i<Roles.Length;i++)
            {
                var r=new Rect(left+i*side/9,bottom+10,side/9-2,31);
                if(Button(r,Roles[i],i==brush,i==0 || i>=7 || Level.stage!=1)) brush=i;
            }
            string help=brush==0?"点敌棋选中，再点空格移动":brush==7?"点击放置掩体":brush==8?"点击擦除护卫或掩体":"点击放置黑"+Roles[brush];
            Print(new Rect(left,bottom+44,side,22),help+"    ·    右键擦除    ·    Ctrl+Z 撤销",12,Muted);
            var foe=preview.Enemies[watched];
            string action=order?.Target==null?"暂无可达目标":Cell(order.Destination)+(order.Strikes?"  攻击 ":"  追击 ")+order.Target.DisplayName;
            Print(new Rect(left,bottom+67,side,25),$"{foe.DisplayName}   {Cell(foe.Position)}   →   {action}",14,Gold,true);
        }

        void DrawInspector(float x,float h)
        {
            EditorGUI.DrawRect(new Rect(x,52,310,h-83),new Color32(32,38,46,255));
            x+=15;
            Print(new Rect(x,62,180,23),"遭遇名称",12,Muted);
            Print(new Rect(x+212,62,65,23),"轮次上限",12,Muted);
            string title=EditorGUI.TextField(new Rect(x,87,202,27),Level.title);
            if(title!=Level.title)Change("修改名称",()=>Level.title=title);
            int rounds=EditorGUI.DelayedIntField(new Rect(x+212,87,68,27),Level.rounds);
            if(rounds!=Level.rounds)Change("修改轮次",()=>Level.rounds=Mathf.Clamp(rounds,1,99));
            Print(new Rect(x,120,280,23),"战斗引导    /    按住 Alt 查看",12,Muted);
            string hint=EditorGUI.TextArea(new Rect(x,145,280,68),Level.hint,field);
            if(hint!=Level.hint)Change("修改战斗引导",()=>Level.hint=hint);
            Print(new Rect(x,222,280,24),$"双剑落点    /    {IslandCampaign.Names[Level.stage]}   #{Level.cell}",13,Text,true);
            float height=Mathf.Min(260,h-518);
            DrawMap(new Rect(x,251,280,height));
            float y=height+255;
            Print(new Rect(x,y,280,22),"金色 当前    白色 可选    灰色 占用    绿点 其他战斗",11,Muted);
            Print(new Rect(x,y+32,280,22),"开局行动顺序    /    默认站位",13,Text,true);
            for(int i=0;i<queue.Count;i++)
            {
                float pos=x+i*47;
                var unit=queue[i].Unit;
                var r=new Rect(pos,y+60,43,43);
                EditorGUI.DrawRect(r,unit.Team==BattleTeam.Ally?Line:Muted);
                Icon(r,unit.Piece,unit.Team==BattleTeam.Ally);
                Print(new Rect(pos,y+104,43,21),Cell(unit.Position),11,Text,false,true);
            }
            if(preview==null)return;
            var foe=preview.Enemies[watched];
            Print(new Rect(x,y+133,280,22),$"当前敌棋    生命 {foe.MaxHealth}    攻击 {foe.Attack}    速度 {foe.Speed}",12,Gold);
            if(Level.hint.Length>58 || Level.hint.Split('\n').Length>4)
                Print(new Rect(x,y+155,280,21),"引导较长，建议在试战中检查排版",12,Coral);
        }

        void DrawMap(Rect r)
        {
            EditorGUI.DrawRect(r,Ink);
            var min=new Vector2(float.MaxValue,float.MaxValue);
            var max=new Vector2(float.MinValue,float.MinValue);
            foreach(var cell in grid.cells)
            {
                if(cell.stage!=Level.stage)continue;
                var point=new Vector2(cell.x,-cell.z);
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            float scale=Mathf.Min((r.width-10)/(max.x-min.x+1.1f),(r.height-10)/(max.y-min.y+1.2f));
            int closest=-1;
            float best=scale*.56f;
            Vector2 Center(ExplorationGrid.Cell c) => r.center+(new Vector2(c.x,-c.z)-(min+max)*.5f)*scale;
            var evt=Event.current;
            for(int i=0;i<grid.cells.Length;i++)
            {
                var c=grid.cells[i];
                if(c.stage!=Level.stage)continue;
                var d=Vector2.Distance(Center(c),evt.mousePosition);
                if(d<best){best=d;closest=i;}
            }
            if(evt.type==EventType.Repaint)
            {
                Handles.BeginGUI();
                var saved=Handles.color;
                var points=new Vector3[6];
                for(int i=0;i<grid.cells.Length;i++)
                {
                    var c=grid.cells[i];
                    if(c.stage!=Level.stage)continue;
                    Vector2 center=Center(c);
                    bool free=Free(i,Level.stage);
                    Handles.color=i==Level.cell?Gold:!free?Line:closest==i?Color.white:Muted;
                    for(int j=0;j<6;j++)
                    {
                        float angle=Mathf.PI*j/3;
                        points[j]=center+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*(scale*.51f);
                    }
                    Handles.DrawAAConvexPolygon(points);
                    if(i!=Level.cell && book.levels.Exists(l=>l.cell==i))
                    {
                        Handles.color=Mint;
                        Handles.DrawSolidDisc(center,Vector3.forward,scale*.22f);
                    }
                }
                Handles.color=saved;
                Handles.EndGUI();
            }
            if(closest>=0 && evt.type==EventType.MouseDown && evt.button==0)
            {
                if(Free(closest,Level.stage))Change("移动双剑",()=>Level.cell=closest);
                else if(closest!=Level.cell)Notify("该格已占用");
                evt.Use();
            }
        }
    }
}
