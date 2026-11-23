using System;
using HGW.Challenge;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed class TacticalBattleDemo : MonoBehaviour
    {
        private static readonly Color TileIdle = new Color(0.14f, 0.18f, 0.20f, 1f);
        private static readonly Color TileThreat = new Color(0.31f, 0.10f, 0.10f, 1f);
        private static readonly Color TileSelect = new Color(0.62f, 0.42f, 0.18f, 1f);
        private static readonly Color AllyColor = new Color(0.20f, 0.48f, 0.70f, 1f);
        private static readonly Color EnemyColor = new Color(0.68f, 0.24f, 0.20f, 1f);
        private static readonly Color TextColor = new Color(0.95f, 0.92f, 0.84f, 1f);
        private static readonly Color Muted = new Color(0.68f, 0.67f, 0.63f, 1f);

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
        private readonly Renderer[,] tileRenderers = new Renderer[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
        private readonly TextMesh[,] tileLabels = new TextMesh[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];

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
            battleCamera.backgroundColor = new Color(0.018f, 0.025f, 0.035f, 1f);
            // The battle HUD receives its own Canvas after the camera is created.

            arenaRoot = new GameObject("TacticalArena3D");
            var lightObject = new GameObject("BattleLight", typeof(Light));
            lightObject.transform.SetParent(arenaRoot.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(52f, -26f, 0f);
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.91f, 0.77f, 1f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;

            CreateBlock("ArenaFloor", new Vector3(0f, -0.16f, 0f), new Vector3(13f, 0.25f, 12f), new Color(0.06f, 0.075f, 0.08f, 1f));
            CreateBlock("BackWall", new Vector3(0f, 1.2f, 5f), new Vector3(13f, 2.4f, 0.35f), new Color(0.10f, 0.11f, 0.11f, 1f));
            CreateBlock("LeftRuin", new Vector3(-6.2f, 1.4f, 1f), new Vector3(0.5f, 2.8f, 6f), new Color(0.14f, 0.13f, 0.11f, 1f));
            CreateBlock("RightRuin", new Vector3(6.2f, 1.4f, 1f), new Vector3(0.5f, 2.8f, 6f), new Color(0.14f, 0.13f, 0.11f, 1f));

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


            titleText = CreateText(rootRect, "战斗", 28, 58, 880, TextAnchor.MiddleLeft, TextColor);
            Anchor(titleText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -35));
            titleText.fontStyle = FontStyle.Bold;

            roundText = CreateText(rootRect, string.Empty, 19, 52, 440, TextAnchor.MiddleRight, new Color(0.86f, 0.60f, 0.25f, 1f));
            Anchor(roundText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-35, -35));

            var sidePanel = CreateRect("BattleInfoPanel", rootRect, new Vector2(470, 700));
            sidePanel.anchorMin = sidePanel.anchorMax = new Vector2(1, 0.5f);
            sidePanel.pivot = new Vector2(0.5f, 0.5f);
            sidePanel.anchoredPosition = new Vector2(-255, -20);
            sidePanel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.095f, 0.12f, 0.96f);

            selectedText = CreateText(sidePanel, "未选择奕子", 19, 150, 430, TextAnchor.UpperLeft, TextColor);
            Anchor(selectedText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -30));

            logText = CreateText(sidePanel, "点选友军，再点击地面格移动，或点击敌人发动攻击。\n暗红色为敌方下一回合威胁范围。", 17, 150, 430, TextAnchor.UpperLeft, Muted);
            Anchor(logText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -195));

            var endTurn = CreateButton(sidePanel, "结束回合", EndTurn, new Vector2(200, 54), new Color(0.72f, 0.45f, 0.18f, 1f));
            Anchor(endTurn.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 32));
            var retreat = CreateButton(sidePanel, "主角撤退", Retreat, new Vector2(180, 54), new Color(0.31f, 0.16f, 0.18f, 1f));
            Anchor(retreat.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(235, 32));
        }

        private void CreateBattle()
        {
            battle = new TacticalBattleState(8);
            battle.AddUnit(new BattleUnitState("master", "主角", BattleTeam.Ally, new GridPosition(1, 3), 120, 30, 3, 2, true));
            battle.AddUnit(new BattleUnitState("servant", "英灵", BattleTeam.Ally, new GridPosition(1, 4), 160, 40, 2, 2));
            battle.AddUnit(new BattleUnitState("enemy_melee", run.Day >= 4 ? "幻影剑士" : "敌对使魔", BattleTeam.Enemy, new GridPosition(6, 3), 100, 22, 1, 1));
            battle.AddUnit(new BattleUnitState("enemy_ranged", run.Day >= 4 ? "幻影弓手" : "哨戒魔兽", BattleTeam.Enemy, new GridPosition(5, 5), 80, 18, 2, 1));
            if (run.Day >= 4)
            {
                battle.AddUnit(new BattleUnitState("enemy_extra", "幻影枪兵", BattleTeam.Enemy, new GridPosition(6, 1), 115, 24, 2, 1));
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
                logText.text = $"已选择 {unit.DisplayName}。移动与攻击可以分别执行。";
                Refresh();
                return;
            }

            if (selectedUnit == null)
            {
                logText.text = "请先点选一名友军。";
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
                Finish(battle.EndReason == BattleEndReason.EnemiesDefeated, battle.EndReason);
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

            titleText.text = $"战术战斗  ·  {mapEvent.Title}";
            roundText.text = $"回合 {battle.Round} / {battle.MaxRounds}　魔力上限 {run.EffectiveManaCap}";
            var threats = BuildThreatGrid();
            for (var y = 0; y < TacticalBattleState.BoardSize; y++)
            {
                for (var x = 0; x < TacticalBattleState.BoardSize; x++)
                {
                    var position = new GridPosition(x, y);
                    var unit = FindUnit(position);
                    var renderer = tileRenderers[x, y];
                    if (unit != null && unit.IsAlive)
                    {
                        renderer.material.color = unit == selectedUnit ? TileSelect : TileIdle;
                    }
                    else
                    {
                        renderer.material.color = threats[x, y] ? TileThreat : TileIdle;
                    }
                    tileLabels[x, y].text = $"{(char)('A' + x)}{y + 1}";
                }
            }

            RefreshUnits();
            selectedText.text = selectedUnit == null
                ? "未选择奕子"
                : $"{selectedUnit.DisplayName}\n生命 {selectedUnit.Health}/{selectedUnit.MaxHealth}\n攻击 {selectedUnit.Attack}　射程 {selectedUnit.AttackRange}\n移动 {selectedUnit.MoveDistance}　已移动 {(selectedUnit.HasMoved ? "是" : "否")}　已攻击 {(selectedUnit.HasAttacked ? "是" : "否")}";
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

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = unit.DisplayName;
            body.transform.SetParent(unitRoot.transform, false);
            body.transform.position = ToWorld(unit.Position.X, unit.Position.Y, 0.65f);
            body.transform.localScale = unit.IsProtagonist ? new Vector3(0.42f, 0.62f, 0.42f) : new Vector3(0.36f, 0.5f, 0.36f);
            var renderer = body.GetComponent<Renderer>();
            renderer.material = MakeMaterial(unit.Team == BattleTeam.Ally ? AllyColor : EnemyColor);
            Destroy(body.GetComponent<Collider>());
            var label = CreateWorldLabel(body.transform, $"{unit.DisplayName}\n{unit.Health}/{unit.MaxHealth}", new Vector3(0f, 1.2f, 0f));
            label.color = TextColor;
        }

        private bool[,] BuildThreatGrid()
        {
            var threats = new bool[TacticalBattleState.BoardSize, TacticalBattleState.BoardSize];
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
                case BattleEndReason.ProtagonistRetreated: return "主角重伤撤退。";
                case BattleEndReason.RoundLimit: return "回合耗尽，事件失败。";
                default: return "战斗结束。";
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
            image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var text = CreateText(rect, label, 17, size.y, size.x, TextAnchor.MiddleCenter, TextColor);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
            return button;
        }
    }
}
