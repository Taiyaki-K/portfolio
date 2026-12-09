using System;
using System.Collections.Generic;
using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using KanKikuchi.AudioManager;
using R3;
using TMPro;

using Party.AppCore;

namespace Party.JustStop
{
    /// <summary>
    /// ぴったりストップ。STARTと同時に全員のタイマーが0.00から動き出し、右ボタン(<see cref="PlayerAgent.ButtonRight"/>)で
    /// 自分のタイマーを1回だけ止められる。目標の秒数(既定10.00秒)との差が小さい人ほど上位。
    /// 数字は最初の数秒だけ見えて、そのあとは「??.??」に隠れる(体内時計の勝負)。止めた人の列には「STOP!」とだけ出す。
    /// 全員が止めるか、打ち切りの秒数がたったら、全員の数字をいっせいに見せ、少し見せてから <see cref="MiniGameBase.FinishGame"/> を呼ぶ。
    /// 押さなかった人は、押した誰よりも下の順位になる。Result画面には、目標との差が「0.12秒」のように出る。
    /// 制限時間の機能(Use Time Limit)は使わない(ゲームが自分で終わる)。画面は <see cref="JustStopBoard"/> が実行時に組み立てる。
    /// </summary>
    public sealed class JustStopGame : MiniGameBase
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary>ゲームの進み具合。ストップを受け付けるのは <see cref="Visible"/> と <see cref="Hidden"/> のあいだだけ。</summary>
        private enum Phase
        {
            /// <summary>カウントダウン中。</summary>
            Waiting,

            /// <summary>数字が見えている(STARTから、隠れるまで)。</summary>
            Visible,

            /// <summary>数字が「??.??」に隠れている。</summary>
            Hidden,

            /// <summary>全員の数字を見せた。ここから先の入力は無視する。</summary>
            Revealed,
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultTargetSeconds = 10f;
        private const float DefaultHideAfterSeconds = 3f;
        private const float DefaultGiveUpSeconds = 20f;
        private const float DefaultRevealHoldSeconds = 1.5f;
        // 秒を、画面に出す精度(小数第2位)の整数にするための倍率。順位は、この整数で比べる(表示が同じなら同着)。
        private const int CentisPerSecond = 100;
        // 押さなかった人の差を、押した人の差の最大値より、少なくともこれだけ大きくする(同着にしないため)。
        private const int NoStopMarginCentis = 1;
        private const string ScoreUnit = "秒";

        [Header("ルール")]
        [SerializeField, Tooltip("目標の秒数。この秒数との差が小さいほど上位。")]
        private float _targetSeconds = DefaultTargetSeconds;
        [SerializeField, Tooltip("STARTからこの秒数がたつと、数字が「??.??」に隠れる。")]
        private float _hideAfterSeconds = DefaultHideAfterSeconds;
        [SerializeField, Tooltip("STARTからこの秒数がたつと、押していない人がいても打ち切って、全員の数字を見せる。目標の秒数より長くすること。")]
        private float _giveUpSeconds = DefaultGiveUpSeconds;
        [SerializeField, Tooltip("全員の数字を見せてから、FINISH!(FinishGame)までの秒数。")]
        private float _revealHoldSeconds = DefaultRevealHoldSeconds;

        [Header("見た目")]
        [SerializeField, Tooltip("列の名前帯(P1など)を塗るプレイヤーカラー。未設定なら白になる。")]
        private PlayerColorPalette _palette;
        [SerializeField, Tooltip("文字のフォント。未設定なら TextMesh Pro の既定のフォントを使う。")]
        private TMP_FontAsset _font;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("誰かがタイマーを止めたとき。")]
        private AudioClip _stopSe;
        [SerializeField, Tooltip("数字が「??.??」に隠れたとき。")]
        private AudioClip _hideSe;
        [SerializeField, Tooltip("全員の数字をいっせいに見せたとき。")]
        private AudioClip _revealSe;

        private JustStopBoard _board;
        private int _playerCount;
        private bool[] _hasStopped;
        private int[] _stoppedCentis;
        private int _stoppedCount;
        private double _startTime;
        private Phase _phase = Phase.Waiting;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>参加人数分の列を組み立て、各プレイヤーの右ボタンを購読する(押しても、STARTまでは数えない)。</summary>
        protected override void OnSceneReady()
        {
            if (HasTimeLimit)
            {
                Debug.LogWarning(
                    "[JustStopGame] Use Time Limit がONです。このゲームは自分で終わるので、JustStopGame の Inspector でOFFにしてください。", this);
            }

            if (_palette == null)
            {
                Debug.LogWarning("[JustStopGame] Palette が未設定です。列の名前帯が白になります。", this);
            }

            _playerCount = GameSession.Instance.PlayerCount;
            _hasStopped = new bool[_playerCount];
            _stoppedCentis = new int[_playerCount];

            _board = new JustStopBoard(transform, _playerCount, _palette, _font, _targetSeconds);

            for (int i = 0; i < _playerCount; i++)
            {
                SubscribeStopButton(i);
            }
        }

        /// <summary>STARTの瞬間。全員のタイマーを同時に0.00から動かし始める。</summary>
        protected override void OnCountdownFinished()
        {
            _startTime = Time.timeAsDouble;
            _phase = Phase.Visible;
        }

        /// <summary>見えているあいだは数字を進め、隠す時刻・打ち切りの時刻が来たら次へ進める。</summary>
        private void Update()
        {
            if (!IsRunning || !IsAcceptingStops()) return;

            float elapsedSeconds = GetElapsedSeconds();
            if (elapsedSeconds >= _giveUpSeconds)
            {
                RevealAndFinishAsync().Forget();
                return;
            }

            if (_phase != Phase.Visible) return;

            if (elapsedSeconds >= _hideAfterSeconds)
            {
                HideTimes();
            }
            else
            {
                ShowRunningTimes(elapsedSeconds);
            }
        }

        /// <summary>
        /// 右ボタンの「押した瞬間」だけを拾う。購読した瞬間に現在値が1回流れるので <c>Skip(1)</c> で捨てる。
        /// カウントダウン中・結果を見せたあと・決着後は無視する(<see cref="OnStopPressed"/> で判定)。
        /// </summary>
        private void SubscribeStopButton(int playerIndex)
        {
            PlayerAgent playerAgent = PlayerAgentRepository.Instance.PlayerAgents[playerIndex];

            playerAgent.ButtonRight
                .Skip(1)
                .Where(isPressed => isPressed)
                .Subscribe(_ => OnStopPressed(playerIndex))
                .AddTo(this);
        }

        private void OnStopPressed(int playerIndex)
        {
            if (!IsRunning || !IsAcceptingStops() || _hasStopped[playerIndex]) return;

            float elapsedSeconds = GetElapsedSeconds();
            // 打ち切りの時刻を過ぎた押下は数えない(このあとの Update で結果を見せる)。
            // 押した人の差が、押さなかった人の扱い(GetNoStopDiffCentis)を超えないようにするため。
            if (elapsedSeconds >= _giveUpSeconds) return;

            _hasStopped[playerIndex] = true;
            _stoppedCentis[playerIndex] = ToCentis(elapsedSeconds);
            _stoppedCount++;

            _board.GetColumn(playerIndex).ShowStopped();
            PlaySe(_stopSe);

            if (_stoppedCount >= _playerCount)
            {
                RevealAndFinishAsync().Forget();
            }
        }

        private void ShowRunningTimes(float elapsedSeconds)
        {
            float displaySeconds = ToSeconds(ToCentis(elapsedSeconds));
            for (int i = 0; i < _playerCount; i++)
            {
                if (_hasStopped[i]) continue;

                _board.GetColumn(i).ShowRunningTime(displaySeconds);
            }
        }

        private void HideTimes()
        {
            _phase = Phase.Hidden;

            for (int i = 0; i < _playerCount; i++)
            {
                if (_hasStopped[i]) continue;

                _board.GetColumn(i).ShowHidden();
            }

            PlaySe(_hideSe);
        }

        /// <summary>
        /// 全員の数字をいっせいに見せ、<c>_revealHoldSeconds</c> 秒見せてから決着させる。
        /// 見せた時点で入力の受付は終わっているので、結果はここで確定させてから待つ。
        /// </summary>
        private async UniTaskVoid RevealAndFinishAsync(CancellationToken ct = default)
        {
            _phase = Phase.Revealed;

            ShowAllResults();
            PlaySe(_revealSe);
            GameResult result = CreateResult();

            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);
            await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0f, _revealHoldSeconds)), cancellationToken: linkedCts.Token);

            FinishGame(result);
        }

        private void ShowAllResults()
        {
            int targetCentis = GetTargetCentis();

            int bestDiffCentis = int.MaxValue;
            for (int i = 0; i < _playerCount; i++)
            {
                if (_hasStopped[i]) bestDiffCentis = Mathf.Min(bestDiffCentis, GetStoppedDiffCentis(i));
            }

            for (int i = 0; i < _playerCount; i++)
            {
                JustStopPlayerColumn column = _board.GetColumn(i);
                if (!_hasStopped[i])
                {
                    column.ShowNoStop();
                    continue;
                }

                int diffCentis = GetStoppedDiffCentis(i);
                column.ShowResult(
                    ToSeconds(_stoppedCentis[i]),
                    ToSeconds(diffCentis),
                    isEarly: _stoppedCentis[i] < targetCentis,
                    isBest: diffCentis == bestDiffCentis);
            }
        }

        /// <summary>目標との差(秒)をスコアにして、差が小さい順に並べる。差が同じなら同着。押さなかった人は、押した誰よりも下になる。</summary>
        private GameResult CreateResult()
        {
            int noStopDiffCentis = GetNoStopDiffCentis();

            Dictionary<int, float> scores = new(_playerCount);
            for (int i = 0; i < _playerCount; i++)
            {
                int diffCentis = _hasStopped[i] ? GetStoppedDiffCentis(i) : noStopDiffCentis;
                scores[i] = ToSeconds(diffCentis);
            }

            return GameResult.FromScores(scores, ScoreUnit, higherIsBetter: false);
        }

        private int GetStoppedDiffCentis(int playerIndex)
        {
            return Mathf.Abs(_stoppedCentis[playerIndex] - GetTargetCentis());
        }

        /// <summary>
        /// 押さなかった人の差。ふつうは打ち切りの秒数(既定20秒)にする。
        /// 押せるのは0秒〜打ち切りまでなので、押した人の差は最大でも「目標」か「打ち切り−目標」の大きいほう。
        /// それより必ず大きくなるようにして、押さなかった人を押した誰よりも下にする(設定がおかしいときの保険も兼ねる)。
        /// </summary>
        private int GetNoStopDiffCentis()
        {
            int targetCentis = GetTargetCentis();
            int giveUpCentis = ToCentis(_giveUpSeconds);
            int worstStoppedDiffCentis = Mathf.Max(targetCentis, Mathf.Abs(giveUpCentis - targetCentis));
            return Mathf.Max(giveUpCentis, worstStoppedDiffCentis + NoStopMarginCentis);
        }

        private int GetTargetCentis()
        {
            return Mathf.RoundToInt(_targetSeconds * CentisPerSecond);
        }

        private bool IsAcceptingStops()
        {
            return _phase == Phase.Visible || _phase == Phase.Hidden;
        }

        /// <summary>STARTからの経過秒数。Time.timeAsDouble は一時停止(Time.timeScale = 0)中は進まないので、切断中にタイマーは進まない。</summary>
        private float GetElapsedSeconds()
        {
            return (float)(Time.timeAsDouble - _startTime);
        }

        /// <summary>秒を、小数第2位までの整数(1/100秒単位)にする。ストップウォッチと同じく切り捨て。</summary>
        private static int ToCentis(float seconds)
        {
            return Mathf.FloorToInt(seconds * CentisPerSecond);
        }

        private static float ToSeconds(int centis)
        {
            return (float)centis / CentisPerSecond;
        }

        private static void PlaySe(AudioClip clip)
        {
            if (clip == null) return;

            SEManager.Instance.Play(clip);
        }
    }
}
