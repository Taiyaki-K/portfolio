using System;
using System.Threading;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using Cysharp.Threading.Tasks;
using DG.Tweening;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 人数選択画面。Inspectorで設定した(ボタン, 人数)の組を並べ、どのコントローラーからでも操作できる。
    /// スティックの左右で選択を移し、右ボタンで決定、下ボタンでタイトルへ戻る(マウスでのクリックによる決定にも対応)。
    /// この時点ではどのコントローラーも <see cref="PlayerAgent"/> に割り当てられていないため、
    /// <see cref="PlayerAgent"/> ではなく、全デバイスを受け付ける専用の入力(<see cref="PartyGameActions"/>)を
    /// パネルが有効な間だけ持って読む。
    /// 各ボタンとその子孫に <see cref="UiFeedback"/> が付いていれば、選択の移動・決定に合わせて、すべてに
    /// Select / Deselect / Submit の演出を再生する(カード本体の拡大、中の数字の色など、部品ごとに演出を付けられる。
    /// マウスの乗った/外れたへの反応は、選択状態と競合するため自動でOFFにする)。
    /// カーソル(<c>_cursor</c>、任意)を指定すると、選択に合わせて選択中のカードの上へ跳ねるように滑る。
    /// 決定したら決定演出を見せる短い待ちを置いてから遷移する(待ち中の入力は無視する)。
    /// </summary>
    public sealed class PlayerCountSelectPanel : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        [Serializable]
        private struct PlayerCountOption
        {
            [SerializeField] private Button _button;
            [SerializeField] private int _playerCount;

            public Button Button => _button;
            public int PlayerCount => _playerCount;
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultConfirmDelaySeconds = 0.35f;
        private const float DefaultCursorOffsetY = 260f;
        private const float DefaultCursorMoveDuration = 0.25f;
        private const float NavigateThreshold = 0.6f;
        private const float NeutralThreshold = 0.3f;
        private const int InitialSelectedIndex = 0;
        private const int StepLeft = -1;
        private const int StepRight = 1;

        [SerializeField] private LobbyFlowController _flowController;
        [SerializeField] private PlayerCountOption[] _options;
        [SerializeField, Tooltip("決定してから次の画面へ遷移するまでの待ち時間(秒)。決定演出を見せる時間。")]
        private float _confirmDelaySeconds = DefaultConfirmDelaySeconds;
        [SerializeField, Tooltip("選択中のカードの上に出るカーソル。選択に合わせて滑る。任意。")]
        private RectTransform _cursor;
        [SerializeField, Tooltip("カーソルを置く位置。選択中のカードの中心からのずれ(Canvas上の座標。カードの大きさや傾きには影響されない)。")]
        private Vector2 _cursorOffset = new(0f, DefaultCursorOffsetY);
        [SerializeField] private float _cursorMoveDuration = DefaultCursorMoveDuration;

        private UiFeedback[][] _optionFeedbacks;
        private Tween _cursorTween;
        private DisposableBag _inputBag = new();
        private int _selectedIndex;
        private bool _isStickNeutral;
        private bool _isConfirming;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _optionFeedbacks = new UiFeedback[_options.Length][];

            for (int i = 0; i < _options.Length; i++)
            {
                int capturedIndex = i;
                Button button = _options[i].Button;
                button.onClick.AddListener(() => OnOptionClicked(capturedIndex));

                UiFeedback[] feedbacks = button.GetComponentsInChildren<UiFeedback>(true);
                foreach (UiFeedback feedback in feedbacks)
                {
                    feedback.SetReactToPointer(false);
                }

                _optionFeedbacks[i] = feedbacks;
            }
        }

        private void OnEnable()
        {
            _selectedIndex = FindInitialSelectedIndex();
            _isStickNeutral = true;
            _isConfirming = false;

            PartyGameActions actions = new();
            actions.Enable();

            actions.Player.Stick.PerformedAsObservable()
                .Subscribe(OnStickChanged)
                .AddTo(ref _inputBag);
            actions.Player.Stick.CanceledAsObservable()
                .Subscribe(OnStickChanged)
                .AddTo(ref _inputBag);
            actions.Player.ButtonRight.StartedAsObservable()
                .Subscribe(_ => OnConfirmPressed())
                .AddTo(ref _inputBag);
            actions.Player.ButtonDown.StartedAsObservable()
                .Subscribe(_ => OnBackPressed())
                .AddTo(ref _inputBag);

            actions.DisableAndDispose().AddTo(ref _inputBag);

            InitializeSelectionAsync(destroyCancellationToken).Forget();
        }

        /// <summary>
        /// 最初に選択しておく項目を返す。前回選んだ人数(接続画面から戻ってきたとき)があれば、その項目。なければ先頭。
        /// </summary>
        private int FindInitialSelectedIndex()
        {
            // シーン開始直後は、LobbyFlowControllerの初期化前に呼ばれうるため、無ければ先頭にする。
            if (_flowController == null || _flowController.RequiredPlayerCount == null) return InitialSelectedIndex;

            int lastChosenPlayerCount = _flowController.RequiredPlayerCount.CurrentValue;
            for (int i = 0; i < _options.Length; i++)
            {
                if (_options[i].PlayerCount == lastChosenPlayerCount) return i;
            }

            return InitialSelectedIndex;
        }

        private void OnDisable()
        {
            _inputBag.Dispose();
            _inputBag = new DisposableBag();

            _cursorTween?.Kill();
            _cursorTween = null;
        }

        /// <summary>
        /// 最初の選択項目に Select 演出を付け、カーソルをその上へ置く。子のUiFeedbackの有効化や、カードのレイアウト計算は
        /// このパネルの有効化より後になるため、1フレーム待ってから行う。
        /// </summary>
        private async UniTaskVoid InitializeSelectionAsync(CancellationToken ct = default)
        {
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            await UniTask.NextFrame(linkedCts.Token);
            PlayFeedback(_selectedIndex, UiFeedbackTrigger.Select);
            MoveCursor(_selectedIndex, false);
        }

        /// <summary>
        /// スティックの左右入力から、選択を1つずつ移す。傾けっぱなしで連続して動かないよう、
        /// 一度スティックが中立に戻るまで次の移動は受け付けない。
        /// </summary>
        private void OnStickChanged(InputAction.CallbackContext context)
        {
            float horizontal = context.ReadValue<Vector2>().x;

            if (Mathf.Abs(horizontal) < NeutralThreshold)
            {
                _isStickNeutral = true;
                return;
            }

            if (!_isStickNeutral || Mathf.Abs(horizontal) < NavigateThreshold) return;

            _isStickNeutral = false;
            MoveSelection(horizontal > 0f ? StepRight : StepLeft);
        }

        private void MoveSelection(int step)
        {
            SelectOption(Mathf.Clamp(_selectedIndex + step, 0, _options.Length - 1));
        }

        private void SelectOption(int newIndex)
        {
            if (_isConfirming || newIndex == _selectedIndex) return;

            PlayFeedback(_selectedIndex, UiFeedbackTrigger.Deselect);
            _selectedIndex = newIndex;
            PlayFeedback(_selectedIndex, UiFeedbackTrigger.Select);
            MoveCursor(_selectedIndex, true);
        }

        private void OnOptionClicked(int optionIndex)
        {
            SelectOption(optionIndex);
            OnConfirmPressed();
        }

        private void OnConfirmPressed()
        {
            ConfirmAsync(_selectedIndex, destroyCancellationToken).Forget();
        }

        private void OnBackPressed()
        {
            if (_isConfirming) return;

            _flowController.GoToTitle();
        }

        private async UniTaskVoid ConfirmAsync(int optionIndex, CancellationToken ct = default)
        {
            if (_isConfirming) return;

            _isConfirming = true;
            using CancellationTokenSource linkedCts = destroyCancellationToken.CreateLinked(ct);

            PlayFeedback(optionIndex, UiFeedbackTrigger.Submit);
            await UniTask.Delay(TimeSpan.FromSeconds(_confirmDelaySeconds), cancellationToken: linkedCts.Token);

            _flowController.GoToControllerConnect(_options[optionIndex].PlayerCount);
        }

        /// <summary>
        /// 選択項目のカードとその子孫のUiFeedbackすべてに、演出を再生する。
        /// </summary>
        private void PlayFeedback(int optionIndex, UiFeedbackTrigger trigger)
        {
            foreach (UiFeedback feedback in _optionFeedbacks[optionIndex])
            {
                feedback.Play(trigger);
            }
        }

        /// <summary>
        /// カーソルを、選択項目のカードの上(<c>_cursorOffset</c> だけずれた位置)へ動かす。
        /// <paramref name="animate"/> がfalseなら、その場所へ即座に置く(画面の表示直後の初期配置用)。
        /// </summary>
        private void MoveCursor(int optionIndex, bool animate)
        {
            if (_cursor == null) return;

            // ずれは、カード自身ではなく、カードの親(レイアウトの行)の座標系で足す。カード自身の大きさや傾きは、
            // 登場演出や選択演出で常に変化する(登場直後は大きさがほぼ0)ため、それに左右されない位置にするため。
            Transform card = _options[optionIndex].Button.transform;
            Vector3 destination = card.position + card.parent.TransformVector(_cursorOffset);
            _cursorTween?.Kill();

            if (!animate)
            {
                _cursor.position = destination;
                return;
            }

            _cursorTween = _cursor.DOMove(destination, _cursorMoveDuration)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);
        }
    }
}
