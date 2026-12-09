using System;

using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// 操作説明の1項目分(「どの入力を」「何のために使うか」)。例: (右ボタン, "ジャンプ")、(スティック, "移動")。
    /// <see cref="ControllerGuide"/> に渡すほか、ミニゲームの定義(操作説明の一覧)としても使える。
    /// </summary>
    [Serializable]
    public struct ControllerGuideEntry
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private ControllerInput _input;
        [SerializeField, Tooltip("その入力で何ができるか。4文字以内(例: ジャンプ、いどう)。空なら、光るだけでラベルは出さない。")]
        private string _label;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>光らせる入力。</summary>
        public ControllerInput Input => _input;

        /// <summary>その入力で何ができるかの説明。</summary>
        public string Label => _label;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public ControllerGuideEntry(ControllerInput input, string label)
        {
            _input = input;
            _label = label;
        }
    }
}
