using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="IUiFeedbackEffect"/> の実装の共通土台。「開始までの遅延」の設定と適用を引き受ける。
    /// 継承側は <see cref="CreateTween"/> でTweenを作るだけでよい。
    /// </summary>
    public abstract class UiFeedbackEffectBase : IUiFeedbackEffect
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("演出を始めるまでの待ち時間(秒)。複数の演出をずらして重ねたいときに使う。")]
        private float _delay;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public Tween Create(UiFeedbackTarget target)
        {
            Tween tween = CreateTween(target);
            if (tween != null && _delay > 0f)
            {
                tween.SetDelay(_delay);
            }

            return tween;
        }

        /// <summary>
        /// 演出のTweenを作って返す(<see cref="IUiFeedbackEffect.Create"/> と同じ契約)。遅延は呼び出し側で付与される。
        /// </summary>
        protected abstract Tween CreateTween(UiFeedbackTarget target);

        /// <summary>
        /// ループ演出の開始位置をランダムにずらす。同じ演出を付けた複数のUIが、揃って動いて不自然に見えるのを防ぐ。
        /// </summary>
        protected static void RandomizeLoopPhase(Tween loopTween, float loopDuration)
        {
            loopTween.Goto(UnityEngine.Random.Range(0f, loopDuration), true);
        }
    }
}
