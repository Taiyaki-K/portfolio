using System;
using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// ゲーム中(<see cref="GameSession.IsSessionActive"/>)に参加プレイヤーのコントローラーが切断されたら、
    /// ゲーム全体を一時停止して「再接続してください」のオーバーレイを出し、全員が復帰したら再開する常駐コンポーネント。
    /// 一時停止は <c>Time.timeScale = 0</c> と <c>AudioListener.pause</c> で行うため、<see cref="MiniGameBase"/> の
    /// カウントダウンや制限時間、DOTween、<c>UniTask.Delay</c>、物理演算はミニゲーム側の実装なしで止まる。
    /// 復帰は、同じデバイスが戻ってきた場合は <see cref="PlayerAgent"/> が自動で行い、別デバイスとして現れた場合は
    /// 未割り当てのコントローラーのボタン押下で、切断中の最も若い番号のプレイヤーへ割り当てる(オーバーレイの表示と同じ順)。
    /// 一時停止中は全プレイヤーの入力を抑止し(<see cref="PlayerAgent.SetInputSuppressed"/>)、再開時に暴発しないようにする。
    /// Bootstrapシーンのルートオブジェクトとして配置する(<c>DontDestroyOnLoad</c> はルートにしか効かないため)。
    /// オーバーレイ(<c>_overlayRoot</c>)は、このオブジェクトの子として置いた最前面のCanvas配下に作る。
    /// </summary>
    public sealed class ControllerDisconnectHandler : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float PausedTimeScale = 0f;
        private const float NormalTimeScale = 1f;
        private const int NoPlayerIndex = -1;

        [SerializeField, Tooltip("切断時に表示するオーバーレイの親。エディタ上ではInactiveにしておいてよい。")]
        private GameObject _overlayRoot;
        [SerializeField] private TMP_Text _messageLabel;
        [SerializeField, Tooltip("表示するメッセージ。{0}に切断したプレイヤー名(P1など)が入る。")]
        private string _messageFormat = "{0} のコントローラーが切断されました\nボタンを押して再接続してください";

        private PartyGameActions _scanActions;
        private IDisposable _scanActionsDisposable;
        private IDisposable _scanSubscription;
        private bool _isPaused;
        private int _displayedPlayerIndex = NoPlayerIndex;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            if (_overlayRoot == null || _messageLabel == null)
            {
                Debug.LogWarning("[ControllerDisconnectHandler] _overlayRoot または _messageLabel が未割り当てです。切断時に何も表示されません。");
            }

            SetOverlayVisible(false);
            Disposable.Create(ReleaseGlobalPause)
                .AddTo(this);
        }

        private void Update()
        {
            int disconnectedPlayerIndex = FindFirstDisconnectedPlayerIndex();
            bool shouldPause = disconnectedPlayerIndex != NoPlayerIndex;

            if (shouldPause && !_isPaused)
            {
                EnterPause();
            }
            else if (!shouldPause && _isPaused)
            {
                ExitPause();
            }

            if (_isPaused)
            {
                RefreshMessage(disconnectedPlayerIndex);
            }
        }

        /// <summary>
        /// セッション中に切断状態の参加プレイヤーがいれば、その最小のIndexを返す。いなければ(セッション外も含む) <see cref="NoPlayerIndex"/>。
        /// </summary>
        private static int FindFirstDisconnectedPlayerIndex()
        {
            GameSession session = GameSession.Instance;
            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            if (session == null || repository == null || !session.IsSessionActive) return NoPlayerIndex;

            IReadOnlyList<PlayerAgent> agents = repository.PlayerAgents;
            int participantCount = Mathf.Min(session.PlayerCount, agents.Count);
            for (int i = 0; i < participantCount; i++)
            {
                if (agents[i].ConnectionState.CurrentValue == PlayerConnectionState.Disconnected)
                {
                    return i;
                }
            }

            return NoPlayerIndex;
        }

        private void EnterPause()
        {
            _isPaused = true;
            Time.timeScale = PausedTimeScale;
            AudioListener.pause = true;

            SetAllInputSuppressed(true);
            SetOverlayVisible(true);
            StartScan();
        }

        private void ExitPause()
        {
            _isPaused = false;
            _displayedPlayerIndex = NoPlayerIndex;
            Time.timeScale = NormalTimeScale;
            AudioListener.pause = false;

            StopScan();
            SetOverlayVisible(false);
            SetAllInputSuppressed(false);
        }

        /// <summary>このコンポーネントの破棄時(アプリ終了・Editorの再生停止)に、一時停止状態を残さないよう戻す。</summary>
        private void ReleaseGlobalPause()
        {
            StopScan();
            if (!_isPaused) return;

            Time.timeScale = NormalTimeScale;
            AudioListener.pause = false;
        }

        private static void SetAllInputSuppressed(bool isSuppressed)
        {
            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            if (repository == null) return;

            foreach (PlayerAgent agent in repository.PlayerAgents)
            {
                agent.SetInputSuppressed(isSuppressed);
            }
        }

        private void SetOverlayVisible(bool isVisible)
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(isVisible);
            }
        }

        private void RefreshMessage(int playerIndex)
        {
            if (playerIndex == _displayedPlayerIndex) return;

            _displayedPlayerIndex = playerIndex;
            if (_messageLabel != null)
            {
                _messageLabel.text = string.Format(_messageFormat, PlayerLabelHelper.For(playerIndex));
            }
        }

        /// <summary>再接続の受付を始める。未割り当てのコントローラーのボタン押下を監視する。</summary>
        private void StartScan()
        {
            if (_scanActions != null) return;

            _scanActions = new PartyGameActions();
            _scanActionsDisposable = _scanActions.DisableAndDispose();
            _scanActions.Enable();

            _scanSubscription = Observable.Merge(
                    _scanActions.Player.ButtonDown.StartedAsObservable(),
                    _scanActions.Player.ButtonRight.StartedAsObservable(),
                    _scanActions.Player.ButtonLeft.StartedAsObservable(),
                    _scanActions.Player.ButtonUp.StartedAsObservable())
                .Subscribe(OnAnyButtonStarted);
        }

        private void StopScan()
        {
            _scanSubscription?.Dispose();
            _scanSubscription = null;

            _scanActionsDisposable?.Dispose();
            _scanActionsDisposable = null;
            _scanActions = null;
        }

        private void OnAnyButtonStarted(InputAction.CallbackContext context)
        {
            InputDevice device = context.control.device;

            // キーボードのテスト用バインドが含まれるため、運営の誤打鍵で割り当てが奪われないようにキーボードは無視する。
            if (device is Keyboard) return;
            if (IsDeviceAssignedToConnectedPlayer(device)) return;

            int targetIndex = FindFirstDisconnectedPlayerIndex();
            if (targetIndex == NoPlayerIndex) return;

            PlayerAgentRepository.Instance.PlayerAgents[targetIndex].AssignDevice(device);
        }

        private static bool IsDeviceAssignedToConnectedPlayer(InputDevice device)
        {
            foreach (PlayerAgent agent in PlayerAgentRepository.Instance.PlayerAgents)
            {
                if (agent.ConnectionState.CurrentValue == PlayerConnectionState.Connected
                    && agent.AssignedDevice == device)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
