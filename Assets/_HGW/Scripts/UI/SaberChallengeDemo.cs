using System.Collections.Generic;
using HGW.Challenge;
using HGW.Core;
using HGW.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    public sealed partial class SaberChallengeDemo : MonoBehaviour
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
        private Canvas canvas;
        private GameObject setupOverlay;
        private GameObject challengeResultOverlay;
        private GameObject churchOverlay;
        private Text churchStatusText;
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


        private void Start()
        {
            run = ChallengeContentFactory.CreateSaberRun();
            random = new SeededRandomSource((ulong)System.DateTime.Now.Ticks);
            BindMap();
            BuildInterface();
            BuildSetup();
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            BuildHud();
        }

        private void SelectRelic(int index)
        {
            selectedRelic = index;
            run.RelicChoice = index;
            UpdateConfirmButton();
        }

        private void SelectSite(int index)
        {
            if (selectedRelic < 0)
            {
                return;
            }
            selectedSite = index;
            run.SummonSite = index;
            UpdateConfirmButton();
        }

        private void ConfirmSummon()
        {
            if (selectedRelic < 0 || selectedSite < 0)
            {
                return;
            }

            run.ServantSummoned = true;
            setupOverlay.SetActive(false);
            foreach (var site in sites) site.Rect.gameObject.SetActive(false);
            planner.gameObject.SetActive(true);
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

        private void SelectEvent(MapEventState selected)
        {
            if (tacticalBattleActive || churchOverlay != null || run.Phase != ChallengePhase.Planning ||
                selected.IsUsed || run.FindEvent(selected.Id) != selected) return;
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
            if (run.IsSlotSpent(actor, slot) || slot > run.EffectiveActionSlots(actor))
            {
                selectedSlot = 0;
                statusText.text = run.IsSlotSpent(actor, slot) ? "该行动槽今天已经使用。" : "重伤期间无法使用此行动槽。";
                return;
            }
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
                RenderSettings.ambientLight = HGWPalette.Ink400;

                statusText.text = $"进入战斗：{mapEvent.Title}";
                var battleView = GetComponent<TacticalBattleDemo>();
                if (battleView == null) battleView = gameObject.AddComponent<TacticalBattleDemo>();
                battleView.Initialize(canvas, mapCamera, worldRoot, run, mapEvent, OnTacticalBattleCompleted);
                RefreshAll();
                return;
            }

            ResolveMapEvent(mapEvent, joint);
            run.ClearResolvedAction(next.Slot, mapEvent.Id);
            RefreshAll();
            if (mapEvent.Type == MapEventType.Church) ShowChurch();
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
            RenderSettings.ambientLight = mapAmbient;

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
                RefreshAll();
                ShowChallengeResult(success);
                return;
            }

            run.ClearResolvedAction(slot, combatEvent.Id);
            if (run.IsHeavyInjured) run.TryClearSlot(ActorRole.Master, ChallengeRunState.DailyActionSlots);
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

        private void UseHealingPotion()
        {
            if (run.Phase != ChallengePhase.Planning || tacticalBattleActive || churchOverlay != null) return;
            statusText.text = run.UsePotionToHeal() ? "已使用药剂，重伤解除。" : "需要重伤状态和一瓶治疗药剂。";
            RefreshAll();
        }

        private void ShowChurch()
        {
            churchOverlay = new GameObject("ChurchOverlay", typeof(RectTransform), typeof(Image));
            churchOverlay.transform.SetParent(canvas.transform, false);
            var background = churchOverlay.GetComponent<RectTransform>();
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            churchOverlay.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.94f);
            churchOverlay.AddComponent<HGWPlaceholderBackground>();
            churchOverlay.GetComponent<Image>().raycastTarget = true;

            var title = CreateText(churchOverlay.transform, "灰烬教会", 34, 55, 700, TextAnchor.MiddleCenter, Gold);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 190));
            churchStatusText = CreateText(churchOverlay.transform, string.Empty, 21, 70, 720, TextAnchor.MiddleCenter, TextColor);
            Anchor(churchStatusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 95));
            var potion = CreateButton(churchOverlay.transform, "治疗药剂 · 15 圣砂", () => BuyChurchItem(false), new Vector2(340, 55), Navy);
            Anchor(potion.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 25));
            var charm = CreateButton(churchOverlay.transform, "魔力护符 +20 · 30 圣砂", () => BuyChurchItem(true), new Vector2(340, 55), Navy);
            Anchor(charm.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -45));
            var leave = CreateButton(churchOverlay.transform, "离开教会", CloseChurch, new Vector2(200, 50), Gold);
            Anchor(leave.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -125));
            UpdateChurchStatus("本次访问已消耗行动；购买不再消耗行动。");
        }

        private void BuyChurchItem(bool charm)
        {
            string message;
            if (charm) run.TryBuyChurchManaCharm(out message);
            else run.TryBuyChurchPotion(out message);
            UpdateChurchStatus(message);
            RefreshAll();
        }

        private void UpdateChurchStatus(string message)
        {
            churchStatusText.text = $"圣砂 {run.SaintSand}　药剂库存 {run.ChurchPotionsRemaining}　护符 {(run.ChurchManaCharmAvailable ? "有货" : "售罄")}\n{message}";
        }

        private void CloseChurch()
        {
            Destroy(churchOverlay);
            churchOverlay = null;
            statusText.text = "离开教会。";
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
            challengeResultOverlay.AddComponent<HGWPlaceholderBackground>();
            challengeResultOverlay.GetComponent<Image>().raycastTarget = true;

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
            headerText.text = $"第 {run.Day:00} 日  /  {ChallengeRunState.FinalDay:00}    ·    SABER";
            resourceText.text =
                $"魔力上限 {run.EffectiveManaCap}　圣砂 {run.SaintSand}　龙牙 {run.DragonTeeth}　密卷 {run.Scrolls}　枯骨 {run.Bones}　药剂 {run.Potions}";
            executeButton.interactable = clearButton.interactable = run.Plan.Count > 0;
            nextDayButton.interactable = run.Day < ChallengeRunState.FinalDay;
            healButton.gameObject.SetActive(run.IsHeavyInjured);
            healButton.interactable = run.Potions > 0;
            UpdateEventPanel();
            UpdateTimeline();
            UpdateMarkers();
        }

        private void UpdateEventPanel()
        {
            if (selectedEvent == null)
            {
                eventTitleText.text = "事件详情";
                eventDescriptionText.text = "点击地图标记查看事件。选择下方行动槽，再点地图标记即可安排。";
                eventMetaText.text = "主角和英灵在相同序号选择同一事件，可组成联合行动。";
                eventIllustration.Show("special", 1, "圣杯挑战 · 选择地图事件");
                return;
            }
            eventTitleText.text = selectedEvent.Title;
            eventDescriptionText.text = selectedEvent.Description;
            eventMetaText.text =
                $"类型：{EventLabel(selectedEvent.Type)}　状态：{(selectedEvent.IsUsed ? "已处理" : Planned(selectedEvent) ? "已安排" : "可处理")}\n" +
                $"莫德雷德线索：{run.MordredClues} / 2";
            ShowEventIllustration(selectedEvent);
        }

        private void UpdateTimeline()
        {
            timelineTitleText.text = selectedSlot > 0
                ? $"行动序列    /    {ActorName(selectedActor)} {selectedSlot}  ·  选择地图事件"
                : $"行动序列    /    {run.Plan.Count} 项已安排";
            var index = 0;
            for (var actorIndex = 0; actorIndex < 2; actorIndex++)
            {
                var actor = actorIndex == 0 ? ActorRole.Master : ActorRole.Servant;
                for (var slot = 1; slot <= ChallengeRunState.DailyActionSlots; slot++)
                {
                    var text = timelineTexts[index++];
                    run.HasSlot(actor, slot, out var action);
                    var button = slots[index - 1];
                    var active = actor == selectedActor && slot == selectedSlot;
                    var used = run.IsSlotSpent(actor, slot);
                    var injured = slot > run.EffectiveActionSlots(actor);
                    button.interactable = !used && !injured;
                    HGWArt.Apply(button.image, active ? "ui_btn_slot_9s_selected" : "ui_btn_slot_9s_normal", Navy);
                    var detail = used ? "已用" : injured ? "重伤" : action == null ? null : MarkerCode(run.FindEvent(action.EventId));
                    text.text = detail == null ? slot.ToString("00") : $"{slot:00}\n{detail}";
                    text.color = active ? Gold : used || injured ? Muted : action != null ? Success : TextColor;
                }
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
                case MapEventType.Combat: return "战斗 " + suffix;
                case MapEventType.Intel: return "情报 " + suffix;
                case MapEventType.Church: return "教会";
                case MapEventType.Special: return "异象";
                case MapEventType.MordredChallenge: return "莫德雷德";
                case MapEventType.Boss: return "王座决战";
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
