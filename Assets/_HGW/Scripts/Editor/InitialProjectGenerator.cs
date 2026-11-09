using System;
using System.Collections.Generic;
using System.IO;
using HGW.Cards;
using HGW.Core;
using HGW.Events;
using HGW.Story;
using HGW.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HGW.Editor
{
    public static class InitialProjectGenerator
    {
        private const string Root = "Assets/_HGW";
        private const string CampaignPath = Root + "/Resources/HGW/Campaign.asset";

        [MenuItem("HGW/Generate Initial Project Content")]
        public static void Generate()
        {
            Directory.CreateDirectory($"{Root}/Scenes");
            Directory.CreateDirectory($"{Root}/Data/Cards");
            Directory.CreateDirectory($"{Root}/Data/Events");
            Directory.CreateDirectory($"{Root}/Resources/HGW");

            CreateContentAssets();
            CreateScenesIfMissing();
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("HGW vertical slice content generated. Open GameBoard.unity and press Play.");
        }

        private static void CreateContentAssets()
        {
            var seed = DemoCampaignFactory.CreateVolatileCampaign();
            var cards = new List<CardDefinition>();
            foreach (var source in seed.StartingCards)
            {
                cards.Add(UpsertCard(source));
            }

            var events = new List<EventDefinition>();
            foreach (var source in seed.EventSequence)
            {
                events.Add(UpsertEvent(source));
            }

            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null)
            {
                campaign = ScriptableObject.CreateInstance<CampaignDefinition>();
                AssetDatabase.CreateAsset(campaign, CampaignPath);
            }

            campaign.Initialize(seed.Title, seed.ClosingDay, cards, events);
            EditorUtility.SetDirty(campaign);
        }

        private static CardDefinition UpsertCard(CardDefinition source)
        {
            var path = $"{Root}/Data/Cards/{CardAssetFileName(source.Id)}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CardDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Initialize(
                source.Id,
                source.DisplayName,
                source.Type,
                source.Tags,
                source.MasterActionPointCost,
                source.ServantActionPointCost,
                source.ManaCost,
                source.Modifiers);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static EventDefinition UpsertEvent(EventDefinition source)
        {
            var path = $"{Root}/Data/Events/{EventAssetFileName(source.Id)}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<EventDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<EventDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.Initialize(
                source.Id,
                source.DisplayName,
                source.DayMin,
                source.Difficulty,
                source.SuccessFlag,
                source.FallbackFlag,
                source.Slots,
                source.Description,
                source.CheckStat,
                source.MapLocation,
                source.MapPosition);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static string CardAssetFileName(string id)
        {
            switch (id)
            {
                case "master_apprentice": return "Card_MasterApprentice";
                case "clue_ledger": return "Card_ClueLedger";
                case "barrier_sigil": return "Card_BarrierSigil";
                case "rogue_servant": return "Card_RogueServant";
                default: return "Card_" + id;
            }
        }

        private static string EventAssetFileName(string id)
        {
            switch (id)
            {
                case "chapel_gate": return "Event_ChapelGate";
                case "clock_tower_girl": return "Event_ClockTowerGirl";
                case "grail_vigil": return "Event_GrailVigil";
                default: return "Event_" + id;
            }
        }

        private static void CreateScenesIfMissing()
        {
            CreateSceneIfMissing($"{Root}/Scenes/Bootstrap.unity", CreateBootstrapScene);
            CreateSceneIfMissing($"{Root}/Scenes/MainMenu.unity", () => CreateEmptyScene("MainMenu"));
            CreateSceneIfMissing($"{Root}/Scenes/GameBoard.unity", CreateGameBoardScene);
        }

        private static void CreateSceneIfMissing(string assetPath, Action create)
        {
            if (File.Exists(ToAbsolutePath(assetPath)))
            {
                return;
            }

            create();
        }

        private static void CreateBootstrapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Bootstrap", typeof(BootstrapLoader));
            EditorSceneManager.SaveScene(scene, $"{Root}/Scenes/Bootstrap.unity");
        }

        private static void CreateEmptyScene(string name)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(name);
            EditorSceneManager.SaveScene(scene, $"{Root}/Scenes/{name}.unity");
        }

        private static void CreateGameBoardScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameBoard", typeof(GameBoardDemo));
            EditorSceneManager.SaveScene(scene, $"{Root}/Scenes/GameBoard.unity");
            SceneManager.SetActiveScene(scene);
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{Root}/Scenes/Bootstrap.unity", true),
                new EditorBuildSettingsScene($"{Root}/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{Root}/Scenes/GameBoard.unity", true)
            };
        }

        private static string ToAbsolutePath(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }
    }
}

