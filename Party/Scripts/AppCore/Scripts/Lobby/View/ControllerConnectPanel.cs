using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// コントローラー接続画面。必要人数分のPlayerSlotのみを表示し、
    /// 全員の接続が完了すると、接続済みのいずれかのプレイヤーが左ボタン(<see cref="PlayerAgent.ButtonLeft"/>。
    /// ProコンではYボタン、右Joy-ConではBボタン、左Joy-Conでは十字キー上にあたる)を押すことでゲームを開始できるようにする。
    /// 右ボタンは<see cref="PlayerAvatar"/>のジャンプに使っているため、開始を左ボタンに分けることで、
    /// 全員そろった瞬間にジャンプ中の誰かが意図せずゲームを開始させてしまう事故を避けられる。
    /// <c>_startGameButton</c>(マウスでのクリック用、任意)と<c>_startPromptRoot</c>(「START」の案内、任意)は、
    /// どちらも<see cref="PlayerJoinBackground"/>の「GAME START!」表示と役割が重なるため、
    /// 展示でコントローラーのみを使うなら両方とも未設定のままでよい(実際の開始判定・操作の受付はこのクラスが引き続き担う)。
    /// マウスでのテストプレイ用に開始ボタンを置きたい場合だけ<c>_startGameButton</c>を割り当てる。
    /// コントローラーの参加/離脱(上ボタンでの解除)は <see cref="ControllerAssignmentService"/> が担当する。
    /// 接続済みのいずれかのプレイヤーが下ボタン(<see cref="PlayerAgent.ButtonDown"/>)を<c>_backHoldSeconds</c>秒間押し続けると、
    /// 人数選択画面へ戻る。短く押しただけでは戻らない(誤操作を防ぐため)。
    /// 長押しの進み具合は、常に表示しておくゲージ(<c>_backHoldGauge</c>)が塗りつぶされていくことで見せる(離すと、なめらかに空へ戻る)。
    /// 押し始め・離した瞬間には、ゲージ全体の <see cref="UiFeedback"/>(<c>_backHoldFeedback</c>)の Select / Deselect を再生する。
    /// 見た目の一式は、メニュー「GameObject &gt; UI &gt; Party &gt; Back Hold Gauge」で作れる。
    /// </summary>
    public sealed class ControllerConnectPanel : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float DefaultStartInputGraceSeconds = 0.4f;
        private const float DefaultBackHoldSeconds = 1f;
        private const float BackHoldDrainSpeed = 3f;

        [SerializeField] private LobbyFlowController _flowController;
        [SerializeField] private PlayerSlot[] _playerSlots;
        [SerializeField, Tooltip("マウスでのクリックでもゲームを開始できるようにするボタン。任意(未設定ならクリックでの開始は無効)。")]
        private Button _startGameButton;
        [SerializeField, Tooltip("全員の接続が完了したときだけ表示する「START」の案内。任意(未設定なら何も表示しない)。ゲーム開始ボタン自身を指定してもよい。")]
        private GameObject _startPromptRoot;
        [SerializeField, Tooltip("全員がそろってから、左ボタンでのゲーム開始を受け付け始めるまでの猶予(秒)。最後の1人が参加するために押したボタンが、そのまま開始として扱われるのを防ぐ。")]
        private float _startInputGraceSeconds = DefaultStartInputGraceSeconds;
        [SerializeField, Tooltip("下ボタンを押し続けて、人数選択画面へ戻るまでの時間(秒)。短く押しただけでは戻らない。")]
        private float _backHoldSeconds = DefaultBackHoldSeconds;
        [SerializeField, Tooltip("長押しの進み具合を見せるゲージ(塗りの部分)。Image Type を Filled、Fill Method を Radial 360 にする。任意。")]
        private Image _backHoldGauge;
        [SerializeField, Tooltip("長押しを始めた瞬間に Select、離した瞬間に Deselect の演出を再生するUiFeedback(ゲージ全体に付ける)。任意。")]
        private UiFeedback _backHoldFeedback;

        private float _startAcceptableTime;
        private float _backHeldSeconds;
        private bool _wasAllConnected;
        private bool _isLeaving;
        private bool _isHoldingBack;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnEnable()
        {
            // 人数選択画面から来た(または戻ってきた)直後の押下が、開始や長押しの判定に混ざらないようにする。
            _startAcceptableTime = Time.unscaledTime + _startInputGraceSeconds;
            _wasAllConnected = false;
            _isLeaving = false;
            _isHoldingBack = false;
            ResetBackHold();
        }

        private void OnDisable()
        {
            ResetBackHold();
        }

        private void Start()
        {
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            for (int i = 0; i < playerAgents.Count; i++)
            {
                int playerIndex = i;

                playerAgents[i].ConnectionState
                    .Subscribe(_ => RefreshStartAvailability())
                    .AddTo(this);

                playerAgents[i].ButtonLeft
                    .Skip(1)
                    .Where(isPressed => isPressed)
                    .Subscribe(_ => OnPlayerPressedStartButton(playerIndex))
                    .AddTo(this);
            }

            _flowController.RequiredPlayerCount
                .Subscribe(OnRequiredPlayerCountChanged)
                .AddTo(this);

            if (_startGameButton != null)
            {
                _startGameButton.onClick.AddListener(_flowController.StartGame);
            }
        }

        private void Update()
        {
            // ゲームの開始を受け付けたあとは、幕が閉じる間に長押しが満ちて人数選択へ戻らないよう、何もしない。
            if (_isLeaving || _flowController.IsStarting) return;

            bool isHolding = IsAnyConnectedPlayerHoldingBack();
            if (isHolding != _isHoldingBack)
            {
                _isHoldingBack = isHolding;
                PlayBackHoldFeedback(isHolding ? UiFeedbackTrigger.Select : UiFeedbackTrigger.Deselect);
            }

            // 押している間は進み、離すと(押した時間に関わらず)速めになめらかに空へ戻る。
            _backHeldSeconds = isHolding
                ? _backHeldSeconds + Time.unscaledDeltaTime
                : Mathf.Max(0f, _backHeldSeconds - Time.unscaledDeltaTime * BackHoldDrainSpeed * _backHoldSeconds);
            UpdateBackHoldGauge();

            if (_backHeldSeconds >= _backHoldSeconds)
            {
                _isLeaving = true;
                ResetBackHold();
                _flowController.GoToPlayerCountSelect();
            }
        }

        /// <summary>
        /// 参加に必要な人数の範囲で、接続済みのプレイヤーの誰かが、下ボタンを押し続けているか。
        /// 未接続のコントローラーは、下ボタンを押すと「参加」として扱われる(接続画面の入力)ので、長押しの対象にしない。
        /// </summary>
        private bool IsAnyConnectedPlayerHoldingBack()
        {
            if (_flowController.CurrentStep.CurrentValue != LobbyStep.ControllerConnect) return false;

            int requiredPlayerCount = _flowController.RequiredPlayerCount.CurrentValue;
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;

            for (int i = 0; i < requiredPlayerCount; i++)
            {
                PlayerAgent agent = playerAgents[i];
                if (agent.ConnectionState.CurrentValue == PlayerConnectionState.Connected && agent.ButtonDown.CurrentValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>長押しの進み具合(0〜1)をゲージの塗りに反映する。</summary>
        private void UpdateBackHoldGauge()
        {
            if (_backHoldGauge != null)
            {
                _backHoldGauge.fillAmount = Mathf.Clamp01(_backHeldSeconds / _backHoldSeconds);
            }
        }

        private void ResetBackHold()
        {
            _backHeldSeconds = 0f;
            UpdateBackHoldGauge();
        }

        private void PlayBackHoldFeedback(UiFeedbackTrigger trigger)
        {
            if (_backHoldFeedback != null)
            {
                _backHoldFeedback.Play(trigger);
            }
        }

        private void OnRequiredPlayerCountChanged(int requiredPlayerCount)
        {
            for (int i = 0; i < _playerSlots.Length; i++)
            {
                _playerSlots[i].gameObject.SetActive(i < requiredPlayerCount);
            }

            RefreshStartAvailability();
        }

        /// <summary>
        /// 参加に必要な人数分のコントローラーがそろっているかを確認し、開始ボタンと「START」の案内へ反映する。
        /// そろった瞬間から、左ボタンでの開始を受け付け始めるまでの猶予を数える。
        /// </summary>
        private void RefreshStartAvailability()
        {
            bool isAllConnected = IsAllConnected();

            if (_startGameButton != null)
            {
                _startGameButton.interactable = isAllConnected;
            }

            if (_startPromptRoot != null)
            {
                _startPromptRoot.SetActive(isAllConnected);
            }

            if (isAllConnected && !_wasAllConnected)
            {
                _startAcceptableTime = Time.unscaledTime + _startInputGraceSeconds;
            }

            _wasAllConnected = isAllConnected;
        }

        private void OnPlayerPressedStartButton(int playerIndex)
        {
            // 前のセッションの割り当てが残っていると、タイトルなど別の画面でも「全員接続済み」になりうるため、この画面のときだけ受け付ける。
            if (_flowController.CurrentStep.CurrentValue != LobbyStep.ControllerConnect) return;
            if (playerIndex >= _flowController.RequiredPlayerCount.CurrentValue) return;
            if (!IsAllConnected() || Time.unscaledTime < _startAcceptableTime) return;

            _flowController.StartGame();
        }

        private bool IsAllConnected()
        {
            int requiredPlayerCount = _flowController.RequiredPlayerCount.CurrentValue;
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;

            for (int i = 0; i < requiredPlayerCount; i++)
            {
                if (playerAgents[i].ConnectionState.CurrentValue != PlayerConnectionState.Connected)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
