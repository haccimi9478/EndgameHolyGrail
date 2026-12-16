using System.Collections.Generic;
using HGW.Challenge;
using HGW.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    // Project the actual FBX transforms into the same Canvas as the planner.
    public sealed partial class SaberChallengeDemo
    {
        [SerializeField] private GameObject worldRoot;
        [SerializeField] private Camera mapCamera;
        [SerializeField] private Transform grailMap;

        private const float PanelWidth = 480f;
        private const float Margin = 20f;
        private readonly Dictionary<string, Transform> sockets = new Dictionary<string, Transform>();
        private readonly List<Pin> markers = new List<Pin>();
        private readonly List<Pin> sites = new List<Pin>();
        private readonly List<Button> relics = new List<Button>();
        private RectTransform pinLayer;
        private RectTransform planner;
        private Text setupHint;
        private Button nextDayButton;
        private Button executeButton;
        private Button clearButton;
        private Button healButton;
        private readonly List<Button> slots = new List<Button>();
        private Color mapAmbient;

        private sealed class Pin
        {
            public Transform Target;
            public RectTransform Rect;
            public Button Button;
            public Image Accent;
            public Image Icon;
            public Text Label;
            public string Caption;
            public MapEventState Event;
        }

        private void BindMap()
        {
            mapAmbient = RenderSettings.ambientLight;
            foreach (var node in grailMap.GetComponentsInChildren<Transform>(true))
            {
                if (node.name.StartsWith("Socket_") || node.name.StartsWith("Summon_"))
                    sockets.Add(node.name, node);
            }
        }

        public static string SocketName(MapEventState item)
        {
            // The day's prefix changes. Combat and intel retain their stable numbered suffix.
            switch (item.Type)
            {
                case MapEventType.Combat:
                case MapEventType.Intel:
                    return "Socket_" + item.Type + item.Id.Substring(item.Id.LastIndexOf('_'));
                case MapEventType.Church: return "Socket_Church";
                case MapEventType.Special: return "Socket_Special";
                case MapEventType.MordredChallenge: return "Socket_Mordred";
                case MapEventType.Boss: return "Socket_Boss";
                default: throw new System.ArgumentOutOfRangeException(nameof(item));
            }
        }

        private static string PinIcon(MapEventType type)
        {
            switch (type)
            {
                case MapEventType.Combat: return "ui_icon_sword";
                case MapEventType.Intel: return "ui_icon_clue";
                case MapEventType.Church: return "ui_icon_church";
                case MapEventType.Special: return "ui_icon_special";
                case MapEventType.MordredChallenge: return "ui_icon_shield";
                default: return "ui_icon_boss";
            }
        }

        private static Image Plate(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rect = CreateRect(name, parent, new Vector2(w, h));
            Anchor(rect, Vector2.up, Vector2.up, new Vector2(x, -y));
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Line(Transform parent, string label, float x, float y, float w, float h,
            int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = CreateText(parent, label, size, h, w, align, color);
            Anchor(text.rectTransform, Vector2.up, Vector2.up, new Vector2(x, -y));
            return text;
        }

        private static RectTransform PanelRect(Transform parent, string name)
        {
            var panel = CreateRect(name, parent, new Vector2(PanelWidth, 770));
            var right = new Vector2(1, .5f);
            Anchor(panel, right, right, new Vector2(-Margin, -28));
            HGWArt.Apply(panel.gameObject.AddComponent<Image>(), "ui_panel_9s_normal", Panel);
            Plate(panel, "GoldRule", 24, 0, 65, 3, Gold);
            return panel;
        }

        private void BuildHud()
        {
            pinLayer = CreateRect("MapPins", canvas.transform, Vector2.zero);
            pinLayer.anchorMin = Vector2.zero;
            pinLayer.anchorMax = Vector2.one;
            pinLayer.offsetMin = pinLayer.offsetMax = Vector2.zero;

            var bar = Plate(canvas.transform, "ChallengeTopBar", Margin, 16, 0, 62, HGWPalette.Ink700);
            bar.rectTransform.anchorMax = Vector2.one;
            bar.rectTransform.sizeDelta = new Vector2(-Margin * 2, 62);
            Plate(bar.transform, "Gold", 0, 0, 4, 62, Gold);
            Line(bar.transform, "终焉圣杯战争", 25, 0, 216, 62, 26, TextColor).fontStyle = FontStyle.Bold;
            Plate(bar.transform, "Divider", 225, 19, 1, 24, HGWPalette.Line1);
            headerText = Line(bar.transform, "召唤准备    /    SABER", 250, 0, 410, 62, 20, Gold);
            resourceText = CreateText(bar.transform, "关底挑战    /    亚瑟王与圆桌骑士", 18, 62, 840, TextAnchor.MiddleRight, TextColor);
            Anchor(resourceText.rectTransform, Vector2.one, Vector2.one, new Vector2(-24, 0));

            planner = PanelRect(canvas.transform, "PlannerPanel");
            var art = CreateRect("EventIllustrationSlot", planner, new Vector2(PanelWidth, 196));
            PositionInPanel(art, 0, 0);
            eventIllustration = art.gameObject.AddComponent<HGWIllustrationSlot>();
            eventTitleText = Line(planner, "", 24, 210, 432, 43, 28, Gold);
            eventTitleText.fontStyle = FontStyle.Bold;
            eventDescriptionText = Line(planner, "", 24, 265, 432, 82, 18, TextColor, TextAnchor.UpperLeft);
            eventMetaText = Line(planner, "", 24, 347, 432, 60, 16, Muted);
            Plate(planner, "Rule", 24, 421, 432, 1, HGWPalette.Line1);
            timelineTitleText = Line(planner, "行动序列", 24, 435, 432, 40, 21, Gold);
            BuildTimeline(planner);
            statusText = Line(planner, "", 24, 610, 432, 69, 16, Muted);
            executeButton = CreateButton(planner, "执行下一行动", ExecuteNextAction, new Vector2(180, 53), Gold);
            PositionInPanel((RectTransform)executeButton.transform, 24, -694);
            clearButton = CreateButton(planner, "清空计划", ClearPlan, new Vector2(110, 53), Navy);
            PositionInPanel((RectTransform)clearButton.transform, 214, -694);
            nextDayButton = CreateButton(planner, "下一日", AdvanceDay, new Vector2(122, 53), Navy);
            PositionInPanel((RectTransform)nextDayButton.transform, 334, -694);
            healButton = CreateButton(canvas.transform, "使用药剂治疗", UseHealingPotion, new Vector2(166, 48), Navy);
            Anchor((RectTransform)healButton.transform, Vector2.zero, Vector2.zero, new Vector2(20, 36));
            healButton.gameObject.SetActive(false);
            planner.gameObject.SetActive(false);
        }

        private void BuildTimeline(Transform parent)
        {
            for (var row = 0; row < 2; row++)
            {
                var actor = row == 0 ? ActorRole.Master : ActorRole.Servant;
                Line(parent, ActorName(actor), 24, 484 + row * 62, 49, 54, 17, Muted);
                for (var i = 0; i < ChallengeRunState.DailyActionSlots; i++)
                {
                    var slot = i + 1;
                    var button = CreateButton(parent, (row == 0 ? "主" : "英") + slot,
                        () => SelectSlot(actor, slot), new Vector2(72, 54), Navy);
                    PositionInPanel((RectTransform)button.transform, 72 + i * 78, -484 - row * 62);
                    var label = button.GetComponentInChildren<Text>();
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 11;
                    label.resizeTextMaxSize = 17;
                    slots.Add(button);
                    timelineTexts.Add(label);
                }
            }
        }

        private void BuildSetup()
        {
            var panel = PanelRect(canvas.transform, "SetupOverlay");
            setupOverlay = panel.gameObject;
            var illustration = CreateRect("SummonIllustration", panel, new Vector2(PanelWidth, 196));
            PositionInPanel(illustration, 0, 0);
            illustration.gameObject.AddComponent<HGWIllustrationSlot>().Show("combat", 3, "SABER   /   亚瑟王与圆桌骑士");
            Line(panel, "选择圣遗物", 24, 210, 432, 45, 28, Gold).fontStyle = FontStyle.Bold;
            Line(panel, "选定一件圣遗物，再点击地图上的召唤地点。", 24, 265, 432, 42, 18, TextColor);
            for (var i = 0; i < 3; i++)
            {
                var choice = i;
                var relic = CreateButton(panel, $"圣遗物轮廓 {i + 1}", () => SelectRelic(choice), new Vector2(432, 70), Navy);
                PositionInPanel((RectTransform)relic.transform, 24, -329 - i * 81);
                AddButtonIcon(relic, RelicIcon(i));
                relics.Add(relic);
                var site = CreatePin($"Summon_{i + 1}", $"召唤点 {i + 1}", SiteIcon(i), Gold, () => SelectSite(choice));
                sites.Add(site);
            }
            Plate(panel, "Rule", 24, 587, 432, 1, HGWPalette.Line1);
            setupHint = Line(panel, "", 24, 607, 432, 60, 17, Muted);
            confirmSetupButton = CreateButton(panel, "确认召唤", ConfirmSummon, new Vector2(432, 53), Gold);
            PositionInPanel((RectTransform)confirmSetupButton.transform, 24, -694);
            UpdateConfirmButton();
            LayoutMap();
        }

        private void UpdateConfirmButton()
        {
            confirmSetupButton.interactable = selectedRelic >= 0 && selectedSite >= 0;
            for (var i = 0; i < 3; i++)
            {
                HGWArt.Apply(relics[i].image, i == selectedRelic ? "ui_btn_slot_9s_selected" : "ui_btn_secondary_9s_normal", Navy);
                sites[i].Button.interactable = selectedRelic >= 0;
                StylePin(sites[i], i == selectedSite, false, false);
            }
            setupHint.text = selectedRelic < 0 ? "请选择圣遗物。" :
                selectedSite < 0 ? $"已选圣遗物 {selectedRelic + 1}，请选择召唤地点。" :
                $"圣遗物 {selectedRelic + 1}    /    召唤点 {selectedSite + 1}";
        }

        private Pin CreatePin(string name, string caption, string icon, Color color, UnityEngine.Events.UnityAction click)
        {
            var socket = sockets[name];
            var rect = CreateRect(name, pinLayer, new Vector2(114, 44));
            rect.pivot = new Vector2(.5f, 0);
            var face = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(click);
            var tint = button.colors;
            tint.highlightedColor = HGWPalette.Select;
            tint.pressedColor = HGWPalette.Gold;
            tint.disabledColor = Muted;
            tint.colorMultiplier = 1.18f;
            button.colors = tint;
            var tab = Plate(rect, "Type", 0, 0, 4, 44, color);
            var glyph = Plate(rect, "Icon", 11, 10, 24, 24, color);
            HGWArt.ApplyIcon(glyph, icon, color);
            var label = Line(rect, caption, 37, 0, 73, 44, 16, TextColor, TextAnchor.MiddleCenter);
            var pointer = Plate(rect, "Pointer", 57, 44, 12, 12, HGWPalette.Ink700).rectTransform;
            pointer.pivot = new Vector2(.5f, .5f);
            pointer.localRotation = Quaternion.Euler(0, 0, 45);
            var dot = Plate(rect, "Anchor", 57, 57, 8, 8, color).rectTransform;
            dot.pivot = new Vector2(.5f, .5f);
            dot.localRotation = Quaternion.Euler(0, 0, 45);
            return new Pin { Target = socket, Rect = rect, Button = button, Accent = tab, Icon = glyph, Label = label, Caption = caption };
        }

        private static void StylePin(Pin pin, bool selected, bool planned, bool done)
        {
            HGWArt.Apply(pin.Button.image, selected ? "ui_btn_primary_9s_normal" :
                planned ? "ui_btn_slot_9s_selected" : "ui_panel_9s_normal", Panel);
            pin.Label.color = selected ? HGWPalette.Ink900 : done ? Muted : planned ? Gold : TextColor;
            pin.Icon.color = selected ? HGWPalette.Ink900 : done ? Muted : pin.Accent.color;
            pin.Label.fontSize = done || planned ? 14 : 16;
            pin.Label.text = pin.Caption + (done ? "\n已完成" : planned ? "\n已安排" : "");
        }

        private void RebuildMarkers()
        {
            foreach (var marker in markers)
            {
                marker.Rect.gameObject.SetActive(false);
                Destroy(marker.Rect.gameObject);
            }
            markers.Clear();
            foreach (var item in run.DayEvents)
            {
                var pin = CreatePin(SocketName(item), MarkerCode(item), PinIcon(item.Type),
                    EventColor(item.Type), () => SelectEvent(item));
                pin.Event = item;
                markers.Add(pin);
            }
        }

        private bool Planned(MapEventState item)
        {
            foreach (var a in run.Plan)
                if (a.EventId == item.Id) return true;
            return false;
        }

        private void UpdateMarkers()
        {
            pinLayer.gameObject.SetActive(!tacticalBattleActive && run.Phase == ChallengePhase.Planning);
            foreach (var pin in markers)
            {
                var done = pin.Event.IsUsed;
                pin.Button.interactable = !done && !tacticalBattleActive;
                StylePin(pin, !done && selectedEvent == pin.Event, Planned(pin.Event), done);
            }
            LayoutMap();
        }

        private void LateUpdate() => LayoutMap();

        private void LayoutMap()
        {
            if (!canvas || !canvas.isActiveAndEnabled || !mapCamera.isActiveAndEnabled) return;
            var area = ((RectTransform)canvas.transform).rect;
            // Reserve the right rail, then fit the island landmarks and the lowest pin.
            var rail = PanelWidth + Margin * 2;
            if (area.width <= rail || area.height < 1) return;
            var zoom = Mathf.Max(14.7f / area.height, 17.6f / (area.width - rail));
            var size = zoom * area.height * .5f;
            if (!Mathf.Approximately(mapCamera.orthographicSize, size)) mapCamera.orthographicSize = size;
            var position = mapCamera.transform.position;
            var center = -5.6f + rail * zoom * .5f;
            if (!Mathf.Approximately(position.x, center))
                mapCamera.transform.position = new Vector3(center, position.y, position.z);
            if (!pinLayer.gameObject.activeInHierarchy) return;
            foreach (var pin in run.Phase == ChallengePhase.Setup ? sites : markers)
            {
                var v = mapCamera.WorldToViewportPoint(pin.Target.position);
                var point = new Vector2((v.x - .5f) * area.width, (v.y - .5f) * area.height + 13);
                if (pin.Rect.anchoredPosition != point) pin.Rect.anchoredPosition = point;
            }
        }
    }
}
