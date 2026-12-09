using UnityEngine;

using Party.AppCore;

namespace Party.Template3D
{
    /// <summary>
    /// スティックで自由移動、右ボタン(<see cref="PlayerAgent.ButtonRight"/>)でジャンプする最小構成の3Dプレイヤーキャラクター。
    /// シーンに参加人数分(最大4体)あらかじめ配置し、同じオブジェクトの <see cref="PlayerColorApplier"/> の
    /// プレイヤー番号で対応する <see cref="PlayerAgent"/> と紐付ける(番号の設定場所を色分けと1か所にそろえるため)。
    /// ジャンプは <c>_canJump</c> で有効/無効を切り替えられる。Root Motionは使わず、移動は全てこのスクリプトが
    /// <see cref="CharacterController"/> 経由で駆動する。<see cref="Animator"/> は見た目の再生だけを担当する。
    /// 入力受付は <see cref="EnableInput"/> を呼ぶまで無効(カウントダウン中に動けてしまうのを防ぐため)。
    /// 入力は <c>Update</c> の中で <see cref="PlayerAgent"/> から毎フレーム読む(R3の購読は使わない)。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerColorApplier))]
    public sealed class Template3DCharacterController : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultMoveSpeed = 5f;
        private const float DefaultJumpSpeed = 6f;
        private const float DefaultGravity = -20f;
        private const float GroundedVerticalVelocity = -2f;
        private const float RotationThresholdSqr = 0.0001f;

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int GroundedParam = Animator.StringToHash("Grounded");
        private static readonly int JumpParam = Animator.StringToHash("Jump");

        [SerializeField] private float _moveSpeed = DefaultMoveSpeed;
        [SerializeField, Tooltip("OFFにすると、右ボタンを押してもジャンプしない。")]
        private bool _canJump = true;
        [SerializeField] private float _jumpSpeed = DefaultJumpSpeed;
        [SerializeField] private float _gravity = DefaultGravity;
        [SerializeField] private Animator _animator;

        private CharacterController _characterController;
        private PlayerColorApplier _colorApplier;
        private PlayerAgent _playerAgent;
        private float _verticalVelocity;
        private bool _jumpRequested;
        private bool _inputEnabled;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _colorApplier = GetComponent<PlayerColorApplier>();

            if (_animator != null) _animator.applyRootMotion = false;
        }

        private void Start()
        {
            if (_colorApplier == null)
            {
                Debug.LogError(
                    $"[Template3DCharacterController] '{name}' に PlayerColorApplier が付いていません。プレイヤー番号を読めないため、操作を受け付けません。" +
                    "色分け付きのキャラクターPrefab(PlayerCharacterBase のVariant)を使ってください。", this);
                enabled = false;
                return;
            }

            _playerAgent = PlayerAgentRepository.Instance.PlayerAgents[_colorApplier.PlayerIndex];
        }

        private void Update()
        {
            // 入力はここで毎フレーム読む。スティックは今の値、ボタンは「押したフレームだけ true」で受け取る。
            Vector2 moveInput = _inputEnabled ? _playerAgent.Stick.CurrentValue : Vector2.zero;
            if (_playerAgent.WasPressedThisFrame(ControllerInput.ButtonRight))
            {
                TryJump();
            }

            Vector3 moveDirection = new(moveInput.x, 0f, moveInput.y);

            if (_jumpRequested)
            {
                _verticalVelocity = _jumpSpeed;
                _jumpRequested = false;
            }
            else if (_characterController.isGrounded)
            {
                _verticalVelocity = GroundedVerticalVelocity;
            }
            else
            {
                _verticalVelocity += _gravity * Time.deltaTime;
            }

            Vector3 velocity = moveDirection * _moveSpeed + Vector3.up * _verticalVelocity;
            _characterController.Move(velocity * Time.deltaTime);

            if (moveDirection.sqrMagnitude > RotationThresholdSqr)
            {
                transform.rotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            }

            UpdateAnimator(moveDirection.magnitude);
        }

        /// <summary>カウントダウン終了の合図で、移動・ジャンプの入力受付を開始する。</summary>
        public void EnableInput()
        {
            _inputEnabled = true;
        }

        /// <summary>決着の合図で、移動・ジャンプの入力受付を止める(「FINISH!」演出中に動けてしまうのを防ぐ)。</summary>
        public void DisableInput()
        {
            _inputEnabled = false;
        }

        private void TryJump()
        {
            if (!_canJump || !_inputEnabled || !_characterController.isGrounded) return;

            _jumpRequested = true;
            if (_animator != null) _animator.SetTrigger(JumpParam);
        }

        private void UpdateAnimator(float speed)
        {
            if (_animator == null) return;

            _animator.SetFloat(SpeedParam, speed);
            _animator.SetBool(GroundedParam, _characterController.isGrounded);
        }
    }
}
