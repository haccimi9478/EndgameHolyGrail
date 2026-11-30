using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.UI
{
    /// <summary>
    /// 事件插画槽。挂在事件面板（PlannerPanel）的顶部，自己会长出一块 8:3 的插画区。
    /// 用法：slot.Show("combat", 1, "战斗 · 03")；
    /// 没有图就退化成"类型色 + 编号"，不会塌，也不会报错。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class HGWIllustrationSlot : MonoBehaviour
    {
        [Header("布局（相对父面板）")]
        [SerializeField] private float height = 180f;
        [SerializeField] private float sidePadding = 16f;
        [SerializeField] private float topOffset = -16f;

        private Image _frame;
        private Image _art;
        private Text _caption;
        private RectTransform _rt;

        private static readonly Dictionary<string, Color> KindColors = new Dictionary<string, Color>
        {
            { "combat",  new Color32(255, 106, 51, 255) },   // Ember
            { "intel",   new Color32(0, 224, 184, 255) },    // Teal
            { "church",  new Color32(255, 197, 61, 255) },   // Gold
            { "special", new Color32(157, 92, 255, 255) },   // Violet
            { "mordred", new Color32(255, 45, 85, 255) },    // Crimson
            { "boss",    new Color32(255, 197, 61, 255) },   // Gold
        };

        private void Awake()
        {
            Build();
        }

        private void Build()
        {
            if (_art != null)
            {
                return;
            }

            _rt = GetComponent<RectTransform>();

            var frameGo = new GameObject("Illustration", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(transform, false);
            var frt = frameGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 1f);
            frt.anchorMax = new Vector2(1f, 1f);
            frt.pivot = new Vector2(0.5f, 1f);
            frt.anchoredPosition = new Vector2(0f, topOffset);
            frt.sizeDelta = new Vector2(-sidePadding * 2f, height);
            _frame = frameGo.GetComponent<Image>();
            _frame.color = HGWPalette.Ink700;
            _frame.raycastTarget = false;

            var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image));
            artGo.transform.SetParent(frameGo.transform, false);
            var artRt = artGo.GetComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = new Vector2(1f, 1f);
            artRt.offsetMax = new Vector2(-1f, -1f);
            _art = artGo.GetComponent<Image>();
            _art.raycastTarget = false;
            _art.type = Image.Type.Simple;
            _art.preserveAspect = false;

            var capGo = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            capGo.transform.SetParent(artGo.transform, false);
            var crt = capGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(1f, 0f);
            crt.pivot = new Vector2(0f, 0f);
            crt.offsetMin = new Vector2(12f, 8f);
            crt.offsetMax = new Vector2(-12f, 30f);
            _caption = capGo.GetComponent<Text>();
            _caption.font = FindUiFont();
            _caption.fontSize = 15;
            _caption.alignment = TextAnchor.LowerLeft;
            _caption.raycastTarget = false;
            _caption.color = new Color(0.95f, 0.9f, 0.82f, 0.85f);
            _caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            _caption.verticalOverflow = VerticalWrapMode.Truncate;
            _caption.text = string.Empty;
        }

        /// <summary>切换事件；kind 传 combat / intel / church / special / mordred / boss。</summary>
        public void Show(string kind, int variant, string caption)
        {
            Build();
            var key = (kind ?? "combat").Trim().ToLowerInvariant();
            var tint = KindColors.TryGetValue(key, out var c) ? c : HGWPalette.Gold;
            var name = string.Format("ui_event_{0}_{1:00}", key, Mathf.Max(1, variant));

            var sprite = HGWArt.Get(name);
            if (sprite != null)
            {
                _art.sprite = sprite;
                _art.color = Color.white;
                _caption.text = caption ?? string.Empty;
                _caption.color = new Color(0.95f, 0.9f, 0.82f, 0.9f);
                return;
            }

            // 没有图：类型色渐变 + 角标，至少能看出是哪一类事件
            _art.sprite = null;
            _art.color = new Color(tint.r * 0.16f, tint.g * 0.16f, tint.b * 0.16f, 1f);
            _frame.color = new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 0.55f);
            _caption.text = (caption ?? string.Empty) + "  [" + name + "]";
            _caption.color = new Color(tint.r, tint.g, tint.b, 0.9f);
        }

        public void Clear()
        {
            Build();
            _art.sprite = null;
            _art.color = HGWPalette.Ink600;
            _frame.color = HGWPalette.Line1;
            _caption.text = string.Empty;
        }

        private static Font FindUiFont()
        {
            var names = new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" };
            var font = Font.CreateDynamicFontFromOSFont(names, 15);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>插画区占的高度，程序排版时可以用它算下方正文的起始位置。</summary>
        public float SlotHeight
        {
            get { return height + Mathf.Abs(topOffset); }
        }
    }
}
