using RECO.Core;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Field
{
    public class FieldSpawnRoot : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [AutoLocationSetup]
        [SerializeField, ReadOnly] private LocationType _myLocation;

        [Tooltip("下のボタンで自動収集できます")]
        [SerializeField, ReadOnly] private List<FieldObjectCondition> _conditions = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public LocationType LocationType => _myLocation;
        public IReadOnlyList<FieldObjectCondition> Conditions => _conditions;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
#if UNITY_EDITOR
        [Button("Collect Child Conditions", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1)]
        public void CollectConditions() // DevToolsのウィンドウから使用するためpublic
        {
            UnityEditor.Undo.RecordObject(this, "Collect Child Conditions");

            _conditions.Clear();
            // 自分の子オブジェクトから全て取得（非アクティブなものも含む）
            _conditions.AddRange(GetComponentsInChildren<FieldObjectCondition>(true));
            Debug.Log($"[{_myLocation}] {_conditions.Count} 個の条件付きオブジェクトを収集しました。");

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
