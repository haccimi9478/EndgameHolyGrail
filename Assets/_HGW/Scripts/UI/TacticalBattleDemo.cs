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
        private static readonly Color TileIdle = HGWPalette.TileIdle;
        private static readonly Color TileThreat = HGWPalette.TileThreat;
        private static readonly Color TileSelect = HGWPalette.TileSelect;
        private static readonly Color AllyColor = HGWPalette.AllyColor;
        private static readonly Color EnemyColor = HGWPalette.EnemyColor;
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
        private readonly Renderer[,] tileRenderers = new Renderer[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
        private readonly SpriteRenderer[,] tileOverlays = new SpriteRenderer[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
        private readonly TextMesh[,] tileLabels = new TextMesh[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
        private readonly Dictionary<GridPosition, GameObject> coverObjects =
            new Dictionary<GridPosition, GameObject>();
        private Sprite tileIdleSprite;
        private Sprite tileMoveSprite;
        private Sprite tileSelectSprite;
        private Sprite tileThreatSprite;
        private Sprite tileBlockedSprite;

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
            if (!battle.DeploymentComplete)
            {
                logText.text = battle.Scenario == BattleScenarioType.SaberFinal
                    ? "决战部署阶段。选择友军并放到左侧两列。深红地格为敌方威胁，王炮每三回合贯穿一行或一列。"
                    : "部署阶段。选择友军并放到左侧两列空格，随后点击“开始战斗”。";
            }
            Refresh();
        }

        private void BuildWorldArena()
        {
            var cameraObject = new GameObject("TacticalBattleCamera", typeof(Camera));
            cameraObject.transform.position = new Vector3(1.8f, 10.5f, -15.5f);
            cameraObject.transform.rotation = Quaternion.Euler(33f, 0f, 0f);
            battleCamera = cameraObject.GetComponent<Camera>();
            battleCamera.orthographic = false;
            battleCamera.fieldOfView = 39f;
            battleCamera.nearClipPlane = 0.1f;
            battleCamera.farClipPlane = 60f;
            battleCamera.clearFlags = CameraClearFlags.SolidColor;
            battleCamera.backgroundColor = HGWPalette.Ink900;
            // The battle HUD receives its own Canvas after the camera is created.

            arenaRoot = new GameObject("TacticalArena3D");
            var lightObject = new GameObject("BattleLight", typeof(Light));
            lightObject.transform.SetParent(arenaRoot.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(52f, -26f, 0f);
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = HGWPalette.FxCore;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;

            CreateBlock("ArenaFloor", new Vector3(0f, -0.16f, 0f), new Vector3(13f, 0.25f, 12f), HGWPalette.Ink900);
            CreateBlock("BackWall", new Vector3(0f, 1.2f, 5f), new Vector3(13f, 2.4f, 0.35f), HGWPalette.Ink700);
            CreateBlock("LeftRuin", new Vector3(-6.2f, 1.4f, 1f), new Vector3(0.5f, 2.8f, 6f), HGWPalette.Ink500);
            CreateBlock("RightRuin", new Vector3(6.2f, 1.4f, 1f), new Vector3(0.5f, 2.8f, 6f), HGWPalette.Ink500);

            tileIdleSprite = HGWArt.Get("ui_tile_idle");
            tileMoveSprite = HGWArt.Get("ui_tile_move");
            tileSelectSprite = HGWArt.Get("ui_tile_select");
            tileThreatSprite = HGWArt.Get("ui_tile_threat");
            tileBlockedSprite = HGWArt.Get("ui_tile_blocked");

            for (var y = 0; y < TacticalBattleState.BoardSize; y++)
            {
                for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                {
                    var tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Tile_{x}_{y}";
                    tile.transform.SetParent(arenaRoot.transform, false);
                    tile.transform.position = ToWorld(x, y, 0.015f);
                    tile.transform.localScale = new Vector3(0.94f, 0.04f, 0.94f);
                    var renderer = tile.GetComponent<Renderer>();
                    renderer.material = MakeMaterial(TileIdle);
                    tileRenderers[x, y] = renderer;
                    var marker = tile.AddComponent<TacticalTileMarker>();
                    marker.Initialize(x, y);
                    var overlay = new GameObject("TileArt");
                    overlay.name = $"TileArt_{x}_{y}";
                    overlay.transform.SetParent(arenaRoot.transform, false);
                    overlay.transform.position = ToWorld(x, y, 0.045f);
                    overlay.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    overlay.transform.localScale = new Vector3(0.94f, 0.94f, 1f);
                    var overlayRenderer = overlay.AddComponent<SpriteRenderer>();
                    overlayRenderer.sprite = tileIdleSprite;
                    overlayRenderer.color = Color.white;
                    overlayRenderer.sortingOrder = -10;
                    tileOverlays[x, y] = overlayRenderer;
                    tileLabels[x, y] = CreateWorldLabel(tile.transform, string.Empty, new Vector3(0f, 0.08f, 0f));
                }
            }

            unitRoot = new GameObject("BattleUnits");
            unitRoot.transform.SetParent(arenaRoot.transform, false);
        }

        private void BuildHud()
        {
            battleCanvasObject = new GameObject("TacticalBattleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            battleCanvas = battleCanvasObject.GetComponent<Canvas>();
            battleCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            battleCanvas.worldCamera = battleCamera;
            battleCanvas.planeDistance = 1f;
            var battleScaler = battleCanvasObject.GetComponent<CanvasScaler>();
            battleScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            battleScaler.referenceResolution = new Vector2(1600, 900);
            battleScaler.matchWidthOrHeight = 0.5f;

            battleRoot = new GameObject("TacticalBattleHud", typeof(RectTransform));
            battleRoot.transform.SetParent(battleCanvas.transform, false);
            var rootRect = battleRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            // The 3D battlefield is rendered by the dedicated battle camera.


            var titleBar = CreateRect("BattleTitleBar", rootRect, new Vector2(1040, 64));
            Anchor(titleBar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -22));
            var titleBarImage = titleBar.gameObject.AddComponent<Image>();
            HGWArt.Apply(titleBarImage, "ui_bar_bg_9s", HGWPalette.Ink800);

            titleText = CreateText(titleBar, "战斗", 28, 58, 880, TextAnchor.MiddleLeft, TextColor);
            Anchor(titleText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -35));
            titleText.fontStyle = FontStyle.Bold;

            roundText = CreateText(rootRect, string.Empty, 19, 52, 440, TextAnchor.MiddleRight, HGWPalette.Gold);
            Anchor(roundText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-35, -35));

            var sidePanel = CreateRect("BattleInfoPanel", rootRect, new Vector2(470, 700));
            sidePanel.anchorMin = sidePanel.anchorMax = new Vector2(1, 0.5f);
            sidePanel.pivot = new Vector2(0.5f, 0.5f);
            sidePanel.anchoredPosition = new Vector2(-255, -20);
            var sidePanelImage = sidePanel.gameObject.AddComponent<Image>();
            HGWArt.Apply(sidePanelImage, "ui_panel_9s_normal", HGWPalette.Ink700);

            selectedText = CreateText(sidePanel, "未选择奕子", 19, 150, 430, TextAnchor.UpperLeft, TextColor);
            Anchor(selectedText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -30));

            logText = CreateText(sidePanel, "点选友军，再点击地面格移动，或点击敌人发动攻击。\n暗红色为敌方下一回合威胁范围。", 17, 150, 430, TextAnchor.UpperLeft, Muted);
            Anchor(logText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -195));

            actionButton = CreateButton(sidePanel, "开始战斗", EndTurn, new Vector2(200, 54), HGWPalette.Gold);
            actionButtonText = actionButton.GetComponentInChildren<Text>();
            Anchor(actionButton.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 32));
            var retreat = CreateButton(sidePanel, "主角撤退", Retreat, new Vector2(180, 54), HGWPalette.DangerBg);
            Anchor(retreat.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(235, 32));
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
                var cover = CreateBlock(
                    $"Cover_{position.X}_{position.Y}",
                    ToWorld(position.X, position.Y, 0.32f),
                    new Vector3(0.78f, 0.64f, 0.78f),
                    HGWPalette.Ink400);
                coverObjects[position] = cover;
            }
        }

        private void Update()
        {
            if (!active || battle == null || battleCamera == null || battle.IsFinished)
            {
                return;
            }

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
            var unit = FindUnit(position);
            if (unit != null && unit.Team == BattleTeam.Ally)
            {
                selectedUnit = unit;
                logText.text = battle.DeploymentComplete
                    ? $"已选择 {unit.DisplayName}。移动与攻击可以分别执行。"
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
            var callback = completed;
            completed = null;
            if (battleRoot != null) Destroy(battleRoot);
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
            roundText.text = $"回合 {battle.Round} / {battle.MaxRounds}　魔力上限 {run.EffectiveManaCap}";
            if (battle.Scenario == BattleScenarioType.SaberFinal)
            {
                roundText.text += battle.BossCharge > 0
                    ? $"　王炮蓄力 {battle.BossCharge}/{TacticalBattleState.BossChargeTurns}"
                    : "　王炮待机";
            }
            if (actionButtonText != null)
            {
                actionButtonText.text = battle.DeploymentComplete ? "结束回合" : "开始战斗";
            }
            var threats = BuildThreatGrid();
            for (var y = 0; y < TacticalBattleState.BoardSize; y++)
            {
                for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                {
                    var position = new GridPosition(x, y);
                    var unit = FindUnit(position);
                    var renderer = tileRenderers[x, y];
                    Sprite overlaySprite;
                    if (battle.IsCover(position))
                    {
                        renderer.material.color = TileIdle;
                        overlaySprite = tileBlockedSprite;
                    }
                    else if (unit != null && unit.IsAlive)
                    {
                        renderer.material.color = unit == selectedUnit ? TileSelect : TileIdle;
                        overlaySprite = unit == selectedUnit ? tileSelectSprite : tileIdleSprite;
                    }
                    else
                    {
                        var isReachable = selectedUnit != null &&
                                          selectedUnit.Position.ManhattanDistance(position) <= selectedUnit.MoveDistance;
                        renderer.material.color = threats[x, y]
                            ? TileThreat
                            : isReachable ? HGWPalette.Teal : TileIdle;
                        overlaySprite = threats[x, y]
                            ? tileThreatSprite
                            : isReachable ? tileMoveSprite : tileIdleSprite;
                    }
                    tileOverlays[x, y].sprite = overlaySprite;
                    tileOverlays[x, y].color = Color.white;
                    tileLabels[x, y].text = $"{(char)('A' + x)}{y + 1}";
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
                    ? "未选择奕子"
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

            var card = new GameObject("StandeeCard");
            card.transform.SetParent(unitObject.transform, false);
            card.transform.localPosition = new Vector3(0f, unit.IsProtagonist ? 1.35f : 1.2f, 0f);
            card.transform.rotation = battleCamera.transform.rotation;

            var targetHeight = unit.IsProtagonist ? 1.65f : 1.35f;
            var body = new GameObject("Standee");
            body.name = "Standee";
            body.transform.SetParent(card.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            var sprite = HGWArt.Get(StandeeArt(unit));
            var bodyRenderer = body.AddComponent<SpriteRenderer>();
            bodyRenderer.sortingOrder = 10;
            bodyRenderer.color = Color.white;
            bodyRenderer.sprite = sprite;
            var targetWidth = unit.IsProtagonist ? 1.1f : 0.9f;
            if (sprite != null)
            {
                var scale = targetHeight / sprite.bounds.size.y;
                targetWidth = sprite.bounds.size.x * scale;
                body.transform.localScale = Vector3.one * scale;
            }
            else
            {
                body.transform.localScale = new Vector3(targetWidth, targetHeight, 1f);
            }
            var width = targetWidth + 0.06f;
            var height = targetHeight + 0.06f;
            AddCardFrame(card.transform, width, height);
            var label = CreateWorldLabel(
                unitObject.transform,
                $"{unit.DisplayName}\n{unit.Health}/{unit.MaxHealth}",
                new Vector3(0f, 2.45f, 0f));
            label.color = TextColor;
        }

        private static string StandeeArt(BattleUnitState unit)
        {
            if (unit.IsProtagonist)
            {
                return "char_standee_master";
            }
            if (unit.Id == "servant")
            {
                return "char_standee_saber";
            }
            if (unit.Id == "enemy_ranged")
            {
                return "char_standee_enemy_ranged";
            }
            if (unit.Team == BattleTeam.Enemy)
            {
                return "char_standee_enemy_melee";
            }
            return unit.Team == BattleTeam.Ally ? "ui_standee_ally" : "ui_standee_enemy";
        }

        private void AddCardFrame(Transform parent, float width, float height)
        {
            const float border = 0.035f;
            AddFrameBar(parent, new Vector3(0f, height * 0.5f, -0.02f), new Vector3(width, border, 0.02f));
            AddFrameBar(parent, new Vector3(0f, -height * 0.5f, -0.02f), new Vector3(width, border, 0.02f));
            AddFrameBar(parent, new Vector3(-width * 0.5f, 0f, -0.02f), new Vector3(border, height, 0.02f));
            AddFrameBar(parent, new Vector3(width * 0.5f, 0f, -0.02f), new Vector3(border, height, 0.02f));
        }

        private void AddFrameBar(Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "CardFrame";
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = localPosition;
            bar.transform.localRotation = Quaternion.identity;
            bar.transform.localScale = localScale;
            bar.GetComponent<Renderer>().sharedMaterial = MakeMaterial(HGWPalette.GoldDeep);
            Destroy(bar.GetComponent<Collider>());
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

        private GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Color color)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(arenaRoot.transform, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().material = MakeMaterial(color);
            var collider = block.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Destroy(collider);
            }
            return block;
        }

        private static Material MakeMaterial(Color color)
        {
            var shader = Shader.Find("Standard");
            var material = shader != null ? new Material(shader) : new Material(Shader.Find("Diffuse"));
            material.color = color;
            return material;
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
            var primary = color == HGWPalette.Gold;
            HGWArt.Apply(
                image,
                primary ? "ui_btn_primary_9s_normal" : "ui_btn_secondary_9s_normal",
                color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = HGWPalette.Select;
            colors.pressedColor = HGWPalette.GoldDeep;
            colors.selectedColor = HGWPalette.Select;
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
