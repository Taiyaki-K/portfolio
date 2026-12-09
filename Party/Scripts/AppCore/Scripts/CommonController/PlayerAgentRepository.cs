using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace Party.AppCore
{
    /// <summary>
    /// 4人分のPlayerAgentをシーンを跨いで保持するSingleton。
    /// Bootstrapシーン(常にBuild Settingsの最初のシーン)に配置され、以降のシーン遷移でも破棄されない。
    /// </summary>
    public sealed class PlayerAgentRepository : MonoBehaviour
    {
        // ==========================================
        // フィールド (Fields)
        // ==========================================
        private const string JoyConLayoutPrefix = "SwitchJoyCon";
        private const int FirstPlayerIndex = 0;

        private static PlayerAgentRepository _instance;

        [SerializeField] private PlayerAgent[] _playerAgents;

        // ==========================================
        // プロパティ (Properties)
        // ==========================================
        public static PlayerAgentRepository Instance => _instance;
        public IReadOnlyList<PlayerAgent> PlayerAgents => _playerAgents;

        // ==========================================
        // メソッド (Methods)
        // ==========================================
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// テストランチャー専用: 指定した人数分、キーボードをテストスロットとして割り当てる。
        /// P1は、接続中のProコン・Joy-Con(ゲームパッド全般を含む。複数あれば最初に見つかった1台)があれば、それでも操作できる。
        /// <paramref name="keyboardLayout"/> でP1のキーボード配置を選べる。
        /// P2〜P4は、<see cref="TestKeyboardLayout.Standard"/> ならテスト配置、
        /// <see cref="TestKeyboardLayout.P1Wasd"/> なら入力を受けない(接続済みのまま。キーが重なるため)。
        /// <see cref="BootstrapEntryPoint"/> からのみ呼ばれる想定。
        /// </summary>
        internal void AssignTestKeyboardPlayers(int playerCount, TestKeyboardLayout keyboardLayout = TestKeyboardLayout.Standard)
        {
            int assignCount = Mathf.Min(playerCount, _playerAgents.Length, PlayerAgent.MaxTestSlotCount);
            for (int i = 0; i < assignCount; i++)
            {
                if (i == FirstPlayerIndex)
                {
                    AssignTestFirstPlayer(_playerAgents[i], keyboardLayout);
                }
                else if (keyboardLayout == TestKeyboardLayout.P1Wasd)
                {
                    _playerAgents[i].AssignIdleTestSlot();
                }
                else
                {
                    _playerAgents[i].AssignKeyboardTestSlot(i);
                }
            }
        }

        /// <summary>P1だけ、選ばれたキーボード配置に加えて、接続中のコントローラーがあればそれも使えるようにする。</summary>
        private static void AssignTestFirstPlayer(PlayerAgent agent, TestKeyboardLayout keyboardLayout)
        {
            InputDevice controller = FindFirstController();
            if (keyboardLayout == TestKeyboardLayout.P1Wasd)
            {
                agent.AssignKeyboardWasdTest(controller);
            }
            else
            {
                agent.AssignKeyboardTestSlot(FirstPlayerIndex, controller);
            }

            LogControllerAssignment(controller);
        }

        /// <summary>
        /// プレイヤーが手に持つコントローラー(Proコン・Joy-Con・ゲームパッド全般)かどうか。
        /// <c>.inputactions</c> のGamepad / JoyConのバインドで読めるデバイスに合わせている(キーボードやマウスは含まない)。
        /// </summary>
        internal static bool IsPhysicalController(InputDevice device)
        {
            return device is Gamepad
                || device.layout.StartsWith(JoyConLayoutPrefix, StringComparison.Ordinal);
        }

        /// <summary>接続中のProコン・Joy-Con(ゲームパッド全般を含む)のうち、最初に見つかった1台を返す。なければnull。</summary>
        private static InputDevice FindFirstController()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (IsPhysicalController(device))
                {
                    return device;
                }
            }

            return null;
        }

        private static void LogControllerAssignment(InputDevice controller)
        {
            if (controller != null)
            {
                Debug.Log($"[PlayerAgentRepository] テストモード: P1にコントローラー({controller.layout})を追加しました。");
            }
            else
            {
                Debug.Log("[PlayerAgentRepository] テストモード: コントローラーが接続されていないため、P1もキーボードのみで操作します。");
            }
        }
    }
}
