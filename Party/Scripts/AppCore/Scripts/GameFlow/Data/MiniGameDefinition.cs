using System;
using System.Collections.Generic;

using UnityEngine;

namespace Party.AppCore
{
    /// <summary>
    /// 1つのミニゲームのメタ情報を保持するScriptableObject。
    /// 「どのシーンを読み込むか」「Overview画面で何を見せるか(説明文・画像・操作説明)」「対応人数はいくつか」を定義する。
    /// </summary>
    [CreateAssetMenu(fileName = "MiniGameDefinition", menuName = "Party/Mini Game Definition")]
    public sealed class MiniGameDefinition : ScriptableObject
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private string _gameName;
        [SerializeField] private string _sceneName;
        [SerializeField, Tooltip("Overview画面に大きく出す、勝ち条件の一言。1行・20字以内。例: 最後までリングに残れ! 細かいルールは Overview Sprite の画像で見せる。")]
        private string _overviewText;
        [SerializeField] private Sprite _overviewSprite;
        [SerializeField, Tooltip("Overview画面に図で出す操作説明。使う入力(スティック・ボタン)と、その使い道を並べる。例: 右ボタン = ジャンプ。")]
        private ControllerGuideEntry[] _controlGuide = Array.Empty<ControllerGuideEntry>();
        [SerializeField, Range(PlayerCountRule.Min, PlayerCountRule.Max), Tooltip("プレイ可能な最小人数。ロビーで選べる人数の範囲内で指定する。")]
        private int _minPlayerCount = PlayerCountRule.Min;
        [SerializeField, Range(PlayerCountRule.Min, PlayerCountRule.Max), Tooltip("プレイ可能な最大人数。ロビーで選べる人数の範囲内で、最小人数以上を指定する。")]
        private int _maxPlayerCount = PlayerCountRule.Max;
        [SerializeField, Tooltip("本編で流すBGM。空なら GameSession の既定ミニゲームBGMを使う。")]
        private AudioClip _bgm;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>Overview画面などに表示するミニゲーム名。</summary>
        public string GameName => _gameName;

        /// <summary>本編として読み込むシーン名。ビルドではBuild Settingsに登録済みであること(Editorで再生するときは、未登録でも名前で探して読み込む。<see cref="SceneLoader"/>)。</summary>
        public string SceneName => _sceneName;

        /// <summary>Overview画面に表示する、勝ち条件の一言(1行・20字以内。検査ウィンドウで確認する)。</summary>
        public string OverviewText => _overviewText;

        /// <summary>Overview画面に表示するルール説明用のスプライト。細かいルールはこの画像で見せる。</summary>
        public Sprite OverviewSprite => _overviewSprite;

        /// <summary>Overview画面に表示する操作説明(使う入力と、その使い道の一覧)。未入力なら空。</summary>
        public IReadOnlyList<ControllerGuideEntry> ControlGuide => _controlGuide;

        /// <summary>プレイ可能な最小人数。</summary>
        public int MinPlayerCount => _minPlayerCount;

        /// <summary>プレイ可能な最大人数。</summary>
        public int MaxPlayerCount => _maxPlayerCount;

        /// <summary>本編で流すBGM。空なら <see cref="GameSession"/> の既定ミニゲームBGMが使われる。</summary>
        public AudioClip Bgm => _bgm;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// Inspectorで人数が範囲外や逆転(最小 &gt; 最大)になっても、ロビーで選べる範囲(<see cref="PlayerCountRule"/>)に収める。
        /// </summary>
        private void OnValidate()
        {
            _minPlayerCount = Mathf.Clamp(_minPlayerCount, PlayerCountRule.Min, PlayerCountRule.Max);
            _maxPlayerCount = Mathf.Clamp(_maxPlayerCount, _minPlayerCount, PlayerCountRule.Max);
        }

        /// <summary>
        /// 指定した参加人数でこのミニゲームをプレイ可能かを返す。
        /// </summary>
        public bool SupportsPlayerCount(int playerCount)
        {
            return playerCount >= _minPlayerCount && playerCount <= _maxPlayerCount;
        }
    }
}
