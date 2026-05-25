using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using RECO.Core;

namespace RECO.Location
{
    public class LocationSpotRoot : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        [System.Serializable]
        public struct LocationSpot
        {
            public string SpotName;  // "Window", "Desk_A" など
            public Transform Anchor; // 実際の場所
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [AutoLocationSetup]
        [SerializeField, ReadOnly] private LocationType _myLocation;

        [Title("Default Settings")]
        [Tooltip("FastTravel等で出現するデフォルトの位置。下のリストのSpotNameから選択します。")]
        [ValueDropdown("@LocationSpotHelper.GetSpotsForLocation(_myLocation)")]
        [SerializeField] private string _defaultSpawnSpotName;

        [Tooltip("下のボタンで子オブジェクトを自動収集できます")]
        [TableList(AlwaysExpanded = true, ShowIndexLabels = true)]
        [SerializeField, ReadOnly] private List<LocationSpot> _spawnPoints = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public LocationType LocationType => _myLocation;
        public IReadOnlyList<LocationSpot> SpawnPoints => _spawnPoints;
        public Transform DefaultSpawnPoint // FastTravelなどで使用するデフォルトのスポーンポイント
        {
            get
            {
                // 1. 文字列が未設定の場合
                if (string.IsNullOrEmpty(_defaultSpawnSpotName))
                {
                    Debug.LogError($"[{_myLocation}] DefaultSpawnSpotName が設定されていません。一度LocationSpotRootを確認してください。");
                    return this.transform;
                }

                var point = _spawnPoints.FirstOrDefault(p => p.SpotName == _defaultSpawnSpotName);

                // 2. 見つからなかった、または Anchor が null だった場合
                if (point.Anchor == null)
                {
                    Debug.LogError($"[{_myLocation}] 指定された DefaultSpawnSpotName ('{_defaultSpawnSpotName}') が見つからないか、座標(Anchor)が失われています。");
                    return this.transform;
                }

                return point.Anchor;
            }
        }

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 指定されたSpotNameに対応するTransformを返す
        /// </summary>
        public Transform GetSpawnPoint(string spotName)
        {
            // 名前で検索
            var point = _spawnPoints.FirstOrDefault(p => p.SpotName == spotName);
            if (point.Anchor != null)
            {
                return point.Anchor;
            }

            Debug.LogError($"検索したspotNameが存在しません");
            // 見つからなければ部屋の中心（自分自身）を返す
            return this.transform;
        }

#if UNITY_EDITOR
        [Title("Editor Tools")]
        [Button("Collect Child Spots", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1)]
        public void CollectChildSpots() // DevToolsのウィンドウから使用するためpublic
        {
            // Undo可能にする
            UnityEditor.Undo.RecordObject(this, "Collect Child Spots");

            // ---実際の処理---
            _spawnPoints.Clear();

            // 1.自分自身を含む、すべての子Transformを取得（非アクティブなものも含む）
            var allTransforms = GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                // 自分自身（Rootオブジェクト）はSpotとして登録しない
                if (t == this.transform) continue;

                _spawnPoints.Add(new LocationSpot
                {
                    SpotName = t.name,
                    Anchor = t
                });
            }
            // 2.同じLocationのPortalViewを収集して追加
            var allPortals = Object.FindObjectsByType<PortalView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var myPortals = allPortals.Where(p => p.MyLocationPoint.Location == _myLocation);
            foreach (var portal in myPortals)
            {
                _spawnPoints.Add(new LocationSpot
                {
                    SpotName = $"P_{portal.gameObject.name}",
                    Anchor = portal.SpawnPointTransform
                });
            }

            Debug.Log($"[{_myLocation}] {_spawnPoints.Count} 個のSpotを収集しました。");

            // 変更をUnityに認識させ、シーン保存の対象にする
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}