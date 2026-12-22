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
        private Action bridgeVictory;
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
        private Material courtStone, courtTrim;
        private readonly Dictionary<GridPosition, GameObject> coverObjects =
            new Dictionary<GridPosition, GameObject>();
        public void Initialize(
            Canvas canvas,
            Camera camera,
            GameObject world,
            ChallengeRunState challengeRun,
            MapEventState eventState,
            Action<bool, string> onCompleted, Action onBridgeVictory=null)
        {
            targetCanvas = canvas;
            originalCamera = camera;
            mapWorld = world;
            run = challengeRun;
            mapEvent = eventState;
            completed = onCompleted;
            bridgeVictory = onBridgeVictory;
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
            Refresh();
        }

        private static readonly Color Navy = new Color32(17,23,31,247);
        private static readonly Color Blue = new Color32(48,61,73,255);
        private static readonly Color Gilt = CardSurface.Amber;
        private static readonly Color Aqua = new Color32(40,203,213,255);
        private static readonly Color Coral = new Color32(239,101,95,255);

        private void BuildWorldArena()
        {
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

            var court = Instantiate(Resources.Load<GameObject>("TideCourt/OilCourt"),arenaRoot.transform);
            court.transform.localRotation = Quaternion.Euler(0,180,0);
            var pigment = Resources.Load<Shader>("TideCourt/Impasto");
            Material Paint(string texture) => new Material(pigment)
            {
                mainTexture = Resources.Load<Texture2D>("TideCourt/"+texture)
            };
            courtStone = Paint("InlaidStone");
            courtTrim = Paint("Pigments");
            courtTrim.SetTexture("_CloudTex",Resources.Load<Texture2D>("TideCourt/CloudBank"));
            foreach (var part in court.GetComponentsInChildren<MeshRenderer>())
                part.sharedMaterial = part.name switch
                {
                    "Squares" => courtStone,
                    _ => courtTrim
                };

            // Squares share a single painted mesh. Picking and range light stay per cell.
            for (int y=0;y<TacticalBattleState.BoardSize;y++)
            {
                for (int x=0;x<TacticalBattleState.BoardSize;x++)
                {
                    var tile = new GameObject($"Tile_{x}_{y}");
                    tile.transform.SetParent(arenaRoot.transform,false);
                    tile.transform.position = ToWorld(x,y,0);
                    var hit = tile.AddComponent<BoxCollider>();
                    hit.center = Vector3.down*.07f;
                    hit.size = new Vector3(1,.14f,1);
                    tile.AddComponent<TacticalTileMarker>().Initialize(x,y);
                }
                var file = CreateWorldLabel(arenaRoot.transform,((char)('A'+y)).ToString(),ToWorld(y,0,.067f)+Vector3.back*.76f);
                var rank = CreateWorldLabel(arenaRoot.transform,(y+1).ToString(),ToWorld(0,y,.067f)+Vector3.left*.76f);
                file.color = rank.color = new Color32(46,55,77,255);
                file.characterSize = rank.characterSize = .033f;
            }
            unitRoot = new GameObject("BattleUnits");
            unitRoot.transform.SetParent(arenaRoot.transform,false);
        }

        readonly OrbitView view = new OrbitView(59,43);
        readonly List<Transform> coordinates = new List<Transform>();
        readonly List<Transform> healthBars = new List<Transform>();
        readonly bool[,] threats = new bool[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
        Quaternion framedRotation;
        float framedAspect, framedFov;

        private void FrameBoard()
        {
            var cam = battleCamera.transform;
            framedRotation = view.Rotation;
            cam.rotation = framedRotation;
            var inverse = Quaternion.Inverse(framedRotation);
            float aspect = battleCamera.aspect;
            framedAspect = aspect;
            framedFov = battleCamera.fieldOfView;
            float width = Mathf.Max(1600,900*aspect);
            float height = width/aspect;
            float focal = height*.5f / Mathf.Tan(battleCamera.fieldOfView*Mathf.Deg2Rad*.5f);
            // Fit the projected corners into the free rectangle between hand and commands.
            float minX = (-width*.5f+24)/focal, maxX = (width*.5f-24)/focal;
            float minY = (-height*.5f+232)/focal, maxY = (height*.5f-78)/focal;
            float lowX=float.MinValue,highX=float.MaxValue,lowY=float.MinValue,highY=float.MaxValue;
            for (int i=0;i<8;i++)
            {
                Vector3 corner = inverse *
                    new Vector3((i&1)==0?-4.83f:4.83f,(i&4)==0?-.22f:.28f,(i&2)==0?-4.83f:4.83f);
                lowX = Mathf.Max(lowX,corner.x-maxX*corner.z);
                highX = Mathf.Min(highX,corner.x-minX*corner.z);
                lowY = Mathf.Max(lowY,corner.y-maxY*corner.z);
                highY = Mathf.Min(highY,corner.y-minY*corner.z);
            }
            float distance = Mathf.Max((lowX-highX)/(maxX-minX),(lowY-highY)/(maxY-minY));
            float dx = (lowX+highX-(maxX+minX)*distance)*.5f;
            float dy = (lowY+highY-(maxY+minY)*distance)*.5f;
            cam.position = cam.right*dx+cam.up*dy-cam.forward*distance;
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
            var header=GuideGraphic.Group(root,"BattleTitleBar",0,12,480,86);
            GuideGraphic.Heading(header);
            titleText=Caption(header,"",21,62,0,375,34,IvoryRelief.Letter);
            battleGoal=GuideGraphic.Print(header,uiFont,"",62,38,365,32);

            BuildCommands(root);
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
                Message=null;
                Refresh();
                return;
            }

            if (!slots.Contains(index))
            {
                return;
            }
            if (!battle.SkillReady(index,out var reason))
            {
                Message=reason;
                return;
            }
            var def=battle.Skills[index].Definition;
            selectedSkillIndex=index;
            selectedUnit=FindUnitById(def.OwnerId);
            Reveal(selectedUnit);
            Message=null;
            Refresh();
        }

        internal bool UsesEscape => active && (modal || selectedSkillIndex>=0);

        private void Update()
        {
            if (DemoMenu.Blocked || !active || battle == null || battleCamera == null)
            {
                return;
            }

            PlaceEcho();
            if (!modal) TickGuidance();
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
            // RefreshUnits and playback already update labels when pieces move.
            // An idle board needs no new fitting or pairwise label comparisons.
            if (!view.Rotation.Equals(framedRotation) || battleCamera.aspect != framedAspect ||
                battleCamera.fieldOfView != framedFov) FrameBoard();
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
                Message=skillMessage;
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
                Message=null;
                return;
            }
            if (unit != null && unit.Team == BattleTeam.Ally)
            {
                selectedUnit = unit;
                Message=battle.DeploymentComplete && !battle.CanCommand(unit)
                    ? $"正在查看{unit.DisplayName}，当前由{battle.ActiveUnit.DisplayName}行动。" : null;
                Refresh();
                return;
            }

            if (selectedUnit == null)
            {
                Message="请先点选一名友军。";
                return;
            }

            if (!battle.DeploymentComplete)
            {
                if (unit == null && battle.TryDeploy(selectedUnit, position))
                {
                    Present($"{selectedUnit.DisplayName} 已部署到 {Cell(position)}");
                    return;
                }
                else
                {
                    Message="部署区仅限 A、B 列空格";
                }
                Refresh();
                return;
            }

            if (!battle.CanCommand(selectedUnit))
            {
                FocusActor();
                return;
            }

            if (selectedUnit.IsAutomatic && unit!=null)
            {
                Message="普攻自动触发，自身行动时刷新。";
                return;
            }

            if (unit != null && unit.Team == BattleTeam.Enemy)
            {
                bool hit=battle.TryAttack(selectedUnit,unit);
                if (hit) { Present($"{unit.DisplayName} 剩余生命 {unit.Health}"); return; }
                Message=selectedUnit.HasAttacked ? "本次行动已普攻" : "目标超出射程";
            }
            else if (unit == null)
            {
                if (battle.TryMove(selectedUnit,position)) { Present(null); return; }
                Message="该格不可到达，或本次行动已经移动。";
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

            if (battle.DeploymentComplete && selectedUnit != battle.ActiveUnit)
            {
                FocusActor();
                return;
            }
            selectedSkillIndex = -1;
            Snapshot();
            Reveal(null);
            if (!battle.DeploymentComplete) battle.CompleteDeployment();
            else battle.EndPlayerTurn();
            Present(null, true);
        }

        private void FocusActor()
        {
            selectedSkillIndex = -1;
            selectedUnit = battle.ActiveUnit;
            Reveal(null);
            Message = null;
            Refresh();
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

        // Returning to the title during battle skips Finish and its map reward callback.
        void OnDestroy()
        {
            if (!active || battle==null) return;
            battle.ActionResolved-=RecordAction;
            DisposeMotion();
            DisposeChess();
            Destroy(borderMaterial);
            Destroy(courtStone);
            Destroy(courtTrim);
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
            Destroy(courtStone);
            Destroy(courtTrim);
            borders.Clear();
            pieces.Clear();
            badges.Clear();
            runners.Clear();
            waiting.Clear();
            gateRing=null;
            before.Clear();
            arenaRoot.SetActive(false);
            battleCamera.enabled = false;
            var callback = completed;
            completed = null;
            bridgeVictory = null;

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

            titleText.text = mapEvent.Title;
            int remaining=0;
            foreach (var enemy in battle.Enemies) if (enemy.IsAlive) remaining++;
            battleGoal.text=battle.Scenario switch {
                BattleScenarioType.MordredTrial=>"击破一条血，或坚持五轮",
                BattleScenarioType.SaberFinal=>"保护白王，击败亚瑟王",
                _=>$"{battle.MaxRounds} 轮内清除敌人    {battle.Enemies.Count-remaining} / {battle.Enemies.Count}"
            };
            roundText.text=battle.DeploymentComplete ? $"第 {battle.Round} / {battle.MaxRounds} 轮" : "部署阶段";
            if(battle.Scenario==BattleScenarioType.SaberFinal)
                roundText.text+=$"    王炮 {battle.BossCharge}/{TacticalBattleState.BossChargeTurns}";
            string plays=$"出牌 {battle.SkillCardsUsedThisTurn}/{TacticalBattleState.MaxSkillCardsPerTurn}";
            metrics.text=$"魔力 {battle.Mana}/{battle.MaxMana}    {plays}    宝具 {battle.NoblePhantasmEnergy}";
            float resource=Mathf.Clamp01((float)battle.Mana/Mathf.Max(1,battle.MaxMana));
            if (battle.Council && (selectedUnit==null || selectedUnit.Id=="servant"))
            {
                metrics.text=(battle.Cannon?"炮":"锤")+(battle.Transformed?"·已变形":"·可变形")+
                    (battle.Charged?" 蓄能":battle.Overload?" 过载":"")+$"   {plays}   魔力 {battle.Mana}";
            }
            manaBar.sizeDelta=new Vector2(279*resource,3);
            if (actionButtonText != null)
            {
                actionButtonText.text = !battle.DeploymentComplete ? "开始战斗" :
                    selectedUnit != battle.ActiveUnit ? "返回行动棋子" : "结束行动";
            }
            UpdateInitiative();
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
            BuildThreatGrid();
            RefreshLesson();
            bool anyTarget=false;
            for (var y = 0; y < TacticalBattleState.BoardSize; y++)
            {
                for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                {
                    var position = new GridPosition(x, y);
                    var unit = FindUnit(position);
                    bool skill = selectedSkill!=null && battle.CanUseSkill(selectedSkillIndex,position,out _);
                    anyTarget |= skill;
                    bool reachable = !battle.DeploymentComplete ? x<2 && !battle.IsCover(position) : selectedSkill==null &&
                        selectedUnit != null && battle.CanMoveAlly(selectedUnit,position);
                    bool canHit=selectedSkill==null && selectedUnit!=null &&
                        !selectedUnit.IsAutomatic && battle.CanAttack(selectedUnit,unit);
                    if (!battle.IsCover(position) && !battle.IsFinished)
                    {
                        bool inRange=selectedSkill!=null
                            ? battle.InAttackArea(selectedSkillIndex,position)
                            : battle.CanCommand(selectedUnit) &&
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
                }
            }
            DrawMotes();
            foreach (var pair in coverObjects)
            {
                pair.Value.SetActive(battle.IsCover(pair.Key));
            }

            RefreshUnits();
            baseBorders=visibleBorders;
            if (battle.IsBridgeBattle) BridgeInfo();
            aimLabel.transform.parent.gameObject.SetActive(selectedSkill!=null);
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
                int damage=battle.SkillPower(selectedSkillIndex).Total;
                aimText=def.DisplayName+"   ·   "+RoleName(skillActor)+"\n"+
                    (anyTarget?hint:"暂无目标，请调整站位或换牌")+
                    (damage>0 ? $"\n当前伤害  {damage}" : "");
                aimLabel.text=aimText;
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
                ring.sharedMaterial=borderMaterial;
                ring.startColor=ring.endColor=new Color32(158,79,241,255);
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
                    badge.bar.sizeDelta=new Vector2(138f*unit.Health/unit.MaxHealth,4);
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
            bool friendly=unit.Team==BattleTeam.Ally;
            IvoryRelief.Mount(back,IvoryRelief.Cut.Badge,friendly?IvoryRelief.Ivory:IvoryRelief.Letter,
                friendly?IvoryRelief.Quiet:IvoryRelief.Bronze,2);
            var team = friendly ? IvoryRelief.Blue : IvoryRelief.Bronze;
            var bar=Panel(back,"Health",Vector2.up,0,-35,138f*unit.Health/unit.MaxHealth,4,team);
            var name = Caption(back,unit.DisplayName+"  "+unit.Health,18,9,1,120,32,friendly?IvoryRelief.Letter:Color.white);
            badges.Add(unit,(hp.transform,marker,bar,name,unit.Health));
            name.alignment = TextAnchor.MiddleCenter;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 12;
            name.resizeTextMaxSize = 20;
        }

        private void BuildThreatGrid()
        {
            Array.Clear(threats, 0, threats.Length);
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
        }

        private BattleUnitState FindUnit(GridPosition position) => battle.FindUnit(position);
        private BattleUnitState FindUnitById(string unitId) => battle.FindUnitById(unitId);

        private static string EndMessage(BattleEndReason reason)
        {
            switch (reason)
            {
                case BattleEndReason.EnemiesDefeated: return "敌方全灭，战斗胜利。";
                case BattleEndReason.BossDefeated: return "亚瑟王已倒下，王座讨伐完成。";
                case BattleEndReason.MordredBarBroken: return "击破莫德雷德第一条生命，招募成立。";
                case BattleEndReason.MordredSurvived: return "坚持五轮，莫德雷德承认了挑战者。";
                case BattleEndReason.ProtagonistRetreated: return "主角重伤撤退。";
                case BattleEndReason.RoundLimit: return "轮次耗尽，事件失败。";
                default: return "战斗结束。";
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
            var face=CardSurface.Bind(rect,primary?IvoryRelief.Blue:IvoryRelief.Ivory,IvoryRelief.Bronze);
            var text=CreateText(
                face,
                label,
                17,
                size.y,
                size.x,
                TextAnchor.MiddleCenter,
                primary ? Color.white : IvoryRelief.Letter);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            text.fontStyle=FontStyle.Bold;
            return button;
        }
    }
}
