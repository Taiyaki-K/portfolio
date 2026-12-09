using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// コントローラー接続画面がアクティブな間、未割り当てのデバイスのボタン入力を監視し、
    /// 空いているPlayerAgentのスロットへ順番に割り当てる。また、割り当て済みのプレイヤーが上ボタン
    /// (<see cref="PlayerAgent.ButtonUp"/>。ProコンではXボタン、右Joy-ConではYボタン、左Joy-Conでは十字キー右にあたる)を押すと、割り当てを解除する
    /// (参加と離脱を対にして、このサービスで一括管理する)。
    /// このコンポーネント自体はLobbyシーンで常時有効だが、タイトルや人数選択画面のボタン操作で
    /// 意図せずコントローラーが割り当て/解除されないよう、どちらも接続画面のときだけ行う。
    /// ゲームの開始を受け付けたあと(<see cref="LobbyFlowController.IsStarting"/>)も行わない。幕が閉じる間に上ボタンで解除されると、
    /// 参加人数に対してコントローラーが足りないまま Overview へ進み、切断の一時停止になってしまうため。
    /// </summary>
    public sealed class ControllerAssignmentService : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        [SerializeField] private LobbyFlowController _flowController;

        private PartyGameActions _scanActions;
        private IDisposable _scanActionsDisposable;
        private IDisposable _scanSubscription;
        private DisposableBag _releaseBag = new();

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void OnEnable()
        {
            _scanActions = new PartyGameActions();
            _scanActionsDisposable = _scanActions.DisableAndDispose();
            _scanActions.Enable();

            _scanSubscription = Observable.Merge(
                    _scanActions.Player.ButtonDown.StartedAsObservable(),
                    _scanActions.Player.ButtonRight.StartedAsObservable(),
                    _scanActions.Player.ButtonLeft.StartedAsObservable(),
                    _scanActions.Player.ButtonUp.StartedAsObservable())
                .Subscribe(OnAnyButtonStarted);

            foreach (PlayerAgent agent in PlayerAgentRepository.Instance.PlayerAgents)
            {
                agent.ButtonUp
                    .Skip(1)
                    .Where(isPressed => isPressed)
                    .Subscribe(_ => OnReleasePressed(agent))
                    .AddTo(ref _releaseBag);
            }
        }

        private void OnDisable()
        {
            _scanSubscription?.Dispose();
            _scanSubscription = null;

            _scanActionsDisposable?.Dispose();
            _scanActionsDisposable = null;
            _scanActions = null;

            _releaseBag.Dispose();
            _releaseBag = new DisposableBag();
        }

        private void OnReleasePressed(PlayerAgent agent)
        {
            if (!CanChangeAssignment()) return;
            if (agent.ConnectionState.CurrentValue != PlayerConnectionState.Connected) return;

            agent.ReleaseDevice();
        }

        private void OnAnyButtonStarted(InputAction.CallbackContext context)
        {
            if (!CanChangeAssignment()) return;

            InputDevice device = context.control.device;

            if (!IsDeviceAlreadyAssigned(device))
            {
                PlayerAgent targetAgent = FindNextUnassignedAgent();
                targetAgent?.AssignDevice(device);
            }
        }

        /// <summary>割り当て・解除をしてよいか。接続画面にいて、まだゲームの開始を受け付けていないときだけ。</summary>
        private bool CanChangeAssignment()
        {
            return _flowController.CurrentStep.CurrentValue == LobbyStep.ControllerConnect && !_flowController.IsStarting;
        }

        private bool IsDeviceAlreadyAssigned(InputDevice device)
        {
            foreach (PlayerAgent agent in PlayerAgentRepository.Instance.PlayerAgents)
            {
                if (agent.AssignedDevice == device)
                {
                    return true;
                }
            }

            return false;
        }

        private PlayerAgent FindNextUnassignedAgent()
        {
            int requiredPlayerCount = _flowController.RequiredPlayerCount.CurrentValue;
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;

            for (int i = 0; i < requiredPlayerCount; i++)
            {
                PlayerAgent agent = playerAgents[i];
                if (agent.ConnectionState.CurrentValue == PlayerConnectionState.Disconnected)
                {
                    return agent;
                }
            }

            return null;
        }
    }
}
