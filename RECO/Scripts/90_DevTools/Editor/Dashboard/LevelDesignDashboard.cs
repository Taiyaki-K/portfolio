using RECO.Core;
using RECO.Field;
using RECO.Location;
using RECO.NPC;
using RECO.Story;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RECO.DevTools.Editor
{
    /// <summary>
    /// レベルデザインおよびデータ管理のための統合ダッシュボード
    /// </summary>
    public class LevelDesignDashboard : OdinMenuEditorWindow
    {
        /// <summary>
        /// ウィンドウの初期化
        /// </summary>
        [MenuItem("RECO Tools/Level Design Dashboard", priority = 10)]
        private static void OpenWindow()
        {
            var window = GetWindow<LevelDesignDashboard>();

            // ウィンドウの初期サイズと画面中央への配置
            window.position = GUIHelper.GetEditorWindowRect().AlignCenter(1200, 800);

            // タブ部分の文字とアイコンを設定
            window.titleContent = new GUIContent("Level Design", EditorGUIUtility.IconContent("d_SceneAsset Icon").image);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            // シーン上のManager類を表示するため、シーンが切り替わったらツリーを再構築する
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened -= OnSceneOpened;
        }

        private void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, UnityEditor.SceneManagement.OpenSceneMode mode)
        {
            // ツリーの再描画を強制
            ForceMenuTreeRebuild();
        }


        /// <summary>
        /// Tree Building
        /// </summary>
        protected override OdinMenuTree BuildMenuTree()
        {
            var tree = new OdinMenuTree(supportsMultiSelect: true)
            {
                // OdinMenuTreeの基本設定
                Config =
                {
                    DrawSearchToolbar = true,                      // 検索バーを表示
                    DefaultMenuStyle = OdinMenuStyle.TreeViewStyle // 階層表示スタイル
                }
            };

            // プロジェクトにあるGameObjectやAssetの数を確認するページ
            tree.Add("Project Overview", new ProjectOverviewPage());

            // 今後の拡張を見据え、カテゴリごとに構築処理を分割
            BuildStoryMenu(tree);
            BuildLevelMenu(tree);
            BuildNPCMenu(tree);

            // 【今後の拡張例】
            // 複雑な専用画面（Condition一覧やYarnNode一覧など）を作る場合は、
            // 単なるC#クラス（ビュー用クラス）を作り、ここにインスタンスを渡すだけでページができます。
            // tree.Add("Conditions/All Conditions", new AllConditionsViewerPage());

            return tree;
        }

        // ---Category Builders---
        /// <summary>
        /// ストーリー関連（Flag, YarnNodeなど）
        /// </summary>
        private void BuildStoryMenu(OdinMenuTree tree)
        {
            // Project内のFlagDatabaseを自動検索して表示
            var flagDb = EditorAssetUtility.FindAndLoadAssets<FlagDatabase>().FirstOrDefault();
            if (flagDb != null)
            {
                tree.Add("Story/Flags", flagDb);
            }
        }

        /// <summary>
        /// シーン上関連（Location, Spawn, Portalなど）
        /// </summary>
        private void BuildLevelMenu(OdinMenuTree tree)
        {
            // Location Spot一覧ページ
            var spotPage = new LocationSpotOverviewPage();
            spotPage.Refresh(); // 開いた時に最新のシーン状態を読み込む
            tree.Add("Scene/Location Spots Overview", spotPage);

            // Field Spawn一覧ページ
            var spawnPage = new FieldSpawnOverviewPage();
            spawnPage.Refresh();
            tree.Add("Scene/Field Spawns Overview", spawnPage);

            // --- シーン上のManager群 ---
            var portalManager = FindAnyObjectByType<PortalManager>();
            if (portalManager != null) tree.Add("Scene/Managers/Portal Manager", portalManager);

            var spawnManager = FindAnyObjectByType<FieldSpawnManager>();
            if (spawnManager != null) tree.Add("Scene/Managers/Field Spawn Manager", spawnManager);

            var spotManager = FindAnyObjectByType<LocationSpotManager>();
            if (spotManager != null) tree.Add("Scene/Managers/Location Spot Manager", spotManager);

            var rootObjManager = FindAnyObjectByType<FieldRootObjectManager>();
            if (rootObjManager != null) tree.Add("Scene/Managers/Field Root Object Manager", rootObjManager);
        }

        /// <summary>
        /// NPC関連（データレジストリ、スケジュール、イベントなど）
        /// </summary>
        private void BuildNPCMenu(OdinMenuTree tree)
        {
            var npcRegistry = EditorAssetUtility.FindAndLoadAssets<NPCDataRegistry>().FirstOrDefault();
            if (npcRegistry != null)
            {
                // 1. レジストリ自体をツリーに登録
                tree.Add("NPC/Data Registry", npcRegistry);

                // 2. Registryに登録されている Schedule をツリーに追加
                foreach (var schedule in npcRegistry.Schedules)
                {
                    if (schedule != null)
                    {
                        tree.Add($"NPC/Schedules/{schedule.name}", schedule);
                    }
                }

                // 3. Registryに登録されている Event をツリーに追加
                foreach (var evt in npcRegistry.Events)
                {
                    if (evt != null)
                    {
                        tree.Add($"NPC/Events/{evt.name}", evt);
                    }
                }
            }
        }
    }
}