using RECO.Core;
using RECO.Location;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Field
{
    public class FieldRootObjectManager : MonoBehaviour, IFieldRootObjectManager
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        [System.Serializable]
        public struct FieldEntry
        {
            public LocationType Location;
            public GameObject RootObject;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [ReadOnly]
        [SerializeField] private List<FieldEntry> _fields;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public void SetActiveField(LocationType location)
        {
            foreach (var entry in _fields)
            {
                bool isActive = (entry.Location == location);
                if (entry.RootObject != null && entry.RootObject.activeSelf != isActive)
                {
                    entry.RootObject.SetActive(isActive);
                }
            }
        }

#if UNITY_EDITOR
        [Button("Collect All Location Roots", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        private void CollectLocationRoots()
        {
            // Undo可能に
            UnityEditor.Undo.RecordObject(this, "Collect Location Roots");

            // ---実際の処理---
            _fields.Clear();

            // シーン内のすべての LocationIdentifier を取得（非アクティブなものも含む）
            var identifiers = Object.FindObjectsByType<LocationIdentifier>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // 取得した Identifier から FieldEntry を作ってリストに追加
            foreach (var identifier in identifiers)
            {
                _fields.Add(new FieldEntry
                {
                    Location = identifier.LocationType,
                    RootObject = identifier.gameObject
                });
            }
            Debug.Log($"[FieldRootObjectManager] {_fields.Count} 個の LocationRoot を自動収集しました！");

            // 変更を保存対象にする
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}