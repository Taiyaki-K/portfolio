using System;

using UnityEngine.UI;
using UnityEngine;

using TMPro;

using RECO.Core;

namespace RECO.Dialogue
{
    public class OptionButton : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _text;

        private Action<int> _onClick;
        private int _optionId;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public void Initialize(string text, int optionId, Action<int> onClick)
        {
            _text.text = text;
            _optionId = optionId;
            _onClick = onClick;

            _button.onClick.AddListener(() => _onClick?.Invoke(_optionId));
        }
    }
}
