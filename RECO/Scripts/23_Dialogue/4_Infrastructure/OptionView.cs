// 選択肢全体を管理するView

using System.Collections.Generic;
using System;

using UnityEngine;

using RECO.Core;

namespace RECO.Dialogue
{
    public class OptionView : MonoBehaviour, IOptionView
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private OptionButton _buttonPrefab;
        [SerializeField] private Transform _container; // ボタンを並べる親オブジェクト

        private List<OptionButton> _activeButtons = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 選択肢を表示する
        /// </summary>
        public void ShowOptions(Yarn.Unity.DialogueOption[] options, Action<int> onSelect)
        {
            _container.gameObject.SetActive(true);

            foreach (var option in options)
            {
                if (!option.IsAvailable) continue;

                // ボタン生成
                var button = Instantiate(_buttonPrefab, _container);

                // セットアップ（クリックされたら onSelect を呼ぶように仕込む）
                button.Initialize(option.Line.Text.Text, option.DialogueOptionID, onSelect);

                _activeButtons.Add(button);
            }

            // EventSystem.current.SetSelectedGameObject(_activeButtons[0].gameObject);
        }

        /// <summary>
        /// 表示を隠してボタンを消す
        /// </summary>
        public void Clear()
        {
            foreach (var btn in _activeButtons)
            {
                if (btn != null)
                {
                    Destroy(btn.gameObject);
                }
            }
            _activeButtons.Clear();

            if (_container != null)
            {
                _container.gameObject.SetActive(false);
            }
        }
    }
}
