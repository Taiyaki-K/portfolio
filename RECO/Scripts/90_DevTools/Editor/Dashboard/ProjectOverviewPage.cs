using RECO.Core;
using RECO.Field;
using RECO.Location;
using RECO.NPC;
using RECO.Story;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RECO.DevTools.Editor
{
    /// <summary>
    /// プロジェクト全体の健康診断（バリデーション）を行うページ
    /// </summary>
    public class ProjectOverviewPage
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        [System.Serializable]
        public class StatusCheckResult
        {
            [DisplayAsString, TableColumnWidth(250, Resizable = false)]
            public string TargetName;

            [DisplayAsString, TableColumnWidth(150)]
            public string FoundCount;

            public StatusCheckResult(string name, int count, int expected)
            {
                TargetName = name;
                FoundCount = $"{count} / {expected}";
                Count = count;
                ExpectedCount = expected;
            }

            [HideInInspector] public int Count;
            [HideInInspector] public int ExpectedCount;
        }

        [System.Serializable]
        public class CountCheckResult
        {
            [DisplayAsString, TableColumnWidth(250, Resizable = false)]
            public string TargetName;

            [DisplayAsString, TableColumnWidth(150)]
            public string CountInfo;

            [DisplayAsString]
            public string Note;

            public CountCheckResult(string name, int current, int expected, string note)
            {
                TargetName = name;
                CurrentCount = current;
                ExpectedCount = expected;
                CountInfo = $"{current} / {expected}";
                Note = note;
            }

            [HideInInspector] public int CurrentCount;
            [HideInInspector] public int ExpectedCount;
        }

        // ==========================================
        // フィールド (表示用)
        // ==========================================
        [Title("単一オブジェクト確認", "1つだけ存在すべきものが正しく1つあるかチェックします")]
        [TableList(IsReadOnly = true, AlwaysExpanded = true)]
        public List<StatusCheckResult> SingleChecks = new();

        [Title("ロケーション関連コンポーネント確認",
            "各ロケーションに必ず1つずつあるべきコンポーネントの数です。分母はEnum:LocationTypeの数です。")]
        [TableList(IsReadOnly = true, AlwaysExpanded = true)]
        public List<CountCheckResult> MultiChecks = new();

        [Title("データ登録漏れチェック", "作成したアセットが正しくRegistryに登録されているかチェックします")]
        [TableList(IsReadOnly = true, AlwaysExpanded = true)]
        public List<CountCheckResult> RegistryChecks = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public ProjectOverviewPage()
        {
            // ページを開いた瞬間に一度だけ自動更新する
            Refresh();
        }

        [Button("最新の状態に更新 (Refresh)", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        public void Refresh()
        {
            SingleChecks.Clear();
            MultiChecks.Clear();
            RegistryChecks.Clear();

            // 1. ---単一想定アセットのチェック (ScriptableObject)---
            CheckSingleAsset<NPCDataRegistry>();
            CheckSingleAsset<NPCAssetRegistry>();
            CheckSingleAsset<FlagDatabase>();
            CheckSingleAsset<Yarn.Unity.YarnProject>();
            CheckSingleAsset<RECO.MainGameApp.GameBootSettings>();
            CheckSingleAsset<PortalSettings>();
            CheckSingleAsset<RECO.Player.PlayerInteractionSettings>();
            CheckSingleAsset<RECO.Character.CharacterMovementSettings>();

            // 2. ---単一想定オブジェクトのチェック (GameObject/Component)---
            CheckSingleComponent<FieldRootObjectManager>();
            CheckSingleComponent<PortalManager>();
            CheckSingleComponent<FieldSpawnManager>();
            CheckSingleComponent<LocationSpotManager>();
            CheckSingleComponent<Yarn.Unity.DialogueRunner>();

            // 3. ---Location関連の数チェック (全て同じ数になるべき)---
            int identifierCount = Object.FindObjectsByType<LocationIdentifier>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int spawnRootCount = Object.FindObjectsByType<FieldSpawnRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int spotRootCount = Object.FindObjectsByType<LocationSpotRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            // 基準となる正解の数をざっくりLocationTypeのEnumの数(-1 for None)として計算
            int expectedLocations = System.Enum.GetValues(typeof(LocationType)).Length - 1;

            MultiChecks.Add(new CountCheckResult("LocationIdentifier (目印)", identifierCount, expectedLocations, "各部屋のRootに1つ"));
            MultiChecks.Add(new CountCheckResult("FieldSpawnRoot (ギミック)", spawnRootCount, expectedLocations, "各部屋に1つ"));
            MultiChecks.Add(new CountCheckResult("LocationSpotRoot (立ち位置)", spotRootCount, expectedLocations, "各部屋に1つ"));

            // 4. ---データ登録漏れチェック (アセット実体数 vs レジストリ登録数)---
            var npcRegistry = EditorAssetUtility.FindAndLoadAssets<NPCDataRegistry>().FirstOrDefault();
            if (npcRegistry != null)
            {
                int actualSchedules = EditorAssetUtility.FindAndLoadAssets<NPCScheduleData>().Count;
                int registeredSchedules = npcRegistry.Schedules.Count;
                RegistryChecks.Add(new CountCheckResult("ScheduleData 登録数", registeredSchedules, actualSchedules, "アセット数と登録数が一致するか"));

                int actualEvents = EditorAssetUtility.FindAndLoadAssets<NPCOverrideScenario>().Count;
                int registeredEvents = npcRegistry.Events.Count;
                RegistryChecks.Add(new CountCheckResult("EventScenario 登録数", registeredEvents, actualEvents, "アセット数と登録数が一致するか"));
            }
        }

        // 以下はヘルパーメソッド
        private void CheckSingleAsset<T>() where T : ScriptableObject
        {
            int count = EditorAssetUtility.FindAndLoadAssets<T>().Count;
            SingleChecks.Add(new StatusCheckResult(typeof(T).Name, count, 1));
        }

        private void CheckSingleComponent<T>() where T : Component
        {
            int count = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            SingleChecks.Add(new StatusCheckResult(typeof(T).Name, count, 1));
        }
    }
}