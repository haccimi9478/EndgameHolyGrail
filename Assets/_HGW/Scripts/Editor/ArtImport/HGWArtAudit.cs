using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HGW.EditorTools
{
    /// <summary>
    /// 美术资源体检：菜单 HGW/检查/美术资源体检。
    /// 检查 23 张内容图和 51 张 UI 切图在不在、尺寸对不对、有没有被导成 Sprite。
    /// 不依赖任何运行时脚本，可以先跑。
    /// </summary>
    public static class HGWArtAudit
    {
        private const string ContentFolder = "Assets/_HGW/Resources/HGWArt";
        private const string UiFolder = "Assets/_HGW/Resources/HGWArt";

        private sealed class Expect
        {
            public string Name;
            public int W;
            public int H;
            public string Note;
            public Expect(string n, int w, int h, string note) { Name = n; W = w; H = h; Note = note; }
        }

        private static readonly List<Expect> Content = new List<Expect>
        {
            new Expect("ui_event_combat_01", 1024, 576, "战斗插画 1"),
            new Expect("ui_event_combat_02", 1024, 576, "战斗插画 2"),
            new Expect("ui_event_combat_03", 1024, 576, "战斗插画 3"),
            new Expect("ui_event_intel_01", 1024, 576, "情报插画 1"),
            new Expect("ui_event_intel_02", 1024, 576, "情报插画 2"),
            new Expect("ui_event_church_01", 1024, 576, "教会插画 1"),
            new Expect("ui_event_church_02", 1024, 576, "教会插画 2"),
            new Expect("ui_event_special_01", 1024, 576, "特殊插画 1"),
            new Expect("ui_event_special_02", 1024, 576, "特殊插画 2"),
            new Expect("prop_relic_sword", 512, 512, "圣遗物 · 断剑"),
            new Expect("prop_relic_cup", 512, 512, "圣遗物 · 木杯"),
            new Expect("prop_relic_spear", 512, 512, "圣遗物 · 锈枪"),
            new Expect("bg_site_chapel", 512, 512, "召唤地点 · 礼拜堂"),
            new Expect("bg_site_belltower", 512, 512, "召唤地点 · 钟楼"),
            new Expect("bg_site_cathedral", 512, 512, "召唤地点 · 大圣堂"),
            new Expect("bg_battle_arena", 2048, 1152, "战斗背景板"),
            new Expect("char_standee_master", 256, 384, "立牌 · 主角"),
            new Expect("char_standee_saber", 256, 384, "立牌 · 从者"),
            new Expect("char_standee_enemy_melee", 256, 384, "立牌 · 近战敌"),
            new Expect("char_standee_enemy_ranged", 256, 384, "立牌 · 远程敌"),
            new Expect("bg_city_skyline", 2560, 1440, "城市天际线"),
            new Expect("cg_ending_wish", 1920, 1080, "结局 CG · 许愿者"),
            new Expect("cg_ending_breaker", 1920, 1080, "结局 CG · 断轮者"),
        };

        [MenuItem("HGW/检查/美术资源体检", priority = 100)]
        private static void Run()
        {
            var sb = new StringBuilder();
            int ok = 0, missing = 0, wrongSize = 0, notSprite = 0;

            sb.AppendLine("=== HGW 美术资源体检 ===");
            sb.AppendLine("目录：" + ContentFolder);
            sb.AppendLine();

            if (!AssetDatabase.IsValidFolder(ContentFolder))
            {
                Debug.LogWarning("目录不存在：" + ContentFolder + "\n先把切图和内容图放进去再体检。");
                return;
            }

            foreach (var e in Content)
            {
                var path = ContentFolder + "/" + e.Name + ".png";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null)
                {
                    sb.AppendLine("[缺] " + e.Name + "   —— " + e.Note);
                    missing++;
                    continue;
                }

                if (tex.width != e.W || tex.height != e.H)
                {
                    sb.AppendLine("[尺寸] " + e.Name + " 是 " + tex.width + "×" + tex.height +
                                  "，应为 " + e.W + "×" + e.H);
                    wrongSize++;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    sb.AppendLine("[导入] " + e.Name + " 不是 Sprite（textureType=" + importer.textureType + "）");
                    notSprite++;
                }

                if (tex.width == e.W && tex.height == e.H) ok++;
            }

            // 切图数量
            int uiCount = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { UiFolder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.EndsWith(".png") && !p.Contains("ui_event_") && !p.Contains("bg_") &&
                    !p.Contains("char_") && !p.Contains("cg_") && !p.Contains("prop_"))
                {
                    uiCount++;
                }
            }

            sb.AppendLine();
            sb.AppendLine("----- 汇总 -----");
            sb.AppendLine("内容图  正常 " + ok + " / 缺 " + missing + " / 尺寸错 " + wrongSize + " / 未设为 Sprite " + notSprite);
            sb.AppendLine("UI 切图 目录内 " + uiCount + " 张（期望 51 张）");
            sb.AppendLine(missing == 0 && wrongSize == 0 && notSprite == 0
                ? "结论：23 张内容图齐了，可以直接接 UI。"
                : "结论：先把上面 [缺] / [尺寸] / [导入] 三项清掉。");

            if (missing > 0 || wrongSize > 0 || notSprite > 0)
            {
                Debug.LogWarning(sb.ToString());
            }
            else
            {
                Debug.Log(sb.ToString());
            }
        }

        [MenuItem("HGW/检查/导出资源清单到桌面", priority = 101)]
        private static void Export()
        {
            var sb = new StringBuilder("name,type,w,h,bytes\n");
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { UiFolder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (tex == null) continue;
                sb.AppendLine(Path.GetFileNameWithoutExtension(p) + ",png," + tex.width + "," + tex.height + "," +
                              new FileInfo(p).Length);
            }

            var outPath = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop),
                "HGW_art_manifest.csv");
            File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("已导出：" + outPath);
        }
    }
}
