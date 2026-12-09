using System.Collections.Generic;
using UnityEngine;
using Party.AppCore;

namespace Party.Template3D
{
    /// <summary>
    /// 3DミニゲームのMiniGameBase継承テンプレート。
    /// </summary>
    public sealed class Template3DGame : MiniGameBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        // スコアの単位。Result画面の順位ボードに「0点」のように出る。ゲームに合わせて「回」「秒」などへ変える(要らなければ "" )。
        private const string ScoreUnit = "点";

        [SerializeField] private Template3DCharacterController[] _playerCharacters;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// シーンがロードされたときに呼ばれる
        /// </summary>
        protected override void OnSceneReady()
        {
            int playerCount = GameSession.Instance.PlayerCount;
            for (int i = 0; i < _playerCharacters.Length; i++)
            {
                _playerCharacters[i].gameObject.SetActive(i < playerCount);
            }
        }

        /// <summary>
        /// カウントダウンが終わってミニゲームがStartしたときに呼ばれる。
        /// </summary>
        protected override void OnCountdownFinished()
        {
            for (int i = 0; i < _playerCharacters.Length; i++)
            {
                if (_playerCharacters[i].gameObject.activeSelf)
                {
                    _playerCharacters[i].EnableInput();
                }
            }
        }

        /// <summary>
        /// 制限時間が来たときに呼ばれる。一連の処理の中でFinishGameを呼ぶ必要がある。
        /// </summary>
        protected override void OnTimeLimitReached()
        {
            FinishAsDraw();
        }

        /// <summary>
        /// 全員を同率優勝にするスコアを書くモック。
        /// </summary>
        private void FinishAsDraw()
        {
            int playerCount = GameSession.Instance.PlayerCount;
            Dictionary<int, float> scores = new(playerCount);
            for (int i = 0; i < playerCount; i++)
            {
                scores[i] = 0f;
            }

            FinishGame(GameResult.FromScores(scores, ScoreUnit));
        }

        /// <summary>
        /// 決着がついた瞬間に、全員の操作を止める(「FINISH!」演出中に動けてしまわないように)。
        /// </summary>
        protected override void OnGameEnded()
        {
            for (int i = 0; i < _playerCharacters.Length; i++)
            {
                _playerCharacters[i].DisableInput();
            }
        }
    }
}
