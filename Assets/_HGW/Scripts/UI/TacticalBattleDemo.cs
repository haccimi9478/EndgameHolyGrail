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
        private bool skillConfigOpen;

        private Text titleText;
        private Text roundText;
        private Text selectedText;
        private Text logText;
        private Button actionButton;
        private Text actionButtonText;
        private GameObject skillConfigOverlay;
        private GameObject skillBarRoot;
        private SkillLoadoutState skillLoadout;
        private Text skillBudgetText;
        private Text skillValidationText;
        private Button loadoutConfirmButton;
        private readonly Dictionary<string, Text> skillCountTexts =
            new Dictionary<string, Text>(StringComparer.Ordinal);
        private readonly List<Button> skillButtons = new List<Button>();
        private readonly List<Text> skillButtonTexts = new List<Text>();
        private int selectedSkillIndex = -1;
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
            ShowSkillConfiguration();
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

        private void ShowSkillConfiguration()
        {
            skillConfigOpen = true;
            arenaRoot.SetActive(false);
            skillLoadout = new SkillLoadoutState(run.EffectiveManaCap, SaberSkillCatalog.All);
            skillLoadout.SetRecommendedLoadout();
            skillConfigOverlay = new GameObject(
                "SkillConfigurationOverlay",
                typeof(RectTransform),
                typeof(Image));
            skillConfigOverlay.transform.SetParent(battleRoot.transform, false);
            var overlayRect = skillConfigOverlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
            var overlayImage = skillConfigOverlay.GetComponent<Image>();
            overlayImage.color = new Color(
                HGWPalette.Ink900.r,
                HGWPalette.Ink900.g,
                HGWPalette.Ink900.b,
                0.94f);

            var panel = CreateRect("SkillConfigurationPanel", skillConfigOverlay.transform, new Vector2(1120, 780));
            Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            var panelImage = panel.gameObject.AddComponent<Image>();
            HGWArt.Apply(panelImage, "ui_panel_9s_normal", HGWPalette.Ink700);

            var title = CreateText(
                panel,
                "战前技能组配置",
                34,
                56,
                960,
                TextAnchor.MiddleCenter,
                HGWPalette.Gold);
            Anchor(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -42));
            title.fontStyle = FontStyle.Bold;

            skillBudgetText = CreateText(
                panel,
                string.Empty,
                18,
                42,
                960,
                TextAnchor.MiddleCenter,
                HGWPalette.TextHi);
            Anchor(skillBudgetText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -92));

            for (var index = 0; index < SaberSkillCatalog.All.Count; index++)
            {
                BuildSkillConfigurationRow(panel, SaberSkillCatalog.All[index], index);
            }

            skillValidationText = CreateText(
                panel,
                string.Empty,
                16,
                32,
                900,
                TextAnchor.MiddleCenter,
                HGWPalette.Muted);
            Anchor(skillValidationText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 122));

            loadoutConfirmButton = CreateButton(
                panel,
                "确认技能组并进入部署",
                ConfirmSkillLoadout,
                new Vector2(330, 58),
                HGWPalette.Gold);
            Anchor(
                loadoutConfirmButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0),
                new Vector2(0.5f, 0),
                new Vector2(0, 46));

            actionButton.interactable = false;
            RefreshSkillConfiguration();
        }

        private void BuildSkillConfigurationRow(
            Transform panel,
            BattleSkillDefinition definition,
            int index)
        {
            var row = CreateRect($"SkillRow_{definition.Id}", panel, new Vector2(1010, 92));
            Anchor(
                row,
                new Vector2(0.5f, 1),
                new Vector2(0.5f, 1),
                new Vector2(0, -132 - index * 102));
            var rowImage = row.gameObject.AddComponent<Image>();
            HGWArt.Apply(rowImage, "ui_panel_9s_sunken", HGWPalette.Ink600);

            var iconRect = CreateRect("Icon", row, new Vector2(48, 48));
            Anchor(iconRect, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0));
            var icon = iconRect.gameObject.AddComponent<Image>();
            HGWArt.ApplyIcon(icon, definition.IconName, HGWPalette.Gold);
            icon.raycastTarget = false;

            var skillName = CreateText(
                row,
                definition.DisplayName + (definition.IsNoblePhantasm ? "  [宝具]" : string.Empty),
                20,
                30,
                560,
                TextAnchor.MiddleLeft,
                HGWPalette.Gold);
            Anchor(skillName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(82, -12));

            var description = CreateText(
                row,
                definition.Description + $"  单张 {definition.ManaCost} 魔力",
                15,
                48,
                670,
                TextAnchor.UpperLeft,
                Muted);
            Anchor(description.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(82, -42));

            var minus = CreateButton(
                row,
                "−",
                () => AdjustSkillCount(definition.Id, -1),
                new Vector2(50, 48),
                HGWPalette.Ink800);
            Anchor(minus.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-190, 0));

            var count = CreateText(
                row,
                "0",
                22,
                48,
                70,
                TextAnchor.MiddleCenter,
                HGWPalette.TextHi);
            Anchor(count.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-132, 0));
            skillCountTexts[definition.Id] = count;

            var plus = CreateButton(
                row,
                "+",
                () => AdjustSkillCount(definition.Id, 1),
                new Vector2(50, 48),
                HGWPalette.Gold);
            Anchor(plus.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-66, 0));
        }

        private void AdjustSkillCount(string skillId, int delta)
        {
            if (skillLoadout.TryChangeCount(skillId, delta, out var reason))
            {
                skillValidationText.text = string.Empty;
            }
            else if (!string.IsNullOrEmpty(reason))
            {
                skillValidationText.text = reason;
            }
            RefreshSkillConfiguration();
        }

        private void RefreshSkillConfiguration()
        {
            if (skillLoadout == null)
            {
                return;
            }

            skillBudgetText.text =
                $"战中魔力 {skillLoadout.BattleManaCap}　配置预算 {skillLoadout.ConfiguredCost}" +
                $" / {skillLoadout.ManaBudget}　卡牌 {skillLoadout.TotalCards} 张";
            foreach (var definition in SaberSkillCatalog.All)
            {
                var count = skillLoadout.GetCount(definition.Id);
                if (skillCountTexts.TryGetValue(definition.Id, out var text))
                {
                    text.text = count + " / " + definition.MaxCopies;
                }
            }

            loadoutConfirmButton.interactable = skillLoadout.IsValid;
            if (!skillLoadout.IsValid && string.IsNullOrEmpty(skillValidationText.text))
            {
                skillValidationText.text = "至少配置一张技能卡，且总魔力不得超过预算。";
            }
        }

        private void ConfirmSkillLoadout()
        {
            if (skillLoadout == null || !skillLoadout.IsValid)
            {
                return;
            }

            battle.ConfigureSkillLoadout(skillLoadout);
            skillConfigOpen = false;
            arenaRoot.SetActive(true);
            actionButton.interactable = true;
            if (skillConfigOverlay != null)
            {
                Destroy(skillConfigOverlay);
            }
            BuildSkillBar();
            logText.text = "技能组已配置。现在部署主角与英灵，点击“开始战斗”进入正式回合。";
            Refresh();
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
            barRect.sizeDelta = new Vector2(920, 104);
            var barImage = skillBarRoot.GetComponent<Image>();
            HGWArt.Apply(barImage, "ui_panel_9s_normal", HGWPalette.Ink800);

            for (var index = 0; index < battle.Skills.Count; index++)
            {
                var captured = index;
                var stack = battle.Skills[index];
                var button = CreateButton(
                    skillBarRoot.transform,
                    stack.Definition.DisplayName,
                    () => SelectSkill(captured),
                    new Vector2(166, 72),
                    HGWPalette.Ink600);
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
            if (!active || skillConfigOpen || battle == null || battleCamera == null || battle.IsFinished)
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
            if (!active || skillConfigOpen || battle == null || battle.IsFinished)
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
            roundText.text = skillConfigOpen
                ? "战前技能组配置"
                : $"回合 {battle.Round}/{battle.MaxRounds}　魔 {battle.Mana}/{battle.MaxMana}" +
                  $"　技能 {battle.SkillCardsUsedThisRound}/{TacticalBattleState.MaxSkillCardsPerRound}" +
                  $"　宝具 {battle.NoblePhantasmEnergy}/{TacticalBattleState.MaxNoblePhantasmEnergy}";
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
            if (!skillConfigOpen)
            {
                RefreshSkillBar();
            }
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
                    Sprite overlaySprite;
                    var validSkillTile = IsValidSkillTile(
                        selectedSkill,
                        skillActor,
                        position,
                        unit);
                    if (validSkillTile)
                    {
                        renderer.material.color = HGWPalette.GoldDeep;
                        overlaySprite = tileSelectSprite;
                    }
                    else if (battle.IsCover(position))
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
