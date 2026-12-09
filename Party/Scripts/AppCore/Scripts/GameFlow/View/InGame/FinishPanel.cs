using TMPro;
using UnityEngine;
using UnityEngine.UI;

using DG.Tweening;
using KanKikuchi.AudioManager;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 決着がついた瞬間に画面中央へ「FINISH!」を大きく叩きつける共有UI。
    /// 効果音は、文字が着弾する瞬間(リングやフラッシュと同じタイミング)に鳴らす。
    /// <see cref="MiniGameBase.OnFinishing"/> を購読し、時間切れでもゴール到達などの早期決着でも同じ演出を出す。
    /// リザルト画面へ進むのは、この演出を見せる時間(<see cref="MiniGameBase"/> の <c>_finishPresentationSeconds</c>)が過ぎた後。
    /// このスクリプトは常に有効なオブジェクトに付け、見た目は <c>_visualRoot</c> 配下に置く(決着の瞬間にスクリプトが有効化する)。
    /// 衝撃波リングとフラッシュは任意で、未割り当てならその演出だけ無効になる。
    /// </summary>
    public sealed class FinishPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string DefaultFinishText = "FINISH!";
        private const float DefaultDropScale = 4f;
        private const float DefaultDropDuration = 0.22f;
        private const float DropFadeRatio = 0.5f;
        private const float DefaultPunchScale = 0.3f;
        private const float DefaultShakeDuration = 0.45f;
        private const float DefaultShakeStrength = 45f;
        private const int ShakeVibrato = 25;
        private const float ShakeRandomness = 90f;

        private const float DefaultRingStartScale = 0.5f;
        private const float DefaultRingEndScale = 5f;
        private const float DefaultRingDuration = 0.6f;
        private const float DefaultRingAlpha = 0.8f;
        private const float RingAppearDuration = 0.03f;

        private const float DefaultFlashAlpha = 0.5f;
        private const float FlashInDuration = 0.05f;
        private const float DefaultFlashOutDuration = 0.4f;

        [SerializeField, Tooltip("見た目一式の親。エディタ上ではInactiveにしておいてよい。決着の瞬間にスクリプトが有効化する。")]
        private GameObject _visualRoot;
        [SerializeField] private TextMeshProUGUI _finishLabel;
        [SerializeField, Tooltip("任意。FinalCountdownRing.png を設定した、ラベルと同じ中心のImage。Raycast Targetはオフにする。")]
        private Image _shockRing;
        [SerializeField, Tooltip("任意。全画面を覆う白系の単色Image。Raycast Targetはオフにする。")]
        private Image _flashImage;

        [SerializeField] private string _finishText = DefaultFinishText;
        [SerializeField] private Color _textColor = new(1f, 0.9f, 0.3f);
        [SerializeField] private float _dropScale = DefaultDropScale;
        [SerializeField] private float _dropDuration = DefaultDropDuration;
        [SerializeField, Tooltip("着弾の瞬間に文字がふくらむ大きさ。")]
        private float _punchScale = DefaultPunchScale;
        [SerializeField] private float _shakeDuration = DefaultShakeDuration;
        [SerializeField] private float _shakeStrength = DefaultShakeStrength;

        [SerializeField] private float _ringStartScale = DefaultRingStartScale;
        [SerializeField] private float _ringEndScale = DefaultRingEndScale;
        [SerializeField] private float _ringDuration = DefaultRingDuration;
        [SerializeField, Range(0f, 1f)] private float _ringAlpha = DefaultRingAlpha;
        [SerializeField, Range(0f, 1f)] private float _flashAlpha = DefaultFlashAlpha;
        [SerializeField] private float _flashOutDuration = DefaultFlashOutDuration;

        [SerializeField, Tooltip("FINISH! が着弾する瞬間に鳴らす音。空なら鳴らさない。")]
        private AudioClip _finishSe;

        private Vector2 _labelBasePosition;
        private Sequence _currentSequence;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _labelBasePosition = _finishLabel.rectTransform.anchoredPosition;

            _finishLabel.alpha = 0f;
            if (_shockRing != null) StartCountdownEffectUtility.SetAlpha(_shockRing, 0f);
            if (_flashImage != null) StartCountdownEffectUtility.SetAlpha(_flashImage, 0f);
            SetVisualActive(false);
        }

        private void Start()
        {
            MiniGameBase miniGame = FindAnyObjectByType<MiniGameBase>();
            if (miniGame == null)
            {
                Debug.LogError("[FinishPanel] シーン内にMiniGameBaseが見つかりません。");
                return;
            }

            miniGame.OnFinishing
                .Subscribe(_ => Play())
                .AddTo(this);
        }

        private void SetVisualActive(bool isActive)
        {
            if (_visualRoot != null) _visualRoot.SetActive(isActive);
        }

        private void Play()
        {
            SetVisualActive(true);

            _finishLabel.text = _finishText;
            _finishLabel.color = new Color(_textColor.r, _textColor.g, _textColor.b, 0f);
            _finishLabel.rectTransform.anchoredPosition = _labelBasePosition;
            _finishLabel.transform.localScale = Vector3.one * _dropScale;

            _currentSequence?.Kill();
            Sequence sequence = DOTween.Sequence();

            sequence.Insert(0f, _finishLabel.transform.DOScale(Vector3.one, _dropDuration).SetEase(Ease.InQuad));
            sequence.Insert(0f, StartCountdownEffectUtility.FadeLabel(_finishLabel, 1f, _dropDuration * DropFadeRatio));

            float impactAt = _dropDuration;
            if (_finishSe != null)
            {
                sequence.InsertCallback(impactAt, () => SEManager.Instance.Play(_finishSe));
            }

            sequence.Insert(impactAt, _finishLabel.transform.DOPunchScale(Vector3.one * _punchScale, _shakeDuration));
            sequence.Insert(impactAt, _finishLabel.rectTransform.DOShakeAnchorPos(_shakeDuration, _shakeStrength, ShakeVibrato, ShakeRandomness));

            InsertShockRingTweens(sequence, impactAt);
            InsertFlashTweens(sequence, impactAt);

            _currentSequence = sequence.SetLink(gameObject);
        }

        private void InsertShockRingTweens(Sequence sequence, float at)
        {
            if (_shockRing == null) return;

            _shockRing.color = new Color(_textColor.r, _textColor.g, _textColor.b, 0f);
            _shockRing.transform.localScale = Vector3.one * _ringStartScale;

            sequence.Insert(at, _shockRing.DOFade(_ringAlpha, RingAppearDuration));
            sequence.Insert(at + RingAppearDuration, _shockRing.DOFade(0f, _ringDuration));
            sequence.Insert(at, _shockRing.transform.DOScale(Vector3.one * _ringEndScale, _ringDuration).SetEase(Ease.OutCubic));
        }

        private void InsertFlashTweens(Sequence sequence, float at)
        {
            if (_flashImage == null) return;

            _flashImage.color = new Color(_textColor.r, _textColor.g, _textColor.b, 0f);

            sequence.Insert(at, _flashImage.DOFade(_flashAlpha, FlashInDuration));
            sequence.Insert(at + FlashInDuration, _flashImage.DOFade(0f, _flashOutDuration));
        }
    }
}
