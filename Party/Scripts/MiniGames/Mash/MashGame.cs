using System.Collections.Generic;

using UnityEngine;

using R3;

using Party.AppCore;

namespace Party.Mash
{
    /// <summary>
    /// 連打ゲーム。制限時間のあいだに右ボタン(<see cref="PlayerAgent.ButtonRight"/>)を押した回数を競い、多い人が上位になる。
    /// 同じ回数のプレイヤーは同着(<see cref="GameResult.FromScores"/>)。Result画面には、順位ボードに「37回」のように回数が出る。
    /// 入力の購読と回数の記録はこのクラスが行い、見た目は人数分の <see cref="MashPlayerView"/> に任せる。
    /// 制限時間は <see cref="MiniGameBase"/> の機能を使うので、シーンのInspectorで <c>Use Time Limit</c> をONにして秒数(10秒)を設定すること。
    /// </summary>
    public sealed class MashGame : MiniGameBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string ScoreUnit = "回";

        [SerializeField, Tooltip("プレイヤー番号の順(0=P1, 1=P2, ...)に4つ並べる。参加人数より多い分は、キャラクターも含めて列ごと非表示になる。")]
        private MashPlayerView[] _playerViews;

        private int[] _pressCounts;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        protected override void OnSceneReady()
        {
            int playerCount = GameSession.Instance.PlayerCount;
            if (_playerViews.Length < playerCount)
            {
                Debug.LogError(
                    $"[MashGame] 参加人数({playerCount}人)に対して Player Views が{_playerViews.Length}個しかありません。", this);
                playerCount = _playerViews.Length;
            }

            _pressCounts = new int[playerCount];

            for (int i = 0; i < _playerViews.Length; i++)
            {
                bool isParticipating = i < playerCount;
                _playerViews[i].SetVisible(isParticipating);
                if (!isParticipating) continue;

                _playerViews[i].Bind(i);
                SubscribeButton(i);
            }
        }

        protected override void OnCountdownFinished()
        {
            if (!HasTimeLimit)
            {
                Debug.LogError(
                    "[MashGame] Use Time Limit がOFFのため、時間切れにならず決着がつきません。MashGame の Inspector でONにして、秒数を設定してください。", this);
            }
        }

        /// <summary>時間切れになったとき、押した回数をスコアにして着順を作る(同じ回数は同着)。</summary>
        protected override void OnTimeLimitReached()
        {
            Dictionary<int, float> scores = new(_pressCounts.Length);
            for (int i = 0; i < _pressCounts.Length; i++)
            {
                scores[i] = _pressCounts[i];
            }

            FinishGame(GameResult.FromScores(scores, ScoreUnit));
        }

        /// <summary>
        /// 右ボタンの「押した瞬間」だけを拾って回数に数える。購読した瞬間に現在値が1回流れるので <c>Skip(1)</c> で捨てる。
        /// カウントダウン中と決着後は <see cref="MiniGameBase.IsRunning"/> がfalseなので数えない。
        /// </summary>
        private void SubscribeButton(int playerIndex)
        {
            PlayerAgent playerAgent = PlayerAgentRepository.Instance.PlayerAgents[playerIndex];

            playerAgent.ButtonRight
                .Skip(1)
                .Where(isPressed => isPressed)
                .Subscribe(_ => OnPressed(playerIndex))
                .AddTo(this);
        }

        private void OnPressed(int playerIndex)
        {
            if (!IsRunning) return;

            _pressCounts[playerIndex]++;
            _playerViews[playerIndex].ShowPress(_pressCounts[playerIndex]);
        }
    }
}
