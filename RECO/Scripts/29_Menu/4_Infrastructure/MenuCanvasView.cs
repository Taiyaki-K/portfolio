using R3;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RECO.Menu
{
    public class MenuCanvasView : MonoBehaviour, IMenuCanvasView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Title("Panels")]
        [ReadOnly]
        [SerializeField] private MenuPanel[] _allPanels; // シーンにある全パネルを登録

        [Title("Root")]
        [SerializeField] private GameObject _menuRoot; // Canvas以下の親オブジェクト

        // パネル操作用のSubject (Presenterが購読する)
        // 例えばTopMenuにある「Map」ボタンが押されたらここを通して通知する
        private Subject<MenuType> _onRequestOpen;

        // Menu右上にある「戻る」が押されたときに発行。積まれてるPanelに戻る。
        private Subject<Unit> _onRequestBack;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<MenuType> OnRequestOpen => _onRequestOpen;
        public Observable<Unit> OnRequestBack => _onRequestBack;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _onRequestOpen = new Subject<MenuType>()
                .AddTo(this);
            _onRequestBack = new Subject<Unit>()
                .AddTo(this);
        }

        /// <summary>
        /// すべてのパネルを含むRootのアクティブを切り替える
        /// </summary>
        public void SetVisible(bool isVisible)
        {
            _menuRoot.SetActive(isVisible);
        }

        /// <summary>
        /// Modelの状態に合わせて全パネルの表示を更新
        /// </summary>
        public void UpdatePanel(MenuType currentType)
        {
            foreach (var panel in _allPanels)
            {
                panel.OnMenuChanged(currentType);
            }
        }

        // UIボタンから呼ぶためのヘルパーメソッド
        // Unity InspectorのButton OnClick()で呼ぶ用
        public void RequestOpen(MenuType type) => _onRequestOpen.OnNext(type);
        public void UI_Back() => _onRequestBack.OnNext(Unit.Default);

        // ==========================================
        // 便利なエディタ機能
        // ==========================================
    #if UNITY_EDITOR
        [Button("Collect All Panels in Scene", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1)]
        private void CollectPanels()
        {
            // Undo可能に
            UnityEditor.Undo.RecordObject(this, "Collect Panels");

            // 値変更
            _allPanels = FindObjectsByType<MenuPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Debug.Log($"[MenuCanvasView] Collected {_allPanels.Length} panels.");

            // 保存マーク
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
    #endif
    }
}
