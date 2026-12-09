using System;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// 「次へ進むまで N秒」の残り時間表示。「次のゲームまで 8秒」のような文字と、文字の後ろで右から減っていくゲージを動かす共有の処理。
    /// <see cref="Begin"/> で秒数を渡して数え始め、持ち主の Update から毎フレーム <see cref="Tick"/> を呼ぶ。0になったら一度だけコールバックを呼ぶ
    /// (次の画面への遷移そのものは、呼び出し側が行う)。Result と FinalResult の右上で使う。
    /// 時間は呼び出し側が渡す経過時間に従う。<c>Time.deltaTime</c> を渡せば <c>Time.timeScale</c> に従うので、
    /// コントローラー切断による一時停止中は進まない(表示の秒数も止まる)。
    /// MonoBehaviour にしていないのは、持ち主のコンポーネントのInspector(文字とゲージの参照)だけで使えるようにするため。
    /// </summary>
    public sealed class AutoProceedCountdown
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int NotShownSeconds = -1;
        private const float PunchScale = 0.25f;
        private const float PunchDuration = 0.3f;
        private const int PunchVibrato = 1;
        private const float PunchElasticity = 0.5f;
        private const string CountdownFormat = "{0}  <size=170%>{1}</size><size=60%>秒</size>";

        private readonly TextMeshProUGUI _label;
        private readonly Image _gauge;
        private readonly GameObject _tweenOwner;

        private Action _onElapsed;
        private string _caption;
        private float _totalSeconds;
        private float _remainingSeconds;
        private int _shownSeconds = NotShownSeconds;
        private bool _isCounting;
        private Tween _punchTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <param name="label">「次のゲームまで 8秒」のような文字。</param>
        /// <param name="gauge">文字の後ろのゲージ。Image Type を Filled(Horizontal・Origin Left)にしておくと、残り時間の割合だけ左側に残り、右から減っていく。</param>
        /// <param name="tweenOwner">弾ませる演出(DOTween)の寿命を結び付けるオブジェクト。持ち主のGameObjectを渡す。</param>
        public AutoProceedCountdown(TextMeshProUGUI label, Image gauge, GameObject tweenOwner)
        {
            _label = label;
            _gauge = gauge;
            _tweenOwner = tweenOwner;
        }

        /// <summary>数え始める。0になったら <paramref name="onElapsed"/> を一度だけ呼ぶ。</summary>
        /// <param name="caption">秒数の前に出す文字(例: 「次のゲームまで」)。</param>
        /// <param name="seconds">数える秒数。</param>
        /// <param name="onElapsed">時間が来たときに呼ぶ処理。</param>
        public void Begin(string caption, float seconds, Action onElapsed)
        {
            if (_label == null || _gauge == null)
            {
                Debug.LogError("[AutoProceedCountdown] 文字またはゲージが未設定です。表示は出ませんが、時間が来れば次へ進みます。", _tweenOwner);
            }

            _caption = caption;
            _totalSeconds = seconds;
            _remainingSeconds = seconds;
            _onElapsed = onElapsed;
            _shownSeconds = NotShownSeconds;
            _isCounting = true;

            UpdateLabel();
            UpdateGauge();
        }

        /// <summary>時間を進める。持ち主の Update から毎フレーム呼ぶ。数え始める前や、数え終わった後は何もしない。</summary>
        public void Tick(float deltaTime)
        {
            if (!_isCounting) return;

            _remainingSeconds -= deltaTime;
            UpdateLabel();
            UpdateGauge();

            if (_remainingSeconds > 0f) return;

            // 画面遷移の読み込み中も持ち主の Update は回るので、二度呼ばないよう先に止める。
            _isCounting = false;
            _onElapsed?.Invoke();
        }

        /// <summary>残り秒数の表示を更新する。秒の値が変わったときだけ文字を書き換え、変わるたびに小さく弾ませる。</summary>
        private void UpdateLabel()
        {
            int seconds = Mathf.Max(Mathf.CeilToInt(_remainingSeconds), 0);
            if (seconds == _shownSeconds) return;

            bool isFirstShow = _shownSeconds == NotShownSeconds;
            _shownSeconds = seconds;

            if (_label == null) return;

            _label.text = string.Format(CountdownFormat, _caption, seconds);
            if (!isFirstShow) PunchLabel();
        }

        /// <summary>ゲージを、残り時間の割合に合わせる(毎フレーム。秒の切り替わりを待たず、なめらかに減らす)。</summary>
        private void UpdateGauge()
        {
            if (_gauge == null) return;

            float ratio = _totalSeconds > 0f ? _remainingSeconds / _totalSeconds : 0f;
            _gauge.fillAmount = Mathf.Clamp01(ratio);
        }

        private void PunchLabel()
        {
            RectTransform labelRect = _label.rectTransform;

            _punchTween?.Kill();
            labelRect.localScale = Vector3.one;
            _punchTween = labelRect
                .DOPunchScale(Vector3.one * PunchScale, PunchDuration, PunchVibrato, PunchElasticity)
                .SetLink(_tweenOwner);
        }
    }
}
