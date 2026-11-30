using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.UI
{
    /// <summary>
    /// 按名字加载美术资源。图片放在 Assets/_HGW/Resources/HGWArt/*.png
    /// 找不到就退回纯色，保证美术没做好时程序也能跑。
    /// 用法：HGWArt.Apply(panelImage, "ui_panel_9s_normal", HGWPalette.Ink700);
    /// </summary>
    public static class HGWArt
    {
        public const string Root = "HGWArt/";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (Cache.TryGetValue(name, out var cached))
            {
                return cached;
            }

            var sprite = Resources.Load<Sprite>(Root + name);
            Cache[name] = sprite;
            return sprite;
        }

        /// <summary>把图片套到 Image 上；没有图片时用 fallback 纯色。</summary>
        public static void Apply(Image image, string name, Color fallback, bool sliced = true)
        {
            if (image == null)
            {
                return;
            }

            var sprite = Get(name);
            if (sprite == null)
            {
                image.sprite = null;
                image.color = fallback;
                return;
            }

            image.sprite = sprite;
            image.color = Color.white;
            if (sliced && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
            }
        }

        /// <summary>图标用：找不到就画一个占位圆点，避免布局塌掉。</summary>
        public static void ApplyIcon(Image image, string iconName, Color tint)
        {
            if (image == null)
            {
                return;
            }

            var sprite = Get(iconName);
            image.sprite = sprite;
            image.color = sprite != null ? tint : new Color(tint.r, tint.g, tint.b, 0.35f);
            image.preserveAspect = true;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
