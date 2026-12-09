using System.Collections.Generic;

using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

using Party.AppCore;

namespace Party.Template
{
    /// <summary>
    /// 何も入っていない最小構成のミニゲーム。勝敗のルールは無く、制限時間が来たときの終わらせ方
    /// (全員同着で <see cref="MiniGameBase.FinishGame"/>)の見本として、コピー元にすることを想定している。
    /// 制限時間で終わらせるには、シーンのInspectorでこのスクリプトの <c>Use Time Limit</c> をONにして秒数を設定する。
    /// </summary>
    public sealed class TemplateGame : MiniGameBase
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DrawScore = 0f;
        // スコアの単位。Result画面の順位ボードに「0点」のように出る。ゲームに合わせて「回」「秒」などへ変える(要らなければ "" )。
        private const string ScoreUnit = "点";

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>シーンが始まった直後(カウントダウンより前)に呼ばれる。プレイヤーの配置やカメラの準備はここで行う。</summary>
        protected override void OnSceneReady()
        {
        }

        /// <summary>カウントダウンが終わった瞬間に呼ばれる。ここからゲーム本編を始める。</summary>
        protected override void OnCountdownFinished()
        {
        }

        /// <summary>
        /// 制限時間が来たときの終わらせ方の見本。
        /// このテンプレートには勝敗のルールが無いので、参加者全員を同スコア(=同着1位)として <see cref="MiniGameBase.FinishGame"/> を呼ぶ。
        /// 呼ぶと「FINISH!」演出が出て、少し待ってからリザルト画面へ進む。
        /// </summary>
        protected override void OnTimeLimitReached()
        {
            FinishAsDraw();
        }

        /// <summary>決着がついた瞬間に呼ばれる。「FINISH!」演出中に操作できてしまわないよう、操作の受付停止などはここで行う。</summary>
        protected override void OnGameEnded()
        {
        }

#if UNITY_EDITOR
        /// <summary>デバッグ用: 本編中にSpaceキーを押すと、即座に決着(全員同着)にして「FINISH!」演出→リザルトの流れを確認できる。</summary>
        private void Update()
        {
            if (IsRunning && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                FinishAsDraw();
            }
        }
#endif

        private void FinishAsDraw()
        {
            int playerCount = GameSession.Instance.PlayerCount;
            Dictionary<int, float> scores = new(playerCount);
            for (int i = 0; i < playerCount; i++)
            {
                scores[i] = DrawScore;
            }

            FinishGame(GameResult.FromScores(scores, ScoreUnit));
        }
    }
}
