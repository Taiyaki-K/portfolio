using RECO.Core;
using RECO.Location;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RECO.DevTools.Editor
{
    /// <summary>
    /// シーン内のすべてのLocationSpotを一覧表示するページ
    /// </summary>
    public class LocationSpotOverviewPage
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>
        /// LocationSpotOverviewPageの1行分のデータ構造
        /// </summary>
        [System.Serializable]
        public class SpotViewData
        {
            [DisplayAsString]
            public LocationType Location;

            [DisplayAsString]
            public string SpotName;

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
        public List<SpotViewData> AllSpots = new List<SpotViewData>();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// リストを構築する処理
        /// </summary>
        public void Refresh()
        {
            AllSpots.Clear();
            var roots = Object.FindObjectsByType<LocationSpotRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var root in roots)
            {
                foreach (var spot in root.SpawnPoints)
                {
                    AllSpots.Add(new SpotViewData
                    {
                        Location = root.LocationType,
                        SpotName = spot.SpotName,
                        AnchorObject = spot.Anchor.gameObject // TransformではなくGameObjectを保持
                    });
                }
            }
        }

        [Title("All Root Collect Child Spots", "RootのCollect Child Spotsをすべて発動させます。")]
        [InfoBox("LocationSpotManagerは更新されません")]
        [Button("シーン内の全Rootとその子を再収集", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        public void BatchCollectAll()
        {
            var roots = Object.FindObjectsByType<LocationSpotRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var root in roots)
            {
                root.CollectChildSpots();
            }
            Refresh(); // 収集後にリストを更新
            Debug.Log($"シーン内の {roots.Length} 個の LocationSpotRoot を更新しました。");
        }
    }
}
