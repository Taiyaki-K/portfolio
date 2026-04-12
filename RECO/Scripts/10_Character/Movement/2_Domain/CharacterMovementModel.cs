using UnityEngine;

using R3;

namespace RECO.Character
{
    public class CharacterMovementModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ICharacterMovementSettings _settings;
        private readonly ReactiveProperty<bool> _isMoving;
        private readonly ReactiveProperty<Vector2> _facingDirection;
        private readonly ReactiveProperty<Vector2> _movementVelocity;
        private readonly Subject<Vector2> _onWarp;

        private Vector2 _lastRawInput = Vector2.zero;
        private bool _preferX = false;

        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<bool> IsMoving => _isMoving;
        public ReadOnlyReactiveProperty<Vector2> FacingDirection => _facingDirection;
        public ReadOnlyReactiveProperty<Vector2> MovementVelocity => _movementVelocity;
        public Observable<Vector2> OnWarp => _onWarp;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public CharacterMovementModel(ICharacterMovementSettings settings)
        {
            // 設定の代入
            _settings = settings;

            // 初期値の設定
            _isMoving = new ReactiveProperty<bool>(false)
                .AddTo(ref _bag);
            _facingDirection = new ReactiveProperty<Vector2>(_settings.DefaultDirection)
                .AddTo(ref _bag);
            _movementVelocity = new ReactiveProperty<Vector2>(Vector2.zero)
                .AddTo(ref _bag);
            _onWarp = new Subject<Vector2>()
                .AddTo(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// 移動量を計算して自身の座標を更新するメソッド
        /// </summary>
        /// <param name="input">現在の入力ベクトル</param>
        public void Move(Vector2 input)
        {
            // 1. 新しく押された軸を検知して優先権（_preferX）を更新
            // 前フレームで入力がほぼ0だったのに、今フレームで入力が入った軸を「後押し」と判定する
            bool isXJustPressed = (Mathf.Abs(_lastRawInput.x) < 0.1f && Mathf.Abs(input.x) >= 0.1f);
            bool isYJustPressed = (Mathf.Abs(_lastRawInput.y) < 0.1f && Mathf.Abs(input.y) >= 0.1f);

            if (isXJustPressed && !isYJustPressed)
            {
                _preferX = true; // X軸が新しく押されたのでXを優先
            }
            else if (isYJustPressed && !isXJustPressed)
            {
                _preferX = false; // Y軸が新しく押されたのでYを優先
            }
            // ジョイスティック等で斜めに倒した時の対策：明らかな入力値の差があれば大きい方を優先
            else if (Mathf.Abs(Mathf.Abs(input.x) - Mathf.Abs(input.y)) > 0.1f)
            {
                _preferX = Mathf.Abs(input.x) > Mathf.Abs(input.y);
            }

            // 次のフレームの比較のために現在の入力を保存
            _lastRawInput = input;

            // 2. 優先権に従って移動方向（上下左右のいずれか一方向）を決定
            Vector2 direction = Vector2.zero;
            if (input != Vector2.zero)
            {
                // 優先されている軸に入力がある場合、そちらを採用
                if (_preferX && Mathf.Abs(input.x) > 0.1f)
                {
                    direction.x = (input.x > 0) ? 1f : -1f;
                }
                else if (!_preferX && Mathf.Abs(input.y) > 0.1f)
                {
                    direction.y = (input.y > 0) ? 1f : -1f;
                }
                else
                {
                    // 優先されている軸の入力が離された場合は、もう一方の軸を採用（フォールバック）
                    if (Mathf.Abs(input.x) > 0.1f) direction.x = (input.x > 0) ? 1f : -1f;
                    else if (Mathf.Abs(input.y) > 0.1f) direction.y = (input.y > 0) ? 1f : -1f;
                }
            }

            _movementVelocity.Value = direction * _settings.MoveSpeed;

            // アニメーションのための状態更新
            bool isMovingNow = (direction != Vector2.zero);
            _isMoving.Value = isMovingNow;
            if (isMovingNow)
            {
                // 「動いている時だけ」向きを更新する（止まった後も最後の向きが保持される）
                _facingDirection.Value = direction;
            }
        }

        public void Warp(Vector2 position, Vector2 direction)
        {
            _movementVelocity.Value = Vector2.zero;
            _onWarp.OnNext(position);

            if (direction != Vector2.zero)
            {
                _facingDirection.Value = direction;
            }
            else
            {
                Debug.LogWarning($"ワープ時に向きが指定されていません");
                // 方向が与えられなかった場合はSettingsに設定していたDefaultを使用
                _facingDirection.Value = _settings.DefaultDirection;
            }
        }

        public void SetFacingDirection(Vector2 direction)
        {
            if (direction != Vector2.zero)
            {
                _facingDirection.Value = direction;
            }
            else
            {
                Debug.LogWarning($"SetFacingDirectionで向きが指定されていません");
                // 方向が与えられなかった場合はSettingsに設定していたDefaultを使用
                _facingDirection.Value = _settings.DefaultDirection;
            }
        }
    }
}
