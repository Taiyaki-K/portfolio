#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using System.Threading;

using UnityEngine;
using UnityEngine.InputSystem;

using Cysharp.Threading.Tasks;
using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 【テストランチャー専用】「全員コントローラー」(<see cref="TestInputSource.AllControllers"/>)で、
    /// 本編(または選んだ開始地点)へ入る前に出す、コントローラーの接続画面。Editor専用で、本番のビルドには含まれない。
    /// Bootstrapシーンを離れずに、<see cref="RunAsync"/> がこのコンポーネントを持つオブジェクトを生成し、接続が終わるまで待ってから消す。
    /// そのため、Lobbyや <see cref="GameSession"/> には何も手を入れずに済む(画面はIMGUIで描くので、シーンやUIの用意も要らない)。
    /// 操作はLobbyの接続画面と揃えている。
    /// 割り当てられていないコントローラー(Proコン・Joy-Con・ゲームパッド)のどれかのボタンを押すと、空いている最も若い番号のプレイヤーへ割り当てる。
    /// 割り当て済みのプレイヤーが上ボタン(<see cref="PlayerAgent.ButtonUp"/>)を押すと、その割り当てを解除する。
    /// 全員そろったら、いずれかのプレイヤーが左ボタン(<see cref="PlayerAgent.ButtonLeft"/>。ProコンではYボタン、右Joy-ConではBボタン、左Joy-Conでは十字キー上)か、キーボードのEnterで開始する。
    /// キーボードのボタン押下では参加できない(誤打鍵で割り当てが奪われないようにするため)。
    /// 抜けるときの割り当てを <see cref="TestLaunchSelection"/> に覚えておき、
    /// <see cref="TestLaunchSelection.ReuseLastControllers"/> がONなら、次回はまだ接続中のコントローラーを自動で割り当て直す。
    /// 全員分がそのまま見つかれば、この画面は出さずに進む(足りない分だけ、画面で接続する)。
    /// 画面のテキストは、F3の入力デバッグ表示と同じく、日本語のフォントを気にしなくて済むよう英語にしている。
    /// </summary>
    internal sealed class TestControllerConnectView : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const float StartInputGraceSeconds = 0.4f;
        /// <summary>割り当てが無いスロットを覚えておくための値。実在するデバイスのIDは1以上なので、どのデバイスにも一致しない。</summary>
        private const int NoDeviceId = 0;
        private const int FontSize = 28;
        private const float ReferenceScreenHeight = 1080f;
        private const float PanelWidth = 1100f;
        private const float PanelPadding = 24f;
        private const string Title = "TEST MODE: CONNECT CONTROLLERS";
        private const string Guide = "Press any button on a controller to join as the next free player.";
        private const string ReleaseGuide = "UP button (X on Pro Controller, Y on right Joy-Con, D-pad right on left Joy-Con) releases a connected controller.";
        private const string StartGuide = "All connected. Press LEFT button (Y on Pro Controller, B on right Joy-Con, D-pad up on left Joy-Con) or Enter to start.";
        private const string WaitingLabel = "Waiting...";
        private static readonly Color PanelBackgroundColor = new(0f, 0f, 0f, 0.85f);

        private readonly StringBuilder _builder = new();

        private int _requiredPlayerCount;
        private float _startAcceptableTime;
        private int _lastReleaseFrame = -1;
        private bool _wasAllConnected;
        private bool _isCompleted;
        private GUIStyle _labelStyle;
        private string _panelText = string.Empty;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        /// <summary>
        /// 指定した人数分のコントローラーの割り当てが終わるまで待つ。
        /// <paramref name="reuseLastControllers"/> がtrueなら、まず前回の割り当てを、まだ接続中のものだけ復元する。
        /// 全員分そろえば画面を出さずに戻り、足りなければ接続画面を出して、全員そろって開始が押されるまで待つ。
        /// </summary>
        internal static async UniTask RunAsync(int playerCount, bool reuseLastControllers, CancellationToken ct = default)
        {
            if (reuseLastControllers)
            {
                AssignFromLastControllers(playerCount);
            }

            if (IsAllConnected(playerCount))
            {
                SaveCurrentControllers(playerCount);
                LogAssignments(playerCount, "前回の割り当てを再利用し、接続画面を飛ばしました");
                return;
            }

            GameObject host = new(nameof(TestControllerConnectView));
            TestControllerConnectView view = host.AddComponent<TestControllerConnectView>();
            view._requiredPlayerCount = playerCount;

            try
            {
                using CancellationTokenSource linkedCts = view.destroyCancellationToken.CreateLinked(ct);
                await UniTask.WaitUntil(() => view._isCompleted, cancellationToken: linkedCts.Token);
            }
            finally
            {
                if (host != null)
                {
                    Destroy(host);
                }
            }

            SaveCurrentControllers(playerCount);
            LogAssignments(playerCount, "コントローラーの接続が完了しました");
        }

        private void Start()
        {
            _startAcceptableTime = Time.unscaledTime + StartInputGraceSeconds;

            InputSystemExtensions.AnyButtonPressedAsObservable()
                .Subscribe(control => OnAnyButtonPressed(control.device))
                .AddTo(this);

            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            for (int i = 0; i < _requiredPlayerCount; i++)
            {
                PlayerAgent agent = playerAgents[i];

                agent.ButtonLeft
                    .Skip(1)
                    .Where(isPressed => isPressed)
                    .Subscribe(_ => TryComplete())
                    .AddTo(this);

                agent.ButtonUp
                    .Skip(1)
                    .Where(isPressed => isPressed)
                    .Subscribe(_ => ReleaseIfConnected(agent))
                    .AddTo(this);
            }
        }

        private void Update()
        {
            bool isAllConnected = IsAllConnected(_requiredPlayerCount);
            if (isAllConnected && !_wasAllConnected)
            {
                // 最後の1人が参加するために押したボタンが、そのまま開始として扱われないようにする。
                _startAcceptableTime = Time.unscaledTime + StartInputGraceSeconds;
            }

            _wasAllConnected = isAllConnected;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.enterKey.wasPressedThisFrame)
            {
                TryComplete();
            }

            BuildPanelText(isAllConnected);
        }

        private void OnGUI()
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = FontSize, wordWrap = true };
                _labelStyle.normal.textColor = Color.white;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;

            float scale = Screen.height / ReferenceScreenHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            float screenWidth = Screen.width / scale;
            float screenHeight = Screen.height / scale;
            float textWidth = PanelWidth - PanelPadding * 2f;
            float textHeight = _labelStyle.CalcHeight(new GUIContent(_panelText), textWidth);
            Rect rect = new(
                (screenWidth - PanelWidth) * 0.5f,
                (screenHeight - textHeight - PanelPadding * 2f) * 0.5f,
                PanelWidth,
                textHeight + PanelPadding * 2f);
            Rect textRect = new(rect.x + PanelPadding, rect.y + PanelPadding, textWidth, textHeight);

            GUI.color = PanelBackgroundColor;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(textRect, _panelText, _labelStyle);

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        private void OnAnyButtonPressed(InputDevice device)
        {
            if (!PlayerAgentRepository.IsPhysicalController(device)) return;

            // 解除した瞬間の同じ押下が、そのまま「参加」として拾われて、すぐ割り当て直されるのを防ぐ。
            if (Time.frameCount == _lastReleaseFrame) return;
            if (IsAssignedToAnyAgent(device)) return;

            PlayerAgent target = FindFirstDisconnectedAgent();
            if (target != null)
            {
                target.AssignDevice(device);
            }
        }

        private void ReleaseIfConnected(PlayerAgent agent)
        {
            if (agent.ConnectionState.CurrentValue != PlayerConnectionState.Connected) return;

            _lastReleaseFrame = Time.frameCount;
            agent.ReleaseDevice();
        }

        private void TryComplete()
        {
            if (_isCompleted) return;
            if (!IsAllConnected(_requiredPlayerCount)) return;
            if (Time.unscaledTime < _startAcceptableTime) return;

            _isCompleted = true;
        }

        private PlayerAgent FindFirstDisconnectedAgent()
        {
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            for (int i = 0; i < _requiredPlayerCount; i++)
            {
                if (playerAgents[i].ConnectionState.CurrentValue == PlayerConnectionState.Disconnected)
                {
                    return playerAgents[i];
                }
            }

            return null;
        }

        private void BuildPanelText(bool isAllConnected)
        {
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;

            _builder.Clear();
            _builder.AppendLine(Title);
            _builder.AppendLine(Guide);
            _builder.AppendLine();

            int waitingCount = 0;
            for (int i = 0; i < _requiredPlayerCount; i++)
            {
                PlayerAgent agent = playerAgents[i];
                bool isConnected = agent.ConnectionState.CurrentValue == PlayerConnectionState.Connected;
                string deviceName = isConnected && agent.AssignedDevice != null ? agent.AssignedDevice.layout : WaitingLabel;
                _builder.AppendLine($"{PlayerLabelHelper.For(i)}   {deviceName}");

                if (!isConnected)
                {
                    waitingCount++;
                }
            }

            _builder.AppendLine();
            _builder.AppendLine(isAllConnected ? StartGuide : $"Waiting for {waitingCount} more player(s).");
            _builder.Append(ReleaseGuide);

            _panelText = _builder.ToString();
        }

        // ---------- 割り当ての復元・保存 ----------
        /// <summary>前回の割り当てのうち、まだ接続中のコントローラーを、同じ番号のプレイヤーへ割り当て直す。</summary>
        private static void AssignFromLastControllers(int playerCount)
        {
            if (!TestLaunchSelection.TryGetLastControllerIds(out int[] deviceIds)) return;

            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            int restoreCount = Mathf.Min(playerCount, deviceIds.Length);
            for (int i = 0; i < restoreCount; i++)
            {
                if (playerAgents[i].ConnectionState.CurrentValue == PlayerConnectionState.Connected) continue;

                InputDevice device = FindConnectedController(deviceIds[i]);
                if (device == null || IsAssignedToAnyAgent(device)) continue;

                playerAgents[i].AssignDevice(device);
            }
        }

        private static void SaveCurrentControllers(int playerCount)
        {
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            int[] deviceIds = new int[playerCount];
            for (int i = 0; i < playerCount; i++)
            {
                InputDevice device = playerAgents[i].AssignedDevice;
                deviceIds[i] = device != null ? device.deviceId : NoDeviceId;
            }

            TestLaunchSelection.SaveLastControllerIds(deviceIds);
        }

        private static InputDevice FindConnectedController(int deviceId)
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device.deviceId == deviceId && PlayerAgentRepository.IsPhysicalController(device))
                {
                    return device;
                }
            }

            return null;
        }

        private static bool IsAllConnected(int playerCount)
        {
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;
            for (int i = 0; i < playerCount; i++)
            {
                if (playerAgents[i].ConnectionState.CurrentValue != PlayerConnectionState.Connected)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsAssignedToAnyAgent(InputDevice device)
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

        private static void LogAssignments(int playerCount, string reason)
        {
            IReadOnlyList<PlayerAgent> playerAgents = PlayerAgentRepository.Instance.PlayerAgents;

            StringBuilder builder = new();
            builder.Append($"[TestControllerConnectView] {reason}:");
            for (int i = 0; i < playerCount; i++)
            {
                InputDevice device = playerAgents[i].AssignedDevice;
                builder.Append($" {PlayerLabelHelper.For(i)}={(device != null ? device.layout : "-")}");
            }

            Debug.Log(builder.ToString());
        }
    }
}
#endif
