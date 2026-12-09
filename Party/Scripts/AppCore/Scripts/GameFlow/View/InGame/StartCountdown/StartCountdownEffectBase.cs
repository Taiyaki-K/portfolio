using System;

using UnityEngine;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// <see cref="IStartCountdownEffect"/> の共通土台。見た目を担当する <typeparamref name="TView"/> を、
    /// 見た目の親の配下から自動で探して保持する(Inspectorでの参照の付け直しをメンバーにさせないため)。
    /// 派生クラスは <see cref="OnBind"/> で初期状態を作り、<see cref="BuildSequence"/> で演出を組み立てる。
    /// </summary>
    [Serializable]
    public abstract class StartCountdownEffectBase<TView> : IStartCountdownEffect where TView : Component
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private TView _view;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>見た目の参照を持つ View。<see cref="Bind"/> が成功した後にのみ有効。</summary>
        protected TView View => _view;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        public void Bind(GameObject visualRoot)
        {
            _view = visualRoot.GetComponentInChildren<TView>(true);
            if (_view == null)
            {
                Debug.LogError(
                    $"[{GetType().Name}] '{visualRoot.name}' の配下に {typeof(TView).Name} が見つかりません。HUDプレハブに配置してください。");
                return;
            }

            _view.gameObject.SetActive(true);
            OnBind();
        }

        public Sequence Play(int remaining)
        {
            return _view == null ? DOTween.Sequence() : BuildSequence(remaining);
        }

        /// <summary>View が見つかった直後に呼ばれる。演出開始前の初期状態(隠す・閉じるなど)を作る。</summary>
        protected abstract void OnBind();

        /// <summary>残り秒数に対応する演出を組み立てる。<c>0</c> は START。</summary>
        protected abstract Sequence BuildSequence(int remaining);
    }
}
