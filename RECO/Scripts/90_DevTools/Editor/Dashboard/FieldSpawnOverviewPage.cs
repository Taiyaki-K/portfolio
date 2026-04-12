using RECO.Core;
using RECO.Field;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RECO.DevTools.Editor
{
    /// <summary>
    /// シーン内のすべてのFieldSpawn(Condition)を一覧表示するページ
    /// </summary>
    public class FieldSpawnOverviewPage
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>
        /// FieldSpawnOverviewPageの1行分のデータ構造
        /// </summary>
        [System.Serializable]
        public class SpawnViewData
        {
            [DisplayAsString]
            public LocationType Location;

            [DisplayAsString]
            public string ObjectName;

            [Button("Select", ButtonSizes.Medium), GUIColor(1f, 0.8f, 0.4f)]
            private void SelectObject()
            {
                // ボタンを押すと、ヒエラルキー上でそのオブジェクトを選択（フォーカス）する
                Selection.activeGameObject = AnchorObject;
                EditorGUIUtility.PingObject(AnchorObject);
            }

            // 表示はしないが、Selectするために裏で保持しておく
            [HideInInspector]
            public GameObject AnchorObject;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Searchable]
        [TableList(
            IsReadOnly = true,
            ShowIndexLabels = true,
            AlwaysExpanded = true,
            ShowPaging = true,
            NumberOfItemsPerPage = 30)]
        public List<SpawnViewData> AllSpawns = new List<SpawnViewData>();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// リストを構築する処理
        /// </summary>
        public void Refresh()
        {
            AllSpawns.Clear();
            var roots = Object.FindObjectsByType<FieldSpawnRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var root in roots)
            {
                foreach (var condition in root.Conditions)
                {
                    AllSpawns.Add(new SpawnViewData
                    {
                        Location = root.LocationType,
                        ObjectName = condition.gameObject.name, // 対象のオブジェクト名を表示
                        AnchorObject = condition.gameObject     // フォーカス用の参照
                    });
                }
            }
        }

        [Title("All Root Collect Child Conditions", "RootのCollect Child Conditionsをすべて発動させます。")]
        [InfoBox("FieldSpawnManagerは更新されません")]
        [Button("シーン内の全Rootとその子を再収集", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        public void BatchCollectAll()
        {
            var roots = Object.FindObjectsByType<FieldSpawnRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var root in roots)
            {
                root.CollectConditions();
            }
            Refresh(); // 収集後にリストを更新
            Debug.Log($"シーン内の {roots.Length} 個の FieldSpawnRoot を更新しました。");
        }
    }
}