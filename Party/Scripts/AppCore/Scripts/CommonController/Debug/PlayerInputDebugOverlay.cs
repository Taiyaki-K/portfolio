#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Party.AppCore
{
    /// <summary>
    /// 【デバッグ用】コントローラー入力の現状を画面に重ねて表示する。F3キーで表示/非表示を切り替える(初期は非表示)。
    /// EditorとDevelopment Buildでのみ有効で、再生開始時に自動で生成される(シーンへの配置は不要)。
    /// 表示内容は3つ。
    /// 1. Devices: 接続中のコントローラーごとの、いま押されている物理ボタンと、スティックの生の値(例: SwitchJoyConLeftHID の dpad/up)。どのプレイヤーへ割り当て済みかも出す。
    /// 2. Players: 各 <see cref="PlayerAgent"/> がゲームへ渡している、Stick(回転などの加工後)と、4つのボタン(Down/Right/Left/Up)の押下状態。
    /// 3. Recent: 直近の押下ログ(物理ボタンが押された瞬間と、それがどのプレイヤーのどのボタンになったか)。
    /// 「Devicesに出ている物理ボタンを押したとき、Playersのどのボタンが点くか」を見て、割り当てを確かめる。
    /// </summary>
    public sealed class PlayerInputDebugOverlay : MonoBehaviour
    {
        // ==========================================
        // データ型 (Internal Types)
        // ==========================================
        /// <summary><see cref="PlayerAgent"/> の4つのボタン(プレイヤーから見た位置)。<c>PlayerAgent.ButtonDown</c> などに対応する。</summary>
        private enum PlayerButton
        {
            Down,
            Right,
            Left,
            Up,
        }

        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string JoyConLayoutPrefix = "SwitchJoyCon";
        private const string UnassignedLabel = "unassigned";
        private const string PressedMark = "[X]";
        private const string ReleasedMark = "[ ]";
        private const int ButtonCountPerPlayer = 4;
        private const int MaxLogLines = 12;
        private const int FontSize = 20;
        private const float ReferenceScreenHeight = 1080f;
        private const float PanelWidth = 1000f;
        private const float PanelMargin = 12f;
        private const float PanelPadding = 10f;
        private static readonly Color PanelBackgroundColor = new(0f, 0f, 0f, 0.8f);

        private static PlayerInputDebugOverlay _instance;

        private readonly StringBuilder _builder = new();
        private readonly List<string> _recentLog = new();
        private readonly bool[] _lastButtonStates = new bool[PlayerCountRule.Max * ButtonCountPerPlayer];

        private GUIStyle _labelStyle;
        private string _panelText = string.Empty;
        private bool _isVisible;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (_instance != null) return;

            GameObject host = new(nameof(PlayerInputDebugOverlay));
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<PlayerInputDebugOverlay>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                _isVisible = !_isVisible;
            }

            // ログは非表示の間も集めておく(表示した瞬間に、直前の入力が見える)。
            CollectPressedControls();
            CollectPlayerButtonPresses();

            if (_isVisible)
            {
                BuildPanelText();
            }
        }

        private void OnGUI()
        {
            if (!_isVisible) return;

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = FontSize, wordWrap = false };
                _labelStyle.normal.textColor = Color.white;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;

            float scale = Screen.height / ReferenceScreenHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            float textHeight = _labelStyle.CalcHeight(new GUIContent(_panelText), PanelWidth);
            Rect rect = new(PanelMargin, PanelMargin, PanelWidth, textHeight + PanelPadding * 2f);
            Rect textRect = new(rect.x + PanelPadding, rect.y + PanelPadding, rect.width - PanelPadding * 2f, textHeight);

            GUI.color = PanelBackgroundColor;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(textRect, _panelText, _labelStyle);

            GUI.color = previousColor;
            GUI.matrix = previousMatrix;
        }

        // ---------- 押下ログの収集 ----------
        /// <summary>コントローラーの物理ボタンが押された瞬間を、押下ログへ追加する。</summary>
        private void CollectPressedControls()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (!IsControllerLike(device)) continue;

                foreach (InputControl control in device.allControls)
                {
                    if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame)
                    {
                        AddLog($"{device.layout}({FindPlayerLabel(device)})  pressed {DescribeControl(device, button)}");
                    }
                }
            }
        }

        /// <summary>各プレイヤーのButtonが押された瞬間を、押下ログへ追加する(どの物理ボタンがどのButtonになったかを見るため)。</summary>
        private void CollectPlayerButtonPresses()
        {
            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            if (repository == null) return;

            IReadOnlyList<PlayerAgent> agents = repository.PlayerAgents;
            int playerCount = Mathf.Min(agents.Count, PlayerCountRule.Max);

            for (int player = 0; player < playerCount; player++)
            {
                for (int button = 0; button < ButtonCountPerPlayer; button++)
                {
                    bool isPressed = GetButtonState(agents[player], (PlayerButton)button);
                    int stateIndex = player * ButtonCountPerPlayer + button;

                    if (isPressed && !_lastButtonStates[stateIndex])
                    {
                        AddLog($"P{player + 1} -> Button{(PlayerButton)button}");
                    }

                    _lastButtonStates[stateIndex] = isPressed;
                }
            }
        }

        private void AddLog(string message)
        {
            _recentLog.Insert(0, $"[{Time.unscaledTime:F1}s] {message}");
            if (_recentLog.Count > MaxLogLines)
            {
                _recentLog.RemoveAt(_recentLog.Count - 1);
            }
        }

        // ---------- 表示テキストの組み立て ----------
        private void BuildPanelText()
        {
            _builder.Clear();
            _builder.AppendLine("Player Input Debug  (F3: hide)");
            _builder.AppendLine();

            AppendDevicesSection();
            _builder.AppendLine();
            AppendPlayersSection();
            _builder.AppendLine();
            AppendRecentSection();

            _panelText = _builder.ToString();
        }

        private void AppendDevicesSection()
        {
            _builder.AppendLine("== Devices (physical controls) ==");

            bool anyDevice = false;
            foreach (InputDevice device in InputSystem.devices)
            {
                if (!IsControllerLike(device)) continue;

                anyDevice = true;
                _builder.AppendLine($"{device.layout} [{FindPlayerLabel(device)}]");

                _builder.Append("    pressed: ");
                AppendPressedControls(device);
                _builder.AppendLine();

                _builder.Append("    sticks : ");
                AppendSticks(device);
                _builder.AppendLine();
            }

            if (!anyDevice)
            {
                _builder.AppendLine("(no controller)");
            }
        }

        private void AppendPressedControls(InputDevice device)
        {
            bool anyPressed = false;
            foreach (InputControl control in device.allControls)
            {
                if (control is not ButtonControl button || button.synthetic || !button.isPressed) continue;

                if (anyPressed)
                {
                    _builder.Append(", ");
                }

                _builder.Append(DescribeControl(device, button));
                anyPressed = true;
            }

            if (!anyPressed)
            {
                _builder.Append('-');
            }
        }

        private void AppendSticks(InputDevice device)
        {
            bool anyStick = false;
            foreach (InputControl control in device.allControls)
            {
                if (control is not StickControl stick) continue;

                if (anyStick)
                {
                    _builder.Append("  ");
                }

                Vector2 value = stick.ReadValue();
                _builder.Append($"{stick.name}({value.x:F2}, {value.y:F2})");
                anyStick = true;
            }

            if (!anyStick)
            {
                _builder.Append('-');
            }
        }

        private void AppendPlayersSection()
        {
            _builder.AppendLine("== Players (what the game receives; Stick is after rotation) ==");

            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            if (repository == null)
            {
                _builder.AppendLine("(no PlayerAgentRepository)");
                return;
            }

            IReadOnlyList<PlayerAgent> agents = repository.PlayerAgents;
            for (int player = 0; player < agents.Count; player++)
            {
                PlayerAgent agent = agents[player];
                string deviceName = agent.AssignedDevice != null ? agent.AssignedDevice.layout : "-";
                if (agent.AdditionalDevice != null)
                {
                    deviceName += "+" + agent.AdditionalDevice.layout;
                }

                Vector2 stick = agent.Stick.CurrentValue;

                _builder.AppendLine(
                    $"P{player + 1} {agent.ConnectionState.CurrentValue,-12} {deviceName,-22} "
                    + $"Stick({stick.x,5:F2}, {stick.y,5:F2})  "
                    + $"Down{ToMark(agent.ButtonDown.CurrentValue)} Right{ToMark(agent.ButtonRight.CurrentValue)} "
                    + $"Left{ToMark(agent.ButtonLeft.CurrentValue)} Up{ToMark(agent.ButtonUp.CurrentValue)}");
            }
        }

        private void AppendRecentSection()
        {
            _builder.AppendLine("== Recent presses (newest first) ==");

            if (_recentLog.Count == 0)
            {
                _builder.AppendLine("(none yet)");
                return;
            }

            foreach (string line in _recentLog)
            {
                _builder.AppendLine(line);
            }
        }

        // ---------- ヘルパー ----------
        /// <summary>ゲームパッド・ジョイスティック・Joy-Conのような、プレイヤーが手に持つコントローラーかどうか。</summary>
        private static bool IsControllerLike(InputDevice device)
        {
            return device is Gamepad
                || device is Joystick
                || device.layout.StartsWith(JoyConLayoutPrefix, StringComparison.Ordinal);
        }

        /// <summary>デバイスが割り当てられているプレイヤーを "P1" のような文字列で返す。未割り当てなら "unassigned"。</summary>
        private static string FindPlayerLabel(InputDevice device)
        {
            PlayerAgentRepository repository = PlayerAgentRepository.Instance;
            if (repository == null) return UnassignedLabel;

            IReadOnlyList<PlayerAgent> agents = repository.PlayerAgents;
            for (int player = 0; player < agents.Count; player++)
            {
                if (agents[player].AssignedDevice == device || agents[player].AdditionalDevice == device)
                {
                    return $"P{player + 1}";
                }
            }

            return UnassignedLabel;
        }

        /// <summary>コントロールを、デバイスからの相対パスと表示名で表す(例: "dpad/up(dpad Up)"、"buttonSouth(B)")。</summary>
        private static string DescribeControl(InputDevice device, InputControl control)
        {
            string relativePath = control.path.StartsWith(device.path, StringComparison.Ordinal)
                ? control.path.Substring(device.path.Length + 1)
                : control.name;

            return relativePath == control.displayName ? relativePath : $"{relativePath}({control.displayName})";
        }

        private static bool GetButtonState(PlayerAgent agent, PlayerButton button)
        {
            return button switch
            {
                PlayerButton.Down => agent.ButtonDown.CurrentValue,
                PlayerButton.Right => agent.ButtonRight.CurrentValue,
                PlayerButton.Left => agent.ButtonLeft.CurrentValue,
                PlayerButton.Up => agent.ButtonUp.CurrentValue,
                _ => false,
            };
        }

        private static string ToMark(bool isPressed)
        {
            return isPressed ? PressedMark : ReleasedMark;
        }
    }
}
#endif
