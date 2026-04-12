using System.Threading;

using UnityEngine;

using Cysharp.Threading.Tasks;
using R3;

namespace RECO.Character
{
    public class CharacterActingModel : System.IDisposable
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private readonly ICharacterActingExecutor _executor;
        private readonly ReactiveProperty<bool> _isActing;
        private readonly CancellationTokenSource _disposeCts;
        private DisposableBag _bag = new();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public ReadOnlyReactiveProperty<bool> IsActing => _isActing; // 演技中かどうかを表すプロパティ

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public CharacterActingModel(ICharacterActingExecutor executor)
        {
            // 代入
            _executor = executor;

            // 初期化
            _isActing = new ReactiveProperty<bool>(false)
                .AddTo(ref _bag);
            _disposeCts = new CancellationTokenSource()
                .AddToWithCancel(ref _bag);
        }

        void System.IDisposable.Dispose() => _bag.Dispose();

        /// <summary>
        /// FacadeからよばれるAnimatorのAnimation再生関数
        /// </summary>
        /// <param name="stateName"></param>
        public async UniTask PlayAsync(string stateName, CancellationToken ct = default)
        {
            if(_isActing.Value)
            {
                Debug.LogWarning("すでに演技中です。新しい演技を開始できません。");
                return;
            }

            // Model自身のDisposeトークンと、渡されたトークンを結合する
            using var linkedCts = _disposeCts.CreateLinked(ct);
            _isActing.Value = true;

            try
            {
                await _executor.PlayAnimationAsync(stateName, linkedCts.Token);
            }
            finally
            {
                // 完了またはキャンセル時にステートを戻す
                _isActing.Value = false;
            }
        }
    }
}
