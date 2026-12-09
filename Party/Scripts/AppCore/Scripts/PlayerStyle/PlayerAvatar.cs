using UnityEngine;

using DG.Tweening;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 「自分がどのコントローラーにつながっているか」を確認するための、プレイヤーの分身キャラクター。
    /// 対応するプレイヤー(<see cref="PlayerColorApplier.PlayerIndex"/>)のコントローラーが接続されると、ポンと出現し、
    /// 右ボタン(<see cref="PlayerAgent.ButtonRight"/>)を押すとジャンプする。切断されると引っ込む。Lobbyの接続画面のほか、Resultなどでも使い回せる。
    /// 物理や <c>CharacterController</c> は使わず、Tween(DOTween)とAnimatorの「見た目」だけで動かす。
    /// Animatorには <c>Speed</c>(float) / <c>Grounded</c>(bool) / <c>Jump</c>(trigger) の3パラメータを渡す(ミニゲームのテンプレートと同じ)。
    /// このコンポーネントは常に有効なまま、出現・消滅はスケール(0 ⇔ 元の大きさ)で表現する
    /// (オブジェクトを無効化すると、接続の監視自体が止まってしまうため)。
    /// 対応するプレイヤー番号は <see cref="PlayerColorApplier"/> から読む(同じオブジェクトに必須)。
    /// </summary>
    [RequireComponent(typeof(PlayerColorApplier))]
    public sealed class PlayerAvatar : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultJumpHeight = 0.6f;
        private const float DefaultJumpRiseDuration = 0.22f;
        private const float DefaultJumpFallDuration = 0.2f;
        private const float DefaultAppearDuration = 0.45f;
        private const float DefaultDisappearDuration = 0.2f;
        private const float HiddenScale = 0f;
        private const float NoSpeed = 0f;

        private const float LandingSquashAmount = 0.2f;
        private const float LandingSquashDuration = 0.25f;
        private const int LandingSquashVibrato = 6;
        private const float LandingSquashElasticity = 0.6f;

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int GroundedParam = Animator.StringToHash("Grounded");
        private static readonly int JumpParam = Animator.StringToHash("Jump");

        [SerializeField, Tooltip("キャラクターのAnimator。未設定なら子オブジェクトから自動で探す。")]
        private Animator _animator;
        [SerializeField, Tooltip("ジャンプの高さ(ワールド単位)。")]
        private float _jumpHeight = DefaultJumpHeight;
        [SerializeField] private float _jumpRiseDuration = DefaultJumpRiseDuration;
        [SerializeField] private float _jumpFallDuration = DefaultJumpFallDuration;
        [SerializeField] private float _appearDuration = DefaultAppearDuration;
        [SerializeField] private float _disappearDuration = DefaultDisappearDuration;

        private PlayerColorApplier _colorApplier;
        private Vector3 _baseScale;
        private float _baseLocalY;
        private Tween _visibilityTween;
        private Sequence _jumpSequence;
        private bool _isConnected;
        private bool _hasReceivedState;
        private bool _isJumping;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _colorApplier = GetComponent<PlayerColorApplier>();

            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_animator != null) _animator.applyRootMotion = false;

            _baseScale = transform.localScale;
            _baseLocalY = transform.localPosition.y;
            transform.localScale = _baseScale * HiddenScale;
        }

        private void Start()
        {
            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            int playerIndex = _colorApplier.PlayerIndex;
            if (playerIndex < 0 || playerIndex >= repository.PlayerAgents.Count)
            {
                Debug.LogError($"[PlayerAvatar] '{name}': プレイヤー番号 {playerIndex} が範囲外です。", this);
                return;
            }

            PlayerAgent playerAgent = repository.PlayerAgents[playerIndex];

            playerAgent.ConnectionState
                .Subscribe(OnConnectionStateChanged)
                .AddTo(this);

            playerAgent.ButtonRight
                .Skip(1)
                .Where(isPressed => isPressed)
                .Subscribe(_ => Jump())
                .AddTo(this);
        }

        /// <summary>
        /// 接続状態に合わせて出現/消滅する。購読直後の最初の値は、演出なしで即座に反映する
        /// (前のセッションから接続が残っている場合や、切断済みの状態でシーンが始まった場合に、いきなりポップしないため)。
        /// </summary>
        private void OnConnectionStateChanged(PlayerConnectionState state)
        {
            bool isConnected = state == PlayerConnectionState.Connected;
            bool shouldAnimate = _hasReceivedState;

            if (shouldAnimate && isConnected == _isConnected) return;

            _hasReceivedState = true;
            _isConnected = isConnected;

            CancelJump();
            _visibilityTween?.Kill();

            Vector3 targetScale = _baseScale * (isConnected ? 1f : HiddenScale);
            if (!shouldAnimate)
            {
                transform.localScale = targetScale;
                return;
            }

            _visibilityTween = isConnected
                ? transform.DOScale(targetScale, _appearDuration).SetEase(Ease.OutBack).SetLink(gameObject)
                : transform.DOScale(targetScale, _disappearDuration).SetEase(Ease.InBack).SetLink(gameObject);
        }

        /// <summary>
        /// ジャンプの高さを変える。UIの上に置くときは、親のUI座標(ピクセル)で動くので、ピクセルに合わせた値(例: 50)を渡す
        /// (既定の0.6では、ほぼ動かない)。コードからPrefabを生成する場合は、生成した直後に呼ぶ。
        /// </summary>
        public void SetJumpHeight(float jumpHeight)
        {
            _jumpHeight = jumpHeight;
        }

        /// <summary>
        /// その場でジャンプする。接続中で、ジャンプ中でも出現/消滅の演出中でもないときだけ動く。
        /// 右ボタンの操作のほか、FinalResultの優勝者が喜ぶ動きなど、コードからも呼べる。
        /// </summary>
        public void Jump()
        {
            if (!_isConnected || _isJumping) return;
            if (_visibilityTween != null && _visibilityTween.IsActive()) return;

            _isJumping = true;
            SetAnimatorGrounded(false);
            if (_animator != null) _animator.SetTrigger(JumpParam);

            _jumpSequence = DOTween.Sequence().SetLink(gameObject);
            _jumpSequence.Append(transform.DOLocalMoveY(_baseLocalY + _jumpHeight, _jumpRiseDuration).SetEase(Ease.OutQuad));
            _jumpSequence.Append(transform.DOLocalMoveY(_baseLocalY, _jumpFallDuration).SetEase(Ease.InQuad));
            _jumpSequence.AppendCallback(OnLanded);
            _jumpSequence.Append(transform.DOPunchScale(
                new Vector3(LandingSquashAmount, -LandingSquashAmount, LandingSquashAmount),
                LandingSquashDuration,
                LandingSquashVibrato,
                LandingSquashElasticity));
            _jumpSequence.OnComplete(() => _isJumping = false);
        }

        private void OnLanded()
        {
            SetAnimatorGrounded(true);
        }

        /// <summary>ジャンプの途中で消滅などが起きたときに、位置・大きさ・Animatorを元へ戻して打ち切る。</summary>
        private void CancelJump()
        {
            if (!_isJumping) return;

            _jumpSequence?.Kill();
            _jumpSequence = null;
            _isJumping = false;

            Vector3 position = transform.localPosition;
            position.y = _baseLocalY;
            transform.localPosition = position;
            transform.localScale = _baseScale;
            SetAnimatorGrounded(true);
        }

        private void SetAnimatorGrounded(bool isGrounded)
        {
            if (_animator == null) return;

            _animator.SetFloat(SpeedParam, NoSpeed);
            _animator.SetBool(GroundedParam, isGrounded);
        }
    }
}
