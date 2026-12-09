using System;

using UnityEngine;
using UnityEngine.InputSystem;

using R3;

namespace Party.AppCore
{
    /// <summary>
    /// 1人分のプレイヤー入力を抽象化するクラス。シーンを跨いで常駐し(DontDestroyOnLoad)、
    /// 割り当てられたコントローラーの入力をVector2のスティックと4つのボタンとしてR3のReactivePropertyで公開する。
    /// 4つのボタンは、コントローラーの機種や持ち方によらず、プレイヤーから見た位置(下/右/左/上)で表す。
    /// <code>
    ///         ButtonUp
    /// ButtonLeft    ButtonRight
    ///        ButtonDown
    /// </code>
    /// 「ジャンプ」等の意味付けは各ミニゲーム側の責務とするが、メニュー操作の決まりとして、
    /// 右(<see cref="ButtonRight"/>)を「決定/主ボタン」、下(<see cref="ButtonDown"/>)を「戻る/サブボタン」に揃える。
    /// なお各ReactivePropertyはSubscribe直後に現在値を即座に流すため(押しっぱなし状態で購読しても検知できる)、
    /// 「押した瞬間」だけを拾いたい場合は、<c>Skip(1)</c> で購読時の1回を捨てて <c>Where(isPressed =&gt; isPressed)</c> を付けること。
    /// 割り当て済みのデバイスが切断(または取り外し)されると、自動で <see cref="ConnectionState"/> を
    /// <see cref="PlayerConnectionState.Disconnected"/> に切り替え、スティックとボタンを未入力状態へ戻す(押しっぱなしの残留を防ぐ)。
    /// 同じデバイスが復帰(Reconnected)した場合は自動で入力を再開する。
    /// R3を使わずに読みたい場合は、スティックは <c>Stick.CurrentValue</c>、ボタンは <see cref="IsPressed"/>(押している間)と
    /// <see cref="WasPressedThisFrame"/>(押した瞬間のフレームだけ)を、Update の中で呼ぶ。
    /// </summary>
    public sealed class PlayerAgent : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        /// <summary>
        /// テストモード用のキーボード割り当てスロット名(<see cref="PartyGameActions"/> のバインドグループ名と対応)。
        /// Indexがそのまま <see cref="AssignKeyboardTestSlot"/> の引数になる。
        /// </summary>
        private static readonly string[] TestSlotGroupNames = { "TestP1", "TestP2", "TestP3", "TestP4" };

        /// <summary>通常のキーボード配置(WASD・矢印キーで移動、ZXCVでボタン)のバインドグループ名。</summary>
        private const string KeyboardGroupName = "Keyboard&Mouse";
        private const string GamepadGroupName = "Gamepad";
        private const string JoyConGroupName = "JoyCon";

        /// <summary>どのバインドも属していないグループ名。これでバインドを絞ると、接続済みのまま入力が何も入らない状態になる。</summary>
        private const string IdleGroupName = "TestIdle";

        /// <summary>「まだ一度も押されていない」を表すフレーム番号。<see cref="Time.frameCount"/> と一致しない値であればよい。</summary>
        private const int NeverFrame = -1;
        private const string NotButtonMessage = "ボタン以外(Stick)は指定できません。スティックは Stick.CurrentValue で読んでください。";

        [SerializeField] private int _playerIndex;

        private PartyGameActions _actions;
        private InputDevice _assignedDevice;
        private InputDevice _additionalDevice;
        private bool _isInputSuppressed;
        private ReactiveProperty<PlayerConnectionState> _connectionState;
        private ReactiveProperty<Vector2> _stick;
        private ReactiveProperty<bool> _buttonDown;
        private ReactiveProperty<bool> _buttonRight;
        private ReactiveProperty<bool> _buttonLeft;
        private ReactiveProperty<bool> _buttonUp;

        /// <summary>入力の種類(<see cref="ControllerInput"/>)ごとに、最後に押されたフレーム番号。<see cref="WasPressedThisFrame"/> の判定に使う。</summary>
        private readonly int[] _pressedFrames = CreateNeverFrames();

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        /// <summary>キーボードテストモードで割り当て可能な最大人数。<see cref="TestSlotGroupNames"/> の要素数と一致する。</summary>
        public static int MaxTestSlotCount => TestSlotGroupNames.Length;

        public int PlayerIndex => _playerIndex;
        public InputDevice AssignedDevice => _assignedDevice;

        /// <summary>
        /// テストモードで、<see cref="AssignedDevice"/>(キーボード)に加えて操作に使っているコントローラー。なければnull。
        /// 切断されても <see cref="ConnectionState"/> には影響しない(キーボードで操作を続けられるため)。
        /// </summary>
        public InputDevice AdditionalDevice => _additionalDevice;
        public ReadOnlyReactiveProperty<PlayerConnectionState> ConnectionState => _connectionState;
        public ReadOnlyReactiveProperty<Vector2> Stick => _stick;
        /// <summary>下のボタン。「戻る/サブボタン」に使う決まり。</summary>
        public ReadOnlyReactiveProperty<bool> ButtonDown => _buttonDown;

        /// <summary>右のボタン。「決定/主ボタン」に使う決まり。</summary>
        public ReadOnlyReactiveProperty<bool> ButtonRight => _buttonRight;

        /// <summary>左のボタン。意味は各ミニゲームで自由に決めてよい。</summary>
        public ReadOnlyReactiveProperty<bool> ButtonLeft => _buttonLeft;

        /// <summary>上のボタン。意味は各ミニゲームで自由に決めてよい。</summary>
        public ReadOnlyReactiveProperty<bool> ButtonUp => _buttonUp;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            _connectionState = new ReactiveProperty<PlayerConnectionState>(PlayerConnectionState.Disconnected)
                .AddTo(this);
            _stick = new ReactiveProperty<Vector2>(Vector2.zero)
                .AddTo(this);
            _buttonDown = new ReactiveProperty<bool>(false).AddTo(this);
            _buttonRight = new ReactiveProperty<bool>(false).AddTo(this);
            _buttonLeft = new ReactiveProperty<bool>(false).AddTo(this);
            _buttonUp = new ReactiveProperty<bool>(false).AddTo(this);

            _actions = new PartyGameActions();
            _actions.DisableAndDispose().AddTo(this);

            _actions.Player.Stick.PerformedAsObservable()
                .Subscribe(OnStickChanged)
                .AddTo(this);
            _actions.Player.Stick.CanceledAsObservable()
                .Subscribe(OnStickChanged)
                .AddTo(this);

            SubscribeButton(_actions.Player.ButtonDown, _buttonDown, ControllerInput.ButtonDown);
            SubscribeButton(_actions.Player.ButtonRight, _buttonRight, ControllerInput.ButtonRight);
            SubscribeButton(_actions.Player.ButtonLeft, _buttonLeft, ControllerInput.ButtonLeft);
            SubscribeButton(_actions.Player.ButtonUp, _buttonUp, ControllerInput.ButtonUp);

            InputSystem.onDeviceChange += OnDeviceChanged;
            Disposable.Create(() => InputSystem.onDeviceChange -= OnDeviceChanged)
                .AddTo(this);
        }

        private void SubscribeButton(InputAction action, ReactiveProperty<bool> state, ControllerInput input)
        {
            int pressedFrameIndex = ToButtonIndex(input);

            // 押したフレームは、購読者に値を流す前に記録する(購読者の中から WasPressedThisFrame を呼んでも正しく判定できるように)。
            action.StartedAsObservable()
                .Subscribe(_ =>
                {
                    _pressedFrames[pressedFrameIndex] = Time.frameCount;
                    state.Value = true;
                })
                .AddTo(this);
            action.CanceledAsObservable()
                .Subscribe(_ => state.Value = false)
                .AddTo(this);
        }

        /// <summary>
        /// 指定したボタンを、今押しているか。押している間ずっと true。
        /// <c>ButtonRight.CurrentValue</c> などと同じ値を、ボタンの種類を引数で選んで読める。
        /// <paramref name="input"/> に <see cref="ControllerInput.Stick"/> は指定できない(<see cref="ArgumentOutOfRangeException"/>)。
        /// </summary>
        public bool IsPressed(ControllerInput input)
        {
            return GetButtonState(input).Value;
        }

        /// <summary>
        /// 指定したボタンが、このフレームに押されたか。押された1フレームだけ true になる(<c>Input.GetKeyDown</c> と同じ感覚)。
        /// R3の購読(<c>Skip(1)</c> など)なしで「押した瞬間」を拾える。Update の中で呼ぶこと
        /// (FixedUpdate はフレームと同期しないため、取りこぼしたり同じ押下を複数回拾ったりする)。
        /// <paramref name="input"/> に <see cref="ControllerInput.Stick"/> は指定できない(<see cref="ArgumentOutOfRangeException"/>)。
        /// </summary>
        public bool WasPressedThisFrame(ControllerInput input)
        {
            return _pressedFrames[ToButtonIndex(input)] == Time.frameCount;
        }

        private ReactiveProperty<bool> GetButtonState(ControllerInput input)
        {
            return input switch
            {
                ControllerInput.ButtonUp => _buttonUp,
                ControllerInput.ButtonRight => _buttonRight,
                ControllerInput.ButtonDown => _buttonDown,
                ControllerInput.ButtonLeft => _buttonLeft,
                _ => throw CreateNotButtonException(input),
            };
        }

        private static int ToButtonIndex(ControllerInput input)
        {
            if (input == ControllerInput.Stick) throw CreateNotButtonException(input);

            return (int)input;
        }

        private static ArgumentOutOfRangeException CreateNotButtonException(ControllerInput input)
        {
            return new ArgumentOutOfRangeException(nameof(input), input, NotButtonMessage);
        }

        private static int[] CreateNeverFrames()
        {
            int[] frames = new int[Enum.GetValues(typeof(ControllerInput)).Length];
            Array.Fill(frames, NeverFrame);
            return frames;
        }

        /// <summary>
        /// 指定したデバイスをこのPlayerAgentに割り当て、入力の受付を開始する。
        /// </summary>
        public void AssignDevice(InputDevice device)
        {
            _assignedDevice = device;
            _additionalDevice = null;
            _actions.devices = new[] { device };
            EnableActionsUnlessSuppressed();
            _connectionState.Value = PlayerConnectionState.Connected;
        }

        /// <summary>
        /// デバイスの割り当てを解除し、入力の受付を停止する。
        /// </summary>
        public void ReleaseDevice()
        {
            _assignedDevice = null;
            _additionalDevice = null;
            MarkDisconnected();
        }

        /// <summary>
        /// 入力の一時的な抑止を切り替える。抑止中は入力の受付を止めてスティックとボタンを未入力状態に保ち、
        /// 解除すると(コントローラーが接続済みなら)受付を再開する。全体を一時停止している間に、
        /// 接続済みのプレイヤーの入力が溜まって再開時に暴発しないようにするために使う(<see cref="ControllerDisconnectHandler"/> が制御する)。
        /// 解除後、押しっぱなしのボタンは押し直すまで反映されない(スティックは即座に現在値へ戻る)。
        /// </summary>
        public void SetInputSuppressed(bool isSuppressed)
        {
            _isInputSuppressed = isSuppressed;
            if (_connectionState.Value != PlayerConnectionState.Connected) return;

            if (isSuppressed)
            {
                _actions.Disable();
                ResetInputValues();
            }
            else
            {
                _actions.Enable();
            }
        }

        /// <summary>
        /// テストモード専用: 物理コントローラーの代わりに、キーボードの一部キー群(スロットごとに異なる)を
        /// このPlayerAgentに割り当てる。Lobbyの<see cref="ControllerAssignmentService"/>を経由せず、
        /// ミニゲームシーンを直接再生してテストする際に使う。
        /// <paramref name="additionalController"/> を渡すと、キーボードに加えてそのコントローラー(Proコン・Joy-Conなど)からも操作できる。
        /// </summary>
        public void AssignKeyboardTestSlot(int slotIndex, InputDevice additionalController = null)
        {
            if (slotIndex < 0 || slotIndex >= TestSlotGroupNames.Length)
            {
                Debug.LogError($"[PlayerAgent] テストスロットIndex {slotIndex} が範囲外です(0-{TestSlotGroupNames.Length - 1})。");
                return;
            }

            AssignTestKeyboard(TestSlotGroupNames[slotIndex], additionalController);
        }

        /// <summary>
        /// テストモード専用: 通常のキーボード配置(WASD・矢印キーで移動、ZXCVでボタン)をこのPlayerAgentに割り当てる。
        /// 他のスロットのテスト配置とキーが重なる(W / A S D / Z X C V)ため、他のスロットには
        /// <see cref="AssignIdleTestSlot"/> を使って入力を受けない状態にするのが前提(P1の単独確認向け)。
        /// <paramref name="additionalController"/> の扱いは <see cref="AssignKeyboardTestSlot"/> と同じ。
        /// </summary>
        public void AssignKeyboardWasdTest(InputDevice additionalController = null)
        {
            AssignTestKeyboard(KeyboardGroupName, additionalController);
        }

        /// <summary>
        /// テストモード専用: 入力を一切受けないまま、接続済みの状態にする。
        /// 未割り当て(<see cref="PlayerConnectionState.Disconnected"/>)のままだと、参加人数に含まれるプレイヤーが
        /// 切断扱いになり、<see cref="ControllerDisconnectHandler"/> がゲームを一時停止してしまうため、
        /// 「操作しないプレイヤー」はこの状態にする。
        /// </summary>
        public void AssignIdleTestSlot()
        {
            AssignTestKeyboard(IdleGroupName, null);
        }

        private void AssignTestKeyboard(string keyboardGroupName, InputDevice additionalController)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                Debug.LogError("[PlayerAgent] キーボードが見つからないため、テストモードの割り当てに失敗しました。");
                return;
            }

            _assignedDevice = keyboard;
            _additionalDevice = additionalController;

            if (additionalController == null)
            {
                _actions.devices = new InputDevice[] { keyboard };
                _actions.bindingMask = InputBinding.MaskByGroup(keyboardGroupName);
            }
            else
            {
                // devicesで実際に使うデバイスを絞っているため、グループにGamepad・JoyConを両方入れておけば、
                // 渡されたコントローラーの種類に合うバインドだけが働く。
                _actions.devices = new InputDevice[] { keyboard, additionalController };
                _actions.bindingMask = InputBinding.MaskByGroups(keyboardGroupName, GamepadGroupName, JoyConGroupName);
            }

            EnableActionsUnlessSuppressed();
            _connectionState.Value = PlayerConnectionState.Connected;
        }

        private void OnStickChanged(InputAction.CallbackContext context)
        {
            _stick.Value = context.ReadValue<Vector2>();
        }

        private void OnDeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (_assignedDevice == null || device != _assignedDevice) return;

            switch (change)
            {
                case InputDeviceChange.Disconnected:
                    // 同じデバイスが復帰(Reconnected)する可能性があるため、割り当て自体は保持する。
                    MarkDisconnected();
                    break;
                case InputDeviceChange.Removed:
                    // システムから取り除かれたデバイスは、戻ってきても別インスタンスになるため割り当てを破棄する。
                    ReleaseDevice();
                    break;
                case InputDeviceChange.Reconnected:
                    AssignDevice(device);
                    break;
            }
        }

        /// <summary>入力の受付を止め、未入力状態へ戻して、切断状態にする(割り当て済みデバイスの参照は変更しない)。</summary>
        private void MarkDisconnected()
        {
            _actions.Disable();
            ResetInputValues();
            _connectionState.Value = PlayerConnectionState.Disconnected;
        }

        private void EnableActionsUnlessSuppressed()
        {
            if (_isInputSuppressed) return;

            _actions.Enable();
        }

        private void ResetInputValues()
        {
            _stick.Value = Vector2.zero;
            _buttonDown.Value = false;
            _buttonRight.Value = false;
            _buttonLeft.Value = false;
            _buttonUp.Value = false;
        }
    }
}
