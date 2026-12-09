using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 制限時間制のミニゲームで、残り時間をゲージと数字で表示する共有UI。
    /// <see cref="MiniGameBase.TimeRemaining"/> を購読し、残りわずかになると警告色とパルス演出に切り替える。
    /// このスクリプトは常に有効なオブジェクトに付け、見た目は <c>_visualRoot</c> 配下に置く。
    /// 制限時間のあるミニゲームでのみスクリプトが見た目を有効化し、無いミニゲームでは何も表示しない(ミニゲーム側の配線は不要)。
    /// </summary>
    public sealed class TimerPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultLowTimeThresholdSeconds = 10f;
        private const float DefaultFillTweenDuration = 0.2f;
        private const float DefaultPulseDuration = 0.4f;
        private const float DefaultPulseScale = 1.15f;

        [SerializeField, Tooltip("見た目一式の親。エディタ上ではInactiveにしておいてよい。制限時間があるミニゲームでのみスクリプトが有効化する。")]
        private GameObject _visualRoot;
        [SerializeField] private Image _fillGauge;
        [SerializeField] private TextMeshProUGUI _timeLabel;
        [SerializeField] private float _lowTimeThresholdSeconds = DefaultLowTimeThresholdSeconds;
        [SerializeField] private Color _normalColor = new(0.3f, 0.75f, 1f);
        [SerializeField] private Color _lowTimeColor = new(1f, 0.25f, 0.25f);
        [SerializeField, Tooltip("数字の色。ゲージの上に重なるため、ゲージの色と同化しない色にする。")]
        private Color _labelColor = Color.white;
        [SerializeField, Tooltip("残り時間わずかの間の数字の色。赤いゲージの上でも読める明るい色にする。")]
        private Color _lowTimeLabelColor = new(1f, 0.95f, 0.6f);
        [SerializeField] private float _fillTweenDuration = DefaultFillTweenDuration;
        [SerializeField] private float _pulseDuration = DefaultPulseDuration;
        [SerializeField] private float _pulseScale = DefaultPulseScale;

        private float _totalSeconds = -1f;
        private bool _isLowTimeState;
        private Tween _fillTween;
        private Tween _colorTween;
        private Tween _pulseTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Start()
        {
            MiniGameBase miniGame = FindAnyObjectByType<MiniGameBase>();
            if (miniGame == null)
            {
                Debug.LogError("[TimerPanel] シーン内にMiniGameBaseが見つかりません。");
                return;
            }

            if (!miniGame.HasTimeLimit)
            {
                SetVisualActive(false);
                return;
            }

            SetVisualActive(true);
            _timeLabel.color = _labelColor;

            miniGame.TimeRemaining
                .Subscribe(UpdateDisplay)
                .AddTo(this);
        }

        private void SetVisualActive(bool isActive)
        {
            if (_visualRoot != null) _visualRoot.SetActive(isActive);
        }

        /// <summary>
        /// 残り時間の表示を更新する。購読直後に流れてくる最初の値を制限時間の総量として記憶し、
        /// 以降はそれを分母にゲージの割合を計算する。
        /// </summary>
        private void UpdateDisplay(float remaining)
        {
            if (_totalSeconds < 0f) _totalSeconds = remaining;

            float fillAmount = _totalSeconds > 0f ? remaining / _totalSeconds : 0f;
            _fillTween?.Kill();
            _fillTween = _fillGauge.DOFillAmount(fillAmount, _fillTweenDuration).SetEase(Ease.Linear).SetLink(gameObject);

            _timeLabel.text = Mathf.CeilToInt(remaining).ToString();

            bool isLowTime = remaining <= _lowTimeThresholdSeconds;
            if (isLowTime == _isLowTimeState) return;

            _isLowTimeState = isLowTime;
            ApplyLowTimeState(isLowTime);
        }

        /// <summary>
        /// 残り時間が閾値を跨いだ瞬間にのみ呼ばれる。警告色への切り替えと、
        /// ラベルのパルス演出(閾値を下回っている間ループ)の開始/停止を行う。
        /// </summary>
        private void ApplyLowTimeState(bool isLowTime)
        {
            _colorTween?.Kill();
            _colorTween = _fillGauge.DOColor(isLowTime ? _lowTimeColor : _normalColor, _fillTweenDuration).SetLink(gameObject);
            _timeLabel.color = isLowTime ? _lowTimeLabelColor : _labelColor;

            _pulseTween?.Kill();
            if (isLowTime)
            {
                _pulseTween = _timeLabel.transform
                    .DOScale(Vector3.one * _pulseScale, _pulseDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetLink(gameObject);
            }
            else
            {
                _timeLabel.transform.localScale = Vector3.one;
            }
        }
    }
}
