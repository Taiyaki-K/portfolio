using R3;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using RECO.Core;

namespace RECO.Location
{
    public class PortalManager : MonoBehaviour, IPortalManager
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        [System.Serializable]
        public class PortalConnection
        {
            [ReadOnly, HorizontalGroup("Connection")]
            public PortalView From;

            [HorizontalGroup("Connection")]
            [ValueDropdown("@EditorDropdownUtility.GetAllInScene<PortalView>()")]
            public PortalView To;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Searchable]
        [TableList(
            ShowIndexLabels = true, 
            AlwaysExpanded = true,
            ShowPaging = true, 
            NumberOfItemsPerPage = 30)]
        [SerializeField] private List<PortalConnection> _connections = new();

        private Subject<LocationPoint> _onWarpRequested;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<LocationPoint> OnWarpRequested => _onWarpRequested;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _onWarpRequested = new Subject<LocationPoint>()
                .AddTo(this);
        }

        private void Start()
        {
            // 全てのFromポータルのイベントを購読
            foreach (var conn in _connections)
            {
                if (conn.From != null)
                {
                    conn.From.OnEnterPortal
                        .Subscribe(_ => HandlePortalEnter(conn))
                        .AddTo(this);
                }
            }
        }

        private void HandlePortalEnter(PortalConnection conn)
        {
            if (conn.To != null)
            {
                // 行き先のLocationPointを発行する
                _onWarpRequested.OnNext(conn.To.MyLocationPoint);
            }
            else
            {
                Debug.LogError($"{conn.From.name} の行き先ポータルが設定されていません。");
            }
        }

#if UNITY_EDITOR
        [Title("Editor Tools")]
        [Button("Collect All Portals in Scene", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1)]
        private void CollectPortals()
        {
            // Undo可能に
            UnityEditor.Undo.RecordObject(this, "Collect Portals");

            // 1. シーン上の全てのPortalViewを取得
            var portals = FindObjectsByType<PortalView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var portalSet = new HashSet<PortalView>(portals);

            // 2. 自動クリーンアップ
            int removedCount = _connections.RemoveAll(c => c.From == null || !portalSet.Contains(c.From));

            // 3. 既存の接続設定を維持しつつ、新しいポータルを追加する
            var existingFroms = _connections.Select(c => c.From).ToHashSet();
            int addedCount = 0;

            foreach (var p in portals)
            {
                if (!existingFroms.Contains(p))
                {
                    _connections.Add(new PortalConnection { From = p, To = null });
                    addedCount++;
                }
            }

            // 4. 名前順ソート
            _connections = _connections.OrderBy(c => c.From.gameObject.name).ToList();

            if (removedCount > 0 || addedCount > 0)
            {
                Debug.Log($"[PortalManager] {addedCount}件追加、{removedCount}件削除。全{_connections.Count}件を名前順でソートしました。");
            }
            else
            {
                Debug.Log($"[PortalManager] 変更はありませんでした。");
            }

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        [Button("Clean Up Missing References", ButtonSizes.Large), GUIColor(1f, 0.6f, 0.6f)]
        private void CleanUpConnections()
        {
            UnityEditor.Undo.RecordObject(this, "Clean Up Portal Connections");

            int removedCount = _connections.RemoveAll(c => c.From == null);

            if (removedCount > 0)
            {
                Debug.Log($"[PortalManager] {removedCount} 個の無効な接続を削除しました。");
            }
            else
            {
                Debug.Log("[PortalManager] 削除する無効な接続はありませんでした。");
            }

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        [Button("Auto Fill Reverse Links", ButtonSizes.Large), GUIColor(0.4f, 1f, 0.4f)]
        private void AutoFillReverseLinks()
        {
            UnityEditor.Undo.RecordObject(this, "Auto Fill Reverse Links");

            int filledCount = 0;

            foreach (var conn in _connections)
            {
                // 自分(From)と 行き先(To) が設定されている場合
                if (conn.From != null && conn.To != null)
                {
                    // 相手側(To)のコネクションデータを探す
                    var targetConn = _connections.Find(c => c.From == conn.To);

                    if (targetConn != null)
                    {
                        // 相手の行き先がまだ空欄、または自分以外を向いている場合、自分をセットする
                        if (targetConn.To != conn.From)
                        {
                            targetConn.To = conn.From;

                            filledCount++;
                        }
                    }
                }
            }

            if (filledCount > 0)
            {
                Debug.Log($"[PortalManager] {filledCount} 件の逆方向リンクを自動補完しました！");
            }
            else
            {
                Debug.Log("[PortalManager] 補完が必要なリンクはありませんでした。");
            }

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}