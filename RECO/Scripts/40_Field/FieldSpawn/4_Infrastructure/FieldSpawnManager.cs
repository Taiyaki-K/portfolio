using RECO.Core;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RECO.Field
{
    public class FieldSpawnManager : MonoBehaviour, IFieldSpawnManager
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [ReadOnly]
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        [SerializeField] private List<FieldSpawnRoot> _locationRoots = new();

        private Dictionary<LocationType, FieldSpawnRoot> _rootDict;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _rootDict = new Dictionary<LocationType, FieldSpawnRoot>();
            foreach (FieldSpawnRoot root in _locationRoots)
            {
                if (root != null && !_rootDict.ContainsKey(root.LocationType))
                {
                    _rootDict.Add(root.LocationType, root);
                }
                else
                {
                    Debug.LogError($"{root.LocationType}を登録できませんでした。nullか重複している可能性があります");
                }
            }
        }

        public void RefreshAll(LocationType currentLocation, Func<FieldObjectCondition, bool> evaluateFunc)
        {
            if (_rootDict == null) return;

            foreach (var kvp in _rootDict)
            {
                var locType = kvp.Key;
                var root = kvp.Value;

                // プレイヤーがいない部屋のオブジェクトは一律で非アクティブにする
                if (locType != currentLocation)
                {
                    foreach (var condition in root.Conditions)
                    {
                        if (condition.gameObject.activeSelf)
                            condition.gameObject.SetActive(false);
                    }
                    continue; // 評価ロジック(evaluateFunc)を呼ばずに次へ
                }

                // プレイヤーがいる部屋のオブジェクトだけ、条件を評価してActiveを切り替える
                foreach (var condition in root.Conditions)
                {
                    bool isConditionMet = evaluateFunc(condition);

                    if (condition.gameObject.activeSelf != isConditionMet)
                    {
                        condition.gameObject.SetActive(isConditionMet);
                    }
                }
            }
        }

#if UNITY_EDITOR
        [Button("Collect All Location Roots in Scene", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1)]
        private void CollectRoots()
        {
            UnityEditor.Undo.RecordObject(this, "Collect Location Roots");

            _locationRoots.Clear();
            _locationRoots.AddRange(FindObjectsByType<FieldSpawnRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            Debug.Log($"[FieldSpawnManager] {_locationRoots.Count} 個の Root を収集しました。");

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
