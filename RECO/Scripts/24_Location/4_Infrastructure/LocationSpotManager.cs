using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using RECO.Core;

namespace RECO.Location
{
    /// <summary>
    /// シーン内の NPCLocationRoot を一括管理し、Presenterに提供するマネージャー
    /// </summary>
    public class LocationSpotManager : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Title("Location Roots")]
        [InfoBox("シーン内の全ての NPCLocationRoot を管理します。下のボタンで自動収集できます。")]
        [ReadOnly]
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        [SerializeField] private List<LocationSpotRoot> _locationRoots = new();

        // 実行時の高速検索用辞書
        private Dictionary<LocationType, LocationSpotRoot> _rootDictionary;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            InitializeDictionary();
        }

        /// <summary>
        /// 実行時にリストを辞書に変換
        /// </summary>
        private void InitializeDictionary()
        {
            _rootDictionary = new Dictionary<LocationType, LocationSpotRoot>();

            foreach (var root in _locationRoots)
            {
                if (root == null) continue;

                if (!_rootDictionary.ContainsKey(root.LocationType))
                {
                    _rootDictionary.Add(root.LocationType, root);
                }
                else
                {
                    Debug.LogError($"[NPCLocationManager] {root.LocationType} が複数登録されています。");
                }
            }
        }

        /// <summary>
        /// 指定されたLocationTypeのRootを返す。見つからなければnull。
        /// </summary>
        public LocationSpotRoot GetRoot(LocationType locationType)
        {
            // まだ初期化されていなければ（Awakeより前に呼ばれた事故対策）初期化する
            if (_rootDictionary == null) InitializeDictionary();

            _rootDictionary.TryGetValue(locationType, out var root);
            return root;
        }

#if UNITY_EDITOR
        [Button("Collect All Location Roots in Scene", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1f)]
        private void CollectAllLocationRoots()
        {
            // Undo可能にする
            UnityEditor.Undo.RecordObject(this, "Collect Location Roots");

            _locationRoots.Clear();

            // シーン内の全ての NPCLocationRoot を取得（非アクティブなものも含む）
            var foundRoots = Object.FindObjectsByType<LocationSpotRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (foundRoots != null)
            {
                _locationRoots.AddRange(foundRoots);
            }

            // Unityに変更を通知
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

            Debug.Log($"[NPCLocationManager] {_locationRoots.Count} 個の NPCLocationRoot を収集しました！");
        }
#endif
    }
}