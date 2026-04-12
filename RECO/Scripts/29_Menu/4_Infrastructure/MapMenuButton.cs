using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using MessagePipe;
using R3;
using VContainer;

using RECO.Core;

namespace RECO.Menu
{
    [RequireComponent(typeof(Button))]
    public class MapMenuButton : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private LocationType _location;
        [SerializeField] private Button _button;
        
        [SerializeField] private Transform _characterIconContainer;
        [SerializeField] private GameObject _characterIconPrefab;
        
        private List<GameObject> _spawnedIcons = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public LocationType Location => _location; // MapMenuPanelからアイコン配置のためにアクセスする用
        public Observable<Unit> OnClickAsObservable() => _button.OnClickAsObservable();

        // ==========================================
        // メソッド (Methods)
        // ==========================================

        private void Awake()
        {
            if (_button == null)
            {
                Debug.LogWarning("MapMenuのButtonが登録されていないため、自動で取得します");
                _button = GetComponent<Button>();
            };

            if (_characterIconContainer == null)
            {
                if (transform.childCount > 0)
                {
                    Debug.LogWarning("MapMenuのcharacterIconContainerが登録されていないため、自動で取得します");
                    _characterIconContainer = transform.GetChild(0);
                }
                else
                {
                    Debug.LogError("MapMenuのcharacterIconContainerを設定できません");
                }
            }

            if (_characterIconPrefab == null)
            {
                Debug.LogError("CharaIconPrefabが設定されていません");
            }
        }

        /// <summary>
        /// キャラクターアイコンを更新する
        /// </summary>
        public void UpdateCharacterIcons(List<Sprite> icons)
        {
            // 古いアイコンを破棄
            foreach (var spawned in _spawnedIcons)
            {
                if (spawned != null)
                {
                    Destroy(spawned);
                }
            }
            _spawnedIcons.Clear();

            if (_characterIconContainer == null || _characterIconPrefab == null || icons == null)
            {
                return;
            }

            // 新しいアイコンを生成
            foreach (var sprite in icons)
            {
                var iconObj = Instantiate(_characterIconPrefab, _characterIconContainer);
                if (iconObj.TryGetComponent<Image>(out var image))
                {
                    image.sprite = sprite;
                }
                _spawnedIcons.Add(iconObj);
            }
        }
    }
}
