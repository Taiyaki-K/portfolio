using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;

using DG.Tweening;

namespace Party.AppCore
{
    /// <summary>
    /// UIに「動き」と「音」の手応えを付ける汎用コンポーネント。ボタンやロゴ、ラベルなど、どのUIにも付けられる。
    /// きっかけ(<see cref="UiFeedbackTrigger"/>)ごとに、Inspectorのドロップダウンで演出(<see cref="IUiFeedbackEffect"/>)を
    /// 選んで並べる。同じきっかけに登録した演出は同時に再生される(遅延でずらせる)。SEも演出の1種類として並べられる。
    /// 演出はスクリプトから <see cref="Play"/> でも呼べるので、コントローラー操作のメニューなど、
    /// EventSystemを介さない入力からも同じ演出を再生できる。
    /// <list type="bullet">
    /// <item><description>Appear: 有効になった瞬間に再生(登場演出)。</description></item>
    /// <item><description>Idle: 何もされていない間、ループし続ける(ゆらゆら、呼吸)。ループする演出はここだけに登録する。</description></item>
    /// <item><description>Select / Deselect: 選択された/外れた瞬間。Selectの間は Idle を止める。</description></item>
    /// <item><description>Submit: 決定された瞬間。</description></item>
    /// </list>
    /// 演出は、このコンポーネントが有効になった時点のスケール・回転・色を基準にする。
    /// レイアウトグループの配下で使う場合は、位置ではなくスケール・回転・色の演出だけを使うこと。
    /// </summary>
    public sealed class UiFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField, Tooltip("演出をかける対象。未設定ならこのオブジェクト自身。ボタンに付けて、中の見た目だけを動かしたいときに指定する。")]
        private Transform _target;
        [SerializeField, Tooltip("マウスが乗った/外れた/クリックされたときに、Select/Deselect/Submit を再生する。コントローラーで選ぶメニューでは、選択中の項目と競合するのでOFFにする。")]
        private bool _reactToPointer = true;

        [Header("演出(きっかけごとに、ドロップダウンで選んで並べる)")]
        [SerializeReference] private List<IUiFeedbackEffect> _appearEffects = new();
        [SerializeReference, Tooltip("ループする演出はここだけに登録する。")]
        private List<IUiFeedbackEffect> _idleEffects = new();
        [SerializeReference] private List<IUiFeedbackEffect> _selectEffects = new();
        [SerializeReference, Tooltip("空でもよい。選択中に大きさを変えている場合は、倍率1のScaleToで元へ戻す演出を登録する。")]
        private List<IUiFeedbackEffect> _deselectEffects = new();
        [SerializeReference] private List<IUiFeedbackEffect> _submitEffects = new();

        private readonly List<Tween> _idleTweens = new();
        private UiFeedbackTarget _feedbackTarget;
        private Sequence _burstSequence;
        private bool _isSelected;
        private bool _isAppearing;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>現在 Select 状態(選択中)かどうか。</summary>
        public bool IsSelected => _isSelected;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            Transform targetTransform = _target != null ? _target : transform;
            _feedbackTarget = new UiFeedbackTarget(targetTransform);
        }

        private void OnEnable()
        {
            _isSelected = false;
            Play(UiFeedbackTrigger.Appear);
        }

        private void OnDisable()
        {
            KillAll();
            _isSelected = false;
            _feedbackTarget?.ResetToBase();
        }

        /// <summary>
        /// 指定したきっかけの演出を再生する。すでに Select 中の Select、Select 中でないときの Deselect は無視される
        /// (マウスとコントローラーの両方から呼ばれても二重に再生しないため)。
        /// 登場演出(Appear)の再生中に Select / Deselect が呼ばれた場合は、登場演出を止めず、選択状態だけを記録する
        /// (Selectだった場合、登場演出が終わってから Select の演出を再生する)。
        /// 無効なオブジェクトに対しては何もしない。
        /// </summary>
        public void Play(UiFeedbackTrigger trigger)
        {
            if (!isActiveAndEnabled || _feedbackTarget == null) return;

            switch (trigger)
            {
                case UiFeedbackTrigger.Appear:
                    StartBurst(_appearEffects, true, OnAppearCompleted);
                    _isAppearing = _burstSequence != null;
                    break;

                case UiFeedbackTrigger.Select:
                    if (_isSelected) return;
                    _isSelected = true;
                    if (_isAppearing) return;
                    StartBurst(_selectEffects, true, null);
                    break;

                case UiFeedbackTrigger.Deselect:
                    if (!_isSelected) return;
                    _isSelected = false;
                    if (_isAppearing) return;
                    StartBurst(_deselectEffects, false, ResumeIdle);
                    break;

                case UiFeedbackTrigger.Submit:
                    // Select中は、Selectの見た目(拡大など)を保ったまま、その上に決定演出を重ねる。
                    StartBurst(_submitEffects, !_isSelected, ResumeIdle);
                    break;
            }
        }

        /// <summary>
        /// マウスの乗った/外れた/クリックへの反応を切り替える(Inspectorの <c>_reactToPointer</c> と同じ)。
        /// コントローラー操作のメニューが、自分で選択状態を管理するために切るときに使う。
        /// </summary>
        public void SetReactToPointer(bool isEnabled)
        {
            _reactToPointer = isEnabled;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_reactToPointer) Play(UiFeedbackTrigger.Select);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_reactToPointer) Play(UiFeedbackTrigger.Deselect);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_reactToPointer) Play(UiFeedbackTrigger.Submit);
        }

        /// <summary>
        /// 実行中の演出を止めて、<paramref name="effects"/> を同時に再生する。再生が終わったら <paramref name="onComplete"/> を呼ぶ
        /// (演出が1つも無い場合は即座に呼ぶ)。<paramref name="resetToBase"/> は、再生前に初期状態へ戻すかどうか。
        /// </summary>
        private void StartBurst(List<IUiFeedbackEffect> effects, bool resetToBase, Action onComplete)
        {
            KillAll();
            if (resetToBase) _feedbackTarget.ResetToBase();

            Sequence sequence = BuildSequence(effects);
            if (sequence == null)
            {
                onComplete?.Invoke();
                return;
            }

            _burstSequence = sequence.OnComplete(() =>
            {
                _burstSequence = null;
                onComplete?.Invoke();
            });
        }

        private Sequence BuildSequence(List<IUiFeedbackEffect> effects)
        {
            Sequence sequence = null;

            foreach (IUiFeedbackEffect effect in effects)
            {
                if (effect == null) continue;

                Tween tween = effect.Create(_feedbackTarget);
                if (tween == null) continue;

                if (tween.Loops() < 0)
                {
                    Debug.LogWarning($"[UiFeedback] '{name}': ループする演出({effect.GetType().Name})は Idle にだけ登録できます。無視します。", this);
                    tween.Kill();
                    continue;
                }

                sequence ??= DOTween.Sequence().SetLink(gameObject);
                sequence.Join(tween);
            }

            return sequence;
        }

        /// <summary>
        /// 登場演出が終わったとき。登場中に選択されていた場合はSelectの演出を、そうでなければIdle演出を始める。
        /// </summary>
        private void OnAppearCompleted()
        {
            _isAppearing = false;

            if (_isSelected)
            {
                StartBurst(_selectEffects, false, null);
                return;
            }

            ResumeIdle();
        }

        /// <summary>
        /// 初期状態へ戻してから、Idle演出を開始する。Select中は開始しない(選択中の見た目を優先するため)。
        /// </summary>
        private void ResumeIdle()
        {
            KillAll();
            if (_isSelected) return;

            _feedbackTarget.ResetToBase();

            foreach (IUiFeedbackEffect effect in _idleEffects)
            {
                if (effect == null) continue;

                Tween tween = effect.Create(_feedbackTarget);
                if (tween == null) continue;

                _idleTweens.Add(tween.SetLink(gameObject));
            }
        }

        private void KillAll()
        {
            _burstSequence?.Kill();
            _burstSequence = null;
            _isAppearing = false;

            foreach (Tween tween in _idleTweens)
            {
                tween.Kill();
            }

            _idleTweens.Clear();
        }
    }
}
