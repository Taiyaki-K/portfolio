using MessagePipe;
using R3;
using RECO.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VContainer;

namespace RECO.Menu
{
    public class MapMenuPanel : SerializedMonoBehaviour, IMapMenuView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [Title("Character Icons")]
        [OdinSerialize, ShowInInspector]
        private Dictionary<CharacterType, Sprite> _characterIconDict = new();

        [Title("Buttons")]
        [SerializeField] private List<MapMenuButton> _buttons = new(); // 配置済みのロケーションボタン群

        private MapMenuDataViewModel _viewModel;

        private Subject<LocationType> _onRequestFastTravel;
        private Dictionary<LocationType, MapMenuButton> _buttonDict = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public Observable<LocationType> OnRequestFastTravel => _onRequestFastTravel;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [Inject]
        public void Construct(MapMenuDataViewModel viewModel)
        {
            _viewModel = viewModel;
        }

        private void Awake()
        {
            _onRequestFastTravel = new Subject<LocationType>()
                .AddTo(this);

            foreach (var button in _buttons)
            {
                if (button != null)
                {
                    _buttonDict[button.Location] = button;
                }
            }
        }

        private void Start()
        {
            _viewModel.LocationData
                .Subscribe(UpdateMapUI)
                .AddTo(this);

            foreach (var btn in _buttonDict.Values)
            {
                btn.OnClickAsObservable()
                    .Subscribe(_ => _onRequestFastTravel.OnNext(btn.Location))
                    .AddTo(this);
            }
        }

        private void UpdateMapUI(Dictionary<LocationType, List<MapMenuDataViewModel.CharacterMapInfo>> data)
        {
            // UIデザインが後回しのため、仮
            // TODO: PlacementTypeまで考慮したUI更新ロジックの実装（UIデザインが決まったら）

            // まずすべてのボタンのアイコン表示をリセット
            foreach (var btn in _buttonDict.Values)
            {
                btn.UpdateCharacterIcons(new List<Sprite>());
            }

            foreach (var kvp in data)
            {
                LocationType loc = kvp.Key;
                List<MapMenuDataViewModel.CharacterMapInfo> chars = kvp.Value;

                if (_buttonDict.TryGetValue(loc, out var button))
                {
                    var spriteList = new List<Sprite>();
                    foreach (var charInfo in chars)
                    {
                        if (_characterIconDict.TryGetValue(charInfo.Character, out var sprite) && sprite != null)
                        {
                            spriteList.Add(sprite);
                        }
                    }
                    button.UpdateCharacterIcons(spriteList);
                }
            }
        }

        /// <summary>
        /// FastTravelのエラーメッセージ表示
        /// </summary>
        /// <param name="message"></param>
        public void ShowToast(string message)
        {
            // TODO: UIのポップアップ表示等ができたらここに書く
            Debug.LogWarning($"[MapMenuPanel] ワープ失敗: {message}");
        }

        // ==========================================
        // 便利なエディタ機能
        // ==========================================
#if UNITY_EDITOR
        [Button("Collect All Map Buttons", ButtonSizes.Large), GUIColor(0.4f, 0.8f, 1)]
        private void CollectButtons()
        {
            UnityEditor.Undo.RecordObject(this, "Collect Buttons");
            
            _buttons = Object.FindObjectsByType<MapMenuButton>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();
            Debug.Log($"[MapMenuPanel] Collected {_buttons.Count} buttons.");

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }
}
