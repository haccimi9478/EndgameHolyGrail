using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HGW.EditorTools
{
    /// <summary>
    /// 把 Assets/_HGW/Resources/HGWArt/ 下的 PNG 自动设成 Sprite，并按文件名套九宫格边距。
    /// 美术只要把图丢进这个目录，不用手动点 Import Settings。
    /// 文件名规则见 ui_spec.csv。
    /// </summary>
    public sealed class HGWArtPostprocessor : AssetPostprocessor
    {
        private const string Folder = "/Resources/HGWArt/";

        // Vector4 = (左边距, 下边距, 右边距, 上边距)，单位像素（@2x 图上的实际像素）
        private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "ui_panel_9s",     new Vector4(24, 24, 24, 24) },
            { "ui_btn_primary",  new Vector4(24, 14, 24, 14) },
            { "ui_btn_secondary",new Vector4(24, 14, 24, 14) },
            { "ui_btn_slot",     new Vector4(20, 12, 20, 12) },
            { "ui_chip",         new Vector4(16, 10, 16, 10) },
            { "ui_bar_bg",       new Vector4(10, 10, 10, 10) },
            { "ui_bar_fill",     new Vector4(10, 10, 10, 10) },
            { "ui_tile",         new Vector4(12, 12, 12, 12) },
        };

        private void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            if (path.IndexOf(Folder, System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;

            var file = System.IO.Path.GetFileNameWithoutExtension(path);
            foreach (var pair in Borders)
            {
                if (file.StartsWith(pair.Key, System.StringComparison.OrdinalIgnoreCase))
                {
                    importer.spriteBorder = pair.Value;
                    break;
                }
            }
        }

        [MenuItem("HGW/切图/重新导入 HGWArt")]
        private static void ReimportAll()
        {
            var folder = "Assets/_HGW/Resources/HGWArt";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogWarning("没有找到 " + folder + "，先把 ui_spec.csv 里的切图放进去。");
                return;
            }

            AssetDatabase.ImportAsset(folder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("HGWArt 已按九宫格规则重新导入。");
        }
    }
}
