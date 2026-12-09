using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using KanKikuchi.AudioManager;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 制限時間制のミニゲームで、残り時間がわずかになったら画面中央に大きな数字を1秒ごとに表示する共有UI。
    /// 数字が出るたびに、効果音(<c>_countSe</c>)を鳴らせる。
    /// <see cref="MiniGameBase.TimeRemaining"/> を購読し、数字が小さくなるほど赤く・大きく登場させて切迫感を出す。
    /// 数字に加えて、背景の帯・衝撃波リング・縁の赤いビネット・全画面フラッシュを任意で組み合わせられる(未割り当てなら何もしない)。
    /// 数字は毎秒揺れながら登場し、最後の1秒に向けて揺れが大きくなっていく。
    /// このスクリプトは常に有効なオブジェクトに付け、見た目は <c>_visualRoot</c> 配下に置く(最初の数字が出る瞬間に有効化し、演出が終わると無効化する)。
    /// 制限時間の無いミニゲームでは何も表示しないため、シーンに置くだけで動く。
    /// </summary>
    public sealed class FinalCountdownPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const int DefaultThresholdSeconds = 5;
        private const int LastSecond = 1;
        private const float DefaultEntryScale = 2.2f;
        private const float DefaultLastSecondEntryScaleBonus = 0.6f;
        private const float DefaultExitScale = 1.4f;
        private const float DefaultEntryRotationZ = 10f;
        private const float DefaultPopInDuration = 0.25f;
        private const float DefaultHoldDuration = 0.3f;
        private const float DefaultFadeOutDuration = 0.4f;
        private const float DefaultMaxAlpha = 0.75f;

        private const float DefaultFlashAlpha = 0.25f;
        private const float FlashInDuration = 0.08f;
        private const float FlashOutDuration = 0.5f;
        private const float FlashMinIntensityRatio = 0.5f;

        private const float BandOpenDuration = 0.25f;

        private const float DefaultRingStartScale = 0.5f;
        private const float DefaultRingEndScale = 3f;
        private const float DefaultRingDuration = 0.6f;
        private const float DefaultRingAlpha = 0.8f;

        private const float DefaultVignetteMinAlpha = 0.25f;
        private const float DefaultVignetteMaxAlpha = 0.6f;
        private const float VignetteBeatRatio = 1.5f;
        private const float VignetteBeatInDuration = 0.08f;
        private const float VignetteBeatOutDuration = 0.5f;

        private const float DefaultShakeMinStrength = 10f;
        private const float DefaultShakeMaxStrength = 45f;
        private const float ShakeDuration = 0.4f;
        private const int ShakeVibrato = 25;
        private const float ShakeRandomness = 90f;

        [SerializeField, Tooltip("見た目一式(数字・帯・リング・ビネット・フラッシュ)の親。エディタ上ではInactiveにしておいてよい。最初の数字が出る瞬間にスクリプトが有効化する。")]
        private GameObject _visualRoot;
        [SerializeField] private TextMeshProUGUI _countLabel;

        [Header("演出用Image(すべて任意。未割り当てならその演出だけ無効)")]
        [SerializeField, Tooltip("数字の後ろに敷く帯。画面幅いっぱいに引き伸ばした単色のImageを割り当てる。Raycast Targetはオフにする。")]
        private Image _bandImage;
        [SerializeField, Tooltip("数字の裏から広がるリング。FinalCountdownRing.png(白)を設定したImageを数字と同じ中心に置く。Raycast Targetはオフにする。")]
        private Image _ringImage;
        [SerializeField, Tooltip("画面の縁を染めるビネット。FinalCountdownVignette.png(白)を設定した全画面Imageを割り当てる。Raycast Targetはオフにする。")]
        private Image _vignetteImage;
        [SerializeField, Tooltip("全画面を覆う単色のImage。数字の切り替わりに合わせて一瞬光る。Raycast Targetはオフにする。")]
        private Image _flashImage;

        [Header("タイミング")]
        [SerializeField, Tooltip("残り何秒以下で表示を始めるか。")]
        private int _thresholdSeconds = DefaultThresholdSeconds;
        [SerializeField] private float _popInDuration = DefaultPopInDuration;
        [SerializeField] private float _holdDuration = DefaultHoldDuration;
        [SerializeField] private float _fadeOutDuration = DefaultFadeOutDuration;

        [Header("数字")]
        [SerializeField] private float _entryScale = DefaultEntryScale;
        [SerializeField, Tooltip("最後の1秒の数字の登場時に、通常の登場スケールへ上乗せする大きさ。")]
        private float _lastSecondEntryScaleBonus = DefaultLastSecondEntryScaleBonus;
        [SerializeField] private float _exitScale = DefaultExitScale;
        [SerializeField, Tooltip("登場時の傾き(度)。1秒ごとに左右交互に傾く。")]
        private float _entryRotationZ = DefaultEntryRotationZ;
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = DefaultMaxAlpha;
        [SerializeField] private Color _firstColor = new(1f, 0.85f, 0.2f);
        [SerializeField] private Color _lastColor = new(1f, 0.2f, 0.15f);
        [SerializeField, Tooltip("数字の揺れの強さ(px)。残り5秒の数字はこの強さで揺れ、1に近づくにつれて下の最大値まで大きくなる。")]
        private float _shakeMinStrength = DefaultShakeMinStrength;
        [SerializeField, Tooltip("最後の1秒の数字の揺れの強さ(px)。")]
        private float _shakeMaxStrength = DefaultShakeMaxStrength;

        [Header("帯 / リング / ビネット / フラッシュ")]
        [SerializeField] private Color _bandColor = new(0.05f, 0f, 0f, 0.6f);
        [SerializeField] private float _ringStartScale = DefaultRingStartScale;
        [SerializeField] private float _ringEndScale = DefaultRingEndScale;
        [SerializeField] private float _ringDuration = DefaultRingDuration;
        [SerializeField, Range(0f, 1f)] private float _ringAlpha = DefaultRingAlpha;
        [SerializeField, Range(0f, 1f), Tooltip("ビネットの基準の濃さ(残り5秒時点)。")]
        private float _vignetteMinAlpha = DefaultVignetteMinAlpha;
        [SerializeField, Range(0f, 1f), Tooltip("ビネットの基準の濃さ(残り1秒時点)。")]
        private float _vignetteMaxAlpha = DefaultVignetteMaxAlpha;
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = DefaultFlashAlpha;

        [Header("効果音(空なら鳴らさない)")]
        [SerializeField, Tooltip("数字が出るたび(「残り何秒以下で表示を始めるか」の秒数から1秒ごと)に鳴らす音。")]
        private AudioClip _countSe;

        private MiniGameBase _miniGame;
        private Vector2 _labelBasePosition;
        private int _lastShownSecond = int.MaxValue;
        private bool _isShowing;
        private Sequence _currentSequence;
        private Tween _bandTween;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _labelBasePosition = _countLabel.rectTransform.anchoredPosition;
            HideImmediately();
        }

        private void Start()
        {
            _miniGame = FindAnyObjectByType<MiniGameBase>();
            if (_miniGame == null)
            {
                Debug.LogError("[FinalCountdownPanel] シーン内にMiniGameBaseが見つかりません。");
                return;
            }

            if (!_miniGame.HasTimeLimit) return;

            _miniGame.TimeRemaining
                .Subscribe(OnTimeRemainingChanged)
                .AddTo(this);

            _miniGame.OnFinishing
                .Subscribe(_ => HideImmediately())
                .AddTo(this);
        }

        /// <summary>
        /// 残り秒数(切り上げ)が閾値以下で、かつ前回表示した数字と変わったときだけ演出を再生する。
        /// カウントダウン中(購読直後の初回値を含む)は <see cref="MiniGameBase.IsRunning"/> で弾く。
        /// 時間切れ(0秒)になったら、帯やビネットなど残り続ける演出をまとめて消す。
        /// </summary>
        private void OnTimeRemainingChanged(float remaining)
        {
            if (!_miniGame.IsRunning) return;

            int seconds = Mathf.CeilToInt(remaining);
            if (seconds <= 0)
            {
                if (_isShowing) HideImmediately();
                return;
            }

            if (seconds > _thresholdSeconds || seconds == _lastShownSecond) return;

            _lastShownSecond = seconds;
            if (_countSe != null) SEManager.Instance.Play(_countSe);
            if (!_isShowing) OpenPersistentEffects();

            _currentSequence?.Kill();
            _currentSequence = BuildSequence(seconds).SetLink(gameObject);
        }

        /// <summary>最初の数字が出る瞬間に一度だけ、残り続ける演出(帯)を開く。ビネットは秒ごとのシーケンス側で濃さを更新する。</summary>
        private void OpenPersistentEffects()
        {
            _isShowing = true;
            SetVisualActive(true);

            if (_bandImage == null) return;

            _bandImage.color = _bandColor;
            _bandTween?.Kill();
            _bandTween = _bandImage.transform
                .DOScaleY(1f, BandOpenDuration)
                .SetEase(Ease.OutCubic)
                .SetLink(gameObject);
        }

        private Sequence BuildSequence(int seconds)
        {
            float intensity = Mathf.InverseLerp(_thresholdSeconds, LastSecond, seconds);
            Color color = Color.Lerp(_firstColor, _lastColor, intensity);
            float entryScale = _entryScale + _lastSecondEntryScaleBonus * intensity;
            float rotationSign = seconds % 2 == 0 ? 1f : -1f;

            _countLabel.text = seconds.ToString();
            _countLabel.rectTransform.anchoredPosition = _labelBasePosition;
            _countLabel.transform.localScale = Vector3.one * entryScale;
            _countLabel.transform.localRotation = Quaternion.Euler(0f, 0f, _entryRotationZ * rotationSign);
            _countLabel.color = new Color(color.r, color.g, color.b, 0f);

            Sequence sequence = DOTween.Sequence();

            sequence.Append(_countLabel.transform.DOScale(Vector3.one, _popInDuration).SetEase(Ease.OutBack));
            sequence.Join(_countLabel.transform.DORotate(Vector3.zero, _popInDuration).SetEase(Ease.OutBack));
            sequence.Join(DOTween.To(() => _countLabel.alpha, a => _countLabel.alpha = a, _maxAlpha, _popInDuration));

            sequence.AppendInterval(_holdDuration);

            sequence.Append(_countLabel.transform.DOScale(Vector3.one * _exitScale, _fadeOutDuration).SetEase(Ease.InQuad));
            sequence.Join(DOTween.To(() => _countLabel.alpha, a => _countLabel.alpha = a, 0f, _fadeOutDuration));

            float shakeStrength = Mathf.Lerp(_shakeMinStrength, _shakeMaxStrength, intensity);
            sequence.Insert(0f, _countLabel.rectTransform.DOShakeAnchorPos(
                ShakeDuration, shakeStrength, ShakeVibrato, ShakeRandomness));

            InsertRingTweens(sequence, color);
            InsertVignetteTweens(sequence, color, intensity);
            InsertFlashTweens(sequence, color, intensity);

            return sequence;
        }

        private void InsertRingTweens(Sequence sequence, Color color)
        {
            if (_ringImage == null) return;

            _ringImage.color = new Color(color.r, color.g, color.b, _ringAlpha);
            _ringImage.transform.localScale = Vector3.one * _ringStartScale;

            sequence.Insert(0f, _ringImage.transform
                .DOScale(Vector3.one * _ringEndScale, _ringDuration)
                .SetEase(Ease.OutCubic));
            sequence.Insert(0f, _ringImage.DOFade(0f, _ringDuration).SetEase(Ease.InQuad));
        }

        /// <summary>
        /// 秒が切り替わるたびにビネットを一瞬濃くしてから、その秒の基準の濃さまで戻す(鼓動のような脈打ち)。
        /// 基準の濃さは残り時間が少ないほど濃くなり、次の秒の演出が来るまで残り続ける。
        /// </summary>
        private void InsertVignetteTweens(Sequence sequence, Color color, float intensity)
        {
            if (_vignetteImage == null) return;

            float baselineAlpha = Mathf.Lerp(_vignetteMinAlpha, _vignetteMaxAlpha, intensity);
            float peakAlpha = Mathf.Min(1f, baselineAlpha * VignetteBeatRatio);

            _vignetteImage.color = new Color(color.r, color.g, color.b, _vignetteImage.color.a);

            sequence.Insert(0f, _vignetteImage.DOFade(peakAlpha, VignetteBeatInDuration));
            sequence.Insert(VignetteBeatInDuration, _vignetteImage.DOFade(baselineAlpha, VignetteBeatOutDuration));
        }

        private void InsertFlashTweens(Sequence sequence, Color color, float intensity)
        {
            if (_flashImage == null) return;

            float flashPeakAlpha = _flashAlpha * Mathf.Lerp(FlashMinIntensityRatio, 1f, intensity);

            _flashImage.color = new Color(color.r, color.g, color.b, 0f);

            sequence.Insert(0f, _flashImage.DOFade(flashPeakAlpha, FlashInDuration));
            sequence.Insert(FlashInDuration, _flashImage.DOFade(0f, FlashOutDuration));
        }

        private void HideImmediately()
        {
            _currentSequence?.Kill();
            _currentSequence = null;
            _bandTween?.Kill();
            _bandTween = null;
            _isShowing = false;

            _countLabel.alpha = 0f;
            _countLabel.rectTransform.anchoredPosition = _labelBasePosition;

            SetAlpha(_ringImage, 0f);
            SetAlpha(_vignetteImage, 0f);
            SetAlpha(_flashImage, 0f);

            if (_bandImage != null) _bandImage.transform.localScale = new Vector3(1f, 0f, 1f);

            SetVisualActive(false);
        }

        private void SetVisualActive(bool isActive)
        {
            if (_visualRoot != null) _visualRoot.SetActive(isActive);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            if (graphic == null) return;

            Color color = graphic.color;
            graphic.color = new Color(color.r, color.g, color.b, alpha);
        }
    }
}
