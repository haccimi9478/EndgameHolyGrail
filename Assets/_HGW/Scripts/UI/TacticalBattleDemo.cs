using System;
using System.Collections.Generic;
using HGW.Challenge;
using HGW.Tactical;
using HGW.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo : MonoBehaviour
    {
        private static readonly Color TextColor = CardSurface.Paper;
        private static readonly Color Muted = CardSurface.Grey;

        private static Font uiFont;

        private GameObject battleRoot;
        private GameObject arenaRoot;
        private GameObject unitRoot;
        private Camera originalCamera;
        private Camera battleCamera;
        private Canvas targetCanvas;
        private GameObject battleCanvasObject;
        private Canvas battleCanvas;

        private GameObject mapWorld;
        private TacticalBattleState battle;
        private BattleUnitState selectedUnit;
        private ChallengeRunState run;
        private MapEventState mapEvent;
        private Action<bool, string> completed;
        private bool active;

        private Text titleText;
        private Text roundText, metrics;
        private RectTransform manaBar;
        private Text selectedText;
        private Text logText;
        private Button actionButton;
        private Text actionButtonText;
        private readonly List<int> slots = new List<int>();
        private readonly List<Button> skillButtons = new List<Button>();
        private readonly List<SkillFace> faces = new List<SkillFace>();
        private int selectedSkillIndex = -1;
        private readonly Renderer[,] tileRenderers = new Renderer[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
        private readonly Dictionary<GridPosition, GameObject> coverObjects =
            new Dictionary<GridPosition, GameObject>();
        public void Initialize(
            Canvas canvas,
            Camera camera,
            GameObject world,
            ChallengeRunState challengeRun,
            MapEventState eventState,
            Action<bool, string> onCompleted)
        {
            targetCanvas = canvas;
            originalCamera = camera;
            mapWorld = world;
            run = challengeRun;
            mapEvent = eventState;
            completed = onCompleted;
            active = true;
            mapWorld.SetActive(false);
            targetCanvas.gameObject.SetActive(false);

            BuildWorldArena();
            resolving=false;
            modal=null;
            CreateBattle();
            BuildHud();
            BuildCoverVisuals();
            selectedUnit = null;
            selectedSkillIndex = -1;
            run.Kit.Apply(battle, run.EffectiveManaCap);
            InitializeHands();
            if (!battle.DeploymentComplete)
            {
                logText.text = battle.IsBridgeBattle ? "白王八向走 1 格，白后沿直线或斜线走 1–2 格。\n点击棋子查看立绘。" : battle.Scenario == BattleScenarioType.SaberFinal
                    ? "王炮每三回合贯穿一行或一列。留意蓄力，避免集中站位。"
                    : "金框标出正在观察的黑棋，红框预示落点。按 Tab 切换观察，准备好后开始战斗。";
            }
            Refresh();
        }

        private MaterialPropertyBlock tint;
        private static readonly Color Navy = new Color32(17,23,31,247);
        private static readonly Color Blue = new Color32(48,61,73,255);
        private static readonly Color Gilt = CardSurface.Amber;
        private static readonly Color Aqua = new Color32(40,203,213,255);
        private static readonly Color Coral = new Color32(239,101,95,255);

        private void BuildWorldArena()
        {
            tint = new MaterialPropertyBlock();
            battleCamera = new GameObject("TacticalBattleCamera").AddComponent<Camera>();
            view.Reset();
            coordinates.Clear();
            healthBars.Clear();
            battleCamera.orthographic = false;
            battleCamera.fieldOfView = 32;
            battleCamera.farClipPlane = 65;
            battleCamera.clearFlags = CameraClearFlags.SolidColor;
            battleCamera.backgroundColor = Navy;
            FrameBoard();

            arenaRoot = new GameObject("TacticalArena3D");
            var light = new GameObject("Court Sun").AddComponent<Light>();
            light.transform.SetParent(arenaRoot.transform,false);
            light.transform.rotation = Quaternion.Euler(51,-30,0);
            light.type = LightType.Directional;
            light.color = new Color32(255,244,220,255);
            light.intensity = .76f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .62f;
            light.shadowBias = .03f;
            light.shadowNormalBias = .22f;

            var court = Instantiate(Resources.Load<GameObject>("TideCourt/Court"),arenaRoot.transform);
            court.transform.localRotation = Quaternion.Euler(0,180,0);
            court.transform.Find("Astrolabe")?.gameObject.SetActive(false);
            cloister = court.transform.Find("Cloister")?.GetComponent<Renderer>();
            var sea = Instantiate(Resources.Load<GameObject>("TideCourt/Sea"),arenaRoot.transform);
            foreach (var r in mapWorld.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Water_Surface")
                {
                    sea.GetComponentInChildren<Renderer>().sharedMaterial = r.sharedMaterial;
                    break;
                }

            var stone = Resources.Load<GameObject>("TideCourt/Ashlar");
            for (int y=0;y<TacticalBattleState.BoardSize;y++)
            {
                for (int x=0;x<TacticalBattleState.BoardSize;x++)
                {
                    var tile = Instantiate(stone,arenaRoot.transform);
                    tile.name = $"Tile_{x}_{y}";
                    tile.transform.position = ToWorld(x,y,0);
                    var hit = tile.AddComponent<BoxCollider>();
                    hit.center = Vector3.down*.07f;
                    hit.size = new Vector3(1,.14f,1);
                    tile.AddComponent<TacticalTileMarker>().Initialize(x,y);
                    tileRenderers[x,y] = tile.GetComponentInChildren<Renderer>();
                }
                var file = CreateWorldLabel(arenaRoot.transform,((char)('A'+y)).ToString(),ToWorld(y,0,.067f)+Vector3.back*.76f);
                var rank = CreateWorldLabel(arenaRoot.transform,(y+1).ToString(),ToWorld(0,y,.067f)+Vector3.left*.76f);
                file.color = rank.color = Gilt;
                file.characterSize = rank.characterSize = .033f;
            }
            unitRoot = new GameObject("BattleUnits");
            unitRoot.transform.SetParent(arenaRoot.transform,false);
        }

        readonly OrbitView view = new OrbitView(59,43);
        readonly List<Transform> coordinates = new List<Transform>();
        readonly List<Transform> healthBars = new List<Transform>();
        Renderer cloister;

        private void FrameBoard()
        {
            var cam = battleCamera.transform;
            cam.rotation = view.Rotation;
            float aspect = battleCamera.aspect;
            float width = Mathf.Max(1600,900*aspect);
            float height = width/aspect;
            float focal = height*.5f / Mathf.Tan(battleCamera.fieldOfView*Mathf.Deg2Rad*.5f);
            // Fit the projected corners into the free rectangle between hand and commands.
            float minX = (-width*.5f+24)/focal, maxX = (width*.5f-398)/focal;
            float minY = (-height*.5f+207)/focal, maxY = (height*.5f-78)/focal;
            float lowX=float.MinValue,highX=float.MaxValue,lowY=float.MinValue,highY=float.MaxValue;
            for (int i=0;i<8;i++)
            {
                Vector3 corner = Quaternion.Inverse(cam.rotation) *
                    new Vector3((i&1)==0?-4.58f:4.58f,(i&4)==0?0:.48f,(i&2)==0?-4.58f:4.58f);
                lowX = Mathf.Max(lowX,corner.x-maxX*corner.z);
                highX = Mathf.Min(highX,corner.x-minX*corner.z);
                lowY = Mathf.Max(lowY,corner.y-maxY*corner.z);
                highY = Mathf.Min(highY,corner.y-minY*corner.z);
            }
            float distance = Mathf.Max((lowX-highX)/(maxX-minX),(lowY-highY)/(maxY-minY));
            float dx = (lowX+highX-(maxX+minX)*distance)*.5f;
            float dy = (lowY+highY-(maxY+minY)*distance)*.5f;
            cam.position = cam.right*dx+cam.up*dy-cam.forward*distance;
            if (cloister) cloister.enabled = cam.position.z < 4;
            foreach(var label in coordinates) label.rotation = cam.rotation;
            foreach(var hp in healthBars)
            {
                hp.rotation = cam.rotation;
                float depth = Vector3.Dot(hp.parent.position-cam.position,cam.forward);
                float scale = Mathf.Clamp(depth/focal,.011f,.018f);
                hp.localScale = Vector3.one*(scale*.525f);
                // Keep the caption above the silhouette at steep overhead angles.
                var point = hp.parent.position + Vector3.up*headroom[hp];
                hp.position = point + cam.up*(.21f+.21f*(1-cam.up.y));
                // Offset a label sideways if a piece on the next rank would be obscured.
                var tag=cam.InverseTransformPoint(hp.position);
                foreach(var other in healthBars)
                {
                    if (other==hp) continue;
                    var basePos=cam.InverseTransformPoint(other.parent.position);
                    var top=cam.InverseTransformPoint(other.parent.position+Vector3.up*headroom[other]);
                    float separation=tag.x/tag.z-basePos.x/basePos.z;
                    if (Mathf.Abs(separation)*focal<49 && tag.y/tag.z>basePos.y/basePos.z-.015f &&
                        tag.y/tag.z<top.y/top.z+.014f)
                    {
                        hp.position+=cam.right*(separation<=0?-1:1)*scale*61;
                        break;
                    }
                }
            }
        }

        private void BuildHud()
        {
            battleCanvasObject = new GameObject("TacticalBattleCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            battleCanvas = battleCanvasObject.GetComponent<Canvas>();
            battleCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            battleCanvas.worldCamera = battleCamera;
            battleCanvas.planeDistance = 1;
            var scaler = battleCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            battleRoot = battleCanvasObject;
            var root = battleCanvas.transform;
            var header=Panel(root,"BattleTitleBar",Vector2.up,22,-16,426,62,Navy);
            CardSurface.Depth(header,CardSurface.Rose);
            Panel(header,"Mark",Vector2.up,6,-6,50,50,TextColor);
            CardSurface.Icon(header,8,10,10,42);
            titleText=Caption(header,"",23,70,0,350,62,TextColor);
            titleText.fontStyle=FontStyle.Bold;

            if (battle.IsBridgeBattle) BridgeHud(root);
            BuildLesson(root);
            var side=Panel(root,"BattleInfoPanel",Vector2.one,-22,-18,354,666,Navy);
            CardSurface.Depth(side,CardSurface.Mint,8);
            InitChess(root,side);
            roundText=Caption(side,"",17,126,52,223,53,CardSurface.Mint);
            Panel(side,"Line",Vector2.up,8,-109,338,3,CardSurface.Mint);
            metrics=Caption(side,"",17,20,118,319,38,TextColor);
            manaBar=Panel(side,"Mana",Vector2.up,20,-157,314,4,CardSurface.Mint);
            var orders=Panel(side,"Orders",Vector2.up,8,-178,338,148,TextColor);
            selectedText=Caption(orders,"",18,14,11,313,131,CardSurface.Ink);
            selectedText.alignment=TextAnchor.UpperLeft;
            selectedText.resizeTextForBestFit=true;
            selectedText.resizeTextMinSize=15;
            selectedText.resizeTextMaxSize=18;
            logText=Caption(side,"",17,21,343,312,99,TextColor);
            logText.alignment=TextAnchor.UpperLeft;
            for(int i=0;i<3;i++)
            {
                Panel(side,"Key",Vector2.up,22+105*i,-455,14,14,new[]{Aqua,Coral,Color.white}[i]);
                Caption(side,new[]{"可移动","威胁区","攻击范围"}[i],16,44+105*i,440,80,41,TextColor);
            }
            Panel(side,"Rule",Vector2.up,22,-487,310,1,Blue);
            var guide=Panel(root,"ViewControls",Vector2.one,-22,-702,354,82,Navy);
            CardSurface.Depth(guide,Blue);
            Caption(guide,"右键拖动  环绕     滚轮  俯角",17,20,6,314,35,TextColor);
            Caption(guide,"Q / E  旋转     Shift  俯视     R  复位",16,20,39,320,34,Muted);
            var summon = CreateButton(side,"召唤龙牙棋子",OpenRoster,new Vector2(310,48),Blue);
            summonButton=summon;
            Anchor((RectTransform)summon.transform,Vector2.zero,Vector2.zero,new Vector2(22,103));
            actionButton = CreateButton(side,"开始战斗",EndTurn,new Vector2(168,58),Gilt);
            actionButtonText = actionButton.GetComponentInChildren<Text>();
            Anchor((RectTransform)actionButton.transform,Vector2.zero,Vector2.zero,new Vector2(22,25));
            var retreat = CreateButton(side,"主角撤退",Retreat,new Vector2(130,58),new Color32(70,50,55,255));
            Anchor((RectTransform)retreat.transform,Vector2.zero,Vector2.zero,new Vector2(202,25));
        }

        private static RectTransform Panel(Transform parent,string id,Vector2 pivot,float x,float y,float w,float h,Color color)
        {
            var r = CreateRect(id,parent,new Vector2(w,h));
            Anchor(r,pivot,pivot,new Vector2(x,y));
            r.gameObject.AddComponent<Image>().color = color;
            return r;
        }

        private static Text Caption(Transform parent,string value,int size,float x,float y,float w,float h,Color color)
        {
            var t = CreateText(parent,value,size,h,w,TextAnchor.MiddleLeft,color);
            Anchor(t.rectTransform,Vector2.up,Vector2.up,new Vector2(x,-y));
            return t;
        }

        private void CreateBattle()
        {
            battle = SaberBattleFactory.Create(run, mapEvent);
        }

        private void BuildCoverVisuals()
        {
            coverObjects.Clear();
            foreach (var position in battle.Covers)
            {
                var cover = Instantiate(Resources.Load<GameObject>("TideCourt/Ward"),arenaRoot.transform);
                cover.name = $"Cover_{position.X}_{position.Y}";
                cover.transform.position = ToWorld(position.X,position.Y,0);
                coverObjects[position] = cover;
            }
        }

        private void SelectSkill(int index)
        {
            if (Busy || !active || !battle.DeploymentComplete) return;
            if (selectedSkillIndex == index)
            {
                selectedSkillIndex = -1;
                Reveal(null);
                logText.text = "已取消技能选择。";
                Refresh();
                return;
            }

            if (!slots.Contains(index))
            {
                return;
            }
            if (!battle.SkillReady(index,out var reason))
            {
                logText.text=reason;
                return;
            }
            var def=battle.Skills[index].Definition;
            selectedSkillIndex=index;
            selectedUnit=FindUnitById(def.OwnerId);
            Reveal(selectedUnit);
            int baseDamage=battle.BaseSkillDamage(index);
            logText.text=(CouncilCards.Print(def)>0 && baseDamage>0 ? $"基础伤害 {baseDamage}   ·   每点折合 20 生命\n" : "")+def.Description;
            Refresh();
        }

        private void Update()
        {
            if (!active || battle == null || battleCamera == null)
            {
                return;
            }

            PlaceEcho();
            if (modal)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) DismissRetreat();
                return;
            }
            if (resolving) { FrameBoard(); return; }
            if (battle.IsFinished) return;
            if (Input.GetKeyDown(KeyCode.Tab)) { CycleEnemy(); return; }
            if (Input.GetKeyDown(KeyCode.Escape) && selectedSkillIndex>=0)
            {
                SelectSkill(selectedSkillIndex);
                return;
            }
            view.Read(true);
            FrameBoard();
            for (int i=0;i<skillButtons.Count && i<9;i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) { SelectSkill(slots[i]); return; }
            if (view.Dragging || EventSystem.current!=null && EventSystem.current.IsPointerOverGameObject())
            {
                AimAt(null);
                return;
            }
            bool click=Input.GetMouseButtonDown(0);
            if (!click && selectedSkillIndex<0) return;
            var ray=battleCamera.ScreenPointToRay(Input.mousePosition);
            var marker=Physics.Raycast(ray,out var hit,60f) ? hit.collider.GetComponentInParent<TacticalTileMarker>() : null;
            if (!marker) { AimAt(null); return; }
            AimAt(new GridPosition(marker.X,marker.Y));
            if (click) OnTileClicked(marker.X,marker.Y);
        }

        private void OnTileClicked(int x, int y)
        {
            if (!active || Busy || battle.IsFinished) return;
            var position = new GridPosition(x, y);
            Snapshot();
            var unit = FindUnit(position);
            if (selectedSkillIndex>=0 && unit?.Team==BattleTeam.Ally && unit!=selectedUnit &&
                !battle.CanUseSkill(selectedSkillIndex,position,out _)) selectedSkillIndex=-1;
            if (selectedSkillIndex >= 0)
            {
                var card=battle.Skills[selectedSkillIndex].Definition;
                var caster=FindUnitById(card.OwnerId);
                if (battle.TryUseSkill(selectedSkillIndex, position, out var skillMessage))
                {
                    selectedSkillIndex = -1;
                    Reveal(null);
                    selectedUnit=caster;
                    Present(skillMessage);
                    return;
                }
                logText.text = skillMessage;
                EvaluateFinish();
                Refresh();
                return;
            }

            if (unit!=null) Reveal(unit);
            else Reveal(null);
            if (unit!=null && unit.Team==BattleTeam.Enemy &&
                (selectedUnit==null || selectedUnit.IsAutomatic || !battle.CanAttack(selectedUnit,unit)))
            {
                watched=unit;
                Refresh();
                FocusPortrait(unit);
                logText.text=$"{RoleName(unit)}  /  {unit.DisplayName}     {Cell(position)}\n{Rule(unit)}   攻击 {unit.Attack}\n生命 {unit.Health}/{unit.MaxHealth}   护盾 {unit.Shield}";
                return;
            }
            if (unit != null && unit.Team == BattleTeam.Ally)
            {
                selectedUnit = unit;
                logText.text = battle.DeploymentComplete
                    ? unit.IsAutomatic ? "可走一格。相邻时自动普攻，未移动则回合末自动追敌。" : $"已选择 {unit.DisplayName}。移动与攻击可以分别执行。"
                    : $"已选择 {unit.DisplayName}。点击己方A、B 列的空格完成部署。";
                Refresh();
                return;
            }

            if (selectedUnit == null)
            {
                logText.text = "请先点选一名友军。";
                return;
            }

            if (!battle.DeploymentComplete)
            {
                if (unit == null && battle.TryDeploy(selectedUnit, position))
                {
                    logText.text = $"{selectedUnit.DisplayName} 已部署到 {Cell(position)}。";
                    Present(logText.text);
                    return;
                }
                else
                {
                    logText.text = "部署阶段只能把友军放在A、B 列空格。";
                }
                Refresh();
                return;
            }

            if (selectedUnit.IsAutomatic && unit!=null)
            {
                logText.text = "普攻自动触发，每回合最多一次。";
                return;
            }

            if (unit != null && unit.Team == BattleTeam.Enemy)
            {
                bool hit=battle.TryAttack(selectedUnit,unit);
                logText.text=hit ? $"{selectedUnit.DisplayName} 攻击 {unit.DisplayName}，剩余生命 {unit.Health}。"
                    : selectedUnit.HasAttacked?"本回合已普攻，可使用技能或切换友军。":"目标超出射程，请先移动或使用技能。";
                if(hit)
                {
                    Present(logText.text);
                    return;
                }
            }
            else if (unit == null)
            {
                bool moved=battle.TryMove(selectedUnit,position);
                logText.text=moved ? $"{selectedUnit.DisplayName} 移动到 {Cell(position)}。"
                    : "该格不可到达，或本回合已经移动。";
                if(moved)
                {
                    Present(logText.text);
                    return;
                }
            }

            EvaluateFinish();
            Refresh();
        }

        private void EndTurn()
        {
            if (Busy || !active || battle == null || battle.IsFinished)
            {
                return;
            }

            if (!battle.DeploymentComplete)
            {
                Reveal(null);
                Snapshot();
                battle.CompleteDeployment();
                selectedUnit ??= FindUnitById("servant");
                if (sequence.Count!=0) { Present("部署完成"); return; }
                if(battle.IsFinished) { if(battle.IsBridgeBattle) ShowDebrief(false); else EvaluateFinish(); return; }
                logText.text = battle.IsBridgeBattle ? "青点移动，白光环标记可攻击目标。\n点击手牌或按数字键选技能，Esc 取消。" : "部署完成。选择友军移动或攻击，然后结束回合。";
                Refresh();
                return;
            }

            selectedSkillIndex = -1;
            Snapshot();
            Reveal(null);
            battle.EndPlayerTurn();
            if(selectedUnit==null || !selectedUnit.IsAlive) selectedUnit=FindUnitById("servant")??FindUnitById("master");
            Present("敌方行动",true);
        }

        private void Retreat()
        {
            if(Busy || !active) return;
            if(battle.IsBridgeBattle) { ShowDebrief(true); return; }
            if (active)
            {
                Finish(false, BattleEndReason.ProtagonistRetreated);
            }
        }

        private void EvaluateFinish()
        {
            if (battle != null && battle.IsFinished)
            {
                Finish(battle.PlayerWon, battle.EndReason);
            }
        }

        private void Finish(bool success, BattleEndReason reason)
        {
            if (!active)
            {
                return;
            }

            active = false;
            battle.ActionResolved-=RecordAction;
            DisposeMotion();
            StopAllCoroutines();
            hands.Clear();
            DisposeChess();
            if(borderMaterial) Destroy(borderMaterial);
            borders.Clear();
            pieces.Clear();
            badges.Clear();
            gateRing=null;
            before.Clear();
            arenaRoot.SetActive(false);
            battleCamera.enabled = false;
            var callback = completed;
            completed = null;

            if (battleCanvasObject != null) Destroy(battleCanvasObject);
            if (arenaRoot != null) Destroy(arenaRoot);
            if (battleCamera != null) Destroy(battleCamera.gameObject);
            targetCanvas.worldCamera = originalCamera;
            targetCanvas.gameObject.SetActive(true);
            mapWorld.SetActive(true);
            callback?.Invoke(success, reason.ToString());
        }

        private void Refresh()
        {
            if (!active || titleText == null || battle == null)
            {
                return;
            }

            titleText.text = $"{ScenarioLabel(battle.Scenario)}  ·  {mapEvent.Title}";
            roundText.text=$"回合   {battle.Round} / {battle.MaxRounds}";
            if(battle.Scenario==BattleScenarioType.SaberFinal)
                roundText.text+=battle.BossCharge>0?$"\n王炮蓄力 {battle.BossCharge}/{TacticalBattleState.BossChargeTurns}":"\n王炮待机";
            metrics.text=$"魔力 {battle.Mana}/{battle.MaxMana}    技能 {battle.SkillCardsUsedThisRound}/{TacticalBattleState.MaxSkillCardsPerRound}    宝具 {battle.NoblePhantasmEnergy}/{TacticalBattleState.MaxNoblePhantasmEnergy}";
            manaBar.sizeDelta=new Vector2(314*Mathf.Clamp01((float)battle.Mana/Mathf.Max(1,battle.MaxMana)),4);
            if (battle.Council && (selectedUnit==null || selectedUnit.Id=="servant"))
            {
                metrics.text=(battle.Cannon?"炮形态":"锤形态")+(battle.Transformed?"   已变形":"   可变形")+
                    $"   出牌 {battle.SkillCardsUsedThisRound}/3"+(battle.Charged?"   蓄能":battle.Overload?"   过载":"");
                manaBar.sizeDelta=new Vector2(battle.Transformed?0:314,4);
            }
            if (actionButtonText != null)
            {
                actionButtonText.text = battle.DeploymentComplete ? "结束回合" : "开始战斗";
            }
            UpdateRoster();
            RefreshSkillBar();
            BattleSkillStack selectedSkill = selectedSkillIndex >= 0 &&
                                             selectedSkillIndex < battle.Skills.Count
                ? battle.Skills[selectedSkillIndex]
                : null;
            var skillActor = selectedSkill == null
                ? null
                : FindUnitById(selectedSkill.Definition.OwnerId);
            ClearBorders();
            pointed=null;
            FocusPortrait(selectedUnit ?? FindUnitById("servant") ?? FindUnitById("master"));
            plan=battle.IsBridgeBattle ? battle.PreviewGuard() : null;
            var threats = BuildThreatGrid();
            RefreshLesson();
            bool anyTarget=false;
            for (var y = 0; y < TacticalBattleState.BoardSize; y++)
            {
                for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                {
                    var position = new GridPosition(x, y);
                    var unit = FindUnit(position);
                    var renderer = tileRenderers[x, y];
                    bool skill = selectedSkill!=null && battle.CanUseSkill(selectedSkillIndex,position,out _);
                    anyTarget |= skill;
                    bool reachable = !battle.DeploymentComplete ? x<2 && !battle.IsCover(position) : selectedSkill==null &&
                        selectedUnit != null && battle.CanMoveAlly(selectedUnit,position);
                    Color color = (x+y)%2==0 ? new Color32(120,143,166,255) : new Color32(207,210,209,255);
                    bool canHit=selectedSkill==null && selectedUnit!=null &&
                        !selectedUnit.IsAutomatic && battle.CanAttack(selectedUnit,unit);
                    if (battle.IsCover(position)) color=Blue;
                    else if (!battle.IsFinished)
                    {
                        bool inRange=selectedSkill!=null
                            ? battle.InAttackArea(selectedSkillIndex,position)
                            : battle.DeploymentComplete && selectedUnit!=null &&
                              !selectedUnit.HasAttacked && battle.CanStrikeFrom(selectedUnit,selectedUnit.Position,position);
                        if (skill || canHit) LightCell(position,Field.Target);
                        else if (inRange) LightCell(position,Field.Range);
                        if (selectedSkill==null && unit!=null && unit==selectedUnit)
                            LightCell(position,Field.Selected);
                        if (reachable && unit==null) LightCell(position,Field.Move);
                        if (selectedSkill==null && battle.DeploymentComplete &&
                            (threats[x,y] || plan!=null && position.Equals(plan.Destination)))
                            LightCell(position,Field.Threat);
                    }
                    tint.SetColor("_Color",color);
                    renderer.SetPropertyBlock(tint);
                }
            }
            foreach (var pair in coverObjects)
            {
                pair.Value.SetActive(battle.IsCover(pair.Key));
            }

            RefreshUnits();
            baseBorders=visibleBorders;
            if (battle.IsBridgeBattle) BridgeInfo();
            if (selectedSkill!=null)
            {
                var def=selectedSkill.Definition;
                var print=CouncilCards.Print(def);
                string hint=print switch {
                    5 or 6=>"点施法者自身释放", 8 or 11=>"选择直线目标，会波及友军",
                    _=>def.Target switch {
                        BattleSkillTarget.EmptyTile=>"选择白光环内的空格",
                        BattleSkillTarget.Ally=>"选择白光环内的友军",
                        _=>"选择白光环内的敌人"
                    }
                };
                aimText=def.DisplayName+"    /    "+RoleName(skillActor)+"\n\n"+
                    (anyTarget?hint:"暂无目标，按 Esc 后先移动或换牌")+"\n再次点牌或按 Esc 取消";
                selectedText.text=aimText;
                return;
            }
            if (battle.IsBridgeBattle) return;
            if (battle.DeploymentComplete && selectedUnit!=null && selectedUnit.IsAutomatic)
            {
                selectedText.text=PawnInfo(selectedUnit);
                return;
            }
            if (!battle.DeploymentComplete)
            {
                selectedText.text = selectedUnit == null
                    ? $"部署阶段    /    A、B 列\n\n我方  {battle.Allies.Count} 人      敌方  {battle.Enemies.Count} 人\n选择友军，点击空格调整位置。"
                    : $"部署    /    {selectedUnit.DisplayName}\n\n生命  {selectedUnit.Health}      护盾  {selectedUnit.Shield}\n点击 A、B 列空格调整位置。";
            }
            else
            {
                selectedText.text = selectedUnit == null
                    ? "行动阶段\n\n选择友军查看属性与行动范围。\n点击手牌选择技能。"
                    : $"{selectedUnit.DisplayName}\n生命 {selectedUnit.Health}/{selectedUnit.MaxHealth}" +
                      $"　护盾 {selectedUnit.Shield}\n血条 {selectedUnit.HealthBars}/{selectedUnit.InitialHealthBars}" +
                      $"\n攻击 {selectedUnit.Attack}　射程 {selectedUnit.AttackRange}" +
                      $"\n移动 {selectedUnit.MoveDistance}{(battle.BonusMove(selectedUnit)>0?"+"+battle.BonusMove(selectedUnit):"")}　已移动 {(selectedUnit.HasMoved ? "是" : "否")}" +
                      $"　已攻击 {(selectedUnit.HasAttacked ? "是" : "否")}";
            }
        }

        readonly Dictionary<BattleUnitState,(Transform head,TacticalTileMarker marker,
            RectTransform bar,Text label,int hp)> badges=new();
        LineRenderer gateRing;

        private void RefreshUnits()
        {
            if (battle.Gate.HasValue && !gateRing)
            {
                var gate = battle.Gate.Value;
                var ring = new GameObject("AccelerationGate").AddComponent<LineRenderer>();
                gateRing=ring;
                ring.transform.SetParent(unitRoot.transform,false);
                ring.transform.position=ToWorld(gate.X,gate.Y,.075f);
                ring.useWorldSpace=false;
                ring.sharedMaterial=tileRenderers[gate.X,gate.Y].sharedMaterial;
                tint.SetColor("_Color",new Color32(126,40,224,255));
                ring.SetPropertyBlock(tint);
                ring.startWidth=ring.endWidth=.058f;
                ring.loop=true;
                ring.positionCount=6;
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    ring.SetPosition(i,new Vector3(Mathf.Cos(a)*.41f,0,Mathf.Sin(a)*.41f));
                }
            }
            if (gateRing)
            {
                gateRing.enabled=battle.Gate.HasValue;
                if(battle.Gate.HasValue) gateRing.transform.position=Ground(battle.Gate.Value)+Vector3.up*.075f;
            }
            foreach (var unit in battle.Allies) SyncUnitVisual(unit);
            foreach (var unit in battle.Enemies) SyncUnitVisual(unit);
            FrameBoard();
        }

        private void SyncUnitVisual(BattleUnitState unit)
        {
            if (pieces.TryGetValue(unit,out var existing))
            {
                var badge=badges[unit];
                if (!unit.IsAlive)
                {
                    healthBars.Remove(badge.head);
                    headroom.Remove(badge.head);
                    badges.Remove(unit);
                    pieces.Remove(unit);
                    existing.gameObject.SetActive(false);
                    Destroy(existing.gameObject);
                    return;
                }
                existing.position=Ground(unit.Position);
                badge.marker.Initialize(unit.Position.X,unit.Position.Y);
                if(badge.hp!=unit.Health)
                {
                    badge.hp=unit.Health;
                    badge.bar.sizeDelta=new Vector2(138f*unit.Health/unit.MaxHealth,6);
                    badge.label.text=unit.DisplayName+"  "+unit.Health;
                    badges[unit]=badge;
                }
                return;
            }
            if (!unit.IsAlive) return;

            var unitObject = new GameObject(unit.DisplayName);
            pieces[unit]=unitObject.transform;
            unitObject.transform.SetParent(unitRoot.transform, false);
            unitObject.transform.position = ToWorld(unit.Position.X, unit.Position.Y, 0f);

            float height=MakePiece(unit,unitObject.transform);
            var marker = unitObject.AddComponent<TacticalTileMarker>();
            marker.Initialize(unit.Position.X,unit.Position.Y);
            var collider = unitObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up*height*.5f;
            collider.size = new Vector3(.52f,height,.52f);
            var hp = new GameObject("Health",typeof(RectTransform),typeof(Canvas));
            hp.transform.SetParent(unitObject.transform,false);
            hp.transform.localPosition = Vector3.up*(unit.Id=="arthur"?1.55f:1.29f);
            headroom[hp.transform]=height;
            healthBars.Add(hp.transform);
            hp.transform.rotation = battleCamera.transform.rotation;
            hp.transform.localScale = Vector3.one*.0071f;
            hp.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)hp.transform;
            root.sizeDelta = new Vector2(138,38);
            var back = Panel(root,"Plate",Vector2.up,0,0,138,38,Navy);
            var team = unit.Team==BattleTeam.Ally ? Aqua : Coral;
            var bar=Panel(back,"Health",Vector2.up,0,-32,138f*unit.Health/unit.MaxHealth,6,team);
            var name = Caption(back,unit.DisplayName+"  "+unit.Health,20,0,0,138,32,TextColor);
            badges.Add(unit,(hp.transform,marker,bar,name,unit.Health));
            name.alignment = TextAnchor.MiddleCenter;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 12;
            name.resizeTextMaxSize = 20;
        }

        private bool[,] BuildThreatGrid()
        {
            var threats = new bool[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
            forecasts.Clear();
            foreach (var enemy in battle.Enemies)
            {
                if (!enemy.IsAlive) continue;
                if (BeamReady(enemy))
                {
                    var target=battle.BeamTarget(enemy,out bool column);
                    if (target!=null)
                        for (int i=0;i<TacticalBattleState.BoardSize;i++)
                            threats[column?target.Position.X:i,column?i:target.Position.Y]=true;
                    continue;
                }
                var order=plan ?? battle.PreviewEnemy(enemy);
                forecasts[enemy]=order;
                if (!battle.DeploymentComplete || order==null) continue;
                var origin=order.Destination;
                for (var y=0;y<TacticalBattleState.BoardSize;y++)
                for (var x=0;x<TacticalBattleState.BoardSize;x++)
                {
                    var p=new GridPosition(x,y);
                    if (battle.CanStrikeFrom(enemy,origin,p) ||
                        enemy.Ability==EnemyAbility.Burst && enemy.Position.ManhattanDistance(p)<=2)
                        threats[x,y]=true;
                }
            }
            return threats;
        }

        private BattleUnitState FindUnit(GridPosition position)
        {
            foreach (var unit in battle.Allies)
            {
                if (unit.IsAlive && unit.Position.X == position.X && unit.Position.Y == position.Y) return unit;
            }
            foreach (var unit in battle.Enemies)
            {
                if (unit.IsAlive && unit.Position.X == position.X && unit.Position.Y == position.Y) return unit;
            }
            return null;
        }

        private BattleUnitState FindUnitById(string unitId)
        {
            foreach (var ally in battle.Allies)
            {
                if (ally.IsAlive && string.Equals(ally.Id, unitId, StringComparison.Ordinal))
                {
                    return ally;
                }
            }
            foreach (var enemy in battle.Enemies)
            {
                if (enemy.IsAlive && string.Equals(enemy.Id, unitId, StringComparison.Ordinal))
                {
                    return enemy;
                }
            }
            return null;
        }

        private static string EndMessage(BattleEndReason reason)
        {
            switch (reason)
            {
                case BattleEndReason.EnemiesDefeated: return "敌方全灭，战斗胜利。";
                case BattleEndReason.BossDefeated: return "亚瑟王已倒下，王座讨伐完成。";
                case BattleEndReason.MordredBarBroken: return "击破莫德雷德第一条生命，招募成立。";
                case BattleEndReason.MordredSurvived: return "坚持五回合，莫德雷德承认了挑战者。";
                case BattleEndReason.ProtagonistRetreated: return "主角重伤撤退。";
                case BattleEndReason.RoundLimit: return "回合耗尽，事件失败。";
                default: return "战斗结束。";
            }
        }

        private static string ScenarioLabel(BattleScenarioType scenario)
        {
            switch (scenario)
            {
                case BattleScenarioType.MordredTrial: return "莫德雷德试探";
                case BattleScenarioType.SaberFinal: return "圆桌王座决战";
                default: return "战术战斗";
            }
        }

        private static Vector3 ToWorld(int x, int y, float height)
        {
            return new Vector3(x - 3.5f, height, y - 3.5f);
        }

        private TextMesh CreateWorldLabel(Transform parent, string text, Vector3 localPosition)
        {
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" },
                    28);
            }
            var labelObject = new GameObject("Label", typeof(TextMesh));
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.localPosition = localPosition;
            coordinates.Add(labelObject.transform);
            labelObject.transform.rotation = battleCamera.transform.rotation;
            var label = labelObject.GetComponent<TextMesh>();
            label.font = uiFont;
            label.fontSize = 64;
            label.characterSize = 0.025f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Muted;
            label.text = text;
            labelObject.GetComponent<MeshRenderer>().sharedMaterial = uiFont.material;
            return label;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 size)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 position)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = min;
            rect.anchoredPosition = position;
        }

        private static Text CreateText(
            Transform parent,
            string value,
            int size,
            float height,
            float width,
            TextAnchor alignment,
            Color color)
        {
            var rect = CreateRect("Text", parent, new Vector2(width, height));
            var text = rect.gameObject.AddComponent<Text>();
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" },
                    28);
            }
            text.font = uiFont;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string label,
            UnityEngine.Events.UnityAction action,
            Vector2 size,
            Color color)
        {
            var rect = CreateRect(label, parent, size);
            bool primary=color==Gilt;
            var button=rect.gameObject.AddComponent<Button>();
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            button.onClick.AddListener(action);
            var face=CardSurface.Bind(rect,color,primary?Navy:color==Blue?CardSurface.Mint:CardSurface.Rose);
            var text=CreateText(
                face,
                label,
                17,
                size.y,
                size.x,
                TextAnchor.MiddleCenter,
                primary ? HGWPalette.Ink900 : TextColor);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.fontStyle=FontStyle.Bold;
            return button;
        }
    }
}
