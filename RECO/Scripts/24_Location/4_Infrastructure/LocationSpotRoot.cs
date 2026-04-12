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

        [Tooltip("下のボタンで子オブジェクトを自動収集できます")]
        [TableList(AlwaysExpanded = true, ShowIndexLabels = true)]
        [SerializeField, ReadOnly] private List<LocationSpot> _spawnPoints = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public LocationType LocationType => _myLocation;
        public IReadOnlyList<LocationSpot> SpawnPoints => _spawnPoints;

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

            // 自分自身を含む、すべての子Transformを取得（非アクティブなものも含む）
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

            Debug.Log($"[{_myLocation}] {_spawnPoints.Count} 個のSpotを収集しました。");

            // 変更をUnityに認識させ、シーン保存の対象にする
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}