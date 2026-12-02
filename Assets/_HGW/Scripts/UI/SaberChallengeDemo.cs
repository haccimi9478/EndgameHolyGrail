using System.Collections.Generic;
using System.Text;
using HGW.Challenge;
using HGW.Core;
using HGW.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed class SaberChallengeDemo : MonoBehaviour
    {
        private static readonly Color Navy = HGWPalette.Navy;
        private static readonly Color Panel = HGWPalette.Panel;
        private static readonly Color Gold = HGWPalette.Gold;
        private static readonly Color TextColor = HGWPalette.TextColor;
        private static readonly Color Muted = HGWPalette.Muted;
        private static readonly Color Success = HGWPalette.Success;

        private static Font uiFont;

        private ChallengeRunState run;
        private SeededRandomSource random;
        private Camera mapCamera;
        private GameObject worldRoot;
        private Canvas canvas;
        private GameObject setupOverlay;
        private GameObject challengeResultOverlay;
        private RectTransform markerRoot;
        private readonly List<EventMarkerView> markers = new List<EventMarkerView>();
        private readonly List<Text> timelineTexts = new List<Text>();

        private Text headerText;
        private Text resourceText;
        private Text statusText;
        private Text eventTitleText;
        private Text eventDescriptionText;
        private Text eventMetaText;
        private Text timelineTitleText;
        private HGWIllustrationSlot eventIllustration;
        private Button confirmSetupButton;
        private int selectedRelic = -1;
        private int selectedSite = -1;
        private ActorRole selectedActor = ActorRole.Master;
        private int selectedSlot;
        private MapEventState selectedEvent;
        private int intelSuccesses;
        private bool tacticalBattleActive;
        private MapEventState pendingBattleEvent;
        private int pendingBattleSlot;


        private sealed class EventMarkerView
        {
            public GameObject Root;
            public Renderer Beacon;
            public TextMesh Label;
            public WorldEventMarker Marker;
            public MapEventState Event;
        }

        private void Start()
        {
            run = ChallengeContentFactory.CreateSaberRun();
            random = new SeededRandomSource((ulong)System.DateTime.Now.Ticks);
            BuildWorld();
            BuildInterface();
            BuildSetup();
        }

        private void BuildWorld()
        {
            worldRoot = new GameObject("SaberChallengeWorld");
            worldRoot.transform.SetParent(transform, false);

            var cameraObject = new GameObject("ChallengeCamera", typeof(Camera));
            cameraObject.transform.SetParent(worldRoot.transform, false);
            cameraObject.transform.position = new Vector3(-1.5f, 9f, -11.5f);
            cameraObject.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
            mapCamera = cameraObject.GetComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = 7.2f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = HGWPalette.Ink900;

            var lightObject = new GameObject("ChallengeLight", typeof(Light));
            lightObject.transform.SetParent(worldRoot.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            var light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = HGWPalette.FxCore;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = HGWPalette.Ink400;

            CreateBlock("Ground", new Vector3(0f, -0.2f, 0f), new Vector3(20f, 0.4f, 14f), HGWPalette.Ink800);
            CreateBlock("Plaza", new Vector3(-2.3f, 0.03f, 1.7f), new Vector3(5.4f, 0.05f, 3f), HGWPalette.Ink600);
            CreateRoad(new Vector3(-6.2f, 0.06f, 0.4f), new Vector3(1.8f, 0.06f, 1.4f), 0.45f);
            CreateRoad(new Vector3(-2.1f, 0.06f, -2.2f), new Vector3(-2.1f, 0.06f, 1.3f), 0.38f);

            var buildings = new[]
            {
                new Vector4(-8f, -1.2f, 1.2f, 1.3f),
                new Vector4(-6.6f, 1f, 1f, 1f),
                new Vector4(-5.2f, -2.2f, 1.1f, 1.2f),
                new Vector4(-3.4f, -2.6f, 1.2f, 1f),
                new Vector4(-1.2f, -2.4f, 1f, 1.2f),
                new Vector4(0.8f, -2.1f, 1f, 1.1f),
                new Vector4(1.7f, 0.3f, 1.4f, 1.3f),
                new Vector4(3.2f, -1.8f, 1.2f, 1.2f),
                new Vector4(4.3f, 0.3f, 1.3f, 1.2f),
                new Vector4(5.8f, -2.3f, 1f, 1f),
                new Vector4(5.6f, 2.1f, 1.2f, 1f)
            };
            for (var index = 0; index < buildings.Length; index++)
            {
                var item = buildings[index];
                var height = 1.4f + (index % 4) * 0.45f;
                CreateBlock(
                    $"Building_{index + 1}",
                    new Vector3(item.x, height * 0.5f, item.y),
                    new Vector3(item.z, height, item.w),
                    Color.Lerp(HGWPalette.Ink500, HGWPalette.Ink400, (index % 3) / 2f));
            }
        }

        private void BuildInterface()
        {
            EnsureEventSystem();
            var canvasObject = new GameObject(
                "SaberChallengeCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mapCamera;
            canvas.planeDistance = 1f;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            var topBar = CreateRect("ChallengeTopBar", canvasObject.transform, new Vector2(1540, 64));
            Anchor(topBar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -18));
            var topBarImage = topBar.gameObject.AddComponent<Image>();
            HGWArt.Apply(topBarImage, "ui_bar_bg_9s", HGWPalette.Ink800);

            headerText = CreateText(canvasObject.transform, string.Empty, 27, 70, 980, TextAnchor.MiddleLeft, TextColor);
            Anchor(headerText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(35, -40));
            headerText.fontStyle = FontStyle.Bold;

            resourceText = CreateText(canvasObject.transform, string.Empty, 18, 70, 470, TextAnchor.MiddleRight, Gold);
            Anchor(resourceText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-35, -40));

            var rightPanel = CreateRect("PlannerPanel", canvasObject.transform, new Vector2(520, 760));
            Anchor(rightPanel, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-285, -10));
            var panelImage = rightPanel.gameObject.AddComponent<Image>();
            HGWArt.Apply(panelImage, "ui_panel_9s_normal", Panel);

            var illustrationRect = CreateRect("EventIllustrationSlot", rightPanel, new Vector2(500, 196));
            Anchor(illustrationRect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -10));
            eventIllustration = illustrationRect.gameObject.AddComponent<HGWIllustrationSlot>();
            eventIllustration.Clear();

            eventTitleText = CreateText(rightPanel, "事件详情", 28, 48, 480, TextAnchor.MiddleLeft, Gold);
            PositionInPanel(eventTitleText.rectTransform, 25, -208);
            eventDescriptionText = CreateText(rightPanel, "点击地图上的事件标记。", 17, 110, 480, TextAnchor.UpperLeft, TextColor);
            PositionInPanel(eventDescriptionText.rectTransform, 25, -264);
            eventMetaText = CreateText(rightPanel, string.Empty, 16, 54, 480, TextAnchor.UpperLeft, Muted);
            PositionInPanel(eventMetaText.rectTransform, 25, -378);

            timelineTitleText = CreateText(rightPanel, "行动序列", 20, 34, 470, TextAnchor.MiddleLeft, TextColor);
            PositionInPanel(timelineTitleText.rectTransform, 25, -438);
            BuildTimeline(rightPanel);

            var executeButton = CreateButton(rightPanel, "执行下一行动", ExecuteNextAction, new Vector2(210, 44), Gold);
            PositionInPanel(executeButton.GetComponent<RectTransform>(), 25, -688);
            var clearButton = CreateButton(rightPanel, "清空计划", ClearPlan, new Vector2(120, 44), Navy);
            PositionInPanel(clearButton.GetComponent<RectTransform>(), 250, -688);
            var dayButton = CreateButton(rightPanel, "进入下一日", AdvanceDay, new Vector2(140, 44), Navy);
            PositionInPanel(dayButton.GetComponent<RectTransform>(), 380, -688);

            statusText = CreateText(canvasObject.transform, string.Empty, 18, 52, 980, TextAnchor.MiddleCenter, Muted);
            Anchor(statusText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28));
        }

        private void BuildTimeline(Transform panel)
        {
            var y = -478f;
            for (var actorIndex = 0; actorIndex < 2; actorIndex++)
            {
                var actor = actorIndex == 0 ? ActorRole.Master : ActorRole.Servant;
                for (var slot = 1; slot <= ChallengeRunState.DailyActionSlots; slot++)
                {
                    var capturedActor = actor;
                    var capturedSlot = slot;
                    var label = actor == ActorRole.Master ? $"主{slot}" : $"英{slot}";
                    var button = CreateButton(
                        panel,
                        label,
                        () => SelectSlot(capturedActor, capturedSlot),
                        new Vector2(92, 42),
                        HGWPalette.Ink800);
                    PositionInPanel(button.GetComponent<RectTransform>(), 25 + (slot - 1) * 95, y - actorIndex * 52);
                    timelineTexts.Add(button.GetComponentInChildren<Text>());
                }
            }
        }

        private void BuildSetup()
        {
            setupOverlay = new GameObject("SetupOverlay", typeof(RectTransform), typeof(Image));
            setupOverlay.transform.SetParent(canvas.transform, false);
            var rect = setupOverlay.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            setupOverlay.GetComponent<Image>().color = new Color(
                HGWPalette.Ink900.r,
                HGWPalette.Ink900.g,
                HGWPalette.Ink900.b,
                0.97f);

            var title = CreateText(setupOverlay.transform, "Saber 挑战  ·  亚瑟王与圆桌骑士", 32, 60, 1000, TextAnchor.MiddleCenter, Gold);
            Anchor(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -80));
            title.fontStyle = FontStyle.Bold;

            var info = CreateText(
                setupOverlay.transform,
                "关底职介已公开：Saber\n从三件圣遗物轮廓中选择一件，再选择召唤地点。",
                20,
                80,
                1000,
                TextAnchor.MiddleCenter,
                TextColor);
            Anchor(info.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -155));

            for (var index = 0; index < 3; index++)
            {
                var captured = index;
                var relic = CreateButton(
                    setupOverlay.transform,
                    $"圣遗物轮廓 {index + 1}",
                    () => SelectRelic(captured),
                    new Vector2(290, 88),
                    HGWPalette.Ink700);
                Anchor(relic.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((index - 1) * 320, 100));
                AddButtonIcon(relic, RelicIcon(index));
            }

            for (var index = 0; index < 3; index++)
            {
                var captured = index;
                var site = CreateButton(
                    setupOverlay.transform,
                    $"召唤地点 {index + 1}",
                    () => SelectSite(captured),
                    new Vector2(290, 70),
                    HGWPalette.Ink600);
                Anchor(site.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((index - 1) * 320, -20));
                AddButtonIcon(site, SiteIcon(index));
            }

            confirmSetupButton = CreateButton(
                setupOverlay.transform,
                "确认召唤",
                ConfirmSummon,
                new Vector2(300, 58),
                Gold);
            Anchor(confirmSetupButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 100));
            confirmSetupButton.interactable = false;
        }

        private void SelectRelic(int index)
        {
            selectedRelic = index;
            run.RelicChoice = index;
            statusText.text = $"已选择圣遗物轮廓 {index + 1}。请选择召唤地点。";
            UpdateConfirmButton();
        }

        private void SelectSite(int index)
        {
            if (selectedRelic < 0)
            {
                statusText.text = "请先选择圣遗物。";
                return;
            }
            selectedSite = index;
            run.SummonSite = index;
            statusText.text = $"召唤地点 {index + 1} 已选定。确认后将获得对应英灵形态。";
            UpdateConfirmButton();
        }

        private void UpdateConfirmButton()
        {
            if (confirmSetupButton != null)
            {
                confirmSetupButton.interactable = selectedRelic >= 0 && selectedSite >= 0;
            }
        }

        private void ConfirmSummon()
        {
            if (selectedRelic < 0 || selectedSite < 0)
            {
                return;
            }

            run.ServantSummoned = true;
            setupOverlay.SetActive(false);
            BeginDay();
            statusText.text = "初始英灵召唤完成。选择行动槽，再点击地图事件进行安排。";
        }

        private void BeginDay()
        {
            var events = ChallengeContentFactory.CreateSaberDayEvents(run, random);
            run.BeginDay(events);
            selectedEvent = null;
            selectedSlot = 0;
            intelSuccesses = 0;
            RebuildMarkers();
            RefreshAll();
        }

        private void RebuildMarkers()
        {
            for (var index = 0; index < markers.Count; index++)
            {
                Destroy(markers[index].Root);
            }
            markers.Clear();

            if (markerRoot != null)
            {
                Destroy(markerRoot.gameObject);
            }

            var root = new GameObject("EventMarkers");
            root.transform.SetParent(worldRoot.transform, false);
            markerRoot = root.GetComponent<RectTransform>();
            if (markerRoot == null)
            {
                markerRoot = root.AddComponent<RectTransform>();
            }

            for (var index = 0; index < run.DayEvents.Count; index++)
            {
                CreateMarker(run.DayEvents[index], index);
            }
        }

        private void CreateMarker(MapEventState mapEvent, int index)
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = $"EventMarker_{index}_{mapEvent.Id}";
            root.transform.SetParent(worldRoot.transform, false);
            root.transform.position = MapToWorld(mapEvent.MapPosition);
            root.transform.localScale = new Vector3(0.5f, 1.45f, 0.5f);
            var renderer = root.GetComponent<Renderer>();
            renderer.material = MakeMaterial(EventColor(mapEvent.Type));
            var marker = root.AddComponent<WorldEventMarker>();
            marker.Initialize(index);

            var lightObject = new GameObject("MarkerLight", typeof(Light));
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            var markerLight = lightObject.GetComponent<Light>();
            markerLight.type = LightType.Point;
            markerLight.range = 4f;
            markerLight.intensity = 0.8f;
            markerLight.color = EventColor(mapEvent.Type);

            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" },
                    28);
            }
            var labelObject = new GameObject("EventLabel", typeof(TextMesh));
            labelObject.transform.SetParent(root.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            labelObject.transform.rotation = mapCamera.transform.rotation;
            var label = labelObject.GetComponent<TextMesh>();
            label.font = uiFont;
            label.fontSize = 64;
            label.characterSize = 0.022f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = TextColor;
            label.text = MarkerCode(mapEvent);
            labelObject.GetComponent<MeshRenderer>().sharedMaterial = uiFont.material;

            markers.Add(new EventMarkerView
            {
                Root = root,
                Beacon = renderer,
                Label = label,
                Marker = marker,
                Event = mapEvent
            });
        }

        private void Update()
        {
            if (canvas == null || mapCamera == null || run == null ||
                tacticalBattleActive || run.Phase != ChallengePhase.Planning)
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

            var ray = mapCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 100f))
            {
                return;
            }

            var marker = hit.collider.GetComponentInParent<WorldEventMarker>();
            if (marker == null || marker.EventIndex < 0 || marker.EventIndex >= run.DayEvents.Count)
            {
                return;
            }

            var selected = run.DayEvents[marker.EventIndex];
            if (selectedSlot > 0)
            {
                if (run.TryAssign(selectedActor, selectedSlot, selected.Id, out var reason))
                {
                    statusText.text = $"{ActorName(selectedActor)}第 {selectedSlot} 次行动已安排：{selected.Title}";
                    selectedSlot = 0;
                    selectedEvent = selected;
                }
                else
                {
                    statusText.text = reason;
                }
            }
            else
            {
                selectedEvent = selected;
            }
            RefreshAll();
        }

        private void SelectSlot(ActorRole actor, int slot)
        {
            selectedActor = actor;
            selectedSlot = slot;
            run.HasSlot(actor, slot, out var planned);
            if (planned != null)
            {
                selectedEvent = run.FindEvent(planned.EventId);
                statusText.text = $"正在调整{ActorName(actor)}第 {slot} 次行动。点击地图事件替换。";
            }
            else
            {
                statusText.text = $"已选择{ActorName(actor)}第 {slot} 次行动。点击地图事件进行安排。";
            }
            RefreshAll();
        }

        private void ExecuteNextAction()
        {
            PlannedAction next = null;
            for (var slot = 1; slot <= ChallengeRunState.DailyActionSlots; slot++)
            {
                for (var index = 0; index < run.Plan.Count; index++)
                {
                    if (run.Plan[index].Slot == slot)
                    {
                        next = run.Plan[index];
                        break;
                    }
                }
                if (next != null) break;
            }

            if (next == null)
            {
                statusText.text = "当前没有已安排的行动。";
                return;
            }

            var mapEvent = run.FindEvent(next.EventId);
            var joint = run.IsJointAction(next.Slot, next.EventId);
            selectedEvent = mapEvent;
            pendingBattleEvent = mapEvent;
            pendingBattleSlot = next.Slot;

            if (mapEvent.Type == MapEventType.Combat ||
                mapEvent.Type == MapEventType.MordredChallenge ||
                mapEvent.Type == MapEventType.Boss)
            {
                tacticalBattleActive = true;
                SetMarkersVisible(false);

                statusText.text = $"进入战斗：{mapEvent.Title}";
                var battleView = GetComponent<TacticalBattleDemo>();
                if (battleView == null) battleView = gameObject.AddComponent<TacticalBattleDemo>();
                battleView.Initialize(canvas, mapCamera, worldRoot, run, mapEvent, OnTacticalBattleCompleted);
                RefreshAll();
                return;
            }

            ResolveMapEvent(mapEvent, joint);
            ClearResolvedSlot(next.Slot);
            RefreshAll();
        }

        private void OnTacticalBattleCompleted(bool success, string reason)
        {
            if (pendingBattleEvent == null)
            {
                return;
            }

            var combatEvent = pendingBattleEvent;
            var slot = pendingBattleSlot;
            pendingBattleEvent = null;
            pendingBattleSlot = 0;
            tacticalBattleActive = false;

            var rewards = GrantBattleRewards(combatEvent, success);
            if (success)
            {
                run.SaintSand += random.NextInt(8, 18) + run.Day * 2;
            }
            run.ResolveEvent(
                combatEvent.Id,
                success,
                string.Equals(reason, "ProtagonistRetreated", System.StringComparison.Ordinal));

            if (combatEvent.Type == MapEventType.MordredChallenge && success)
            {
                run.MordredRecruited = true;
            }

            if (combatEvent.Type == MapEventType.Boss)
            {
                run.BossDefeated = success;
                run.Phase = ChallengePhase.Completed;
                SetMarkersVisible(false);
                RefreshAll();
                ShowChallengeResult(success);
                return;
            }

            ClearResolvedSlot(slot);
            statusText.text = success
                ? $"战斗胜利：{combatEvent.Title}。魔力上限降低 10 点。{rewards}"
                : $"战斗失败：{combatEvent.Title}。";
            RefreshAll();
        }

        private string GrantBattleRewards(MapEventState combatEvent, bool success)
        {
            if (!success || combatEvent.Type != MapEventType.Combat)
            {
                return string.Empty;
            }

            var reward = "获得圣砂。";
            if (run.Day <= 3 && random.NextInt(0, 100) < 55)
            {
                run.DragonTeeth++;
                reward += " 获得龙牙。";
            }
            if (run.Day >= 4)
            {
                if (random.NextInt(0, 100) < 35)
                {
                    run.Scrolls++;
                    reward += " 获得密卷。";
                }
                if (random.NextInt(0, 100) < 35)
                {
                    run.Bones++;
                    reward += " 获得枯骨。";
                }
            }
            if (random.NextInt(0, 100) < 15)
            {
                run.Potions++;
                reward += " 获得药剂。";
            }
            return reward;
        }

        private void ClearResolvedSlot(int slot)
        {
            run.TryClearSlot(ActorRole.Master, slot);
            run.TryClearSlot(ActorRole.Servant, slot);
        }

        private void ResolveMapEvent(MapEventState mapEvent, bool joint)
        {
            if (mapEvent == null || mapEvent.IsUsed)
            {
                return;
            }

            var success = true;
            switch (mapEvent.Type)
            {
                case MapEventType.Intel:
                    intelSuccesses++;
                    run.DiscoverMordredClue(intelSuccesses, random.NextInt(0, 100) / 100f);
                    break;
                case MapEventType.Church:
                    run.SaintSand += 12;
                    break;
                case MapEventType.Special:
                    if (random.NextInt(0, 2) == 0)
                    {
                        run.Potions++;
                    }
                    else
                    {
                        run.DragonTeeth++;
                    }
                    break;
            }

            run.ResolveEvent(mapEvent.Id, success);
            var trialUnlocked = run.MordredUnlocked && !run.MordredRecruited &&
                                run.AddDayEvent(ChallengeContentFactory.CreateMordredChallenge());
            if (trialUnlocked)
            {
                RebuildMarkers();
            }
            statusText.text = trialUnlocked
                ? "两条“骑士的不忠”线索已拼合。莫德雷德挑战已出现在地图中央。"
                : joint
                    ? $"联合行动结算：{mapEvent.Title} · 成功"
                    : $"{mapEvent.Title} · 成功";
        }

        private void ShowChallengeResult(bool victory)
        {
            if (challengeResultOverlay != null)
            {
                return;
            }

            challengeResultOverlay = new GameObject(
                "ChallengeResultOverlay",
                typeof(RectTransform),
                typeof(Image));
            challengeResultOverlay.transform.SetParent(canvas.transform, false);
            var overlayRect = challengeResultOverlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
            challengeResultOverlay.GetComponent<Image>().color = new Color(
                HGWPalette.Ink900.r,
                HGWPalette.Ink900.g,
                HGWPalette.Ink900.b,
                0.96f);

            var panel = CreateRect("ResultPanel", challengeResultOverlay.transform, new Vector2(760, 460));
            Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            var panelImage = panel.gameObject.AddComponent<Image>();
            HGWArt.Apply(panelImage, "ui_panel_9s_lit", HGWPalette.Ink700);

            var title = CreateText(
                panel,
                victory ? "王座讨伐完成" : "挑战终止",
                38,
                70,
                680,
                TextAnchor.MiddleCenter,
                victory ? HGWPalette.Gold : HGWPalette.Crimson);
            Anchor(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -72));
            title.fontStyle = FontStyle.Bold;

            var body = victory
                ? "亚瑟王与圆桌骑士的封锁已被打破。\n" +
                  (run.MordredRecruited
                      ? "莫德雷德在决战中叛离王座，成为挑战者的同伴。"
                      : "莫德雷德没有加入，但你仍凭自身力量抵达了王座。")
                : "主角在决战中倒下，灰烬城的轮回重新开始。";
            var summary = CreateText(
                panel,
                body,
                20,
                130,
                650,
                TextAnchor.MiddleCenter,
                HGWPalette.TextHi);
            Anchor(summary.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 15));

            var restart = CreateButton(
                panel,
                "重新开始挑战",
                () => SceneManager.LoadScene("GameBoard"),
                new Vector2(260, 56),
                HGWPalette.Gold);
            Anchor(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 55));
        }

        private void ClearPlan()
        {
            for (var slot = 1; slot <= ChallengeRunState.DailyActionSlots; slot++)
            {
                run.TryClearSlot(ActorRole.Master, slot);
                run.TryClearSlot(ActorRole.Servant, slot);
            }
            selectedSlot = 0;
            RefreshAll();
            statusText.text = "今日行动计划已清空。";
        }

        private void AdvanceDay()
        {
            if (run.Day >= ChallengeRunState.FinalDay)
            {
                statusText.text = "当前已经是亚瑟王决战日。";
                return;
            }

            run.EndDay();
            BeginDay();
            statusText.text = run.IsHeavyInjured
                ? $"进入第 {run.Day} 日。主角处于重伤状态，今天最多行动 4 次。"
                : $"进入第 {run.Day} 日。";
        }

        private void RefreshAll()
        {
            headerText.text = $"终焉圣杯战争  ·  DAY {run.Day:00} / {ChallengeRunState.FinalDay:00}  ·  SABER";
            resourceText.text =
                $"魔力上限 {run.EffectiveManaCap}　圣砂 {run.SaintSand}　龙牙 {run.DragonTeeth}　密卷 {run.Scrolls}　枯骨 {run.Bones}　药剂 {run.Potions}";
            UpdateEventPanel();
            UpdateTimeline();
            UpdateMarkers();
        }

        private void UpdateEventPanel()
        {
            if (selectedEvent == null)
            {
                eventTitleText.text = "事件详情";
                eventDescriptionText.text = "点击地图事件查看内容；先选择左侧或本面板的行动槽，再点击事件进行安排。";
                eventMetaText.text = "行动槽决定主角与英灵的执行顺序。相同序号选择同一事件会形成联合行动。";
                eventIllustration.Show("special", 1, "圣杯挑战 · 选择地图事件");
                return;
            }
            eventTitleText.text = selectedEvent.Title;
            eventDescriptionText.text = selectedEvent.Description;
            eventMetaText.text =
                $"类型：{EventLabel(selectedEvent.Type)}　状态：{(selectedEvent.IsUsed ? "已处理" : "可处理")}\n" +
                $"莫德雷德线索：{run.MordredClues} / 2";
            ShowEventIllustration(selectedEvent);
        }

        private void UpdateTimeline()
        {
            var index = 0;
            for (var actorIndex = 0; actorIndex < 2; actorIndex++)
            {
                var actor = actorIndex == 0 ? ActorRole.Master : ActorRole.Servant;
                for (var slot = 1; slot <= ChallengeRunState.DailyActionSlots; slot++)
                {
                    var text = timelineTexts[index++];
                    run.HasSlot(actor, slot, out var action);
                    var label = actor == ActorRole.Master ? $"主{slot}" : $"英{slot}";
                    text.text = action == null
                        ? label
                        : label + "\n" + ShortTitle(run.FindEvent(action.EventId)?.Title);
                    text.color = action == null ? Muted : TextColor;
                }
            }
        }

        private void UpdateMarkers()
        {
            for (var index = 0; index < markers.Count; index++)
            {
                var marker = markers[index];
                marker.Root.SetActive(!marker.Event.IsUsed);
                marker.Label.color = marker.Event.IsUsed ? Muted : TextColor;
                marker.Beacon.material.color = EventColor(marker.Event.Type);
            }
        }

        private void SetMarkersVisible(bool visible)
        {
            for (var index = 0; index < markers.Count; index++)
            {
                markers[index].Root.SetActive(visible && !markers[index].Event.IsUsed);
            }
        }


        private void PositionInPanel(RectTransform rect, float x, float y)
        {
            Anchor(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y));
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 position)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = min;
            rect.anchoredPosition = position;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 size)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }

        private static Text CreateText(
            Transform parent,
            string value,
            int fontSize,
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
            text.fontSize = fontSize;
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
            var primary = color == Gold;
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

        private static void AddButtonIcon(Button button, string iconName)
        {
            var iconRect = CreateRect(
                "Icon",
                button.transform,
                new Vector2(46f, 46f));
            Anchor(iconRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f));
            var icon = iconRect.gameObject.AddComponent<Image>();
            HGWArt.ApplyIcon(icon, iconName, HGWPalette.Gold);
            icon.raycastTarget = false;

            var text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.rectTransform.offsetMin = new Vector2(66f, 0f);
                text.alignment = TextAnchor.MiddleLeft;
            }
        }

        private static string RelicIcon(int index)
        {
            switch (index)
            {
                case 0: return "prop_relic_sword_icon";
                case 1: return "prop_relic_cup_icon";
                default: return "prop_relic_spear_icon";
            }
        }

        private static string SiteIcon(int index)
        {
            switch (index)
            {
                case 0: return "ui_icon_church";
                case 1: return "ui_icon_staff";
                default: return "ui_icon_boss";
            }
        }

        private GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Color color)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(worldRoot.transform, false);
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

        private void CreateRoad(Vector3 start, Vector3 end, float width)
        {
            var difference = end - start;
            var road = CreateBlock(
                "Road",
                (start + end) * 0.5f,
                new Vector3(width, 0.035f, difference.magnitude),
                new Color(0.34f, 0.28f, 0.19f, 1f));
            road.transform.rotation = Quaternion.LookRotation(difference.normalized, Vector3.up);
            road.transform.SetParent(worldRoot.transform, true);
        }

        private static Material MakeMaterial(Color color)
        {
            var shader = Shader.Find("Standard");
            var material = shader != null ? new Material(shader) : new Material(Shader.Find("Diffuse"));
            material.color = color;
            return material;
        }

        private static Vector3 MapToWorld(Vector2 position)
        {
            return new Vector3(
                Mathf.Lerp(-7.2f, 3.1f, position.x),
                0f,
                Mathf.Lerp(-3.5f, 3.1f, position.y));
        }

        private static string ShortTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return "?";
            return title.Length <= 6 ? title : title.Substring(0, 6);
        }

        private static string ActorName(ActorRole actor)
        {
            return actor == ActorRole.Master ? "主角" : "英灵";
        }

        private static string EventLabel(MapEventType type)
        {
            switch (type)
            {
                case MapEventType.Combat: return "战斗";
                case MapEventType.Intel: return "情报";
                case MapEventType.Special: return "特殊";
                case MapEventType.Church: return "教会";
                case MapEventType.MordredChallenge: return "莫德雷德";
                case MapEventType.Boss: return "关底";
                default: return type.ToString();
            }
        }

        private static string MarkerCode(MapEventState mapEvent)
        {
            var suffix = mapEvent.Id.Substring(mapEvent.Id.Length - 1);
            switch (mapEvent.Type)
            {
                case MapEventType.Combat: return "战" + suffix;
                case MapEventType.Intel: return "情" + suffix;
                case MapEventType.Church: return "教会";
                case MapEventType.Special: return "异";
                case MapEventType.MordredChallenge: return "莫";
                case MapEventType.Boss: return "王";
                default: return "?";
            }
        }


        private static Color EventColor(MapEventType type)
        {
            switch (type)
            {
                case MapEventType.Combat: return HGWPalette.Ember;
                case MapEventType.Intel: return HGWPalette.Teal;
                case MapEventType.Church: return HGWPalette.Gold;
                case MapEventType.Special: return HGWPalette.Violet;
                case MapEventType.MordredChallenge: return HGWPalette.Crimson;
                case MapEventType.Boss: return HGWPalette.FxBeam;
                default: return Gold;
            }
        }

        private void ShowEventIllustration(MapEventState mapEvent)
        {
            var caption = $"{EventLabel(mapEvent.Type)} · {mapEvent.Title}";
            switch (mapEvent.Type)
            {
                case MapEventType.Combat:
                    eventIllustration.Show("combat", EventVariant(mapEvent, 3), caption);
                    break;
                case MapEventType.Intel:
                    eventIllustration.Show("intel", EventVariant(mapEvent, 2), caption);
                    break;
                case MapEventType.Church:
                    eventIllustration.Show("church", EventVariant(mapEvent, 2), caption);
                    break;
                case MapEventType.Special:
                    eventIllustration.Show("special", EventVariant(mapEvent, 2), caption);
                    break;
                case MapEventType.MordredChallenge:
                    eventIllustration.Show("special", 2, caption);
                    break;
                case MapEventType.Boss:
                    eventIllustration.Show("combat", 3, caption);
                    break;
                default:
                    eventIllustration.Clear();
                    break;
            }
        }

        private static int EventVariant(MapEventState mapEvent, int count)
        {
            var hash = 17;
            for (var index = 0; index < mapEvent.Id.Length; index++)
            {
                hash = unchecked(hash * 31 + mapEvent.Id[index]);
            }
            return 1 + Mathf.Abs(hash % Mathf.Max(1, count));
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }
    }
}
