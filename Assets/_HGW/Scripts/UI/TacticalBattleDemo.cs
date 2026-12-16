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
    public sealed class TacticalBattleDemo : MonoBehaviour
    {
        private static readonly Color TextColor = HGWPalette.TextColor;
        private static readonly Color Muted = HGWPalette.Muted;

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
        private Text roundText;
        private Text selectedText;
        private Text logText;
        private Button actionButton;
        private Text actionButtonText;
        private GameObject skillBarRoot;
        private readonly List<Button> skillButtons = new List<Button>();
        private readonly List<Text> skillButtonTexts = new List<Text>();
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
            BuildHud();
            CreateBattle();
            BuildCoverVisuals();
            selectedUnit = null;
            selectedSkillIndex = -1;
            run.Kit.Apply(battle, run.EffectiveManaCap);
            BuildSkillBar();
            if (!battle.DeploymentComplete)
            {
                logText.text = battle.Scenario == BattleScenarioType.SaberFinal
                    ? "决战部署阶段。选择友军并放到左侧两列。红色地格为敌方威胁，王炮每三回合贯穿一行或一列。"
                    : "部署阶段。选择友军并放到左侧两列空格，随后点击“开始战斗”。";
            }
            Refresh();
        }

        private MaterialPropertyBlock tint;
        private static readonly Color Navy = new Color32(17,43,65,251);
        private static readonly Color Blue = new Color32(37,76,99,255);
        private static readonly Color Gilt = new Color32(245,198,116,255);
        private static readonly Color Aqua = new Color32(40,203,213,255);
        private static readonly Color Coral = new Color32(239,101,95,255);

        private void BuildWorldArena()
        {
            tint = new MaterialPropertyBlock();
            battleCamera = new GameObject("TacticalBattleCamera").AddComponent<Camera>();
            battleCamera.orthographic = true;
            battleCamera.transform.rotation = Quaternion.Euler(61,0,0);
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

        private void FrameBoard()
        {
            // Match the CanvasScaler Expand mode, leaving the right column for commands.
            float aspect = battleCamera.aspect;
            float uiWidth = Mathf.Max(1600,900*aspect);
            float uiHeight = uiWidth/aspect;
            float available = uiWidth-390;
            float size = .5f*uiHeight*Mathf.Max(10.7f/available,8.85f/(uiHeight-181));
            battleCamera.orthographicSize = size;
            var cam = battleCamera.transform;
            cam.position = new Vector3(390*size/uiHeight,0,0)-cam.up*(42*size/uiHeight)-cam.forward*21;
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
            var header = Panel(root,"BattleTitleBar",Vector2.up,22,-18,426,58,Navy);
            Panel(header,"Rule",Vector2.up,0,0,5,58,Gilt);
            titleText = Caption(header,"",24,22,0,396,58,TextColor);
            titleText.fontStyle = FontStyle.Bold;

            var side = Panel(root,"BattleInfoPanel",Vector2.one,-22,-18,354,642,Navy);
            Panel(side,"Rule",Vector2.up,0,0,354,3,Gilt);
            Caption(side,"潮 汐 圣 庭",26,22,12,310,43,Gilt).fontStyle = FontStyle.Bold;
            roundText = Caption(side,"",18,22,58,314,84,TextColor);
            Panel(side,"Rule",Vector2.up,22,-149,310,1,Blue);
            selectedText = Caption(side,"",19,22,163,312,129,TextColor);
            selectedText.alignment = TextAnchor.UpperLeft;
            logText = Caption(side,"",17,22,294,310,113,Muted);
            logText.alignment = TextAnchor.UpperLeft;
            for(int i=0;i<3;i++)
            {
                Panel(side,"Key",Vector2.up,22+105*i,-423,14,14,new[]{Aqua,Coral,Gilt}[i]);
                Caption(side,new[]{"可移动","威胁区","已选中"}[i],16,44+105*i,409,80,41,TextColor);
            }
            Panel(side,"Rule",Vector2.up,22,-461,310,1,Blue);
            var summon = CreateButton(side,"召唤龙牙兵   ·   龙牙 1",SummonDragon,new Vector2(310,48),Blue);
            Anchor((RectTransform)summon.transform,Vector2.zero,Vector2.zero,new Vector2(22,103));
            actionButton = CreateButton(side,"开始战斗",EndTurn,new Vector2(168,58),Gilt);
            actionButtonText = actionButton.GetComponentInChildren<Text>();
            Anchor((RectTransform)actionButton.transform,Vector2.zero,Vector2.zero,new Vector2(22,25));
            var retreat = CreateButton(side,"主角撤退",Retreat,new Vector2(130,58),new Color32(123,52,61,255));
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

        private void SummonDragon()
        {
            if (!active || battle == null) return;
            battle.TrySummonDragonSoldier(run, out var message);
            logText.text = message + $" 剩余龙牙：{run.DragonTeeth}。";
            Refresh();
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

        private void BuildSkillBar()
        {
            if (skillBarRoot != null)
            {
                Destroy(skillBarRoot);
            }
            skillButtons.Clear();
            skillButtonTexts.Clear();

            skillBarRoot = new GameObject("BattleSkillBar", typeof(RectTransform), typeof(Image));
            skillBarRoot.transform.SetParent(battleRoot.transform, false);
            var barRect = skillBarRoot.GetComponent<RectTransform>();
            Anchor(barRect, new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 22));
            barRect.sizeDelta = new Vector2(24+174*battle.Skills.Count, 96);
            var barImage = skillBarRoot.GetComponent<Image>();
            barImage.color = Navy;

            for (var index = 0; index < battle.Skills.Count; index++)
            {
                var captured = index;
                var stack = battle.Skills[index];
                var button = CreateButton(
                    skillBarRoot.transform,
                    stack.Definition.DisplayName,
                    () => SelectSkill(captured),
                    new Vector2(166, 72),
                    Blue);
                Anchor(
                    button.GetComponent<RectTransform>(),
                    new Vector2(0, 0.5f),
                    new Vector2(0, 0.5f),
                    new Vector2(16 + index * 174, 0));
                skillButtons.Add(button);
                skillButtonTexts.Add(button.GetComponentInChildren<Text>());
            }
            RefreshSkillBar();
        }

        private void SelectSkill(int index)
        {
            if (selectedSkillIndex == index)
            {
                selectedSkillIndex = -1;
                logText.text = "已取消技能选择。";
                Refresh();
                return;
            }

            if (index < 0 || index >= battle.Skills.Count)
            {
                return;
            }
            var stack = battle.Skills[index];
            if (!stack.IsReady)
            {
                logText.text = stack.CooldownRemaining > 0
                    ? $"{stack.Definition.DisplayName}仍需冷却 {stack.CooldownRemaining} 回合。"
                    : $"{stack.Definition.DisplayName}的技能卡已经用完。";
                return;
            }
            selectedSkillIndex = index;
            logText.text = stack.Definition.Target == BattleSkillTarget.Enemy
                ? $"已选择{stack.Definition.DisplayName}。点击范围内敌人释放。"
                : stack.Definition.Target == BattleSkillTarget.Ally
                    ? $"已选择{stack.Definition.DisplayName}。点击范围内友军释放。"
                    : $"已选择{stack.Definition.DisplayName}。点击两格内空格移动英灵。";
            Refresh();
        }

        private void RefreshSkillBar()
        {
            for (var index = 0; index < skillButtons.Count; index++)
            {
                var stack = battle.Skills[index];
                var canUse = stack.IsReady &&
                             battle.Mana >= stack.Definition.ManaCost &&
                             battle.SkillCardsUsedThisRound < TacticalBattleState.MaxSkillCardsPerRound &&
                             (!stack.Definition.IsNoblePhantasm ||
                              battle.NoblePhantasmEnergy >= TacticalBattleState.MaxNoblePhantasmEnergy);
                skillButtons[index].interactable = canUse;
                skillButtonTexts[index].text =
                    $"{stack.Definition.DisplayName}\n余 {stack.UsesRemaining}/{stack.CardCount} · {stack.Definition.ManaCost} 魔";
                skillButtonTexts[index].color = index == selectedSkillIndex
                    ? HGWPalette.Gold
                    : canUse ? TextColor : HGWPalette.TextDis;
            }
        }

        private void Update()
        {
            if (!active || battle == null || battleCamera == null || battle.IsFinished)
            {
                return;
            }

            FrameBoard();
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (!Input.GetMouseButtonDown(0))
            {
                return;
            }

            var ray = battleCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 60f))
            {
                return;
            }

            var marker = hit.collider.GetComponentInParent<TacticalTileMarker>();
            if (marker != null)
            {
                OnTileClicked(marker.X, marker.Y);
            }
        }

        private void OnTileClicked(int x, int y)
        {
            var position = new GridPosition(x, y);
            if (selectedSkillIndex >= 0)
            {
                if (battle.TryUseSkill(selectedSkillIndex, position, out var skillMessage))
                {
                    selectedSkillIndex = -1;
                }
                logText.text = skillMessage;
                EvaluateFinish();
                Refresh();
                return;
            }

            var unit = FindUnit(position);
            if (unit != null && unit.Team == BattleTeam.Ally)
            {
                selectedUnit = unit;
                logText.text = battle.DeploymentComplete
                    ? unit.IsAutomatic ? "龙牙兵自动绕开障碍，接近最近可到达的攻击位置并攻击。" : $"已选择 {unit.DisplayName}。移动与攻击可以分别执行。"
                    : $"已选择 {unit.DisplayName}。点击己方左侧两列的空格完成部署。";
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
                    logText.text = $"{selectedUnit.DisplayName} 已部署到 ({x + 1}, {y + 1})。";
                }
                else
                {
                    logText.text = "部署阶段只能把友军放在左侧两列空格。";
                }
                Refresh();
                return;
            }

            if (selectedUnit.IsAutomatic)
            {
                logText.text = "龙牙兵在回合结束时自动行动：绕开障碍接近可攻击位置。";
                return;
            }

            if (unit != null && unit.Team == BattleTeam.Enemy)
            {
                logText.text = battle.TryAttack(selectedUnit, unit)
                    ? $"{selectedUnit.DisplayName} 攻击 {unit.DisplayName}，剩余生命 {unit.Health}。"
                    : "目标不在范围，或本回合已经攻击。";
            }
            else if (unit == null)
            {
                logText.text = battle.TryMove(selectedUnit, position)
                    ? $"{selectedUnit.DisplayName} 移动到 ({x + 1}, {y + 1})。"
                    : "该格不可到达，或本回合已经移动。";
            }

            EvaluateFinish();
            Refresh();
        }

        private void EndTurn()
        {
            if (!active || battle == null || battle.IsFinished)
            {
                return;
            }

            if (!battle.DeploymentComplete)
            {
                battle.CompleteDeployment();
                selectedUnit = null;
                logText.text = "部署完成。选择友军移动或攻击，然后结束回合。";
                Refresh();
                return;
            }

            selectedUnit = null;
            battle.EndPlayerTurn();
            logText.text = battle.IsFinished
                ? EndMessage(battle.EndReason)
                : $"敌方行动完成。进入第 {battle.Round} 回合。";
            EvaluateFinish();
            Refresh();
        }

        private void Retreat()
        {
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
            if (titleText == null || battle == null)
            {
                return;
            }

            titleText.text = $"{ScenarioLabel(battle.Scenario)}  ·  {mapEvent.Title}";
            roundText.text = $"回合   {battle.Round}/{battle.MaxRounds}        魔力   {battle.Mana}/{battle.MaxMana}\n" +
                  $"技能   {battle.SkillCardsUsedThisRound}/{TacticalBattleState.MaxSkillCardsPerRound}        宝具   {battle.NoblePhantasmEnergy}/{TacticalBattleState.MaxNoblePhantasmEnergy}";
            if (battle.Scenario == BattleScenarioType.SaberFinal)
            {
                roundText.text += battle.BossCharge > 0
                    ? $"\n王炮蓄力 {battle.BossCharge}/{TacticalBattleState.BossChargeTurns}"
                    : "\n王炮待机";
            }
            if (actionButtonText != null)
            {
                actionButtonText.text = battle.DeploymentComplete ? "结束回合" : "开始战斗";
            }
            RefreshSkillBar();
            BattleSkillStack selectedSkill = selectedSkillIndex >= 0 &&
                                             selectedSkillIndex < battle.Skills.Count
                ? battle.Skills[selectedSkillIndex]
                : null;
            var skillActor = selectedSkill == null
                ? null
                : FindUnitById(selectedSkill.Definition.OwnerId);
            var threats = BuildThreatGrid();
            for (var y = 0; y < TacticalBattleState.BoardSize; y++)
            {
                for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                {
                    var position = new GridPosition(x, y);
                    var unit = FindUnit(position);
                    var renderer = tileRenderers[x, y];
                    bool skill = IsValidSkillTile(selectedSkill,skillActor,position,unit);
                    bool reachable = !battle.DeploymentComplete ? x<2 :
                        selectedUnit != null && !selectedUnit.HasMoved && !selectedUnit.IsAutomatic &&
                        selectedUnit.Position.ManhattanDistance(position)<=selectedUnit.MoveDistance;
                    Color color = (x+y)%2==0 ? new Color32(202,216,226,255) : new Color32(239,235,218,255);
                    if (skill || unit!=null && unit==selectedUnit) color = Gilt;
                    else if (battle.IsCover(position)) color = Blue;
                    else if (unit==null)
                    {
                        if (threats[x,y]) color = Coral;
                        else if (reachable) color = battle.DeploymentComplete ? Aqua : new Color32(124,208,210,255);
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
            if (!battle.DeploymentComplete)
            {
                selectedText.text = selectedUnit == null
                    ? "部署阶段\n选择左侧友军，再点击左侧两列空格"
                    : $"部署 {selectedUnit.DisplayName}\n点击左侧两列空格调整位置";
            }
            else
            {
                selectedText.text = selectedUnit == null
                    ? "选择一名友军"
                    : $"{selectedUnit.DisplayName}\n生命 {selectedUnit.Health}/{selectedUnit.MaxHealth}" +
                      $"　护盾 {selectedUnit.Shield}\n血条 {selectedUnit.HealthBars}/{selectedUnit.InitialHealthBars}" +
                      $"\n攻击 {selectedUnit.Attack}　射程 {selectedUnit.AttackRange}" +
                      $"\n移动 {selectedUnit.MoveDistance}　已移动 {(selectedUnit.HasMoved ? "是" : "否")}" +
                      $"　已攻击 {(selectedUnit.HasAttacked ? "是" : "否")}";
            }
        }

        private void RefreshUnits()
        {
            for (var index = unitRoot.transform.childCount - 1; index >= 0; index--)
            {
                unitRoot.transform.GetChild(index).gameObject.SetActive(false);
                Destroy(unitRoot.transform.GetChild(index).gameObject);
            }

            foreach (var unit in battle.Allies) CreateUnitVisual(unit);
            foreach (var unit in battle.Enemies) CreateUnitVisual(unit);
        }

        private void CreateUnitVisual(BattleUnitState unit)
        {
            if (!unit.IsAlive)
            {
                return;
            }

            var unitObject = new GameObject(unit.DisplayName);
            unitObject.transform.SetParent(unitRoot.transform, false);
            unitObject.transform.position = ToWorld(unit.Position.X, unit.Position.Y, 0f);

            var asset = unit.Id switch
            {
                "master" => "Pilgrim",
                "servant" => "Vanguard",
                "mordred" or "mordred_ally" => "Thorn",
                "arthur" => "Crown",
                "enemy_ranged" or "agravain" => "Oracle",
                _ => "Warden"
            };
            var model = Instantiate(Resources.Load<GameObject>("IslandPieces/" + asset), unitObject.transform);
            model.transform.localPosition = Vector3.up * .06f;
            model.transform.localRotation = Quaternion.Euler(0, unit.Team == BattleTeam.Ally ? 138 : 218, 0);
            model.transform.localScale *= unit.Id == "arthur" ? 1.1f : .93f;
            var marker = unitObject.AddComponent<TacticalTileMarker>();
            marker.Initialize(unit.Position.X,unit.Position.Y);
            var collider = unitObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up*.39f;
            collider.size = new Vector3(.55f,.77f,.46f);
            var hp = new GameObject("Health",typeof(RectTransform),typeof(Canvas));
            hp.transform.SetParent(unitObject.transform,false);
            hp.transform.localPosition = Vector3.up*(unit.Id=="arthur"?1.55f:1.29f);
            hp.transform.rotation = battleCamera.transform.rotation;
            hp.transform.localScale = Vector3.one*.0071f;
            hp.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)hp.transform;
            root.sizeDelta = new Vector2(138,38);
            var back = Panel(root,"Plate",Vector2.up,0,0,138,38,Navy);
            var team = unit.Team==BattleTeam.Ally ? Aqua : Coral;
            Panel(back,"Health",Vector2.up,0,-32,138f*unit.Health/unit.MaxHealth,6,team);
            var name = Caption(back,unit.DisplayName+"  "+unit.Health,20,0,0,138,32,TextColor);
            name.alignment = TextAnchor.MiddleCenter;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 12;
            name.resizeTextMaxSize = 20;
        }

        private bool[,] BuildThreatGrid()
        {
            var threats = new bool[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
            if (!battle.DeploymentComplete)
            {
                return threats;
            }
            foreach (var enemy in battle.Enemies)
            {
                if (!enemy.IsAlive) continue;
                var target = FindNearestAlly(enemy);
                if (target == null) continue;
                var origin = enemy.Position;
                if (origin.ManhattanDistance(target.Position) > enemy.AttackRange)
                {
                    origin = StepToward(origin, target.Position);
                }
                for (var y = 0; y < TacticalBattleState.BoardSize; y++)
                {
                    for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                    {
                        if (origin.ManhattanDistance(new GridPosition(x, y)) <= enemy.AttackRange)
                            threats[x, y] = true;
                    }
                }
            }
            return threats;
        }

        private BattleUnitState FindNearestAlly(BattleUnitState enemy)
        {
            BattleUnitState best = null;
            var distance = int.MaxValue;
            foreach (var ally in battle.Allies)
            {
                if (!ally.IsAlive) continue;
                var current = enemy.Position.ManhattanDistance(ally.Position);
                if (current < distance)
                {
                    distance = current;
                    best = ally;
                }
            }
            return best;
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

        private bool IsValidSkillTile(
            BattleSkillStack stack,
            BattleUnitState actor,
            GridPosition position,
            BattleUnitState target)
        {
            if (stack == null || actor == null)
            {
                return false;
            }

            var definition = stack.Definition;
            if (definition.Target == BattleSkillTarget.Enemy)
            {
                return target != null && target.Team == BattleTeam.Enemy &&
                       actor.Position.ManhattanDistance(position) <= definition.Range;
            }
            if (definition.Target == BattleSkillTarget.Ally)
            {
                return target != null && target.Team == BattleTeam.Ally &&
                       actor.Position.ManhattanDistance(position) <= definition.Range;
            }
            return target == null && !battle.IsCover(position) &&
                   actor.Position.ManhattanDistance(position) <= definition.MoveDistance;
        }

        private static GridPosition StepToward(GridPosition from, GridPosition target)
        {
            var dx = target.X - from.X;
            var dy = target.Y - from.Y;
            if (Math.Abs(dx) >= Math.Abs(dy) && dx != 0)
                return new GridPosition(from.X + Math.Sign(dx), from.Y);
            return dy == 0 ? from : new GridPosition(from.X, from.Y + Math.Sign(dy));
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
            var image = rect.gameObject.AddComponent<Image>();
            var primary = color == Gilt;
            image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.2f,1.2f,1.2f);
            colors.pressedColor = HGWPalette.GoldDeep;
            colors.selectedColor = Color.white;
            colors.disabledColor = HGWPalette.TextDis;
            colors.colorMultiplier = 1f;
            button.colors = colors;
            var text = CreateText(
                rect,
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
            return button;
        }
    }
}
