using System.Collections.Generic;
using System.Text;
using HGW.Cards;
using HGW.Core;
using HGW.Events;
using HGW.Story;
using HGW.Turns;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HGW.UI
{
    public sealed class GameBoardDemo : MonoBehaviour
    {
        private const string CampaignResourcePath = "HGW/Campaign";
        private static readonly Color BackgroundColor = new Color(0.045f, 0.035f, 0.06f, 1f);
        private static readonly Color BoardColor = new Color(0.095f, 0.075f, 0.11f, 1f);
        private static readonly Color PanelColor = new Color(0.13f, 0.105f, 0.14f, 1f);
        private static readonly Color SlotColor = new Color(0.17f, 0.14f, 0.20f, 1f);
        private static readonly Color AccentColor = new Color(0.72f, 0.43f, 0.18f, 1f);
        private static readonly Color AccentHoverColor = new Color(0.91f, 0.57f, 0.23f, 1f);
        private static readonly Color TextColor = new Color(0.94f, 0.90f, 0.82f, 1f);
        private static readonly Color MutedTextColor = new Color(0.68f, 0.64f, 0.62f, 1f);
        private static readonly Color SuccessColor = new Color(0.25f, 0.50f, 0.31f, 1f);
        private static readonly Color MapColor = new Color(0.07f, 0.08f, 0.075f, 1f);
        private static readonly Color MapDistrictColor = new Color(0.15f, 0.145f, 0.12f, 0.75f);
        private static readonly Color RoadColor = new Color(0.43f, 0.34f, 0.20f, 0.55f);
        private static readonly Color CompletedNodeColor = new Color(0.20f, 0.36f, 0.25f, 1f);
        private static readonly Color WorldGroundColor = new Color(0.095f, 0.105f, 0.09f, 1f);
        private static readonly Color WorldBuildingColor = new Color(0.22f, 0.205f, 0.17f, 1f);
        private static readonly Color WorldLandmarkColor = new Color(0.36f, 0.29f, 0.20f, 1f);



        private static Font uiFont;

        private CampaignDefinition campaign;
        private GameState state;
        private readonly List<RuntimeCard> runtimeCards = new List<RuntimeCard>();
        private readonly List<CardDragView> cardViews = new List<CardDragView>();
        private readonly List<MapNodeView> mapNodes = new List<MapNodeView>();


        private Text dayText;
        private Text resourcesText;
        private Text eventKickerText;
        private Text eventTitleText;
        private Text eventDescriptionText;
        private Text objectiveText;
        private Text previewText;
        private Text statusText;
        private Text historyText;
        private Text slotTitleText;
        private Text slotHintText;
        private Text primaryButtonText;
        private Text mapHintText;


        private Button primaryButton;
        private RectTransform handRow;
        private Image slotImage;
        private EventSlotDropView slotView;
        private RectTransform mapArea;
        private Camera mapCamera;
        private GameObject worldMapRoot;

        private GameObject interactionPromptRoot;
        private GameObject interactionContentRoot;


        private EventSlotDefinition currentSlot;
        private CardDragView placedCard;
        private int eventIndex;
        private bool eventResolved;
        private bool campaignComplete;
        private bool eventOpened;


        private sealed class MapNodeView
        {
            public GameObject Root;
            public WorldEventMarker Marker;
            public Renderer BeaconRenderer;
            public Light BeaconLight;
            public Collider Collider;
            public TextMesh Label;
            public int EventIndex;
            public EventDefinition Definition;
        }

        
private EventDefinition CurrentEvent => campaign != null &&
                                                eventIndex >= 0 &&
                                                eventIndex < campaign.EventSequence.Count
            ? campaign.EventSequence[eventIndex]
            : null;

        public bool HasCardInSlot => placedCard != null && placedCard.IsInSlot;
        public bool InteractionLocked => !eventOpened || eventResolved || campaignComplete;

        private void Start()
        {
            campaign = Resources.Load<CampaignDefinition>(CampaignResourcePath);
            if (campaign == null)
            {
                Debug.LogWarning("HGW: Campaign asset was not found. Using an in-memory vertical slice.");
                campaign = DemoCampaignFactory.CreateVolatileCampaign();
            }

            BuildWorldMap();
            BuildRuntimeCards();
            BuildInterface();
            BeginRun();
        }

        private void BuildRuntimeCards()
        {
            runtimeCards.Clear();
            for (var index = 0; index < campaign.StartingCards.Count; index++)
            {
                var definition = campaign.StartingCards[index];
                runtimeCards.Add(new RuntimeCard($"{definition.Id}#{index + 1}", definition));
            }
        }

private void BeginRun()
        {
            state = new GameState();
            eventIndex = 0;
            eventOpened = false;
            eventResolved = false;
            campaignComplete = false;
            placedCard = null;

            foreach (var view in cardViews)
            {
                view.gameObject.SetActive(true);
                view.ReturnHome();
                view.SetInteractable(true);
            }

            BeginEvent(0, "新的异象出现在灰烬城地图上。点击事件节点进行调查。");
        }

        private void BuildInterface()
        {
            EnsureEventSystem();

            var canvasObject = new GameObject(
                "Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mapCamera;
            canvas.planeDistance = 1f;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            CreateStretchRect("Background", canvasObject.transform);

            var board = CreateRect("Board", canvasObject.transform, new Vector2(1500, 860));
            // The board is a transparent layout root; the 2.5D camera renders behind the HUD.
            var boardLayout = board.gameObject.AddComponent<VerticalLayoutGroup>();
            boardLayout.padding = new RectOffset(28, 28, 26, 26);
            boardLayout.spacing = 10;
            boardLayout.childAlignment = TextAnchor.UpperCenter;
            boardLayout.childControlWidth = true;
            boardLayout.childControlHeight = false;
            boardLayout.childForceExpandWidth = true;
            boardLayout.childForceExpandHeight = false;

            BuildHeader(board);
            BuildMainContent(board);
            BuildHand(board);

            statusText = CreateText(
                board,
                string.Empty,
                20,
                42,
                0,
                TextAnchor.MiddleCenter,
                MutedTextColor);
            statusText.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;

            EventSystem.current.SetSelectedGameObject(primaryButton.gameObject);
        }

        private void BuildHeader(Transform board)
        {
            var header = CreateLayoutRect("Header", board, 74);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var title = CreateText(header, "终焉圣杯战争", 36, 68, 430, TextAnchor.MiddleLeft, TextColor);
            title.fontStyle = FontStyle.Bold;

            dayText = CreateText(header, string.Empty, 22, 68, 190, TextAnchor.MiddleCenter, AccentHoverColor);
            dayText.fontStyle = FontStyle.Bold;

            resourcesText = CreateText(header, string.Empty, 21, 68, 0, TextAnchor.MiddleRight, TextColor);
            resourcesText.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
        }

private void BuildMainContent(Transform board)
        {
            var mainRow = CreateLayoutRect("MainRow", board, 450);
            var rowLayout = mainRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 14;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            BuildMapPanel(mainRow);
            BuildInteractionPanel(mainRow);
        }

private void BuildMapPanel(Transform mainRow)
        {
            var overlay = CreateRect("MapOverlay", mainRow, new Vector2(930, 450));
            var overlayElement = overlay.gameObject.AddComponent<LayoutElement>();
            overlayElement.preferredWidth = 930;
            overlayElement.preferredHeight = 450;

            mapHintText = CreateAnchoredText(
                overlay,
                string.Empty,
                17,
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(0, -18),
                new Vector2(0, 34),
                AccentHoverColor);
            mapHintText.fontStyle = FontStyle.Bold;

            historyText = CreateAnchoredText(
                overlay,
                string.Empty,
                15,
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0, 30),
                new Vector2(0, 46),
                TextColor);
            historyText.alignment = TextAnchor.MiddleLeft;
        }

private void BuildInteractionPanel(Transform mainRow)
        {
            var panel = CreatePanel("InteractionPanel", mainRow, 500, 450, PanelColor);
            var panelLayout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(16, 16, 14, 14);
            panelLayout.spacing = 0;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = false;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            interactionPromptRoot = CreateLayoutRect("EventPrompt", panel, 420).gameObject;
            var promptLayout = interactionPromptRoot.AddComponent<VerticalLayoutGroup>();
            promptLayout.padding = new RectOffset(24, 24, 24, 24);
            promptLayout.spacing = 12;
            promptLayout.childAlignment = TextAnchor.MiddleCenter;
            promptLayout.childControlWidth = true;
            promptLayout.childControlHeight = false;
            promptLayout.childForceExpandWidth = true;

            var promptTitle = CreateText(
                interactionPromptRoot.transform,
                "事件档案",
                28,
                44,
                0,
                TextAnchor.MiddleCenter,
                AccentHoverColor);
            promptTitle.fontStyle = FontStyle.Bold;
            CreateText(
                interactionPromptRoot.transform,
                "地图上出现了新的异象。\n点击橙色事件节点，查看地点、检定条件与可用卡牌。",
                19,
                110,
                0,
                TextAnchor.MiddleCenter,
                MutedTextColor);
            CreateText(
                interactionPromptRoot.transform,
                "每个选择都会留下后果",
                17,
                36,
                0,
                TextAnchor.MiddleCenter,
                TextColor);

            interactionContentRoot = CreateLayoutRect("EventContent", panel, 420).gameObject;
            var contentLayout = interactionContentRoot.AddComponent<VerticalLayoutGroup>();
            contentLayout.padding = new RectOffset(2, 2, 2, 2);
            contentLayout.spacing = 5;
            contentLayout.childAlignment = TextAnchor.UpperCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = false;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            eventKickerText = CreateText(
                interactionContentRoot.transform,
                string.Empty,
                17,
                20,
                0,
                TextAnchor.MiddleLeft,
                AccentHoverColor);
            eventKickerText.fontStyle = FontStyle.Bold;
            eventTitleText = CreateText(
                interactionContentRoot.transform,
                string.Empty,
                30,
                32,
                0,
                TextAnchor.MiddleLeft,
                TextColor);
            eventTitleText.fontStyle = FontStyle.Bold;
            eventDescriptionText = CreateText(
                interactionContentRoot.transform,
                string.Empty,
                18,
                58,
                0,
                TextAnchor.UpperLeft,
                MutedTextColor);
            objectiveText = CreateText(
                interactionContentRoot.transform,
                string.Empty,
                15,
                44,
                0,
                TextAnchor.MiddleLeft,
                TextColor);
            previewText = CreateText(
                interactionContentRoot.transform,
                string.Empty,
                17,
                38,
                0,
                TextAnchor.MiddleLeft,
                TextColor);

            var slotArea = CreateRect("EventSlot", interactionContentRoot.transform, new Vector2(0, 100));
            slotArea.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;
            slotImage = slotArea.gameObject.AddComponent<Image>();
            slotImage.color = SlotColor;
            slotTitleText = CreateAnchoredText(
                slotArea,
                "事件卡槽",
                16,
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(0, -14),
                new Vector2(0, 28),
                AccentHoverColor);
            slotTitleText.fontStyle = FontStyle.Bold;
            slotHintText = CreateAnchoredText(
                slotArea,
                string.Empty,
                16,
                new Vector2(0, 0.5f),
                new Vector2(1, 0.5f),
                new Vector2(0, 8),
                new Vector2(0, 46),
                MutedTextColor);
            slotView = slotArea.gameObject.AddComponent<EventSlotDropView>();

            var actions = CreateLayoutRect("Actions", interactionContentRoot.transform, 42);
            var actionLayout = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 12;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;
            actionLayout.childControlWidth = false;
            actionLayout.childControlHeight = false;
            actionLayout.childForceExpandWidth = false;
            primaryButton = CreateButton(
                actions,
                "确认执行",
                OnPrimaryAction,
                new Vector2(260, 42),
                AccentColor,
                out primaryButtonText);
            CreateButton(
                actions,
                "重置",
                BeginRun,
                new Vector2(140, 42),
                new Color(0.20f, 0.17f, 0.23f, 1f),
                out _);

            interactionPromptRoot.SetActive(true);
            interactionContentRoot.SetActive(false);
        }

private void BuildWorldMap()
        {
            worldMapRoot = new GameObject("2.5D City");
            worldMapRoot.transform.SetParent(transform, false);

            var cameraObject = new GameObject("MapCamera", typeof(Camera));
            // Keep the map camera untagged so MCP ScreenCapture returns the composited game view.
            cameraObject.transform.SetParent(worldMapRoot.transform, false);
            cameraObject.transform.position = new Vector3(-1.5f, 9f, -11.5f);
            cameraObject.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
            mapCamera = cameraObject.GetComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = 7.2f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.025f, 0.03f, 0.035f, 1f);
            mapCamera.nearClipPlane = 0.1f;
            mapCamera.farClipPlane = 80f;

            var lightObject = new GameObject("CityLight", typeof(Light));
            lightObject.transform.SetParent(worldMapRoot.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            var cityLight = lightObject.GetComponent<Light>();
            cityLight.type = LightType.Directional;
            cityLight.color = new Color(1f, 0.91f, 0.76f, 1f);
            cityLight.intensity = 1.15f;
            cityLight.shadows = LightShadows.Soft;

            RenderSettings.ambientLight = new Color(0.22f, 0.21f, 0.19f, 1f);
            CreateWorldBlock(
                "Ground",
                new Vector3(0f, -0.2f, 0f),
                new Vector3(20f, 0.4f, 14f),
                WorldGroundColor);

            CreateWorldBlock("OldDistrict", new Vector3(-6.4f, 0.02f, -2.1f), new Vector3(5.8f, 0.05f, 4.4f), new Color(0.17f, 0.16f, 0.12f, 1f));
            CreateWorldBlock("ClockDistrict", new Vector3(-1.7f, 0.025f, -1.8f), new Vector3(5.2f, 0.05f, 4.0f), new Color(0.14f, 0.17f, 0.16f, 1f));
            CreateWorldBlock("CathedralDistrict", new Vector3(3.7f, 0.02f, -1.3f), new Vector3(4.5f, 0.05f, 4.8f), new Color(0.19f, 0.16f, 0.12f, 1f));
            CreateWorldBlock("AshenPlaza", new Vector3(-2.3f, 0.035f, 1.7f), new Vector3(5.4f, 0.05f, 3.0f), new Color(0.18f, 0.17f, 0.14f, 1f));

            CreateRoadBetween(new Vector3(-6.2f, 0.06f, 0.4f), new Vector3(-2.1f, 0.06f, 0.3f), 0.48f);
            CreateRoadBetween(new Vector3(-2.1f, 0.06f, 0.3f), new Vector3(1.9f, 0.06f, 1.6f), 0.48f);
            CreateRoadBetween(new Vector3(-2.1f, 0.06f, -2.2f), new Vector3(-2.1f, 0.06f, 1.3f), 0.38f);

            BuildCityBlocks();

            for (var index = 0; index < campaign.EventSequence.Count; index++)
            {
                BuildMapNode(campaign.EventSequence[index], index);
            }
        }

private GameObject CreateWorldBlock(
            string name,
            Vector3 position,
            Vector3 scale,
            Color color)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(worldMapRoot.transform, false);
            block.transform.position = position;
            block.transform.localScale = scale;

            var collider = block.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Destroy(collider);
            }

            var renderer = block.GetComponent<Renderer>();
            renderer.material = CreateWorldMaterial(color);
            return block;
        }

        private static Material CreateWorldMaterial(Color color)
        {
            var shader = Shader.Find("Standard");
            var material = shader != null ? new Material(shader) : new Material(Shader.Find("Diffuse"));
            material.color = color;
            return material;
        }

private void CreateRoadBetween(Vector3 start, Vector3 end, float width)
        {
            var difference = end - start;
            var length = difference.magnitude;
            var midpoint = (start + end) * 0.5f;
            var road = CreateWorldBlock(
                "Road",
                midpoint,
                new Vector3(width, 0.035f, length),
                new Color(0.34f, 0.28f, 0.19f, 1f));
            road.transform.rotation = Quaternion.LookRotation(difference.normalized, Vector3.up);
        }

        private void BuildCityBlocks()
        {
            BuildBuilding(-8.2f, -1.2f, 1.15f, 1.35f, 2.4f);
            BuildBuilding(-7.2f, 0.8f, 0.95f, 1.1f, 1.7f);
            BuildBuilding(-6.7f, -2.5f, 1.4f, 1.1f, 3.1f);
            BuildBuilding(-5.2f, -2.1f, 0.9f, 1.2f, 1.35f);
            BuildBuilding(-4.8f, 2.7f, 1.3f, 1.0f, 2.0f);
            BuildBuilding(-3.8f, -3.0f, 1.0f, 0.9f, 2.6f);
            BuildBuilding(-3.1f, -2.3f, 1.15f, 1.1f, 1.55f);
            BuildBuilding(-1.3f, -2.7f, 0.95f, 1.35f, 2.15f);
            BuildBuilding(-0.3f, 2.9f, 1.3f, 1.0f, 1.45f);
            BuildBuilding(0.8f, -2.1f, 0.9f, 1.2f, 2.7f);
            BuildBuilding(1.7f, 0.4f, 1.45f, 1.4f, 3.6f);
            BuildBuilding(2.5f, 2.5f, 1.1f, 1.0f, 1.8f);
            BuildBuilding(3.2f, -1.8f, 1.2f, 1.3f, 2.4f);
            BuildBuilding(4.3f, 0.3f, 1.35f, 1.2f, 3.2f);
            BuildBuilding(5.4f, -2.6f, 0.9f, 1.0f, 1.5f);
            BuildBuilding(5.8f, 2.3f, 1.3f, 1.1f, 2.1f);
        }

        private void BuildBuilding(float x, float z, float width, float depth, float height)
        {
            var variation = Mathf.Abs(Mathf.Sin(x * 3.7f + z * 5.1f));
            var color = Color.Lerp(
                WorldBuildingColor,
                new Color(0.30f, 0.25f, 0.20f, 1f),
                variation * 0.45f);
            CreateWorldBlock(
                "Building",
                new Vector3(x, height * 0.5f, z),
                new Vector3(width, height, depth),
                color);
        }

private void BuildMapNode(EventDefinition definition, int index)
        {
            var root = new GameObject($"WorldEvent_{definition.Id}");
            root.transform.SetParent(worldMapRoot.transform, false);
            root.transform.position = MapPositionToWorld(definition.MapPosition);

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.SetParent(root.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            pedestal.transform.localScale = new Vector3(1.45f, 0.08f, 1.45f);
            var pedestalCollider = pedestal.GetComponent<Collider>();
            pedestalCollider.enabled = false;
            Destroy(pedestalCollider);
            pedestal.GetComponent<Renderer>().material = CreateWorldMaterial(WorldLandmarkColor);

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beacon.name = "EventBeacon";
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            beacon.transform.localScale = new Vector3(0.72f, 2.2f, 0.72f);
            var beaconRenderer = beacon.GetComponent<Renderer>();
            beaconRenderer.material = CreateWorldMaterial(AccentColor);
            var beaconCollider = beacon.GetComponent<BoxCollider>();
            var marker = beacon.AddComponent<WorldEventMarker>();
            marker.Initialize(index);

            var lightObject = new GameObject("BeaconLight", typeof(Light));
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var beaconLight = lightObject.GetComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.range = 5.5f;
            beaconLight.intensity = 1.1f;
            beaconLight.color = AccentColor;
            beaconLight.shadows = LightShadows.None;

            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" },
                    28);
            }

            var labelObject = new GameObject("WorldLabel", typeof(TextMesh));
            labelObject.transform.SetParent(root.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 3.45f, 0f);
            labelObject.transform.rotation = mapCamera.transform.rotation;
            var label = labelObject.GetComponent<TextMesh>();
            label.font = uiFont;
            label.fontSize = 64;
            label.characterSize = 0.035f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = TextColor;
            label.richText = true;
            var labelRenderer = labelObject.GetComponent<MeshRenderer>();
            labelRenderer.sharedMaterial = uiFont.material;

            mapNodes.Add(new MapNodeView
            {
                Root = root,
                Marker = marker,
                BeaconRenderer = beaconRenderer,
                BeaconLight = beaconLight,
                Collider = beaconCollider,
                Label = label,
                EventIndex = index,
                Definition = definition
            });
        }

        private static Vector3 MapPositionToWorld(Vector2 mapPosition)
        {
            return new Vector3(
                Mathf.Lerp(-7.2f, 3.1f, mapPosition.x),
                0f,
                Mathf.Lerp(-3.5f, 3.1f, mapPosition.y));
        }

private void UpdateMapNodes()
        {
            if (mapNodes.Count == 0)
            {
                return;
            }

            for (var index = 0; index < mapNodes.Count; index++)
            {
                var node = mapNodes[index];
                var appeared = node.EventIndex <= eventIndex;
                node.Root.SetActive(appeared);
                if (!appeared)
                {
                    continue;
                }

                var isCurrent = node.EventIndex == eventIndex;
                var completed = node.EventIndex < eventIndex ||
                                (isCurrent && (eventResolved || campaignComplete));
                var interactive = isCurrent && !eventResolved && !campaignComplete;
                node.Collider.enabled = interactive && !eventOpened;
                node.BeaconRenderer.material.color = completed
                    ? CompletedNodeColor
                    : interactive ? AccentColor : new Color(0.22f, 0.19f, 0.16f, 1f);
                node.BeaconLight.color = completed ? new Color(0.32f, 0.72f, 0.42f, 1f) : AccentColor;
                node.BeaconLight.intensity = completed ? 0.22f : interactive ? 1.35f : 0.08f;
                node.Label.color = completed
                    ? new Color(0.72f, 0.90f, 0.76f, 1f)
                    : interactive ? TextColor : MutedTextColor;

                var stateLabel = completed
                    ? "已处理"
                    : interactive && eventOpened ? "交互中" : "点击调查";
                node.Label.text =
                    $"{node.Definition.MapLocation}\n{node.Definition.DisplayName}\n{stateLabel}";
            }

            mapHintText.text = campaignComplete
                ? "本轮主线已结算"
                : eventOpened
                    ? "事件档案已打开 · 在右侧选择卡牌"
                    : "新异象已出现 · 点击发光地标或按 Enter";
        }

        private void Update()
        {
            if (eventOpened || campaignComplete || mapCamera == null)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                var ray = mapCamera.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, 100f))
                {
                    var marker = hit.collider.GetComponentInParent<WorldEventMarker>();
                    if (marker != null && marker.EventIndex == eventIndex)
                    {
                        OpenCurrentEvent();
                    }
                }
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                OpenCurrentEvent();
            }
        }

        private void OpenCurrentEvent()
        {
            if (eventOpened || eventResolved || campaignComplete || CurrentEvent == null)
            {
                return;
            }

            eventOpened = true;
            interactionPromptRoot.SetActive(false);
            interactionContentRoot.SetActive(true);
            Refresh(
                $"已抵达 {CurrentEvent.MapLocation}。选择一张能够处理「{CurrentEvent.DisplayName}」的卡牌。");
            UpdatePreview();
            UpdateMapNodes();
            EventSystem.current.SetSelectedGameObject(primaryButton.gameObject);
        }


        private void BuildHand(Transform board)
        {
            var handPanel = CreateLayoutRect("HandPanel", board, 190);
            var background = handPanel.gameObject.AddComponent<Image>();
            background.color = new Color(0.075f, 0.06f, 0.085f, 1f);

            var layout = handPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 8, 8);
            layout.spacing = 4;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = CreateText(
                handPanel, "手牌　·　选择地图事件后拖入卡槽", 19, 24, 0, TextAnchor.MiddleLeft, MutedTextColor);
            title.fontStyle = FontStyle.Bold;

            handRow = CreateLayoutRect("HandRow", handPanel, 136);
            var handLayout = handRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            handLayout.spacing = 16;
            handLayout.childAlignment = TextAnchor.MiddleCenter;
            handLayout.childControlWidth = false;
            handLayout.childControlHeight = false;
            handLayout.childForceExpandWidth = false;
            handLayout.childForceExpandHeight = false;

            for (var index = 0; index < runtimeCards.Count; index++)
            {
                cardViews.Add(CreateCardView(handRow, runtimeCards[index]));
            }
        }

        private CardDragView CreateCardView(Transform parent, RuntimeCard runtimeCard)
        {
            var definition = runtimeCard.Definition;
            var card = CreateRect($"Card_{definition.Id}", parent, new Vector2(224, 130));
            var layoutElement = card.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = 224;
            layoutElement.preferredHeight = 130;

            var background = card.gameObject.AddComponent<Image>();
            background.color = CardColorFor(definition.Type);
            background.raycastTarget = true;

            var stripe = CreateRect("Accent", card, new Vector2(0, 5));
            stripe.anchorMin = new Vector2(0, 1);
            stripe.anchorMax = new Vector2(1, 1);
            stripe.pivot = new Vector2(0.5f, 1);
            stripe.anchoredPosition = Vector2.zero;
            stripe.sizeDelta = new Vector2(0, 5);
            var stripeImage = stripe.gameObject.AddComponent<Image>();
            stripeImage.color = AccentColorFor(definition.Type);
            stripeImage.raycastTarget = false;

            var label = CreateText(
                card, BuildCardLabel(definition), 16, 116, 200, TextAnchor.MiddleCenter, TextColor);
            label.raycastTarget = false;

            card.gameObject.AddComponent<CanvasGroup>();
            var view = card.gameObject.AddComponent<CardDragView>();
            view.Initialize(this, handRow, runtimeCard);
            return view;
        }

private void BeginEvent(int index, string message)
        {
            eventIndex = Mathf.Clamp(index, 0, campaign.EventSequence.Count - 1);
            eventOpened = false;
            eventResolved = false;
            campaignComplete = false;
            placedCard = null;

            foreach (var view in cardViews)
            {
                view.gameObject.SetActive(true);
                view.ReturnHome();
                view.SetInteractable(true);
            }

            var eventDefinition = CurrentEvent;
            if (eventDefinition == null || eventDefinition.Slots.Count == 0)
            {
                Refresh("配置错误：当前事件没有可用的卡槽。");
                return;
            }

            currentSlot = eventDefinition.Slots[0];
            eventKickerText.text = $"第 {state.Day} 日　/　共 {campaign.ClosingDay} 日　·　{eventDefinition.MapLocation}";
            eventTitleText.text = eventDefinition.DisplayName;
            eventDescriptionText.text = eventDefinition.Description;
            objectiveText.text = BuildObjective(eventDefinition);
            slotTitleText.text = "事件卡槽　·　拖入卡牌";
            slotTitleText.color = AccentHoverColor;
            slotHintText.text = BuildSlotHint(currentSlot);
            slotHintText.color = MutedTextColor;

            slotView.Initialize(this, slotImage, currentSlot, SlotColor, AccentColor);
            slotView.ResetVisual();

            interactionPromptRoot.SetActive(true);
            interactionContentRoot.SetActive(false);
            primaryButtonText.text = "确认执行";
            primaryButton.interactable = false;
            Refresh(message);
        }

public bool CanAccept(CardDragView candidate)
        {
            return eventOpened &&
                   !InteractionLocked &&
                   currentSlot != null &&
                   candidate != null &&
                   candidate.RuntimeCard != null &&
                   currentSlot.Accepts(candidate.RuntimeCard.Definition);
        }

        public bool TryPlaceCard(CardDragView candidate)
        {
            if (!eventOpened)
            {
                Refresh("请先点击地图上的事件节点，再选择卡牌。");
                return false;
            }

            if (!CanAccept(candidate))
            {
                Refresh("放置失败：卡牌类型或标签不满足当前事件卡槽。");
                return false;
            }

            if (placedCard != null && placedCard != candidate)
            {
                placedCard.ReturnHome();
            }

            placedCard = candidate;
            candidate.PlaceInto(slotView.transform as RectTransform);
            slotView.SetOccupied(true);
            slotTitleText.text = "已选择卡牌";
            slotHintText.text = "资源尚未扣除，确认后才会结算";
            slotTitleText.color = AccentHoverColor;
            slotHintText.color = TextColor;
            Refresh("卡牌已放入。此时尚未消耗资源，请检查结算预览。");
            UpdatePreview();
            return true;
        }

        public void BeginCardDrag(CardDragView candidate)
        {
            if (candidate != placedCard)
            {
                return;
            }

            placedCard = null;
            slotView.SetOccupied(false);
            candidate.MarkRemovedFromSlot();
            ResetSlotPrompt();
            Refresh("卡牌已取回，尚未消耗资源。");
            UpdatePreview();
        }

        public void ReturnCardToHand()
        {
            if (placedCard == null || eventResolved || campaignComplete)
            {
                return;
            }

            placedCard.ReturnHome();
            placedCard = null;
            slotView.SetOccupied(false);
            ResetSlotPrompt();
            Refresh("卡牌已返回手牌。");
            UpdatePreview();
        }

private void ResetSlotPrompt()
        {
            if (slotTitleText == null || slotHintText == null)
            {
                return;
            }

            slotTitleText.text = "事件卡槽　·　拖入卡牌";
            slotTitleText.color = AccentHoverColor;
            slotHintText.text = currentSlot == null ? string.Empty : BuildSlotHint(currentSlot);
            slotHintText.color = MutedTextColor;
        }


        private void ResolveEvent()
        {
            var activeCard = placedCard;
            var eventDefinition = CurrentEvent;
            if (!HasCardInSlot || activeCard == null || eventDefinition == null)
            {
                Refresh("无法执行：请先把合法卡牌放入事件卡槽。");
                return;
            }

            var command = new ResolveEventCommand(
                eventDefinition, new List<RuntimeCard> { activeCard.RuntimeCard });
            var result = new EventCommandHandler().Handle(command, state);
            if (!result.RuleResult.IsValid)
            {
                Refresh("规则拒绝：" + result.RuleResult.Message);
                UpdatePreview();
                return;
            }

            eventResolved = true;
            activeCard.SetInteractable(false);
            activeCard.gameObject.SetActive(false);
            slotView.SetResolved();
            slotTitleText.text = "结算完成";
            slotHintText.text = "后果已写入地图与轮回记录";
            slotTitleText.color = SuccessColor;
            slotHintText.color = TextColor;

            var resultFlag = result.RuleResult.Score >= 0
                ? eventDefinition.SuccessFlag
                : eventDefinition.FallbackFlag;
            Refresh(
                $"结算完成：{result.RuleResult.Message}，差值 {result.RuleResult.Score:+#;-#;0}。写入后果：{resultFlag}。");
            UpdatePreview();
            RefreshPrimaryButton();
        }

private void OnPrimaryAction()
        {
            if (!eventOpened && !campaignComplete)
            {
                Refresh("请先点击地图上的事件节点。");
                return;
            }

            if (campaignComplete)
            {
                BeginRun();
                return;
            }

            if (!eventResolved)
            {
                ResolveEvent();
                return;
            }

            if (eventIndex >= campaign.EventSequence.Count - 1)
            {
                ShowEnding();
                return;
            }

            AdvanceDay();
        }

        private void AdvanceDay()
        {
            var result = new AdvanceDayCommandHandler().Handle(
                new AdvanceDayCommand(), state, campaign.ClosingDay);

            if (!result.IsValid)
            {
                ShowEnding();
                return;
            }

            BeginEvent(
                eventIndex + 1,
                result.Message + " 新的异象出现在城市地图上。");
        }

private void ShowEnding()
        {
            campaignComplete = true;
            eventOpened = true;
            eventResolved = false;
            if (placedCard != null)
            {
                placedCard.gameObject.SetActive(false);
            }
            placedCard = null;
            slotView.SetResolved();
            interactionPromptRoot.SetActive(false);
            interactionContentRoot.SetActive(true);

            foreach (var view in cardViews)
            {
                view.SetInteractable(false);
            }

            var ending = CampaignEndingResolver.Resolve(state.Flags);
            eventKickerText.text = "轮回结算";
            eventTitleText.text = ending.Title;
            eventDescriptionText.text = ending.Summary;
            objectiveText.text = $"结局 ID：{ending.Id}";
            slotTitleText.text = "轮回闭环";
            slotHintText.text = "本轮状态已封存，可重新开始体验不同卡牌与后果组合。";
            slotTitleText.color = TextColor;
            slotHintText.color = TextColor;
            previewText.text = "你做出的选择已经写入历史记录。";
            statusText.text = $"达成结局：{ending.Title}";
            primaryButtonText.text = "重新开始";
            primaryButton.interactable = true;
            UpdateChronicle();
            UpdateMapNodes();
        }

        private void UpdatePreview()
        {
            if (previewText == null)
            {
                return;
            }

            var eventDefinition = CurrentEvent;
            if (campaignComplete)
            {
                previewText.text = "本轮已经结束。";
                return;
            }

            if (!HasCardInSlot || eventDefinition == null)
            {
                previewText.text = "预览：卡槽为空，不会消耗资源。";
                primaryButton.interactable = false;
                primaryButtonText.text = "确认执行";
                return;
            }

            var command = new ResolveEventCommand(
                eventDefinition, new List<RuntimeCard> { placedCard.RuntimeCard });
            var preview = new EventResolutionRule().Evaluate(command, state);
            if (!preview.IsValid)
            {
                previewText.text = "预览失败：" + preview.Message;
                primaryButton.interactable = false;
                primaryButtonText.text = "确认执行";
                return;
            }

            var definition = placedCard.RuntimeCard.Definition;
            var statLabel = GetStatLabel(eventDefinition.CheckStat);
            var statValue = definition.GetModifier(eventDefinition.CheckStat);
            var resultFlag = preview.Score >= 0
                ? eventDefinition.SuccessFlag
                : eventDefinition.FallbackFlag;
            previewText.text =
                $"预览：{statLabel} {statValue} - 难度 {eventDefinition.Difficulty} = {preview.Score:+#;-#;0}（{preview.Message}）\n" +
                $"消耗：{BuildCost(definition)}　·　结果旗标：{resultFlag}";
            primaryButton.interactable = true;
            primaryButtonText.text = "确认执行";
        }

private void Refresh(string message)
        {
            if (state == null)
            {
                return;
            }

            dayText.text = $"DAY {state.Day:00} / {campaign.ClosingDay:00}";
            resourcesText.text =
                $"御主 AP {state.MasterActionPoints}　英灵 AP {state.ServantActionPoints}　魔力 {state.Mana}/10　令咒 {state.CommandSpells}";
            statusText.text = message;
            UpdateChronicle();
            RefreshPrimaryButton();
            UpdateMapNodes();
        }

private void RefreshPrimaryButton()
        {
            if (primaryButton == null || primaryButtonText == null)
            {
                return;
            }

            if (!eventOpened && !campaignComplete)
            {
                primaryButtonText.text = "等待调查";
                primaryButton.interactable = false;
                return;
            }

            if (campaignComplete)
            {
                primaryButtonText.text = "重新开始";
                primaryButton.interactable = true;
                return;
            }

            if (!eventResolved)
            {
                primaryButtonText.text = "确认执行";
                primaryButton.interactable = HasCardInSlot;
                return;
            }

            primaryButtonText.text = eventIndex >= campaign.EventSequence.Count - 1
                ? "查看结局"
                : "关闭事件并进入下一日";
            primaryButton.interactable = true;
        }

private void UpdateChronicle()
        {
            if (historyText == null || state == null)
            {
                return;
            }

            var builder = new StringBuilder();
            builder.Append("当前后果：");
            if (state.Flags.Count == 0)
            {
                builder.Append("尚无");
            }
            else
            {
                foreach (var flag in state.Flags)
                {
                    builder.Append(flag).Append("　");
                }
            }

            builder.AppendLine();
            builder.Append("最近记录：");
            builder.Append(state.History.Count == 0
                ? "等待第一次选择"
                : state.History[state.History.Count - 1]);
            historyText.text = builder.ToString();
        }

private static string BuildObjective(EventDefinition definition)
        {
            return $"检定：{GetStatLabel(definition.CheckStat)}　·　难度 {definition.Difficulty}\n" +
                   $"成功：{definition.SuccessFlag}　/　代价：{definition.FallbackFlag}";
        }

        private static string BuildSlotHint(EventSlotDefinition slot)
        {
            var types = new List<string>();
            foreach (var type in slot.AllowedTypes)
            {
                types.Add(GetCardTypeLabel(type));
            }

            return $"可拖入：{string.Join(" / ", types)}　·　需要标签：{string.Join("、", slot.RequiredTags)}";
        }

        private static string BuildCardLabel(CardDefinition definition)
        {
            var statParts = new List<string>();
            var magic = definition.GetModifier("magic");
            var insight = definition.GetModifier("insight");
            if (magic != 0) statParts.Add($"魔术 {magic}");
            if (insight != 0) statParts.Add($"洞察 {insight}");
            if (statParts.Count == 0) statParts.Add("无属性修正");

            return $"{GetCardTypeLabel(definition.Type)}\n{definition.DisplayName}\n" +
                   $"{string.Join(" · ", statParts)}\n消耗 {BuildCost(definition)}";
        }

        private static string BuildCost(CardDefinition definition)
        {
            var parts = new List<string>();
            if (definition.MasterActionPointCost > 0)
                parts.Add($"御主 AP {definition.MasterActionPointCost}");
            if (definition.ServantActionPointCost > 0)
                parts.Add($"英灵 AP {definition.ServantActionPointCost}");
            if (definition.ManaCost > 0)
                parts.Add($"魔力 {definition.ManaCost}");
            return parts.Count == 0 ? "无" : string.Join(" / ", parts);
        }

        private static string GetStatLabel(string stat)
        {
            if (stat == "insight") return "洞察";
            if (stat == "magic") return "魔术";
            return stat;
        }

        private static string GetCardTypeLabel(CardType type)
        {
            switch (type)
            {
                case CardType.Character: return "角色";
                case CardType.Spell: return "魔术";
                case CardType.Item: return "道具";
                case CardType.Intel: return "情报";
                case CardType.Relic: return "圣遗物";
                case CardType.Fate: return "命运";
                default: return type.ToString();
            }
        }

        private static Color CardColorFor(CardType type)
        {
            switch (type)
            {
                case CardType.Character: return new Color(0.28f, 0.19f, 0.16f, 1f);
                case CardType.Intel: return new Color(0.16f, 0.24f, 0.24f, 1f);
                case CardType.Spell: return new Color(0.22f, 0.17f, 0.27f, 1f);
                default: return new Color(0.22f, 0.19f, 0.20f, 1f);
            }
        }

        private static Color AccentColorFor(CardType type)
        {
            switch (type)
            {
                case CardType.Character: return new Color(0.78f, 0.42f, 0.23f, 1f);
                case CardType.Intel: return new Color(0.38f, 0.68f, 0.65f, 1f);
                case CardType.Spell: return new Color(0.65f, 0.47f, 0.82f, 1f);
                default: return AccentColor;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }

        private static RectTransform CreatePanel(
            string name, Transform parent, float width, float height, Color color)
        {
            var panel = CreateRect(name, parent, new Vector2(width, height));
            var layoutElement = panel.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = width;
            layoutElement.preferredHeight = height;
            panel.gameObject.AddComponent<Image>().color = color;
            return panel;
        }

        private static RectTransform CreateLayoutRect(string name, Transform parent, float height)
        {
            var rect = CreateRect(name, parent, new Vector2(0, height));
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.flexibleWidth = 1;
            return rect;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 size)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = item.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform CreateStretchRect(string name, Transform parent)
        {
            var rect = CreateRect(name, parent, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;

            var text = rect.gameObject.AddComponent<Text>();
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" }, 28);
            }

            text.font = uiFont;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = true;
            return text;
        }

private static Text CreateAnchoredText(
            Transform parent,
            string value,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size,
            Color color)
        {
            var rect = CreateRect("Text", parent, size);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var text = rect.gameObject.AddComponent<Text>();
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" }, 28);
            }

            text.font = uiFont;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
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
            Color color,
            out Text labelText)
        {
            var rect = CreateRect(label, parent, size);
            var layoutElement = rect.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = size.x;
            layoutElement.preferredHeight = size.y;

            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.38f, 0.38f, 0.38f, 0.55f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            labelText = CreateText(
                rect, label, 20, size.y, size.x, TextAnchor.MiddleCenter, TextColor);
            labelText.fontStyle = FontStyle.Bold;
            labelText.raycastTarget = false;
            var labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}

